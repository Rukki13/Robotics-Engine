using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Profiling;



public  class GlobalPlanner {

}


public class LocalPlanner {

}

public class NavigationController : RobotController
{
    [Configurable]
    public AMRController amr;

    public GlobalPlanner globalPlanner;
    [Configurable]
    public RobotBoundsController bounds;

    public bool build;

    [Configurable]
    public List<LidarDevice> lidarDevices = new List<LidarDevice>();

    [Realtime(Realtime.RealtimeLevel.Always)]
    public List<Vector2> pathPoints = new List<Vector2>();

    [Persistent]
    [Realtime(Realtime.RealtimeLevel.Always)]
    public EnvironmentMarker dockedMarker;

   

    public RobotBounds mask;
    [Configurable]
    public RobotBounds minMask;

    protected override void OnEnable() {
        base.OnEnable();
#if ROBOT
        obstacleRoot = new GameObject("Objstacles").transform;

#endif
    }

    protected override void OnDestroy() {
        base.OnDestroy();
#if ROBOT
        try {
            if (obstacleRoot != null) {
                Destroy(obstacleRoot.gameObject);
            }
        } catch (Exception e) {
            Debug.LogException(e);
        }
        try {
            obstacleTrackingThread?.Abort();
        }catch(Exception e) {
            Debug.LogException(e);
        }
#endif
    }

    public override void Initialize() {
        base.Initialize();
#if ROBOT
        
        if (ownership == Ownership.Local) {
            CheckForChanges();
        }
        obstacleTrackingThread = new Thread(ObstackleTracking);
        obstacleTrackingThread.Start();
#endif
    }




    public EnvironmentMap activeMap;
    long lastAppliedMapChange;
    public float navigationMapAgentRadius;
    void CheckForChanges() {

        var foundMap = robotTransform.FindComponentInParents<EnvironmentMap>();
#if ROBOT

        if (activeMap != foundMap || (foundMap != null && lastAppliedMapChange != activeMap.lastChange) || navigationMapAgentRadius != bounds.bounds.width * 0.5f) {
            Debug.Log("MapChanges");
            activeMap = foundMap;
            lastAppliedMapChange = activeMap.lastChange;
            navigationMapAgentRadius = bounds.bounds.width * 0.5f;
            var handle = PlayerLoopActionManager.main.AddPlayerLoopAction(GenerateNavigationMap);
            handle.WaitOne(10_000);
        }
#endif

    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        debugColors = new int[1000].Select(val => UnityEngine.Random.ColorHSV(0, 1)).ToArray();
    }
    Color[] debugColors;
    // Update is called once per frame
    void Update()
    {


#if ROBOT
        agentSettings_RemoveAsap.velocityMultiplyer= robotTransform.FindComponentInParents<RobotConrigurationRoot>().speedMultiplier;
        if (build) {
            build = false;
            GenerateNavigationMap();
        }
        
        for (int i = 0;  i < pathPoints.Count -1; i++) {
            Debug.DrawLine(pathPoints[i].AsVector3(), pathPoints[i+1].AsVector3());
        }

        
        // ObstacleTracking();
#endif

        if (previewMesh != null) {
            Graphics.DrawMesh(previewMesh, Matrix4x4.Translate(new Vector3(0,0.01f,0)), EnvironmentPrefabs.main.pointsMaterial, 0);
        }
    }


   

    Mesh previewMesh;

    public override void OnReltimeUpdate() {
        base.OnReltimeUpdate();
        if (previewMesh == null) {
            previewMesh = new Mesh();

        }
        previewMesh.Clear();
        float y = transform.position.y;
        previewMesh.vertices = pathPoints.Select(val => val.AsVector3()).ToArray();
        previewMesh.SetIndices(Enumerable.Range(0, previewMesh.vertexCount).ToArray(), MeshTopology.Lines, 0);
    }

    


    [ExportFunction("MoveTo")]
    public void MoveTo([ExportParameter("Target Position")] EnvironmentPosition environmentPosition, [ExportParameter("timeout", ExportParameter.DisplayType.Default, detail = true, defaultValue = 1000.0f)]float timeout) {

        MoveToCustom(new Transformation(environmentPosition.robotTransform.position, environmentPosition.robotTransform.rotation.eulerAngles), timeout);
    }


    [ExportFunction("MoveRelative")]
    public void MoveRelative(float distance) {
        var configRootTransform = robotTransform.FindComponentInParents<RobotConrigurationRoot>().robotTransform;
        MoveOnPath(new List<Vector2>() { configRootTransform.position.AsVector2(), (configRootTransform.position + (configRootTransform.rotation * Vector3.forward * distance)).AsVector2() }, distance < 0);
    }

    [ExportFunction("DockTo")]
    public void DockTo([ExportParameter("Target Marker")] EnvironmentMarker marker, [ExportParameter("timeout", ExportParameter.DisplayType.Default, detail = true, defaultValue = 1000.0f)] float timeout) {
#if ROBOT
        DockMarker(marker);
#endif
    }

    [ExportFunction("Undock")]
    public void Undock() {
#if ROBOT
        if(dockedMarker != null) {

            float undockDist = (dockedMarker.targetPosition.robotTransform.localPosition - dockedMarker.entryPosition.robotTransform.localPosition).magnitude;
            if (dockedMarker.targetPosition.robotTransform.localRotation.eulerAngles.y > 90) {
                MoveRelative(-undockDist);
            } else {
                MoveRelative(undockDist);
            }
            dockedMarker = null;
        }
#endif
    }


    [ExportFunction("Clear Docked Marker")]
    public void ClearDockedMarker() {

#if ROBOT
        dockedMarker = null;
#endif
    }


    public class GlobalPath {
        public List<Vector3> positions;
#if ROBOT
        public NavigationPath navigationPath;//this needs to go;
#endif

        public GlobalPath(List<Vector3> positions) {
            this.positions = positions;


        }
    }

    public void MoveOnPath(List<Vector2> positions, bool backward) {
#if ROBOT
        try {
            CheckForChanges();
            GlobalPath globalPath = new GlobalPath(positions.Select(val => val.AsVector3()).ToList());

            globalPath.navigationPath = new NavigationPath(positions[^1], agentSettings_RemoveAsap, positions, (positions[^1] - positions[^2]).normalized * (backward ? -1 : 1), false); //edgeDistances
            globalPath.navigationPath.backward = backward;
            pathPoints = globalPath.positions.Select(val => val.AsVector2()).ToList();

            LocalPlanning(globalPath);
        } finally {
            pathPoints.Clear();

        }

#endif
    }



    public void MoveToCustom(Transformation transformation, float timeout) {
#if ROBOT
        try {

            CheckForChanges();
            var configRootTransform = robotTransform.FindComponentInParents<RobotConrigurationRoot>().robotTransform;




            Debug.Log("Moving to " + transformation.translation);


            System.Diagnostics.Stopwatch stopwatch = new System.Diagnostics.Stopwatch();
            while (true) {
                bool success = false;
                GlobalPath globalPath = null;
                var handle = PlayerLoopActionManager.main.AddPlayerLoopAction(delegate () {
                    success = TryGenerateGlobalPath(new Transformation(configRootTransform.position, configRootTransform.rotation.eulerAngles), transformation, out globalPath);
                });

                handle.WaitOne(10_000);


                if (success) {
                    stopwatch.Stop();
                    stopwatch.Reset();
                    pathPoints = globalPath.positions.Select(val => val.AsVector2()).ToList();

                    if (LocalPlanning(globalPath)) {
                        return;
                    }

                } else {
                    pathPoints.Clear();
                    if (stopwatch.ElapsedMilliseconds > timeout * 1000) {
                        throw new Exception("Could not find path! " + stopwatch.ElapsedMilliseconds + "ms");
                    }
                    if (!stopwatch.IsRunning) {
                        stopwatch.Start();
                    }
                }
            }
        } finally {
            pathPoints.Clear();
        }
       
#endif
    }

#if ROBOT




    bool LocalPlanning(GlobalPath globalPath) {
            var drive = amr.drive as DifferentialDriveControler;
        try {

            var robotRootTransform = robotTransform.FindComponentInParents<RobotConrigurationRoot>().robotTransform;

            var path = globalPath.navigationPath;
            float bSign = path.backward ? -1 : 1;

            var pathPoint = globalPath.navigationPath.GetCurrentPathPoint(robotRootTransform.position.AsVector2());



            while (true) {

                Vector2 forward = (robotRootTransform.rotation * Vector3.forward).AsVector2();
                var angle = Vector2.Angle(pathPoint.dir, bSign * forward);
                Debug.Log(name + " "+  forward + " " + angle);
                if (angle < 1) {
                    break;
                }

                var angularVel = Mathf.Clamp(Vector2.SignedAngle(pathPoint.dir, path.backward ? -forward : forward) / 10, -0.5f, 0.5f) * agentSettings_RemoveAsap.velocityMultiplyer;
                angularVel = Mathf.Clamp(angularVel, -0.5f, 0.5f);
                drive.velocity = new Velocity2D(0, angularVel);
                Thread.Sleep(1);
            }
            drive.velocity = new Velocity2D(0, 0);


          
           
           
           
           





            System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();

            while (true) {
                float deltaTime = sw.ElapsedMilliseconds / 1000.0f;
                sw.Restart();
                Vector2 position = robotRootTransform.position.AsVector2();
                Vector2 forward = (robotRootTransform.rotation * Vector3.forward).AsVector2();
                pathPoint = globalPath.navigationPath.GetCurrentPathPoint(position);

                Vector2 tangent = new Vector2(-pathPoint.dir.y, pathPoint.dir.x);


                if (path.targetReached) {
                    break;
                }

                //Check for obstacles and
                List<Vector2> obstaclesInPath = new List<Vector2>();
                float currentSearchDistance = 0;
                for (int i = path.currentIndex; i < path.positions.Count - 1 && currentSearchDistance < (path.allowReplanning ? 3 : 1f); i++) {

                    Vector2 p0 = path.positions[i];
                    Vector2 p1 = path.positions[i + 1];
                    currentSearchDistance += (p0 - p1).magnitude;

                    List<StaticObstacle> _staticObstacles;
                    lock (staticObstacles) {
                        _staticObstacles = staticObstacles.ToList();
                    }
                    for (int j = 0; j < _staticObstacles.Count; j++) {
                        if (GeometryUtility.LinePointDistance(p0, p1, _staticObstacles[j].position) < navigationMapAgentRadius) {
                            obstaclesInPath.Add(_staticObstacles[j].position);
                        }
                    }
                }

                //Replan if neccessary
                if (obstaclesInPath.Count > 0) {
                    drive.velocity = new Velocity2D(0, 0);

                    if (!path.allowReplanning) {
                        Thread.Sleep(10);
                        continue;
                    }

                    return false;
                }

                //Set speed constraint
                float minSqrDist = float.MaxValue;
                Vector2 closestLaserPoint = position;
                for (int i = 0; i < lidarDevices.Count; i++) {
                    var laserPoints = lidarDevices[i]._worldPoints.ToList();
                    for (int j = 0; j < laserPoints.Count; j++) {
                        float currentSqrDist = (laserPoints[j] - (position + forward * navigationMapAgentRadius)).sqrMagnitude;
                        if (currentSqrDist < minSqrDist) {
                            minSqrDist = currentSqrDist;
                            closestLaserPoint = laserPoints[j];
                        }
                    }
                }
               
                float distanceMaxSpeed = Mathf.Max(agentSettings_RemoveAsap.edgeDistanceToMaxSpeed.Evaluate(Mathf.Sqrt(minSqrDist) - navigationMapAgentRadius), 0);
                //float distanceMaxSpeed = 1.5f;// Mathf.Max(settings.edgeDistanceToMaxSpeed.Evaluate(Mathf.Sqrt(minSqrDist) - state.radius), 0);

                float crossTrackError = Vector2.Dot(tangent, position - pathPoint.pos);
                float correctionAngle = Mathf.Atan(-crossTrackError * agentSettings_RemoveAsap.speedToAngleCorrectionGain.Evaluate(bSign * drive.velocity.linear)) * Mathf.Rad2Deg;
                float angleError = Vector2.SignedAngle(bSign * forward, pathPoint.dir) + correctionAngle;

                float pathSpeed = Mathf.Max(Vector2.Dot(pathPoint.dir, bSign * forward * bSign * drive.velocity.linear), 0);
                float pathAngularVelocity = pathSpeed * -pathPoint.anglesPerMeter * Mathf.Deg2Rad * Mathf.Max(Mathf.Cos(angleError * Mathf.Deg2Rad), 0);//

                float velRatio = agentSettings_RemoveAsap.velocityMultiplyer;


                float linVel = bSign * velRatio * Mathf.Min(distanceMaxSpeed,
                                    Mathf.Min((bSign * drive.velocity.linear / velRatio) + agentSettings_RemoveAsap.linearAcceleration * deltaTime,
                                        pathPoint.maxVelocity * Mathf.Max(Mathf.Cos(angleError * Mathf.Deg2Rad), 0)));

                float angVel = -Mathf.Clamp(angleError * agentSettings_RemoveAsap.speedToAngleCorrectionStiffness.Evaluate(bSign * drive.velocity.linear) * Mathf.Clamp(pathSpeed * 4, 0.1f, 1), -2, 2) + pathAngularVelocity;


                drive.velocity = new Velocity2D(linVel, angVel);

                //path.GetIntentionSignals(out AgvInterface.main.mainLeds.blinkRight, out AgvInterface.main.mainLeds.blinkLeft);
                //#if UNITY_EDITOR
                //            if (NavigationDebug.DebugDraw) {
                //                NavigationDebug.DrawLine(pathPoint.pos, pathPoint.pos + tangent * crossTrackError, Color.red);
                //                NavigationDebug.DrawLine(pathPoint.pos, pathPoint.pos + (Vector2)(Quaternion.Euler(0, 0, correctionAngle) * pathPoint.dir), Color.green);
                //                NavigationDebug.DrawLine(pathPoint.pos, pathPoint.pos - state.forward, Color.yellow);
                //                NavigationDebug.DrawLine(pathPoint.pos, pathPoint.pos + pathPoint.dir, Color.blue);
                //                NavigationDebug.DrawLine(state.position, pathPoint.pos, Color.red);
                //            }
                //#endif
                Thread.Sleep(1);


            }


            drive.velocity = new Velocity2D(0, 0);



            while (true) {

                Vector2 forward = (robotRootTransform.rotation * Vector3.forward).AsVector2();
                var angle = Vector2.Angle(path.targetDirection, forward);
                if (angle < 1) {
                    break;
                }

                float angularVel = Mathf.Clamp(Vector2.SignedAngle(path.targetDirection, forward) / 50, -0.5f, 0.5f) * agentSettings_RemoveAsap.velocityMultiplyer;
                angularVel = Mathf.Clamp(angularVel, -0.5f, 0.5f);
                drive.velocity = new Velocity2D(0, angularVel);

                Thread.Sleep(1);
            }
            drive.velocity = new Velocity2D(0, 0);

            return true;

        } catch (Exception e) {
            Debug.LogException(e);
            drive.velocity = new Velocity2D(0, 0);
            throw;

        }

  /*


        var newPos = new Vector2(transform.position.x, transform.position.z);

        if (AgvInterface.main.differentialDrive.linearCurrent > 0.5f && !state.hasStation && !state.hasTrailer) {
            //DriveConnection.main.SwitchSafetyFieldSets(1, 1);
            AgvInterface.main.setSafetyState(SafetyState.Wide);
        }








        if (state.path != null) {
            if (!state.path.done) {
                if (state.path.status == NavigationStatus.NoPathFound || pause) {
                    AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);
                    return;
                }
                bool disabledSafetyToReachTarget = false;//Disabled since not recommedet in production

                
#if UNITY_EDITOR
                if (NavigationDebug.DebugDraw) {
                    NavigationDebug.DrawLine((state.position + state.forward * state.radius), closestLaserPoint, Color.magenta);
                }
#endif


                //Path navigation
                var pathPoint = state.path.GetCurrentPathPoint(new Vector2(transform.position.x, transform.position.z));


                float bSign = state.path.backward ? -1 : 1;

                //InitialRotation
                if (!state.path.initialRotation) {
                    
                    //Follow Path
                } else if (!state.path.targetReached) {

                    
                    //Final Rotation
                } else if (!state.path.done) {
                    
                } else {
                    disabledSafetyToReachTarget = false;
                }
            } 
        }
        //*/

    }






    public class TruMarkerTransform {
        public Vector2 position;
        public Vector2 forward;
        public Vector2 right { get { return new Vector2(forward.y, -forward.x); } }

        public TruMarkerTransform(Vector2 position, Vector2 forward) {
            this.position = position;
            this.forward = forward;
        }
    }



    public void DockMarker(EnvironmentMarker marker) {

        Undock();

        string markerName = "";


        switch (marker) {
            case EnvironmentLVLMarker lvl:
                markerName = "lvl";
                break;
            case EnvironmentFourCircleMarker lvl:
                markerName = "4circle";
                break;
            case EnvironmentBarMarker lvl:
                markerName = "bar";
                break;
            default:
                throw new Exception("Marker Detection not found!");
        }
       

        var drive = amr.drive as DifferentialDriveControler;
        var robotRootTransform = robotTransform.FindComponentInParents<RobotConrigurationRoot>().robotTransform;

        try {
            

            Vector2 stationPosition = marker.robotTransform.position;
            bool frontMarker = Vector3.Dot(marker.robotTransform.forward, marker.targetPosition.robotTransform.forward) < 0;
            Vector2 targetOffset = marker.targetPosition.robotTransform.localPosition.AsVector2();
            bool stopDocking = false;



            MoveToCustom(new Transformation(marker.entryPosition.robotTransform.position, marker.entryPosition.robotTransform.rotation.eulerAngles), 10);










            //Initial detection

            TruMarkerTransform resultMarker = null;
            Matrix4x4 searchPos = Matrix4x4.TRS(marker.robotTransform.position.AsVector2().AsVector3(), Quaternion.Euler(0, marker.robotTransform.rotation.eulerAngles.y,0), Vector3.one);
            int retries = 0;


            for (int i = 0; i < 30; i++) {
                if (MarkerDetection.main.DetectMarker(markerName, lidarDevices, searchPos, out var marterTransform)) {
                    resultMarker = new TruMarkerTransform(marterTransform.GetPosition().AsVector2(), (marterTransform.rotation * Vector3.forward).AsVector2());

                    break;
                } else {
                    if (i >= 29) {
                        throw new Exception($"Could not detect marker {marker.name}!");
                    }
                    drive.velocity = new Velocity2D(0, 0.2f);
                    Thread.Sleep(1000);
                    drive.velocity = new Velocity2D(0, 0);
                }
            }

            List<TruMarkerTransform> markerBuffer = new List<TruMarkerTransform>();

            while (markerBuffer.Count < 10) {
                if (MarkerDetection.main.DetectMarker(markerName, lidarDevices, searchPos, out var newMarkerTransform)) {
                    markerBuffer.Add(new TruMarkerTransform(newMarkerTransform.GetPosition().AsVector2(), (newMarkerTransform.rotation * Vector3.forward).AsVector2()));
                }
                Thread.Sleep(10);
            }

            resultMarker.forward = new Vector2(markerBuffer.Average(val => val.forward.x), markerBuffer.Average(val => val.forward.y)).normalized;
            resultMarker.position = new Vector2(markerBuffer.Average(val => val.position.x), markerBuffer.Average(val => val.position.y));






            Debug.Log("Marker found at " + resultMarker.position);



            MoveToCustom(new Transformation((resultMarker.position + resultMarker.right * marker.entryPosition.robotTransform.localPosition.x +
                                                                    resultMarker.forward * marker.entryPosition.robotTransform.localPosition.z).AsVector3(), marker.entryPosition.robotTransform.rotation.eulerAngles), 10);

            retries = 0;
            while (markerBuffer.Count < 30) {
                if (MarkerDetection.main.DetectMarker(markerName, lidarDevices, searchPos, out var newMarkerTransform)) {
                    markerBuffer.Add(new TruMarkerTransform(newMarkerTransform.GetPosition().AsVector2(), (newMarkerTransform.rotation * Vector3.forward).AsVector2()));
                }
                Thread.Sleep(10);
            }




            dockedMarker = marker;


            if (frontMarker) {

                int count = 0;
                while (true) {

                    if (MarkerDetection.main.DetectMarker(markerName, lidarDevices, searchPos, out var newMarkerTransform)) {
                        markerBuffer.Add(new TruMarkerTransform(newMarkerTransform.GetPosition().AsVector2(), (newMarkerTransform.rotation * Vector3.forward).AsVector2()));
                        if (markerBuffer.Count > 50) {
                            markerBuffer.RemoveAt(0);
                        }
                    }

                    resultMarker.forward = new Vector2(markerBuffer.Average(val => val.forward.x), markerBuffer.Average(val => val.forward.y)).normalized;
                    resultMarker.position = new Vector2(markerBuffer.Average(val => val.position.x), markerBuffer.Average(val => val.position.y));

                    searchPos = Matrix4x4.TRS(new Vector3(resultMarker.position.x, 0, resultMarker.position.y), Quaternion.Euler(0, -Vector2.SignedAngle(new Vector2(0, 1), resultMarker.forward), 0), Vector3.one);
                    Debug.DrawRay(resultMarker.position.AsVector3(), resultMarker.forward.AsVector3(), Color.green); ;

                    Vector2 targetPos = resultMarker.position + targetOffset.y * resultMarker.forward + targetOffset.x * resultMarker.right;


                    Vector2 robotPos = robotRootTransform.position.AsVector2();
                    Vector2 direction = robotPos - targetPos;
                    float angleOffset = Vector2.SignedAngle(robotRootTransform.forward.AsVector2(), -resultMarker.forward);
                    float forwardOffset = Vector2.Dot(direction, resultMarker.forward);

                    bool closeToTarget = forwardOffset < 0.05f;
                    if (!closeToTarget) {
                    }

                    float angularSpeed;
                    float linearSpeed;
                    if (closeToTarget) {
                        var targetAngle = Vector2.SignedAngle(-robotRootTransform.forward.AsVector2(), resultMarker.forward);
                        angularSpeed = Mathf.Clamp(targetAngle, -2, 2) * 0.05f;
                        linearSpeed = -(-0.05f - 0.1f * Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(angleOffset / 5)), 0.5f) * Mathf.Clamp01(forwardOffset)) * 0.5f;

                    } else {
                        angleOffset = Vector2.SignedAngle(robotRootTransform.forward.AsVector2(), -resultMarker.forward);// realRobot.transform.eulerAngles.y - (testVLMarker.main.vLMarkerTransform.eulerAngles.y - 90);
                        forwardOffset = Vector2.Dot(robotRootTransform.position.AsVector2() - resultMarker.position, resultMarker.forward) - targetOffset.y;

                        var targetAngle = -Mathf.Clamp(Vector2.Dot(robotRootTransform.position.AsVector2() - resultMarker.position, new Vector2(-resultMarker.forward.y, resultMarker.forward.x)), -0.05f, 0.05f) * 50 * 5;
                        targetAngle = Mathf.Clamp(targetAngle, -15, 15);
                        angularSpeed = -Mathf.Clamp(targetAngle - angleOffset, -2, 2) * 0.05f;
                        linearSpeed = -(-0.05f - 0.15f * Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(angleOffset / 5)), 0.5f) * Mathf.Clamp01((forwardOffset * 100) / 20));
                    }


                    if (float.IsNaN(linearSpeed) || float.IsNaN(angularSpeed)) {
                        Debug.LogError("Docking code produced NAN " + linearSpeed + " " + angularSpeed);
                        drive.velocity = new Velocity2D(0, 0);
                        throw new System.Exception("Docking code produced NAN " + linearSpeed + " " + angularSpeed);
                    }

                    drive.velocity = new Velocity2D(linearSpeed, -angularSpeed);

                    if (forwardOffset < 0) {
                        drive.velocity = new Velocity2D(0, 0);

                        break;
                    }
                    Thread.Sleep(10);
                }

            } else {

                int count = 0;
                while (true) {

                    if (MarkerDetection.main.DetectMarker(markerName, lidarDevices, searchPos, out var newMarkerTransform)) {
                        markerBuffer.Add(new TruMarkerTransform(newMarkerTransform.GetPosition().AsVector2(), (newMarkerTransform.rotation * Vector3.forward).AsVector2()));
                        if (markerBuffer.Count > 50) {
                            markerBuffer.RemoveAt(0);
                        }
                    }

                    resultMarker.forward = new Vector2(markerBuffer.Average(val => val.forward.x), markerBuffer.Average(val => val.forward.y)).normalized;
                    resultMarker.position = new Vector2(markerBuffer.Average(val => val.position.x), markerBuffer.Average(val => val.position.y));

                    searchPos = Matrix4x4.TRS(new Vector3(resultMarker.position.x, 0, resultMarker.position.y), Quaternion.Euler(0, -Vector2.SignedAngle(new Vector2(0, 1), resultMarker.forward), 0), Vector3.one);
                    Debug.DrawRay(resultMarker.position.AsVector3(), resultMarker.forward.AsVector3(), Color.green); ;

                    Vector2 targetPos = resultMarker.position + targetOffset.y * resultMarker.forward + targetOffset.x * resultMarker.right;


                    Vector2 robotPos = robotRootTransform.position.AsVector2();
                    Vector2 direction = robotPos - targetPos;


                    float angleOffset = Vector2.SignedAngle(robotRootTransform.forward.AsVector2(), resultMarker.forward);
                    float forwardOffset = Vector2.Dot(direction, resultMarker.forward);

                    Vector2 straightmovepath = 0.05f * resultMarker.forward;
                    bool closeToTarget = forwardOffset < 0.05f;
                    if (!closeToTarget) {
                        direction -= straightmovepath;
                    }
                    float offsetangle = Vector2.SignedAngle(resultMarker.forward, direction);

                    Vector2 targetdirection = Quaternion.Euler(0, 0, offsetangle) * direction;
                    Debug.DrawRay(new Vector3(robotPos.x, 0, robotPos.y), new Vector3(-targetdirection.x, 0, -targetdirection.y), Color.cyan);

                    var targetAngle = Vector2.SignedAngle(robotRootTransform.forward.AsVector2(), targetdirection);
                    float angularSpeed;
                    float linearSpeed;
                    if (closeToTarget) {
                        targetAngle = Vector2.SignedAngle(robotRootTransform.forward.AsVector2(), resultMarker.forward);
                        angularSpeed = Mathf.Clamp(targetAngle, -2, 2) * 0.05f;
                        linearSpeed = (-0.05f - 0.1f * Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(angleOffset / 5)), 0.5f) * Mathf.Clamp01(forwardOffset)) * 0.5f;

                    } else {
                        angleOffset = Vector2.SignedAngle(robotRootTransform.forward.AsVector2(), resultMarker.forward);// realRobot.transform.eulerAngles.y - (testVLMarker.main.vLMarkerTransform.eulerAngles.y - 90);
                        forwardOffset = Vector2.Dot(robotRootTransform.position.AsVector2() - resultMarker.position, resultMarker.forward) - targetOffset.y;

                        targetAngle = -Mathf.Clamp(Vector2.Dot(robotRootTransform.position.AsVector2() - resultMarker.position, new Vector2(-resultMarker.forward.y, resultMarker.forward.x)), -0.05f, 0.05f) * 50 * 5;
                        targetAngle = Mathf.Clamp(targetAngle, -15, 15);
                        angularSpeed = -Mathf.Clamp(targetAngle - angleOffset, -2, 2) * 0.05f;
                        linearSpeed = -0.05f - 0.15f * Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(angleOffset / 5)), 0.5f) * Mathf.Clamp01((forwardOffset * 100) / 20);
                    }



                    if (float.IsNaN(linearSpeed) || float.IsNaN(angularSpeed)) {
                        Debug.LogError("Docking code produced NAN " + linearSpeed + " " + angularSpeed);
                        drive.velocity = new Velocity2D(0, 0);
                        throw new System.Exception("Docking code produced NAN " + linearSpeed + " " + angularSpeed);
                    }

                    drive.velocity = new Velocity2D(linearSpeed, -angularSpeed);

                    if (forwardOffset < 0) {
                        drive.velocity = new Velocity2D(0, 0);

                        break;
                    }
                    Thread.Sleep(10);
                }

               //int count = 0;
               //while (!stopDocking) {
               //    var cropedLaserPoints = FollowUnityPath.main.GetLaserData().Where(val => (val - stationPosition).magnitude < 0.5f).ToList();
               //   
               //    var foundMarker = newMarkerDetection.DetectMarker(markerName, cropedLaserPoints, searchPos, out var newMarkerTransform); ;// ICPLineRegistration.FindMarker(ICPLineRegistration.lvlMarker, cropedLaserPoints, resultMarker);
               //    if (foundMarker) {
               //        markerBuffer.Add(new TruMarkerTransform(newMarkerTransform.GetPosition().AsVector2(), (newMarkerTransform.rotation * Vector3.forward).AsVector2()));
               //        if (markerBuffer.Count > 50) {
               //            markerBuffer.RemoveAt(0);
               //        }
               //    }
               //
               //    resultMarker.forward = new Vector2(markerBuffer.Average(val => val.forward.x), markerBuffer.Average(val => val.forward.y)).normalized;
               //    resultMarker.position = new Vector2(markerBuffer.Average(val => val.position.x), markerBuffer.Average(val => val.position.y));
               //
               //    searchPos = Matrix4x4.TRS(new Vector3(resultMarker.position.x, 0, resultMarker.position.y), Quaternion.Euler(0, -Vector2.SignedAngle(new Vector2(0, 1), resultMarker.forward), 0), Vector3.one);
               //    Debug.DrawRay(resultMarker.position.AsVector3(), resultMarker.forward.AsVector3(), Color.green); ;
               //  
               //
               //    Vector2 targetPos = resultMarker.position + targetOffset.y * resultMarker.forward + targetOffset.x * resultMarker.right;
               //    Vector2 robotPos = NavigationAgent.main.state.position;
               //    Vector2 direction = robotPos - targetPos;
               //  
               //
               //    if (float.IsNaN(linearSpeed) || float.IsNaN(angularSpeed)) {
               //        NavigationAgent.main.LogEvent("Docking code produced NAN " + linearSpeed + " " + angularSpeed);
               //        AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);
               //
               //        throw new System.Exception("Docking code produced NAN " + linearSpeed + " " + angularSpeed);
               //    }
               //
               //
               //
               //
               //    AgvInterface.main.differentialDrive.SetTargetVelocity(linearSpeed * Navigation.NavigationAgent.main.settings.velocityMultiplyer, angularSpeed);
               //
               //    if (forwardOffset < 0) {
               //        AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);
               //
               //        break;
               //    }
               //
               //    yield return new WaitForEndOfFrame();
               //}
                
              //  yield return new WaitForEndOfFrame();
            }
        } finally {
            drive.velocity = new Velocity2D(0, 0);
        }
    }

    void GlobalPlanner() {

    }



    void LocalPlannerThread() {
        while (true) {
            try {
                






            } catch(Exception e) {
                Debug.LogException(e);
                //drive.velocity = new Velocity2D(0,0);
            }
            Thread.Sleep(1);
        }

    }






















    public NavigationAgentSettings agentSettings_RemoveAsap = new NavigationAgentSettings();
    [Serializable]
    public class NavigationAgentSettings {

        public AnimationCurve speedToAngleCorrectionGain { get { return new AnimationCurve(new Keyframe(0.002315577f, 3.008713f, -1.256722f, -1.256722f, 0, 0.3333333f), new Keyframe(2.002509f, 0.4950253f, -1.256722f, -1.256722f, 0.3333333f, 0)); } }
        public AnimationCurve speedToAngleCorrectionStiffness { get { return new AnimationCurve(new Keyframe(0.002657475f, 0.02987529f, -0.01428408f, -0.01428408f, 0f, 0.3333333f), new Keyframe(0.9985f, 0.0156506f, -0.01428408f, -0.01428408f, 0.3333333f, 0f)); } }

        public AnimationCurve edgeDistanceToMaxSpeed { get { return new AnimationCurve(new Keyframe(0.006285672f, 0.3071854f, 0.5188608f, 0.3585037f, 0f, 0.5902777f) { weightedMode = WeightedMode.Out }, new Keyframe(1.998413f, 2.016876f, 0.1602803f, 0.1602803f, 0.5442473f, 0f) { weightedMode = WeightedMode.In }); } }
        public AnimationCurve anglesPerMeterToMaxSpeed { get { return new AnimationCurve(new Keyframe(0.09517819f, 2.014746f, -0.06265815f, -0.06265815f, 0f, 0.04085953f) { weightedMode = WeightedMode.None }, new Keyframe(87.38536f, 0.2096971f, -0.008922285f, -0.008922285f, 0.08384782f, 0f) { weightedMode = WeightedMode.None }); } }
        public float maxVelocity = 1.5f;
        public float velocityMultiplyer = 1;

        [Range(0.001f, 4)]
        public float linearAcceleration = 0.3f;

        [Range(0.001f, 1)]
        public float decelleraton = 0.3f;


    }


    [Configurable]
    public float pathSubdivisionLength = 0.5f;
    [Range(0, 10)]
    [Configurable]
    public int pathSmoothingItterations = 10;
    [Configurable]
    public float pathEdgeCompensation = 0.15f;
    [Configurable]
    public float pathMaxEdgeCompensation = 0.25f;
    bool TryGenerateGlobalPath(Transformation start, Transformation target, out GlobalPath globalPath) {
        //public NavigationPath GetPath(NavigationAgent agent, Vector2 to, Vector2 direction, bool allowReplaning = true) {


        NavMeshPath navMeshPath = new NavMeshPath();

        Matrix4x4 mapToWorld = Matrix4x4.TRS(activeMap.robotTransform.localPosition, activeMap.robotTransform.localRotation, Vector3.one);


        NavMesh.CalculatePath(start.translation, target.translation, NavMesh.AllAreas, navMeshPath);

        Debug.Log("GOTO 1: " + navMeshPath.status);
        if (navMeshPath.status != NavMeshPathStatus.PathComplete) {
            Debug.LogError("Could not find Path");
            globalPath = null;
            return false;
        }
        var corners = navMeshPath.corners.Select(val => new Vector2(val.x, val.z)).ToList();

        //subdividePath
        for (int i = 0; i < corners.Count - 1; i++) {
            var p0 = corners[i];
            var p1 = corners[i + 1];
            float length = (p0 - p1).magnitude;

            int subDivs = Mathf.FloorToInt(length / pathSubdivisionLength);

            for (int j = 1; j <= subDivs; j++) {
                corners.Insert(i + 1, Vector2.Lerp(p0, p1, j / (float)(subDivs + 1)));
                i++;
            }
        }

        bool resamplePingPong = false;
        //Processing
        for (int i = 0; i < pathSmoothingItterations; i++) {

            for (int j = 1; j < corners.Count - 1; j++) {
                var p0 = corners[j];
                var p1 = corners[j + 1];
                var dir = (p1 - p0).normalized;
                var tangent = new Vector2(-dir.y, dir.x);
                NavMeshHit edgeHit;
                NavMesh.FindClosestEdge(new Vector3(p0.x, 0, p0.y), out edgeHit, NavMesh.AllAreas);
                if (edgeHit.distance < pathMaxEdgeCompensation) {
                    NavMeshHit moveHit;
                    Vector2 edgeHitNormal = new Vector2(edgeHit.normal.x, edgeHit.normal.z);
                    edgeHitNormal = (tangent * Vector3.Dot(tangent, edgeHitNormal));// Vector3.Reflect(edgeHit.normal, dir);
                    NavMesh.Raycast(new Vector3(p0.x, 0, p0.y), new Vector3(p0.x, 0, p0.y) + new Vector3(edgeHitNormal.x, 0, edgeHitNormal.y) * 1000, out moveHit, NavMesh.AllAreas);
                    p0 += edgeHitNormal * Mathf.Min(Mathf.Max(0, (moveHit.distance - edgeHit.distance) / 2), pathEdgeCompensation) * (pathMaxEdgeCompensation - Mathf.Min(pathMaxEdgeCompensation, edgeHit.distance)) / pathMaxEdgeCompensation;// Mathf.Min(stopDistance, (edgeHit.distance + moveHit.distance)/2) * ((stopDistance - Mathf.Min(stopDistance, edgeHit.distance)) / stopDistance) ;

                    Debug.DrawRay(edgeHit.position, new Vector3(edgeHitNormal.x, 0, edgeHitNormal.y) * edgeHit.distance, new Color(1, 0.5f, 0));
                }
                corners[j] = p0;
            }

            var resampled = new List<Vector2>();
            resampled.Add(corners[0]);
            for (int j = (resamplePingPong ? 0 : 1); j < corners.Count - (resamplePingPong ? 1 : 2); j++) {
                resampled.Add((corners[j] + corners[j + 1]) / 2);
            }
            resampled.Add(corners[corners.Count - 1]);
            resamplePingPong = !resamplePingPong;
            corners = resampled;
        }

        globalPath = new GlobalPath(corners.Select(val => val.AsVector3()).ToList());
        globalPath.navigationPath =  new NavigationPath(start.translation.AsVector2(), agentSettings_RemoveAsap, corners, (Quaternion.Euler(target.rotation) * Vector3.forward).AsVector2(), true); //edgeDistances

        return true;
    }


    List<NavMeshBuildSource> areaSources = new List<NavMeshBuildSource>();

    List<Mesh> areaMeshes = new List<Mesh>();
    [Configurable(Configurable.PermissionLevel.Developer)]
    public NavmeshSettings navMeshSettings;
    [Serializable]
    public class NavmeshSettings {
        public int borderStepCount;
        public float borderStepSize;
        public float borderStepCost;
    }


    public void GenerateNavigationMap() {
        NavMesh.RemoveAllNavMeshData();
        if(activeMap == null) {
            return;
        }
        try {

            stopObstacleTracking = true;
            lock (staticObstacles) {
                for (int i = 0; i < staticObstacles.Count; i++) {
                    staticObstacles[i].Destroy();

                    staticObstacles.Clear();
                }
            }

            //Setup
            int layermaskAll = ~0;
            Bounds bounds = new Bounds(Vector3.zero, Vector3.one * 1000);
            NavMeshBuildSettings settings = new NavMeshBuildSettings() { agentClimb = 0.2f, agentHeight = 2, agentSlope = 0.2f, minRegionArea = 0.1f };
            settings.agentRadius = 0;
            List<NavMeshBuildMarkup> markups = new List<NavMeshBuildMarkup>() {
                new NavMeshBuildMarkup() { area = 0, ignoreFromBuild = false}
            };
            List<NavMeshBuildSource> sources = new List<NavMeshBuildSource>();

            //NavMeshBuilder.CollectSources(buildRoot, layermaskAll, navMeshCollectGeometry, 0, markups, sources);


            Debug.Log(settings.maxJumpAcrossDistance);
            //Build Border Areas
            Matrix4x4 transformation = activeMap.transform.localToWorldMatrix;
            Mesh baseMesh = new Mesh();
            baseMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            baseMesh.vertices = activeMap.mapMesh.vertices.Select(val => transformation.MultiplyPoint(val)).ToArray();
            baseMesh.triangles = activeMap.mapMesh.triangles;
            baseMesh.RecalculateBounds();


            var currentSource = new List<NavMeshBuildSource>() { new NavMeshBuildSource() { area = 3, shape = NavMeshBuildSourceShape.Mesh, sourceObject = baseMesh, size = baseMesh.bounds.size, transform = Matrix4x4.identity } };


            int contranctSteps = Mathf.FloorToInt(navigationMapAgentRadius / 0.5f);
            settings.agentRadius = 0.4f;
            float contranctFrac = Mathf.Max(navigationMapAgentRadius % 0.5f - 0.1f, 0);
            if (contranctFrac > 0) {
                contranctSteps += 1;
            }
            for (int i = 0; i < contranctSteps; i++) {
                settings.agentRadius = (i == contranctSteps - 1 && contranctFrac > 0) ? contranctFrac : 0.4f;

                NavMeshData data = NavMeshBuilder.BuildNavMeshData(settings, currentSource, bounds, Vector3.zero, Quaternion.identity);
                NavMesh.RemoveAllNavMeshData();
                NavMesh.AddNavMeshData(data);
                NavMeshTriangulation triangulation = NavMesh.CalculateTriangulation();

                Mesh mesh = new Mesh();
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.vertices = triangulation.vertices.Select(val => val.y < 0.2f ? new Vector3(val.x, 0, val.z) : Vector3.zero).ToArray();
                mesh.triangles = triangulation.indices;
                mesh.RecalculateBounds();


                var meshSource = new NavMeshBuildSource() { area = 0, shape = NavMeshBuildSourceShape.Mesh, sourceObject = mesh, size = mesh.bounds.size, transform = Matrix4x4.identity };
                currentSource = new List<NavMeshBuildSource>() { meshSource };
            }




            areaSources.Clear();
            areaMeshes.Clear();


            for (int i = 0; i < navMeshSettings.borderStepCount; i++) {
                settings.agentRadius = navMeshSettings.borderStepSize * i;
                NavMeshData data = NavMeshBuilder.BuildNavMeshData(settings, currentSource, bounds, Vector3.zero, Quaternion.identity);
                NavMesh.RemoveAllNavMeshData();
                NavMesh.AddNavMeshData(data);
                NavMeshTriangulation triangulation = NavMesh.CalculateTriangulation();

                Mesh mesh = new Mesh();
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.vertices = triangulation.vertices.Select(val => val.y < 0.2f ? new Vector3(val.x, 0, val.z) : Vector3.zero).ToArray();
                mesh.triangles = triangulation.indices;
                mesh.RecalculateBounds();
                areaMeshes.Add(mesh);
                var meshSource = new NavMeshBuildSource() { area = 3 + i, shape = NavMeshBuildSourceShape.Mesh, sourceObject = mesh, size = mesh.bounds.size, transform = Matrix4x4.identity };
                areaSources.Add(meshSource);
                currentSource = new List<NavMeshBuildSource>() { meshSource };
            }





            for (int i = 0; i < navMeshSettings.borderStepCount; i++) {
                NavMesh.SetAreaCost(i + 3, (navMeshSettings.borderStepCount - i) * navMeshSettings.borderStepCost);
            }

            areaSources.Clear();

            for (int i = 0; i < navMeshSettings.borderStepCount; i++) {
                areaSources.Add(new NavMeshBuildSource() { area = 3 + i, shape = NavMeshBuildSourceShape.Mesh, sourceObject = areaMeshes[i], size = areaMeshes[i].bounds.size, transform = Matrix4x4.identity });
            }



            settings = new NavMeshBuildSettings() { agentRadius = 0, agentClimb = 0.1f, agentHeight = 2, agentSlope = 0 };

            //Bake Navigation Mesh
            NavMeshData areaData = NavMeshBuilder.BuildNavMeshData(settings, areaSources, new Bounds(Vector3.zero, Vector3.one * 1000), Vector3.zero, Quaternion.identity);
            NavMesh.RemoveAllNavMeshData();
            NavMesh.AddNavMeshData(areaData);
        } finally {
            stopObstacleTracking = false;
        }

    }

    [Serializable]
    public class StaticObstacle {
        public UnityEngine.AI.NavMeshObstacle obstacle;
        public bool hasObstacle;
        public Vector2 position;
        public DateTime firstSeen;
        public DateTime lastSeen;
        public DateTime seeThrough;
        public float radius;
        public bool currentlySeeThrough;
        public bool inCriticalZone;
        public StaticObstacle(Vector2 position, float radius) {
            this.position = position;
            this.radius = radius;
            firstSeen = DateTime.Now;
            lastSeen = firstSeen;
            seeThrough = DateTime.Now;

        }
        public void CreateObstacle(Transform obstacleRoot) {
            PlayerLoopActionManager.main.AddPlayerLoopAction(delegate () {
                if (obstacle == null) {
                    hasObstacle = true;
                    obstacle = new GameObject().AddComponent<UnityEngine.AI.NavMeshObstacle>();
                    obstacle.transform.parent = obstacleRoot;
                    obstacle.shape = UnityEngine.AI.NavMeshObstacleShape.Capsule;

                    obstacle.carving = true;
                    obstacle.carveOnlyStationary = false;
                    obstacle.carvingTimeToStationary = 0;
                    obstacle.transform.position = new Vector3(position.x, 0, position.y);
                    UpdateSize(radius);
                }
            });
            
        }

        public void UpdateSize(float radius) {
            this.radius = radius;
            if (obstacle != null) {
                obstacle.size = new Vector3(radius * 2, 1, radius * 2);
                obstacle.radius = Mathf.Max(radius, 0.1f);
            }
        }

        public void Destroy() {
                PlayerLoopActionManager.main.AddPlayerLoopAction(delegate () {
                if (obstacle != null) {

                    obstacle.name = "destroyed";
                    GameObject.Destroy(obstacle.gameObject);
                        hasObstacle = false;
                    }

                });
        }
    }
    public bool SamplePosition(Vector2 position) {
        return false;
        //position -= rasterTranslation;
        //if (rasterMap == null) { return false; }
        //;
        //return rasterMap.GetPixel(Mathf.RoundToInt(position.x / rasterResolution + 0.5f), Mathf.RoundToInt(position.y / rasterResolution + 0.5f)).r > 0;// NavMesh.SamplePosition(new Vector3(position.x, 0, position.y), out var hit, NavMesh.AllAreas,);
    }

    public List<StaticObstacle> staticObstacles = new List<StaticObstacle>();

    public float maxObstacleDistance = 3;
    public float obstacleRadius = 0.1f;
    Transform obstacleRoot;

    Thread obstacleTrackingThread;
    bool stopObstacleTracking = false;
    public void ObstackleTracking() {


        while (true) {

            try {
                if (stopObstacleTracking) {
                    lock (staticObstacles) {
                        for (int i = 0; i < staticObstacles.Count; i++) {
                            staticObstacles[i].Destroy();

                            staticObstacles.Clear();
                        }
                    }
                    Thread.Sleep(10);
                }


                var robotRootTransform = robotTransform.FindComponentInParents<RobotConrigurationRoot>().robotTransform;



                var navigationAgentPos = robotRootTransform.position.AsVector2();
                var navigationAgentForward = (robotRootTransform.rotation * Vector3.forward).AsVector2();


                Profiler.BeginSample("Grab Laser Input");
                var laserPoints = lidarDevices.SelectMany(val => val._worldPoints).Where(val => val != Vector2.zero).ToList();
                //var originalLaserPoints = laserPoints.ToList();
                float maxObstacleDistanceSqr = maxObstacleDistance * maxObstacleDistance;
                laserPoints = laserPoints.Where(val => (navigationAgentPos - val).sqrMagnitude < maxObstacleDistanceSqr).ToList();


                var pos = robotRootTransform.position;
                var rot = robotRootTransform.rotation;
                rot = Quaternion.Inverse(rot);

                var currentMask = new RobotBounds();
                currentMask.min = Vector3.Min(minMask.min, mask.min);
                currentMask.max = Vector3.Max(minMask.max, mask.max);

                laserPoints = laserPoints.Where(val => !currentMask.Contains2D((rot * (val.AsVector3() - pos)).AsVector2())).ToList();
                for (int i = 0; i < laserPoints.Count-1; i++) {
                    Debug.DrawLine(laserPoints[i].AsVector3(), laserPoints[i + 1].AsVector3(), Color.cyan);
                }
                Profiler.EndSample();


                //Downsample To Grid
                Profiler.BeginSample("Downsample");

                laserPoints = laserPoints.Select(val => new Vector2(Mathf.Round(val.x * 10) / 10, Mathf.Round(val.y * 10) / 10)).Distinct().Where(val => !SamplePosition(val)).ToList();


                for (int i = 0; i < laserPoints.Count; i++) {
                    //trackedObstacles.BinarySearch()
                }



                Profiler.EndSample();


                Profiler.BeginSample("Create Obstacles");


                for (int i = 0; i < laserPoints.Count; i++) {
                    var match = staticObstacles.FirstOrDefault(val => val.position == laserPoints[i]);
                    if (match == null) {
                        var newObstacle = new StaticObstacle(laserPoints[i], navigationMapAgentRadius - obstacleRadius);
                        lock (staticObstacles) {
                            staticObstacles.Add(newObstacle);
                        }
                        // newObstacle.inCriticalZone = SampleCriticalZone(laserPoints[i]);
                    } else {
                        match.lastSeen = DateTime.Now;

                    }
                }
                for (int i = 0; i < staticObstacles.Count; i++) {
                    var match = staticObstacles[i];
                    if (match.firstSeen == match.lastSeen && (DateTime.Now - match.firstSeen).TotalMilliseconds > 300) {
                        staticObstacles[i].Destroy();
                        lock (staticObstacles) {
                            staticObstacles.RemoveAt(i);
                        }
                        i--;
                    }
                    //create world Obstacle
                    if (!match.inCriticalZone && (match.lastSeen - match.firstSeen).TotalMilliseconds > 300) {
                        if (!match.hasObstacle) {
                            match.CreateObstacle(obstacleRoot);
                        }
                    }
                }

                Profiler.EndSample();


                Profiler.BeginSample("Update Obstacles");

                for (int i = 0; i < laserPoints.Count; i++) {
                    var match = staticObstacles.FirstOrDefault(val => val.position == laserPoints[i]);
                    if (match != null) {
                        match.lastSeen = DateTime.Now;
                    }
                }
                for (int i = 0; i < staticObstacles.Count; i++) {
                    if ((DateTime.Now - staticObstacles[i].lastSeen).TotalSeconds >= 5 || currentMask.Contains2D((rot * (staticObstacles[i].position.AsVector3() - pos)).AsVector2())) {
                        staticObstacles[i].Destroy();
                        lock (staticObstacles) {
                            staticObstacles.RemoveAt(i);
                        }
                        i--;
                    }
                }


                Profiler.EndSample();

                for (int i = 0; i < staticObstacles.Count; i++) {
                    staticObstacles[i].currentlySeeThrough = false;
                }


                for (int i = 0; i < lidarDevices.Count; i++) {
                    ApplyVisibilityMask(lidarDevices[i].robotTransform.position.AsVector2(),
                    lidarDevices[i]._worldPoints.Where(val => !currentMask.Contains2D((rot * (val.AsVector3() - pos)).AsVector2())).ToList());
                }


                for (int i = 0; i < staticObstacles.Count; i++) {
                    var currentObstacle = staticObstacles[i];
                    if (currentObstacle.currentlySeeThrough) {
                        if ((DateTime.Now - currentObstacle.seeThrough).TotalSeconds > 1) {
                            staticObstacles[i].Destroy();
                            lock (staticObstacles) {
                                staticObstacles.RemoveAt(i);
                            }
                            i--;
                        }
                    } else {
                        currentObstacle.seeThrough = DateTime.Now;
                    }
                }


                for (int i = 0; i < staticObstacles.Count; i++) {
                    staticObstacles[i].currentlySeeThrough = false;
                }
                //if (drawObstacles) {
                //    for (int i = 0; i < staticObstacles.Count; i++) {
                //        if (staticObstacles[i].obstacle != null) {
                //            NavigationDebug.DrawCircle(staticObstacles[i].position, navigationMapAgentRadius, Color.yellow);
                //        }
                //    }
                //}

            } catch (Exception e) {
                Debug.LogException(e);
            }

            Thread.Sleep(20);
        }
    }



    void ApplyVisibilityMask(Vector2 laserPos, List<Vector2> laserPoints) {

        Profiler.BeginSample("Generate Laser Mask");
        //Remove Dynamic with LaserMask
        float[] distancesForAngle = Enumerable.Repeat(0.0f, 360).ToArray();
        var rasterizedLaserPoints = laserPoints.ToList();// FindObjectOfType<NavigationAgent>().state.unfilteredLaserPointsFront;//.Select(val => new Vector2(Mathf.Round(val.x * 10) / 10, Mathf.Round(val.y * 10) / 10)).Distinct().ToList();
        if (rasterizedLaserPoints.Count == 0) {
            return;
        }

        //Vector2 laserPosFront = new Vector2(FindObjectOfType<NavigationAgent>().frontLaserTransform.position.x, FindObjectOfType<NavigationAgent>().frontLaserTransform.position.z);
        Vector2 laserStartNormal = (rasterizedLaserPoints[0] - laserPos).normalized;
        float angleRange = Mathf.Clamp(Mathf.RoundToInt(Vector2.SignedAngle(laserStartNormal, rasterizedLaserPoints.Last() - laserPos) + 180), 0, 360);

        for (int i = 0; i < rasterizedLaserPoints.Count; i++) {
            Vector2 currentLaserPoint = rasterizedLaserPoints[i];
            Vector2 relativeLaserPoint = currentLaserPoint - laserPos;
            float currentDistance = relativeLaserPoint.magnitude;
            int angle = Mathf.Clamp(Mathf.RoundToInt(Vector2.SignedAngle(laserStartNormal, relativeLaserPoint) + 180), 0, 359);
            float lastAngleDistance = distancesForAngle[angle];
            if (lastAngleDistance == 0 || lastAngleDistance > currentDistance) {
                distancesForAngle[angle] = currentDistance;
            }
        }




        Profiler.EndSample();
        PlayerLoopActionManager.main.AddPlayerLoopAction(delegate () {
            var laserMaskPositions = new Vector2[360];
            for (int i = 0; i < distancesForAngle.Length; i++) {
                int angle = i - 180;
                laserMaskPositions[i] = (Vector2)(Quaternion.Euler(0, 0, angle) * laserStartNormal) * distancesForAngle[i];

            }

            for (int i = 0; i < laserMaskPositions.Length; i++) {
                Navigation.NavigationDebug.DrawLine(laserPos + laserMaskPositions[i], laserPos + laserMaskPositions[(i + 1) % laserMaskPositions.Length], Color.green);
            }
        });


        //TODO maybe put laserpoints into buckets so error near laser gets canceled
        Profiler.BeginSample("Update Obstacles Visibility");
        for (int i = 0; i < staticObstacles.Count; i++) {
            var currentObstacle = staticObstacles[i];
            Vector2 relativeObstaclePosition = currentObstacle.position - laserPos;
            float obstacleDistance = relativeObstaclePosition.magnitude;
            int angle = Mathf.Clamp(Mathf.RoundToInt(Vector2.SignedAngle(laserStartNormal, relativeObstaclePosition) + 180), 0, 359);
            float maskDistance = distancesForAngle[angle];
            currentObstacle.currentlySeeThrough = currentObstacle.currentlySeeThrough || (obstacleDistance < maskDistance - 0.1f);
        }
        Profiler.EndSample();
    }





    
    [Serializable]
    public class NavigationPath {


        [Serializable]
        public struct PathPoint {
            public Vector2 pos;
            public Vector2 dir;
            public float anglesPerMeter;
            public float maxVelocity;
            public PathPoint(Vector2 pos, Vector2 dir, float anglesPerMeter, float maxVelocity) {
                this.pos = pos;
                this.dir = dir;
                this.anglesPerMeter = anglesPerMeter;
                this.maxVelocity = maxVelocity;
            }
        }

        public bool allowReplanning = true;
        public NavigationAgentSettings settings = new NavigationAgentSettings();
        public Vector2 targetPosition;
        public Vector2 targetDirection;

        public bool valid;

        public List<Vector2> positions = new List<Vector2>();
        public List<float> anglesPerMeter = new List<float>();
        public List<float> maxVelocities = new List<float>();
        public int currentIndex;

        public bool initialRotation;
        public bool targetReached;
        public bool done;
        public bool aborted;
        public bool backward;

        public NavigationPath() { }
        
        public NavigationPath(Vector2 targetPos, NavigationAgentSettings settings, List<Vector2> positions, Vector2 finalDirection, bool allowReplaning = true) {//, List<float> edgeDistances
            initialRotation = false;
            targetReached = false;
            this.valid = positions != null;
            this.settings = settings;
            this.positions = positions;
            this.targetDirection = finalDirection;
            this.allowReplanning = allowReplaning;
            replanStopwatch.Start();


            targetPosition = targetPos;

            if (!valid) {
                return;
            }
            currentIndex = 0;
            for (int i = 0; i < positions.Count; i++) {
                Vector2 p0 = positions[Mathf.Max(i - 1, 0)];
                Vector2 p1 = positions[i];
                Vector2 p2 = positions[Mathf.Min(positions.Count - 1, (i + 1))];
                Vector2 p0p1 = (p1 - p0).normalized;
                Vector2 p1p2 = (p2 - p1).normalized;

                float apm = Vector2.SignedAngle(p0p1, p1p2) / (0.5f * ((p2 - p1).magnitude + (p1 - p0).magnitude));
                anglesPerMeter.Add(apm);
            }


            for (int i = 0; i < positions.Count; i++) {
                maxVelocities.Add(Mathf.Min(settings.anglesPerMeterToMaxSpeed.Evaluate(Mathf.Abs(anglesPerMeter[i])), settings.maxVelocity));
            }
            float currentMinVel = 0.1f;
            for (int i = positions.Count - 1; i >= 0; i--) {
                float distance = (positions[i] - positions[Mathf.Min(i + 1, positions.Count - 1)]).magnitude;
                currentMinVel = Mathf.Min(maxVelocities[i], currentMinVel + distance * settings.decelleraton);
                maxVelocities[i] = currentMinVel;
            }
        }


        System.Diagnostics.Stopwatch replanStopwatch = new System.Diagnostics.Stopwatch();





        public float GetRemainingDistance(Vector2 agentPos) {
            if (done || targetReached) {
                return 0;
            }

            var pathPoint = GetCurrentPathPoint(agentPos);
            float remainingDistance = 0;
            Vector2 lastPoint = pathPoint.pos;
            for (int i = currentIndex + 1; i < positions.Count; i++) {
                remainingDistance += (positions[i] - lastPoint).magnitude;
                lastPoint = positions[i];
            }
            return remainingDistance;
        }

        public PathPoint GetCurrentPathPoint(Vector2 agentPos) {
            float t;

            if (!targetReached) {
                if (currentIndex >= positions.Count) {
                    currentIndex = positions.Count - 1;
                    targetReached = true;
                }
                while (true) {
                    Vector2 c1 = positions[currentIndex];
                    Vector2 c2 = positions[currentIndex + 1];

                    t = Vector2.Dot((c2 - c1).normalized, agentPos - c1) / (c2 - c1).magnitude;

                    if (t >= 1) {
                        currentIndex++;
                        if (currentIndex >= positions.Count - 1) {
                            targetReached = true;
                            break;
                        }
                    } else {
                        break;
                    }
                }
            } else {
                t = 1;
            }
            return EvaluateAtT(t, currentIndex);
        }
        public void GetIntentionSignals(out bool blinkRight, out bool blinkLeft) {
            float maxAngle = 0;
            for (int i = currentIndex; i < positions.Count && i < currentIndex + 4; i++) {
                var currentAngle = EvaluateAtT(0.5f, i).anglesPerMeter;
                if (Mathf.Abs(currentAngle) > Mathf.Abs(maxAngle)) {
                    maxAngle = currentAngle;
                }
            }
            if (maxAngle > 20f) {
                blinkRight = false;
                blinkLeft = true;
            } else if (maxAngle < -20f) {
                blinkRight = true;
                blinkLeft = false;
            } else {
                blinkRight = false;
                blinkLeft = false;
            }

        }



        public PathPoint EvaluateAtT(float t, int index) {
            Vector2 p0 = positions[Mathf.Max(index - 1, 0)];
            Vector2 p1 = positions[index];
            Vector2 p2 = positions[Mathf.Min(positions.Count - 1, (index + 1))];
            Vector2 p3 = positions[Mathf.Min(positions.Count - 1, (index + 2))];

            float apm0 = anglesPerMeter[Mathf.Max(index - 1, 0)];
            float apm1 = anglesPerMeter[index];
            float apm2 = anglesPerMeter[Mathf.Min(positions.Count - 1, (index + 1))];
            float apm3 = anglesPerMeter[Mathf.Min(positions.Count - 1, (index + 2))];

            float mv0 = maxVelocities[Mathf.Max(index - 1, 0)];
            float mv1 = maxVelocities[index];
            float mv2 = maxVelocities[Mathf.Min(positions.Count - 1, (index + 1))];
            float mv3 = maxVelocities[Mathf.Min(positions.Count - 1, (index + 2))];

            float catmullT = t;
            for (int i = 0; i < 10; i++) {
                Vector2 catmullPos = GetCatmullRomPosition(catmullT, p0, p1, p2, p3);
                float newCatmull = Vector2.Dot((p2 - p1).normalized, catmullPos - p1) / (p2 - p1).magnitude;
                catmullT = Mathf.Clamp01(catmullT + (t - newCatmull));
            }

            CatmullRom(catmullT, p0, p1, p2, p3, out Vector2 pos, out Vector2 deriv);


            float deriv2 = CatmullRom(catmullT, apm0, apm1, apm2, apm3);
            float maxVel = CatmullRom(catmullT, mv0, mv1, mv2, mv3);

            return new PathPoint(pos, deriv.normalized, deriv2, maxVel);
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        public void DebugDraw() {
            if (!valid) { return; }
            for (int i = 0; i < positions.Count; i++) {
                Vector2 p0 = positions[Mathf.Max(i - 1, 0)];
                Vector2 p1 = positions[i];
                Vector2 p2 = positions[Mathf.Min(positions.Count - 1, (i + 1))];
                Vector2 p3 = positions[Mathf.Min(positions.Count - 1, (i + 2))];

                float v1 = maxVelocities[i];
                float v2 = maxVelocities[Mathf.Min(positions.Count - 1, (i + 1))];

                float apm1 = anglesPerMeter[i];
                float apm2 = anglesPerMeter[Mathf.Min(positions.Count - 1, (i + 1))];


                Vector2 p0p1 = (p1 - p0).normalized;
                Vector2 p1p2 = (p2 - p1).normalized;
                Vector2 p2p3 = (p3 - p2).normalized;


                Vector2 tangent1 = new Vector2(-(p0p1 + p1p2).y / 2, (p0p1 + p1p2).x / 2);
                Vector2 tangent2 = new Vector2(-(p1p2 + p2p3).y / 2, (p1p2 + p2p3).x / 2);

                if (Navigation.NavigationDebug.DebugDraw) {
                    Navigation.NavigationDebug.DrawLine(p1 - tangent1 * apm1 * 0.02f, p2 - tangent2 * apm2 * 0.02f, Color.cyan);

                    Navigation.NavigationDebug.DrawLine(p1 + tangent1 * v1, p2 + tangent2 * v2, Color.green);
                    Navigation.NavigationDebug.DrawLine(p1 + tangent1 * 2, p2 + tangent2 * 2, Color.green);

                    Navigation.NavigationDebug.DrawLine(p1, p2, Color.blue);

                    Navigation.NavigationDebug.DrawCircle(p1, 0.1f, Color.red);
                }
            }
        }
        Vector2 GetCatmullRomPosition(float t, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3) {
            Vector2 a = 2f * p1;
            Vector2 b = p2 - p0;
            Vector2 c = 2f * p0 - 5f * p1 + 4f * p2 - p3;
            Vector2 d = -p0 + 3f * p1 - 3f * p2 + p3;
            Vector2 pos = 0.5f * (a + (b * t) + (c * t * t) + (d * t * t * t));
            return pos;
        }

        void CatmullRom(float t, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, out Vector2 pos, out Vector2 deriv) {
            Vector2 a = 2f * p1;
            Vector2 b = p2 - p0;
            Vector2 c = 2f * p0 - 5f * p1 + 4f * p2 - p3;
            Vector2 d = -p0 + 3f * p1 - 3f * p2 + p3;
            pos = 0.5f * (a + (b * t) + (c * t * t) + (d * t * t * t));
            deriv = 0.5f * (b + t * (2 * c + 3 * d * t));
        }
        float CatmullRom(float t, float p0, float p1, float p2, float p3) {
            float a = 2f * p1;
            float b = p2 - p0;
            float c = 2f * p0 - 5f * p1 + 4f * p2 - p3;
            float d = -p0 + 3f * p1 - 3f * p2 + p3;
            return 0.5f * (a + (b * t) + (c * t * t) + (d * t * t * t));
        }
    }




#endif



    /*
























    public List<TrackedObject> trackedObjects = new List<TrackedObject>();

    void ObstacleTracking() {
        var newObjects = new List<TrackedObject>();

        for (int i = 0; i < lidarDevices.Count; i++) {

            newObjects.AddRange(ClusterLaserPoints(lidarDevices[i]._worldPoints.ToList(), clusterDistanceThreshold, downsampleDistance));
            //trackedObjects = MergeTrackedObjects(trackedObjects, ClusterLaserPoints(lidarDevices[i]._worldPoints.ToList(), clusterDistanceThreshold, downsampleDistance), clusterDistanceThreshold);
        }

        for (int i = 0; i < newObjects.Count; i++) {
            var current = newObjects[i];
            current.smoothedPosition = current.position;
            if (current.points.Count > 50) {
                newObjects.RemoveAt(i);
                i--;
            }
            for (int j = 0; j < current.points.Count - 1; j++) {
                Debug.DrawLine(current.points[j].AsVector3(), current.points[j + 1].AsVector3(), new Color(1, 1, 1, 0.2f));
            }
            for (int j = 0; j < current.points.Count; j++) {
                Debug.DrawRay(current.points[j].AsVector3(), current.normals[j].AsVector3() * 0.1f, Color.yellow);
                Debug.DrawRay(current.points[j].AsVector3(), current.tangents[j].AsVector3() * 0.1f, Color.green);
            }
        }
        trackedObjects = MergeTrackedObjects(trackedObjects, newObjects, clusterDistanceThreshold);



        for (int i = 0; i < trackedObjects.Count; i++) {
            var current = trackedObjects[i];

            if (!current.isNew) {
                if (current.newPoints.Count > 0) {
                    //ICP2D_PolylineToPoints.Align(current.points, current.newPoints, out float theta, out Vector2 translation);


                    float errSum = 0f;

                    float pairCount = 0;
                    Vector2 deltaVelocity = Vector2.zero;
                    Vector2 deltaPosition = Vector2.zero;
                    Vector2 deltaPrevPosition = Vector2.zero;
                    Vector2 lastPoint = current.newPoints[0];
                    for (int j = 0; j < current.newPoints.Count; j++) {
                        var q = current.newPoints[j];
                        Vector2 normal = (current.newPoints[Mathf.Max(0, j - 1)] - current.newPoints[Mathf.Min(current.newPoints.Count - 1, j + 1)]).normalized;
                        normal = new Vector2(normal.y, -normal.x);
                        Vector2 tangent = current.newTangents[j];
                        normal = current.newNormals[j];
                        //Vector2 p = ICP2D_PolylineToPoints.ClosestPointOnPolyline(q, current.points);
                        Vector2 p = ICP2D_PolylineToPoints.ClosestPoint(q, current.points);
                        Debug.DrawLine(p.AsVector3(), q.AsVector3(), Color.blue);
                        // Debug.DrawRay(q.AsVector3(), normal.AsVector3() * 0.1f, Color.yellow);
                        float factor = Mathf.Abs(Vector2.Dot((p - q).normalized, normal));


                        factor *= 0.5f + Vector2.Dot(tangent, (lidarDevices[0].transform.position.AsVector2() - q).normalized) * 0.5f;
                        //Debug.DrawRay(q.AsVector3(), tangent.AsVector3() * factor, Color.blue);
                        if ((p - q).magnitude < clusterDistanceThreshold) {//(p- q).magnitude / Time.deltaTime < current.linearVelocity.magnitude * 3

                            deltaVelocity += (q - p) * factor;
                            deltaPosition += q * factor;
                            //Debug.DrawRay(p.AsVector3(), (q - p).AsVector3()  / Time.deltaTime);
                            //Debug.DrawRay(p.AsVector3(), (q - p).AsVector3() * factor / Time.deltaTime, Color.black);
                            //Debug.DrawLine(q.AsVector3(), p.AsVector3(), Color.blue);
                            pairCount += factor;
                            Debug.DrawRay(q.AsVector3(), (q - p).AsVector3() * (1 / Time.deltaTime) * factor * 0.1f, Color.cyan);

                        }
                    }
                    if (pairCount > 0) {
                        deltaVelocity /= pairCount;
                        deltaPosition /= pairCount;
                        deltaPrevPosition /= pairCount;
                    } else {
                        deltaPosition = current.position;
                    }



                    current.points = current.newPoints;
                    current.newPoints = new List<Vector2>(); ;
                    current.newNormals = new List<Vector2>(); ;
                    current.newTangents = new List<Vector2>(); ;
                    Vector2 lastPos = current.smoothedPosition;
                    current.ComputeProperties();
                    current.smoothedPosition = Vector2.Lerp(current.smoothedPosition, deltaPosition, Time.deltaTime * 5);
                    //deltaVelocity = (deltaVelocity + (deltaPosition - lastPos) / Time.deltaTime) * 0.5f;
                    current.linearVelocity = Vector2.Lerp(current.linearVelocity, Vector2.ClampMagnitude(deltaVelocity / Time.deltaTime, 3), Time.deltaTime * 5);
                    //current.angularVelocity = Mathf.Lerp(current.angularVelocity, theta / Time.deltaTime, Time.deltaTime);
                } else {
                    trackedObjects.Remove(current);
                }
            }
            current.isNew = false;
        }

        //for (int i = 0; i < trackedObjects.Count; i++) {
        //    var current = trackedObjects[i];
        //    Vector2 lastPoint = current.points[0];
        //
        //    for (int j = 1; j < current.points.Count; j++) {
        //        Vector2 p = current.points[j];
        //        if((lastPoint-p).magnitude > clusterDistanceThreshold) {
        //            var pointsToSplit = current.points;
        //
        //            current.points = pointsToSplit.Take(j).ToList();
        //            current.ComputeProperties();
        //            var newTracked = new TrackedObject(pointsToSplit.Skip(j).ToList());
        //            newTracked.isNew = false;
        //            current.ComputeProperties();
        //            trackedObjects.Add(current);
        //            break;
        //        }
        //        lastPoint = p;
        //    }
        //}


        for (int i = 0; i < trackedObjects.Count; i++) {
            var current = trackedObjects[i];
            for (int j = 0; j < current.points.Count - 1; j++) {
                Debug.DrawLine(current.points[j].AsVector3(), current.points[j + 1].AsVector3(), current.color);
            }
            Debug.DrawRay(current.smoothedPosition.AsVector3(), current.linearVelocity.AsVector3(), Color.cyan);

        }


    }

    List<TrackedObject> MergeTrackedObjects(List<TrackedObject> listA, List<TrackedObject> newObjects, float clusterThreshold) {
        Profiler.BeginSample("MergeTrackedObjects");

        List<TrackedObject> merged = new(listA);

        foreach (var objB in newObjects) {
            bool mergedIntoExisting = false;

            foreach (var objA in merged) {
                // Bounding sphere overlap check
                float dist = Vector2.Distance(objA.position, objB.position);
                if (dist > objA.boundingRadius + objB.boundingRadius)
                    continue;

                // Fine-grained point-to-point check
                foreach (var pA in objA.points) {
                    foreach (var pB in objB.points) {
                        if (Vector2.Distance(pA, pB) < clusterThreshold) {
                            //objA.MergeWith(objB, clusterDistanceThreshold);
                            objA.newPoints.AddRange(objB.points);
                            objA.newNormals.AddRange(objB.normals);
                            objA.newTangents.AddRange(objB.tangents);
                            mergedIntoExisting = true;
                            break;
                        }
                    }
                    if (mergedIntoExisting) break;
                }

                if (mergedIntoExisting) break;
            }

            if (!mergedIntoExisting) {
                merged.Add(objB);
            }
        }
        Profiler.EndSample();

        return merged;
    }









    [Serializable]
    public class TrackedObject {
        public Vector2 position;
        public Vector2 smoothedPosition;
        public float boundingRadius;
        public List<Vector2> points;
        public List<Vector2> normals = new List<Vector2>();
        public List<Vector2> tangents = new List<Vector2>();

        public Vector2 linearVelocity;
        public float angularVelocity;

        public bool isNew;
        public Color color;
        public TrackedObject(List<Vector2> clusterPoints) {
            points = new List<Vector2>(clusterPoints);
            ComputeProperties();
            smoothedPosition = position;
            isNew = true;
            color = UnityEngine.Random.ColorHSV(0, 1, 1, 1, 1, 1);
        }

        public void ComputeProperties() {
            Profiler.BeginSample("ComputeProperties");

            // Compute centroid
            position = Vector2.zero;
            foreach (var p in points)
                position += p;
            position /= points.Count;

            // Compute bounding radius
            boundingRadius = 0f;
            foreach (var p in points)
                boundingRadius = Mathf.Max(boundingRadius, Vector2.Distance(position, p));
            Profiler.EndSample();

        }



        public List<Vector2> newPoints = new List<Vector2>();
        public List<Vector2> newNormals = new List<Vector2>();
        public List<Vector2> newTangents = new List<Vector2>();

        public void MergeWith(TrackedObject other, float clusterDistanceThreshold) {
            List<Vector2> merged = MergeLines(points, other.points);
            points = merged;
            ComputeProperties();
        }




        private List<Vector2> MergeLines(List<Vector2> a, List<Vector2> b) {
            Profiler.BeginSample("MergeLines");

            List<Vector2> result = new List<Vector2>();
            result.Add(a[0]);
            List<Vector2> other = a.Skip(1).Concat(b).ToList();

            if (a.Count > 50 || b.Count > 50) {
                return a.Concat(b).ToList();
            }

            while (other.Count > 0) {
                Vector2 startPoint = result[0];
                Vector2 endPoint = result[result.Count - 1];
                bool isNewStart = false;
                int nearestIndex = -1;
                float smallestDist = float.MaxValue;
                for (int i = 0; i < other.Count; i++) {
                    var point = other[i];
                    float distStart = (startPoint - point).sqrMagnitude;
                    if (distStart < smallestDist) {
                        isNewStart = true;
                        smallestDist = distStart;
                        nearestIndex = i;
                    }
                    float distEnd = (endPoint - point).sqrMagnitude;
                    if (distEnd < smallestDist) {
                        isNewStart = false;
                        smallestDist = distEnd;
                        nearestIndex = i;
                    }
                }

                if (isNewStart) {
                    result.Insert(0, other[nearestIndex]);
                } else {
                    result.Add(other[nearestIndex]);
                }
                other.RemoveAt(nearestIndex);
            }
            Profiler.EndSample();
            return result;
        }

    }




    public float clusterDistanceThreshold = 0.1f; // distance between points to split clusters
    public float downsampleDistance = 0.05f;      // min distance between points to keep




    List<TrackedObject> ClusterLaserPoints(List<Vector2> orderedPoints, float clusterThreshold, float downsampleDist) {
        Profiler.BeginSample("ClusterLaserPoints");
        List<TrackedObject> clusters = new();
        List<Vector2> currentCluster = new();

        Vector2? lastKeptPoint = null;

        for (int i = 0; i < orderedPoints.Count - 1; i++) {
            Vector2 p = orderedPoints[i];
            Vector2 next = orderedPoints[i + 1];

            // Downsample
            if (lastKeptPoint == null || Vector2.Distance(p, lastKeptPoint.Value) >= downsampleDist) {
                currentCluster.Add(p);
                lastKeptPoint = p;
            }

            // New cluster if distance exceeds threshold
            if (Vector2.Distance(p, next) > clusterThreshold) {
                if (currentCluster.Count > 0) {
                    currentCluster.Add(p);
                    clusters.Add(new TrackedObject(currentCluster));
                }
                currentCluster = new List<Vector2>();
                lastKeptPoint = null;
            }
        }

        // Final cluster
        if (currentCluster.Count > 0)
            clusters.Add(new TrackedObject(currentCluster));


        for (int i = 0; i < clusters.Count; i++) {
            TrackedObject current = clusters[i];
            current.points = NavMesher.DouglasPeuckerReduction(current.points, lineReductionTolerance);


            Vector2 prevC = i > 0 ? clusters[i - 1].points[^1] : current.points[0];
            Vector2 nextC = i < clusters.Count - 1 ? clusters[i + 1].points[0] : current.points[^1];

            for (int j = 0; j < current.points.Count; j++) {
                Vector2 prev = j > 0 ? current.points[j - 1] : current.points[j];
                Vector2 mid = current.points[j];
                Vector2 next = j < current.points.Count - 1 ? current.points[j + 1] : current.points[j];


                Vector2 tangent = (next - prev).normalized;


                current.normals.Add(rot90(tangent));
                current.tangents.Add(Vector2.Dot(tangent, mid - lidarDevices[0].transform.position.AsVector2()) > 0 ? -tangent : tangent);
            }
            current.normals[0] = rot90(current.points[0] - prevC).normalized;
            current.normals[^1] = rot90(nextC - current.points[^1]).normalized;
            current.tangents[0] = (current.points[0] - prevC).normalized;
            current.tangents[^1] = (current.points[^1] - nextC).normalized;



        }

        Profiler.EndSample();
        return clusters;
    }
    public float lineReductionTolerance = 0.01f;
    Vector2 rot90(Vector2 vec) {
        return new Vector2(vec.y, -vec.x);
    }




    static bool ArePointsClose(Vector2 a, Vector2 b, float tol) {
        return Vector2.Distance(a, b) <= tol;
    }


    static (int startA, int startB, int length) FindOverlap(List<Vector2> a, List<Vector2> b, float tol) {
        int maxLen = 0, bestA = -1, bestB = -1;

        for (int i = 0; i < a.Count; i++) {
            for (int j = 0; j < b.Count; j++) {
                int k = 0;
                while (i + k < a.Count && j + k < b.Count &&
                       ArePointsClose(a[i + k], b[j + k], tol)) {
                    k++;
                }
                if (k > maxLen) {
                    maxLen = k;
                    bestA = i;
                    bestB = j;
                }
            }
        }

        return (bestA, bestB, maxLen);
    }

    public static class ICP2D_PolylineToPoints {
        public static bool Align(
            List<Vector2> source,
            List<Vector2> target,
            out float theta,            // total rotation [rad, CCW]
            out Vector2 translation,    // total translation
            int maxIterations = 50,
            float stopThreshold = 1e-4f) {
            theta = 0f;
            translation = Vector2.zero;

            if (source == null || target == null ||
                source.Count < 2 || target.Count == 0) {
                Debug.LogError("Need ≥2 source vertices and ≥1 target point.");
                return false;
            }

            // --- running transform -------------------------------------------------
            float cTot = 1f, sTot = 0f;           // cos/sin(θ_total)
            Vector2 tTot = Vector2.zero;           // translation_total

            float prevErr = float.MaxValue;

            for (int iter = 0; iter < maxIterations; ++iter) {
                // 1. Build correspondences :  for each TARGET point q find
                //    closest point p on the CURRENT (already-transformed) source polyline.
                var pairs = new List<(Vector2 p, Vector2 q)>(target.Count);
                float errSum = 0f;

                foreach (var q in target) {
                    Vector2 p = ClosestPointOnPolyline(q, source);
                    pairs.Add((p, q));
                    errSum += (q - p).sqrMagnitude;
                }

                float rms = Mathf.Sqrt(errSum / pairs.Count);
                if (Mathf.Abs(prevErr - rms) < stopThreshold) break;
                prevErr = rms;

                // 2. Least-squares rigid transform Δ that maps p_i → q_i
                SolveRigidTransform(pairs, out float cΔ, out float sΔ, out Vector2 tΔ);

                // 3. Apply Δ to *all* polyline vertices  (in-place update)
                for (int i = 0; i < source.Count; ++i) {
                    Vector2 v = source[i];
                    source[i] = new Vector2(
                        cΔ * v.x - sΔ * v.y,
                        sΔ * v.x + cΔ * v.y
                    ) + tΔ;
                }

                // 4. Accumulate global transform   (Rtot ← RΔ·Rtot,  ttot ← RΔ·ttot + tΔ)
                float cNew = cΔ * cTot - sΔ * sTot;
                float sNew = sΔ * cTot + cΔ * sTot;
                tTot = new Vector2(
                    cΔ * tTot.x - sΔ * tTot.y,
                    sΔ * tTot.x + cΔ * tTot.y
                ) + tΔ;

                cTot = cNew;
                sTot = sNew;
            }

            theta = Mathf.Atan2(sTot, cTot);
            translation = tTot;
            return true;
        }

        // ---------- helpers -------------------------------------------------------

        public static Vector2 ClosestPointOnPolyline(Vector2 point, List<Vector2> poly) {
            float bestD2 = float.MaxValue;
            Vector2 best = Vector2.zero;

            for (int i = 0; i < poly.Count - 1; ++i) {
                Vector2 a = poly[i];
                Vector2 b = poly[i + 1];
                Vector2 ab = b - a;
                float t = Vector2.Dot(point - a, ab) / ab.sqrMagnitude;
                t = Mathf.Clamp01(t);
                Vector2 proj = a + t * ab;
                float d2 = (point - proj).sqrMagnitude;
                if (d2 < bestD2) { bestD2 = d2; best = proj; }
            }
            return best;
        }

        public static Vector2 ClosestPoint(Vector2 point, List<Vector2> poly) {
            float bestD2 = float.MaxValue;
            Vector2 best = Vector2.zero;

            for (int i = 0; i < poly.Count - 1; ++i) {

                Vector2 current = poly[i];
                float d = (current - point).sqrMagnitude;
                if (d < bestD2) {
                    best = current;
                    bestD2 = d;
                }
            }
            return best;
        }

        static void SolveRigidTransform(
            List<(Vector2 p, Vector2 q)> pairs,
            out float c, out float s, out Vector2 t) {
            Vector2 p̄ = Vector2.zero, q̄ = Vector2.zero;
            foreach (var (p, q) in pairs) { p̄ += p; q̄ += q; }
            p̄ /= pairs.Count; q̄ /= pairs.Count;

            float num = 0f, den = 0f;
            foreach (var (p, q) in pairs) {
                Vector2 ph = p - p̄;
                Vector2 qh = q - q̄;
                num += ph.x * qh.y - ph.y * qh.x;
                den += ph.x * qh.x + ph.y * qh.y;
            }

            float θ = Mathf.Atan2(num, den);
            c = Mathf.Cos(θ);
            s = Mathf.Sin(θ);

            Vector2 Rp̄ = new Vector2(
                c * p̄.x - s * p̄.y,
                s * p̄.x + c * p̄.y
            );
            t = q̄ - Rp̄;
        }
    }
    static List<Vector2> MergeLines(List<Vector2> lineA, List<Vector2> lineB, float tol = 0.01f) {
        (int startA, int startB, int length) = FindOverlap(lineA, lineB, tol);

        if (length == 0) {
            // No overlap: just connect A and B
            var merged = new List<Vector2>(lineA);
            merged.AddRange(lineB);
            return merged;
        }

        // Determine direction: same or reversed
        bool isReversed = Vector2.Distance(lineA[startA], lineB[startB]) >
                          Vector2.Distance(lineA[startA], lineB[startB + length - 1]);

        var mergedLine = new List<Vector2>();

        // Add prefix from A
        mergedLine.AddRange(lineA.Take(startA));

        // Add overlapping segment from A
        mergedLine.AddRange(lineA.GetRange(startA, length));

        // Add suffix from B
        var suffixB = lineB.Skip(startB + length).ToList();
        if (isReversed) suffixB.Reverse();

        // Avoid duplicates at junction
        if (suffixB.Count > 0 && Vector2.Distance(mergedLine.Last(), suffixB[0]) < tol)
            suffixB.RemoveAt(0);

        mergedLine.AddRange(suffixB);

        return mergedLine;
    }



}

public static class PolylineUtils {
    /// <summary>
    /// Merge two partially overlapping polylines that share (roughly) the same path and direction.
    /// Result is one continuous line with overlapping points combined and mild noise ignored.
    /// </summary>
    /// <param name="a">First polyline (ordered list of points).</param>
    /// <param name="b">Second polyline (ordered list of points).</param>
    /// <param name="eps">Distance under which two samples are considered identical.</param>
    /// <param name="resampleStep">
    /// If > 0, each line is resampled to uniform spacing before the merge; this is the target step length.
    /// Set to 0 to skip resampling.
    /// </param>
    public static List<Vector2> MergePolylines(
        IList<Vector2> a,
        IList<Vector2> b,
        float eps = 0.05f,
        float resampleStep = 0.0f) {
        // 0 – quick exit
        if (a == null || a.Count == 0) return new List<Vector2>(b);
        if (b == null || b.Count == 0) return new List<Vector2>(a);

        // 1 – optional resampling to knock out jitter / different point-densities
        var A = resampleStep > 0 ? Resample(a, resampleStep) : new List<Vector2>(a);
        var B = resampleStep > 0 ? Resample(b, resampleStep) : new List<Vector2>(b);

        // 2 – co-direction check (flip B if necessary)
        if (Vector2.Distance(A[0], B[0]) > Vector2.Distance(A[0], B[^1]))
            B.Reverse();

        // 3 – pre-compute cumulative lengths so we can tell which point lies earlier along its own line
        var cumA = CumLengths(A);
        var cumB = CumLengths(B);

        // 4 – two-pointer merge
        var merged = new List<Vector2>(A.Count + B.Count);
        int i = 0, j = 0;
        while (i < A.Count && j < B.Count) {
            var pA = A[i];
            var pB = B[j];

            if (Vector2.SqrMagnitude(pA - pB) < eps * eps) {
                merged.Add((pA + pB) * 0.5f);       // overlap → average
                i++; j++;
            } else if (cumA[i] < cumB[j]) {
                merged.Add(pA);                     // A is earlier along the path
                i++;
            } else {
                merged.Add(pB);                     // B is earlier
                j++;
            }
        }

        // 5 – append leftovers (only one of these loops will run)
        while (i < A.Count) merged.Add(A[i++]);
        while (j < B.Count) merged.Add(B[j++]);

        return merged;
    }

    #region Helpers
    // Uniform resampling using simple linear interpolation
    private static List<Vector2> Resample(IList<Vector2> src, float step) {
        var outList = new List<Vector2>();
        float nextDist = 0;
        float travelled = 0;
        for (int k = 1; k < src.Count; k++) {
            var p0 = src[k - 1];
            var p1 = src[k];
            float segLen = Vector2.Distance(p0, p1);
            while (travelled + segLen >= nextDist) {
                float t = (nextDist - travelled) / segLen;
                outList.Add(Vector2.LerpUnclamped(p0, p1, t));
                nextDist += step;
            }
            travelled += segLen;
        }
        // Make sure we don’t lose the very last point
        if (outList.Count == 0 || outList[^1] != src[^1])
            outList.Add(src[^1]);
        return outList;
    }

    private static float[] CumLengths(IList<Vector2> pts) {
        var arr = new float[pts.Count];
        float len = 0;
        for (int k = 1; k < pts.Count; k++) {
            len += Vector2.Distance(pts[k - 1], pts[k]);
            arr[k] = len;
        }
        return arr;
    }
    #endregion

    */




}