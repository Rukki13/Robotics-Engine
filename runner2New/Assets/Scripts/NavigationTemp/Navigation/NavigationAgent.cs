using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TruLogger;
using UnityEngine;
using UnityEngine.Profiling;
using static UnityEngine.ParticleSystem;

namespace Navigation {



    [DefaultExecutionOrder(100001)]
    public class NavigationAgent : ILogable {

        public static NavigationAgent _main;
        public static NavigationAgent main { get { if (_main == null) { _main = GameObject.FindObjectOfType<NavigationAgent>(); } return _main; } set { _main = value; } }
       
        public Transform frontLaserTransform;
        public Transform backLaserTransform;

        public State state;
        [LogParameter]
        private float distanceTraveled { get { return state.distanceTraveled; } }
        [LogParameter]
        private Vector2 position { get { return state.position; } }
        [LogParameter]
        private Vector2 orientation { get { return state.forward; } }
        [LogParameter]
        private Rect footprint { get { return state.footprintRect; } }

        //[LogParameter]
        private Vector2[] localLaserPointsDownsampled { get { return state.localLaserPointsDownsampled.ToArray(); } }
        [Serializable]
        public class State {
            public float distanceTraveled;
            public Vector2 position;
            public Vector2 forward;
            public float radius;
            public Rect footprintRect;
            public bool hasStation { get { return StartTruOS.main.parametersTruOS.hasStation; } }
            public bool hasTrailer { get { return StartTruOS.main.parametersTruOS.hasTrailer; } }

            public NavigationPath path;
            public List<Vector2> laserPoints = new List<Vector2>();
            public List<Vector2> localLaserPointsDownsampled = new List<Vector2>();
            public List<Vector2> unfilteredLaserPointsFront = new List<Vector2>();
            public List<Vector2> unfilteredLaserPointsBack = new List<Vector2>();
            public bool doFinalRotation = true;

        }

        public Settings settings;
        [Serializable]
        public class Settings  {

            public AnimationCurve speedToAngleCorrectionGain { get { return new AnimationCurve(new Keyframe(0.002315577f, 3.008713f, -1.256722f, -1.256722f, 0, 0.3333333f), new Keyframe(2.002509f, 0.4950253f, -1.256722f, -1.256722f, 0.3333333f, 0)); } }
            public AnimationCurve speedToAngleCorrectionStiffness { get { return new AnimationCurve(new Keyframe(0.002657475f, 0.02987529f, -0.01428408f, -0.01428408f, 0f, 0.3333333f), new Keyframe(0.9985f, 0.0156506f, -0.01428408f, -0.01428408f, 0.3333333f, 0f)); } }

            public AnimationCurve edgeDistanceToMaxSpeed { get { return new AnimationCurve(new Keyframe(0.006285672f, 0.3071854f, 0.5188608f, 0.3585037f, 0f, 0.5902777f) { weightedMode = WeightedMode.Out }, new Keyframe(1.998413f, 2.016876f, 0.1602803f, 0.1602803f, 0.5442473f, 0f) { weightedMode = WeightedMode.In }); } }
            public AnimationCurve anglesPerMeterToMaxSpeed { get { return new AnimationCurve(new Keyframe(0.09517819f, 2.014746f, -0.06265815f, -0.06265815f, 0f, 0.04085953f) { weightedMode = WeightedMode.None }, new Keyframe(87.38536f, 0.2096971f, -0.008922285f, -0.008922285f, 0.08384782f, 0f) { weightedMode = WeightedMode.None }); } }
            public float maxVelocity = 2;
            public float velocityMultiplyer = 1;

            [Range(0.001f, 1)]
            public float linearAcceleration = 0.1f;

            [Range(0.001f, 1)]
            public float decelleraton = 0.1f;
          

        }


        private void Awake() {
            main = this;
        }


        public NavigationHandle GoTo(Vector2 target, Vector2 direction, bool allowReplanning = false, bool doFinalRotation = true, Mission context = null) {
            Stop();
            var path = NavigationMap.main.GetPath(this, target, direction, allowReplanning);
            Debug.Log("GoToP " + JsonUtility.ToJson(path,true));
            state.path = path;
            state.doFinalRotation = doFinalRotation;
            Debug.Log("GoTo " + target);
            Debug.Log("GoToP " + JsonUtility.ToJson(state.path,true));

            return new NavigationHandle(this, state.path, context);
        }
        public NavigationHandle MoveOnPath(List<Vector2> path, bool backward, float? finalRotation = null, Mission context = null) {
            if (state.path == null || state.path.targetReached) {
                Debug.Log("TODO cancel previous path");
            }
            for (int i = 0; i < path.Count - 1; i++) {
                var p0 = path[i];
                var p1 = path[i + 1];
                float length = (p0 - p1).magnitude;


                int subDivs = Mathf.FloorToInt(length / Navigation.NavigationMap.main.pathSubdivisionLength);

                for (int j = 1; j <= subDivs; j++) {
                    path.Insert(i + 1, Vector2.Lerp(p0, p1, j / (float)(subDivs + 1)));
                    i++;
                }
            }

            state.path = new NavigationPath(path[path.Count - 1], this, path, (path[path.Count - 1] - path[path.Count - 2]).normalized, false);
            state.path.backward = backward;
            if(finalRotation == null) {
                state.doFinalRotation = false;
            } else {
                state.doFinalRotation = true;
                state.path.targetDirection = (Vector2)(Quaternion.Euler(0, 0, finalRotation.Value) * new Vector3(0, 1, 0));
            }
            return new NavigationHandle(this, state.path, context);
        }
        public void Stop() {
            evadingSafetyRegion = false;
            
            try {
                StopAllCoroutines();
            } catch (Exception e) {
                Debug.LogException((e));
            }
           // if (!DEBUG_Simulated) {
                if (StartTruOS.main.truOSInformation.aGVMode == TruOSMode.NoPathFound) {
                StartTruOS.main.truOSInformation.aGVMode = TruOSMode.Ready;
                }
            

                AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);
            //}
            if (state != null && state.path != null) {
                if (!state.path.done) {
                    state.path.aborted = true;
                }
                state.path.done = true;
                state.path.targetReached = true;
                state.path.positions = new List<Vector2>();
            }
        }
        public bool pause = false;
        public void Pause() {
            pause = true;
        }
        public void Unpause() {
            pause = false;
        }
        public void SetMaxVelocityMultiplyer(float multiplyer) {
            settings.velocityMultiplyer = Mathf.Clamp(multiplyer, 0.01f, 1);
        }

#if DEBUG
        [Header("DEBUG")]
        public bool DEBUG_Simulated;




        void DEBUG_GenerateLaserInput(out List<Vector2> laserPoints, Vector3 laserPos, Vector3 startDir) {
            laserPos.y = 0.1f;
            int laserCount = 1000;
            laserPoints = new List<Vector2>();
            for (int i = 0; i < laserCount; i++) {
                Vector3 dir = Quaternion.Euler(new Vector3(0, (i / (float)laserCount) * 270, 0)) * startDir;

                var hit = Physics.Raycast(new Ray(laserPos, dir), out RaycastHit hitInfo);
                if (hit) {

                    var hitPoint = new Vector2(hitInfo.point.x + UnityEngine.Random.Range(-0.01f, 0.01f), hitInfo.point.z + UnityEngine.Random.Range(-0.01f, 0.01f));
                    laserPoints.Add(hitPoint + new Vector2(hitInfo.normal.x, hitInfo.normal.z).normalized * 0.02f);
                } else {
                    laserPoints.Add(new Vector2((transform.position + dir * 100).x, (transform.position + dir * 100).z));
                }
            }
        }


#endif
      




        public void Update() {
            try {

                var newPos = new Vector2(transform.position.x, transform.position.z);
                if (state.position != Vector2.zero) {
                    state.distanceTraveled += (newPos - state.position).magnitude;
                }
                state.position = newPos;
                state.forward = new Vector2(transform.forward.x, transform.forward.z);
                if (FollowUnityPath.main != null) {
                    state.footprintRect = new Rect(-FollowUnityPath.main.currentSizeRobot.y / 2 - FollowUnityPath.main.footPrint.w,
                                             -FollowUnityPath.main.currentSizeRobot.x / 2 - FollowUnityPath.main.footPrint.y,
                                              FollowUnityPath.main.currentSizeRobot.y + FollowUnityPath.main.footPrint.z + FollowUnityPath.main.footPrint.w,
                                              FollowUnityPath.main.currentSizeRobot.x + FollowUnityPath.main.footPrint.x + FollowUnityPath.main.footPrint.y);
                }


                if (state.footprintRect.width / 2 != state.radius) {
                    state.radius = state.footprintRect.width / 2;
                    NavigationMap.main.SetAgent(this);
                }



                Profiler.BeginSample("GenerateLaserInput");
                state.laserPoints.Clear();
                state.unfilteredLaserPointsFront.Clear();
                state.unfilteredLaserPointsBack.Clear();
#if DEBUG
                if (FindObjectOfType<NavigationAgent>().DEBUG_Simulated) {


                    DEBUG_GenerateLaserInput(out List<Vector2> laserPointsFront, transform.TransformPoint(new Vector3(state.radius, 0, state.radius)), transform.TransformDirection(Vector3.left));
                    DEBUG_GenerateLaserInput(out List<Vector2> laserPointsBack, transform.TransformPoint(new Vector3(-state.radius, 0, -state.radius)), transform.TransformDirection(Vector3.forward));
                    state.laserPoints.AddRange(laserPointsFront);
                    state.laserPoints.AddRange(laserPointsBack);

                    state.unfilteredLaserPointsFront.AddRange(laserPointsFront);
                    state.unfilteredLaserPointsBack.AddRange(laserPointsBack);
                }

                if (!FindObjectOfType<NavigationAgent>().DEBUG_Simulated) {
#endif
                    state.unfilteredLaserPointsFront.AddRange(AgvInterface.main.sensorFront.worldPoints);
                    state.unfilteredLaserPointsBack.AddRange(AgvInterface.main.sensorBack.worldPoints);



                    Vector2 laserOrigin = new Vector2(frontLaserTransform.position.x, frontLaserTransform.position.z);
                    var currentLaserPoints = AgvInterface.main.sensorFront.worldPoints.Where(val => val != Vector2.zero).ToList();

                    currentLaserPoints = currentLaserPoints.Where(val => !state.footprintRect.Contains((transform.InverseTransformPoint(new Vector3(val.x, 0, val.y))).AsVector2())).ToList();
                    float lastDist = 0;
                    for (int i = 0; i < currentLaserPoints.Count - 1; i++) {
                        float dist = (currentLaserPoints[i] - currentLaserPoints[i + 1]).magnitude;
                        if (dist > 0.05f && lastDist > 0.05f) {
                            currentLaserPoints.RemoveAt(i);
                            i--;
                        }
                        lastDist = dist;
                    }





                    state.laserPoints.AddRange(currentLaserPoints);


                    laserOrigin = new Vector2(backLaserTransform.position.x, backLaserTransform.position.z);
                    currentLaserPoints = AgvInterface.main.sensorBack.worldPoints.Where(val => val != Vector2.zero).ToList();


                    currentLaserPoints = currentLaserPoints.Where(val => !state.footprintRect.Contains((transform.InverseTransformPoint(new Vector3(val.x, 0, val.y))).AsVector2())).ToList();



                    lastDist = 0;
                    for (int i = 0; i < currentLaserPoints.Count - 1; i++) {
                        float dist = (currentLaserPoints[i] - currentLaserPoints[i + 1]).magnitude;
                        if (dist > 0.05f && lastDist > 0.05f) {
                            currentLaserPoints.RemoveAt(i);
                            i--;
                        }
                        lastDist = dist;
                    }
                    state.laserPoints.AddRange(currentLaserPoints);

                    if (state.hasStation) {// AgvInterface.main.GetLifter()
                        state.laserPoints = state.laserPoints.Where(val => Vector2.Dot(state.forward, val - (state.position + state.forward * 0.35f)) > 0).ToList();
                    }
                    if (state.hasTrailer) {// AgvInterface.main.GetLifter()

                        Vector2 trailerPos = TrailerHookModule.main.trailerPosition;
                        Vector2 trailerDirection = TrailerHookModule.main.trailerDirection;
                        Vector2 virtualTrailerRight = new Vector2(trailerDirection.y, -trailerDirection.x);

                        float trailerAxisLength = TrailerHookModule.main.trailerAxisLength;
                        float trailerFootprintWidth = TrailerHookModule.main.trailerFootprintWidth + 0.4f;
                        float trailerFootprintLength = TrailerHookModule.main.trailerFootprintLength + 0.8f;
                        state.laserPoints = state.laserPoints.Where(val =>
                        !((Mathf.Abs(Vector2.Dot(val - trailerPos, trailerDirection)) < trailerFootprintLength * 0.5f) &&
                         (Mathf.Abs(Vector2.Dot(val - trailerPos, virtualTrailerRight)) < trailerFootprintWidth * 0.5f))
                        ).ToList();

                        NavigationSystemDebug.DrawRect(trailerPos, trailerDirection * trailerFootprintLength * 0.5f, virtualTrailerRight * trailerFootprintWidth * 0.5f, Color.yellow);

                    }
#if DEBUG

                }
#endif
                state.localLaserPointsDownsampled.Clear();
                int downsampleRate = Mathf.RoundToInt(state.laserPoints.Count / 360.0f);
                if (downsampleRate > 0) {
                    state.localLaserPointsDownsampled = state.laserPoints.Where((x, i) => i % downsampleRate == 0).Select(val => transform.InverseTransformPoint(new Vector3(val.x, 0, val.y)).AsVector2()).ToList();
                }


                Profiler.EndSample();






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

                        //Check for obstacles and
                        List<Vector2> obstaclesInPath = new List<Vector2>();
                        if (state.path.valid) {
                            float currentSearchDistance = 0;
                            for (int i = state.path.currentIndex; i < state.path.positions.Count - 1 && currentSearchDistance < (state.path.allowReplanning ? 5 : 1f); i++) {

                                Vector2 p0 = state.path.positions[i];
                                Vector2 p1 = state.path.positions[i + 1];
                                currentSearchDistance += (p0 - p1).magnitude;


                                for (int j = 0; j < NavigationMap.main.staticObstacles.Count; j++) {
                                    if (LinePointDistance(p0, p1, NavigationMap.main.staticObstacles[j].position) < state.radius) {
                                        obstaclesInPath.Add(NavigationMap.main.staticObstacles[j].position);
                                    }
                                }
                            }
                        }

                        //Replan if neccessary
                        if (!state.path.targetReached && (obstaclesInPath.Count > 0 || !state.path.valid)) {
                            state.path.status = NavigationStatus.Planning;
                            if (state.path.allowReplanning) {
                                if (!state.path.Replan()) {
                                    AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);
                                    return;
                                }
                            } else {
                                AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);
                                return;
                            }
                        }



                        state.path.status = NavigationStatus.Navigating;

                        //Set speed constraint
                        float minSqrDist = float.MaxValue;
                        Vector2 closestLaserPoint = state.position;
                        for (int i = 0; i < state.laserPoints.Count; i++) {
                            float currentSqrDist = (state.laserPoints[i] - (state.position + state.forward * state.radius)).sqrMagnitude;
                            if (currentSqrDist < minSqrDist) {
                                minSqrDist = currentSqrDist;
                                closestLaserPoint = state.laserPoints[i];
                            }
                        }
                        float distanceMaxSpeed = Mathf.Max(settings.edgeDistanceToMaxSpeed.Evaluate(Mathf.Sqrt(minSqrDist) - state.radius), 0);
#if UNITY_EDITOR
                        if (NavigationDebug.DebugDraw) {
                            NavigationDebug.DrawLine((state.position + state.forward * state.radius), closestLaserPoint, Color.magenta);
                        }
#endif


                        //Path navigation
                        var pathPoint = state.path.GetCurrentPathPoint(new Vector2(transform.position.x, transform.position.z));


                        //trailerCollisionPrevention

                        if (StartTruOS.main.parametersTruOS.hasTrailer) {
                            Profiler.BeginSample("Trailer Collision Prediction");

                            //state.path.currentIndex
                            Vector2 lastPoint = pathPoint.pos;

                            Vector2 virtualTrailerPos = TrailerHookModule.main.trailerPosition;
                            Vector2 virtualTrailerDirection = TrailerHookModule.main.trailerDirection;
                            float trailerAxisLength = TrailerHookModule.main.trailerAxisLength;
                            float trailerFootprintWidth = TrailerHookModule.main.trailerFootprintWidth;
                            float trailerFootprintLength = TrailerHookModule.main.trailerFootprintLength;

                            float predictionDistance = 3 + trailerAxisLength - (trailerFootprintLength / 2);
                            bool collisionPredicted = false;
                            List<Vector2> collisionPoints = state.laserPoints.Where(val => (val - state.position).magnitude < predictionDistance).ToList();
                            for (int i = state.path.currentIndex; i < state.path.positions.Count && !collisionPredicted; i++) {
                                Vector2 currentPoint = state.path.positions[i];
                                predictionDistance -= (lastPoint - currentPoint).magnitude;


                                virtualTrailerPos = (virtualTrailerPos - currentPoint).normalized * trailerAxisLength + currentPoint;
                                virtualTrailerDirection = (currentPoint - virtualTrailerPos).normalized;

                                Vector2 virtualTrailerRight = new Vector2(virtualTrailerDirection.y, -virtualTrailerDirection.x);

                                for (int j = 0; j < collisionPoints.Count && !collisionPredicted; j++) {
                                    Vector2 laserPoint = collisionPoints[j];

                                    if (Mathf.Abs(Vector2.Dot(laserPoint - virtualTrailerPos, virtualTrailerDirection)) < trailerFootprintLength * 0.5f) {
                                        if (Mathf.Abs(Vector2.Dot(laserPoint - virtualTrailerPos, virtualTrailerRight)) < trailerFootprintWidth * 0.5f) {
                                            collisionPredicted = true;
                                            NavigationSystemDebug.DrawCircle(laserPoint, 0.5f, Color.red);
                                            NavigationSystemDebug.DrawCircle(laserPoint, 0.35f, Color.red);
                                            NavigationSystemDebug.DrawCircle(laserPoint, 0.25f, Color.red);
                                            NavigationSystemDebug.DrawCircle(laserPoint, 0.15f, Color.red);
                                            break;
                                        }
                                    }
                                }
                                NavigationSystemDebug.DrawRect(virtualTrailerPos, virtualTrailerDirection * trailerFootprintLength * 0.5f, virtualTrailerRight * trailerFootprintWidth * 0.5f, collisionPredicted ? Color.red : Color.yellow);

                                if (predictionDistance <= 0) {
                                    break;
                                }
                                lastPoint = currentPoint;
                            }

                            Profiler.EndSample();
                            if (collisionPredicted) {
                                state.path.status = NavigationStatus.Planning;
                                AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);

                                return;
                            } else {
                                state.path.status = NavigationStatus.Navigating;
                            }
                        }

                        float bSign = state.path.backward ? -1 : 1;

                        //InitialRotation
                        if (!state.path.initialRotation) {
                            var angle = Vector2.Angle(pathPoint.dir, bSign * state.forward);
                            if (angle > 1) {
                                var angularVel = Mathf.Clamp(-Vector2.SignedAngle(pathPoint.dir, state.path.backward ? -state.forward : state.forward) / 10, -0.5f, 0.5f) * Mathf.Min(settings.velocityMultiplyer, disabledSafetyToReachTarget ? 0.3f : 1);
                                angularVel = Mathf.Clamp(angularVel, -0.5f, 0.5f);
                                AgvInterface.main.differentialDrive.SetTargetVelocity(0, angularVel);
                                AgvInterface.main.mainLeds.blinkLeft = false;// angularVel > 0;
                                AgvInterface.main.mainLeds.blinkRight = false;//angularVel < 0;

                            } else {
                                AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);
                                state.path.initialRotation = true;
                            }
                            //Follow Path
                        } else if (!state.path.targetReached) {

                            Vector2 tangent = new Vector2(-pathPoint.dir.y, pathPoint.dir.x);

                            float crossTrackError = Vector2.Dot(tangent, state.position - pathPoint.pos);
                            float correctionAngle = Mathf.Atan(-crossTrackError * settings.speedToAngleCorrectionGain.Evaluate(bSign * AgvInterface.main.differentialDrive.linearCurrent)) * Mathf.Rad2Deg;
                            float angleError = Vector2.SignedAngle(bSign * state.forward, pathPoint.dir) + correctionAngle;

                            float pathSpeed = Mathf.Max(Vector2.Dot(pathPoint.dir, bSign * state.forward * bSign * AgvInterface.main.differentialDrive.linearCurrent), 0);
                            float pathAngularVelocity = pathSpeed * pathPoint.anglesPerMeter * Mathf.Deg2Rad * Mathf.Max(Mathf.Cos(angleError * Mathf.Deg2Rad), 0);//

                            float velRatio = disabledSafetyToReachTarget ? Mathf.Min(settings.velocityMultiplyer, 0.2f) : settings.velocityMultiplyer;
                            AgvInterface.main.differentialDrive.SetTargetVelocity(bSign * velRatio * Mathf.Min(distanceMaxSpeed,
                                                Mathf.Min((bSign * AgvInterface.main.differentialDrive.linearCurrent / velRatio) + settings.linearAcceleration * Time.deltaTime,
                                                    pathPoint.maxVelocity * Mathf.Max(Mathf.Cos(angleError * Mathf.Deg2Rad), 0))),
                                        Mathf.Clamp(angleError * settings.speedToAngleCorrectionStiffness.Evaluate(bSign * AgvInterface.main.differentialDrive.linearCurrent) * Mathf.Clamp(pathSpeed * 4, 0.1f, 1), -2, 2) + pathAngularVelocity);

                            state.path.GetIntentionSignals(out AgvInterface.main.mainLeds.blinkRight, out AgvInterface.main.mainLeds.blinkLeft);
#if UNITY_EDITOR
                            if (NavigationDebug.DebugDraw) {
                                NavigationDebug.DrawLine(pathPoint.pos, pathPoint.pos + tangent * crossTrackError, Color.red);
                                NavigationDebug.DrawLine(pathPoint.pos, pathPoint.pos + (Vector2)(Quaternion.Euler(0, 0, correctionAngle) * pathPoint.dir), Color.green);
                                NavigationDebug.DrawLine(pathPoint.pos, pathPoint.pos - state.forward, Color.yellow);
                                NavigationDebug.DrawLine(pathPoint.pos, pathPoint.pos + pathPoint.dir, Color.blue);
                                NavigationDebug.DrawLine(state.position, pathPoint.pos, Color.red);
                            }
#endif
                            //Final Rotation
                        } else if (!state.path.done) {
                            if (Vector2.Angle(state.path.targetDirection, state.forward) > 1 && state.doFinalRotation) {
                                float angularVel = Mathf.Clamp(-Vector2.SignedAngle(state.path.targetDirection, state.forward) / 10, -0.5f, 0.5f) * Mathf.Min(settings.velocityMultiplyer, disabledSafetyToReachTarget ? 0.3f : 1);
                                angularVel = Mathf.Clamp(angularVel, -0.5f, 0.5f);
                                AgvInterface.main.differentialDrive.SetTargetVelocity(0, angularVel);
                                AgvInterface.main.mainLeds.blinkLeft = false;//angularVel > 0;
                                AgvInterface.main.mainLeds.blinkRight = false;// angularVel < 0;
                            } else {
                                AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);
                                state.path.done = true;
                                state.path.status = NavigationStatus.None;
                                disabledSafetyToReachTarget = false;
                                StartTruOS.main.truOSInformation.aGVMode = TruOSMode.Ready;
                            }
                        } else {
                            disabledSafetyToReachTarget = false;
                        }


                    } else {
                        AgvInterface.main.mainLeds.blinkLeft = false;
                        AgvInterface.main.mainLeds.blinkRight = false;
                    }









                }

            } catch (Exception e) {
                Debug.LogException(e);
                AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);
            }
























            //
            //
            //
            //
            //
            //
            //
            //
            //
            //
            //            if (state.path != null) {
            //
            //
            //
            //
            //
            //
            //
            //                if (!state.path.done && state.hasStation) {
            //                    if (evadingSafetyRegion) {
            //                        return;
            //                    }
            //
            //                    if (agvController.safetyTriggered) {
            //                        //Debug.Log(JsonUtility.ToJson(MiControlClient.main.LastKnownMiStatus,true));
            //                        Debug.Log("safety triggered");
            //                        StartTruOS.main.truOSInformation.aGVMode = TruOSMode.Collision;
            //                        if (state.path.allowReplanning) {
            //                            if (state.path.GetRemainingDistance(state.position) < 0.6f) {
            //                                if (!disabledSafetyToReachTarget) {
            //                                    disabledSafetyToReachTarget = true;
            //                                    DriveConnection.main.SwitchSafetyFieldSets(0, 0);
            //                                    agvController.differentialDrive.SetTargetVelocity(0, 0);
            //                                }
            //
            //
            //                            } else {
            //                                evadingSafetyRegion = true;
            //                                agvController.statusLeds.blinkLeft = false;
            //                                agvController.statusLeds.blinkRight = false;
            //                                StartCoroutine(EvadeSafetyRegion());
            //                            }
            //                        } else {
            //                            agvController.differentialDrive.SetTargetVelocity(0, 0);
            //                        }
            //                        return;
            //                    }
            //                }
            //
            //               
            //
            //
            //                if (!state.path.targetReached) {
            //
            //                    if (state.path.positions != null) {
            //                        StartTruOS.main.truOSInformation.aGVMode = TruOSMode.Navigation;
            //                        StartTruOS.main.truOSInformation.routeNavigation = state.path.positions.ToList();
            //                    } else {
            //                        StartTruOS.main.truOSInformation.aGVMode = TruOSMode.NoPathFound;
            //                        StartTruOS.main.truOSInformation.routeNavigation = new List<Vector2>();
            //                        
            //                        
            //                        NavigationDebug.DrawCircle(state.path.targetPosition, 0.25f, new Color(0.5f, 0, 1));
            //                        NavigationDebug.DrawCircle(state.path.targetPosition, 0.5f, new Color(0.5f, 0, 1));
            //                        NavigationDebug.DrawCircle(state.path.targetPosition, 0.75f, new Color(0.5f, 0, 1));
            //                    }
            //
            //
            //                    if (agvController.differentialDrive.linearCurrent > 0.5f && !state.hasStation) {
            //                        DriveConnection.main.SwitchSafetyFieldSets(1, 1);
            //                    }
            //
            //
            //
            //                    List<Vector2> obstaclesInPath = new List<Vector2>();
            //                    if (state.path.valid) {
            //                        float currentSearchDistance = 0;
            //                        //if (state.path.allowReplanning) {
            //                        for (int i = state.path.currentIndex; i < state.path.positions.Count - 1 &&  currentSearchDistance < (state.path.allowReplanning ? 5 : 1f); i++) {
            //
            //                            Vector2 p0 = state.path.positions[i];
            //                            Vector2 p1 = state.path.positions[i + 1];
            //                            currentSearchDistance += (p0 - p1).magnitude;
            //                            //for (int j = 0; j < laserPoints.Count; j++) {
            //                            //    if (LinePointDistance(p0, p1, laserPoints[j]) < radius) {
            //                            //        obstaclesInPath.Add(laserPoints[j]);
            //                            //        laserPoints.RemoveAt(j);
            //                            //        j--;
            //                            //    }
            //                            //}
            //
            //                            for (int j = 0; j < NavigationMap.main.staticObstacles.Count; j++) {
            //                                if (LinePointDistance(p0, p1, NavigationMap.main.staticObstacles[j].position) < state.radius) {
            //                                    obstaclesInPath.Add(NavigationMap.main.staticObstacles[j].position);
            //                                }
            //                            }
            //                        }
            //                        //} else {
            //                        //    for (int j = 0; j < NavigationMap.main.staticObstacles.Count; j++) {
            //                        //        float fwdDist = Vector2.Dot(NavigationMap.main.staticObstacles[j].position - state.position, state.forward);
            //                        //        float sideDist = Mathf.Abs(Vector2.Dot(NavigationMap.main.staticObstacles[j].position - state.position, new Vector2(-state.forward.y, state.forward.x)));
            //                        //        if(fwdDist > state.radius && fwdDist < state.radius + 0.4f && sideDist < state.radius) {
            //                        //            obstaclesInPath.Add(NavigationMap.main.staticObstacles[j].position);
            //                        //        }
            //                        //    }
            //                        //}
            //                        //for (int i = 0; i < obstaclesInPath.Count; i++) {
            //                        //    NavigationDebug.DrawCircle(obstaclesInPath[i], state.radius, Color.red);
            //                        //}
            //                    }
            //
            //
            //                    if (obstaclesInPath.Count > 0 || !state.path.valid) {
            //                        if (state.path.allowReplanning) {
            //                            if (!state.path.Replan()) {
            //                                agvController.differentialDrive.SetTargetVelocity(0, 0);
            //                                return;
            //                            }
            //                        } else {
            //                            agvController.differentialDrive.SetTargetVelocity(0, 0);
            //                            return;
            //                        }
            //                    }
            //
            //
            //                    float minSqrDist = float.MaxValue;
            //                    Vector2 closestLaserPoint = state.position;
            //                    for (int i = 0; i < state.laserPoints.Count; i++) {
            //                        float currentSqrDist = (state.laserPoints[i] - (state.position + state.forward * state.radius)).sqrMagnitude;
            //                        if (currentSqrDist < minSqrDist) {
            //                            minSqrDist = currentSqrDist;
            //                            closestLaserPoint = state.laserPoints[i];
            //                        }
            //                    }
            //                    float distanceMaxSpeed = Mathf.Max(settings.edgeDistanceToMaxSpeed.Evaluate(Mathf.Sqrt(minSqrDist) - state.radius), 0);
            //#if UNITY_EDITOR
            //                    if (NavigationDebug.DebugDraw) {
            //                        NavigationDebug.DrawLine((state.position + state.forward * state.radius), closestLaserPoint, Color.magenta);
            //                    }
            //#endif
            //                    var pathPoint = state.path.GetCurrentPathPoint(new Vector2(transform.position.x, transform.position.z));
            //
            //                    if (state.path.targetReached) {
            //                        agvController.differentialDrive.SetTargetVelocity(0, 0);
            //                    } else {
            //
            //                        if (!state.path.initialRotation) {
            //                            if (state.path.backward) {
            //                                if (Vector2.Angle(pathPoint.dir, -state.forward) > 1) {
            //                                    var angularVel = Mathf.Clamp(-Vector2.SignedAngle(pathPoint.dir, -state.forward) / 10, -0.5f, 0.5f) * Mathf.Min(settings.velocityMultiplyer, disabledSafetyToReachTarget ? 0.3f : 1);
            //                                    agvController.differentialDrive.SetTargetVelocity(0, angularVel);
            //                                    agvController.statusLeds.blinkLeft = false;// angularVel > 0;
            //                                    agvController.statusLeds.blinkRight = false;//angularVel < 0;
            //                                } else {
            //                                    agvController.differentialDrive.SetTargetVelocity(0, 0);
            //                                    state.path.initialRotation = true;
            //                                }
            //                            } else {
            //                                
            //                                if (Vector2.Angle(pathPoint.dir, state.forward) > 1) {
            //                                    var angularVel = Mathf.Clamp(-Vector2.SignedAngle(pathPoint.dir, state.forward) / 10, -0.5f, 0.5f) * Mathf.Min(settings.velocityMultiplyer, disabledSafetyToReachTarget ? 0.3f : 1);
            //                                    agvController.differentialDrive.SetTargetVelocity(0, angularVel);
            //                                    agvController.statusLeds.blinkLeft = false;// angularVel > 0;
            //                                    agvController.statusLeds.blinkRight = false;//angularVel < 0;
            //                                } else {
            //                                    agvController.differentialDrive.SetTargetVelocity(0, 0);
            //                                    state.path.initialRotation = true;
            //                                }
            //                            }
            //
            //
            //                        } else {
            //                            if (state.path.backward) {
            //
            //                                Vector2 tangent = new Vector2(-pathPoint.dir.y, pathPoint.dir.x);
            //
            //                                float crossTrackError = Vector2.Dot(tangent, state.position - pathPoint.pos);
            //                                float correctionAngle = Mathf.Atan(-crossTrackError * settings.speedToAngleCorrectionGain.Evaluate(-agvController.differentialDrive.linearCurrent)) * Mathf.Rad2Deg;
            //                                float angleError = Vector2.SignedAngle(-state.forward, pathPoint.dir) + correctionAngle;
            //
            //                                float pathSpeed = Mathf.Max(Vector2.Dot(pathPoint.dir, -state.forward * -agvController.differentialDrive.linearCurrent), 0);
            //                                float pathAngularVelocity = pathSpeed * pathPoint.anglesPerMeter * Mathf.Deg2Rad * Mathf.Max(Mathf.Cos(angleError * Mathf.Deg2Rad), 0);//
            //
            //                                float velRatio = disabledSafetyToReachTarget ? Mathf.Min(settings.velocityMultiplyer, 0.2f) : settings.velocityMultiplyer;
            //                                agvController.differentialDrive.SetTargetVelocity(-velRatio * Mathf.Min(distanceMaxSpeed,
            //                                                    Mathf.Min((-agvController.differentialDrive.linearCurrent / velRatio) + settings.linearAcceleration * Time.deltaTime,
            //                                                      pathPoint.maxVelocity * Mathf.Max(Mathf.Cos(angleError * Mathf.Deg2Rad), 0))),
            //                                            Mathf.Clamp(angleError * settings.speedToAngleCorrectionStiffness.Evaluate(-agvController.differentialDrive.linearCurrent) * Mathf.Clamp(pathSpeed * 4, 0.1f, 1), -2, 2) + pathAngularVelocity);
            //
            //                                state.path.GetIntentionSignals(out agvController.statusLeds.blinkRight, out agvController.statusLeds.blinkLeft);
            //#if UNITY_EDITOR
            //                                if (NavigationDebug.DebugDraw) {
            //
            //                                    NavigationDebug.DrawLine(pathPoint.pos, pathPoint.pos + tangent * crossTrackError, Color.red);
            //
            //                                    NavigationDebug.DrawLine(pathPoint.pos, pathPoint.pos + (Vector2)(Quaternion.Euler(0, 0, correctionAngle) * pathPoint.dir), Color.green);
            //
            //                                    NavigationDebug.DrawLine(pathPoint.pos, pathPoint.pos - state.forward, Color.yellow);
            //
            //                                    NavigationDebug.DrawLine(pathPoint.pos, pathPoint.pos + pathPoint.dir, Color.blue);
            //
            //                                    NavigationDebug.DrawLine(state.position, pathPoint.pos, Color.red);
            //
            //                                }
            //
            //#endif
            //
            //                            } else {
            //
            //                                Vector2 tangent = new Vector2(-pathPoint.dir.y, pathPoint.dir.x);
            //
            //                                float crossTrackError = Vector2.Dot(tangent, state.position - pathPoint.pos);
            //                                float correctionAngle = Mathf.Atan(-crossTrackError * settings.speedToAngleCorrectionGain.Evaluate(agvController.differentialDrive.linearCurrent)) * Mathf.Rad2Deg;
            //                                float angleError = Vector2.SignedAngle(state.forward, pathPoint.dir) + correctionAngle;
            //
            //                                float pathSpeed = Mathf.Max(Vector2.Dot(pathPoint.dir, state.forward * agvController.differentialDrive.linearCurrent), 0);
            //                                float pathAngularVelocity = pathSpeed * pathPoint.anglesPerMeter * Mathf.Deg2Rad * Mathf.Max(Mathf.Cos(angleError * Mathf.Deg2Rad), 0);//
            //
            //                                float velRatio = disabledSafetyToReachTarget ? Mathf.Min(settings.velocityMultiplyer, 0.2f) : settings.velocityMultiplyer;
            //                                agvController.differentialDrive.SetTargetVelocity(velRatio * Mathf.Min(distanceMaxSpeed,
            //                                                    Mathf.Min((agvController.differentialDrive.linearCurrent / velRatio) + settings.linearAcceleration * Time.deltaTime,
            //                                                      pathPoint.maxVelocity * Mathf.Max(Mathf.Cos(angleError * Mathf.Deg2Rad), 0))),
            //                                            Mathf.Clamp(angleError * settings.speedToAngleCorrectionStiffness.Evaluate(agvController.differentialDrive.linearCurrent) * Mathf.Clamp(pathSpeed * 4, 0.1f, 1), -2, 2) + pathAngularVelocity);
            //
            //                                state.path.GetIntentionSignals(out agvController.statusLeds.blinkRight, out agvController.statusLeds.blinkLeft);
            //#if UNITY_EDITOR
            //                                if (NavigationDebug.DebugDraw) {
            //                                    NavigationDebug.DrawLine(pathPoint.pos, pathPoint.pos + tangent * crossTrackError, Color.red);
            //                                    NavigationDebug.DrawLine(pathPoint.pos, pathPoint.pos + (Vector2)(Quaternion.Euler(0, 0, correctionAngle) * pathPoint.dir), Color.green);
            //                                    NavigationDebug.DrawLine(pathPoint.pos, pathPoint.pos + state.forward, Color.yellow);
            //                                    NavigationDebug.DrawLine(pathPoint.pos, pathPoint.pos + pathPoint.dir, Color.blue);
            //                                    NavigationDebug.DrawLine(state.position, pathPoint.pos, Color.red);
            //
            //                                }
            //#endif
            //                            }
            //                        }
            //                    }
            //                } else if (!state.path.done) {
            //                    Debug.LogError("state.doFinalRotation " + state.doFinalRotation);
            //                    if (Vector2.Angle(state.path.targetDirection, state.forward) > 3 && state.doFinalRotation) {
            //                        float angularVel = Mathf.Clamp(-Vector2.SignedAngle(state.path.targetDirection, state.forward) / 10, -0.5f, 0.5f) * Mathf.Min(settings.velocityMultiplyer, disabledSafetyToReachTarget ? 0.3f : 1);
            //                        agvController.differentialDrive.SetTargetVelocity(0, angularVel);
            //                        agvController.statusLeds.blinkLeft = false;//angularVel > 0;
            //                        agvController.statusLeds.blinkRight = false;// angularVel < 0;
            //                    } else {
            //                        agvController.differentialDrive.SetTargetVelocity(0, 0);
            //                        state.path.done = true;
            //                        disabledSafetyToReachTarget = false;
            //                        StartTruOS.main.truOSInformation.aGVMode = TruOSMode.Ready;
            //                    }
            //                } else {
            //                    disabledSafetyToReachTarget = false;
            //                }
            //            } else {
            //                disabledSafetyToReachTarget = false;
            //            }
        }

        bool evadingSafetyRegion;


       


        public bool disabledSafetyToReachTarget;
        public IEnumerator EvadeSafetyRegion() {
            evadingSafetyRegion = true;
            Profiler.BeginSample("SwitchSafetyFieldSets 00");

            //DriveConnection.main.SwitchSafetyFieldSets(0, 0);
            AgvInterface.main.setSafetyState(SafetyState.Narrow);
            Profiler.EndSample();

            float distanceF = float.MaxValue;
            float distanceB = float.MaxValue;
            float distanceR = float.MaxValue;
            float distanceL = float.MaxValue;

            bool fwd = true;
            float linear = 0;
            float angular = 0;
            while (true) {
                if (pause) {
                    yield return new WaitForEndOfFrame();
                    continue;
                }

                Profiler.BeginSample("CalcDistance");
                Profiler.BeginSample("Transform Points");
                var localLaserPoints = state.laserPoints.Select(val => transform.InverseTransformPoint(new Vector3(val.x, 0, val.y))).Select(val => new Vector2(val.x, val.z)).ToList();
                Profiler.EndSample();
                Profiler.BeginSample("Distances");

                float minSqrDist = float.MaxValue;
                Vector2 closestLaserPoint = Vector2.zero;
                distanceF = 0.4f + (state.footprintRect.height / 2);
                distanceB = 0.4f + (state.footprintRect.height / 2);
                distanceR = 0.4f + (state.footprintRect.width / 2);
                distanceL = 0.4f + (state.footprintRect.width / 2);


                for (int i = 0; i < localLaserPoints.Count; i++) {
                    Vector2 currentPoint = localLaserPoints[i];
                    if (Mathf.Abs(currentPoint.x) < (state.footprintRect.width / 2)) {
                        if (currentPoint.y > 0) {
                            //f
                            distanceF = Mathf.Min(distanceF, currentPoint.y);
                        } else {
                            //b
                            distanceB = Mathf.Min(distanceB, -currentPoint.y);
                        }
                    } else if (Mathf.Abs(currentPoint.y) < (state.footprintRect.height / 2 + 0.1f)) {
                        if (currentPoint.x > 0) {
                            //r
                            distanceR = Mathf.Min(distanceR, currentPoint.x);
                        } else {
                            //l
                            distanceL = Mathf.Min(distanceL, -currentPoint.x);
                        }
                    }

                    float currentSqrDist = RectSqrDistance(state.footprintRect, localLaserPoints[i]);
                    if (currentSqrDist < minSqrDist) {
                        minSqrDist = currentSqrDist;
                        closestLaserPoint = localLaserPoints[i];
                    }
                }
                distanceF -= (state.footprintRect.height / 2);
                distanceB -= (state.footprintRect.height / 2);
                distanceR -= (state.footprintRect.width / 2);
                distanceL -= (state.footprintRect.width / 2);

                float minDist = Mathf.Sqrt(minSqrDist);
                Profiler.EndSample();

                if (distanceF > distanceB || (distanceF == distanceB && fwd)) {
                    //Fwd
                    fwd = true;
                    linear = Mathf.Min(Mathf.Max(linear, 0) + Time.deltaTime * 0.05f, 0.05f);
                    if (distanceR == distanceL) {
                        angular = 0;
                    } else if (distanceR > distanceL) {
                        //R
                        if (minDist > 0.03f) {
                            angular = -0.1f;
                        } else {
                            angular = 0;
                        }
                    } else {
                        //L
                        if (minDist > 0.03f) {
                            angular = 0.1f;
                        } else {
                            angular = 0;
                        }
                    }
                } else {
                    //Bwd
                    fwd = false;
                    linear = Mathf.Max(Mathf.Min(linear, 0) - Time.deltaTime * 0.05f, -0.05f);
                    if (distanceR == distanceL) {
                        angular = 0;
                    } else if (distanceR > distanceL) {
                        //L
                        if (minDist > 0.03f) {
                            angular = 0.1f;
                        } else {
                            angular = 0;
                        }
                    } else {
                        //R
                        if (minDist > 0.03f) {
                            angular = -0.1f;
                        } else {
                            angular = 0;
                        }
                    }
                }
                Profiler.EndSample();

                Profiler.BeginSample("Set Velocity");
                AgvInterface.main.differentialDrive.SetTargetVelocity(linear, angular);
                Profiler.EndSample();


                if ((distanceF > 0.399f && Mathf.Min(distanceB, Mathf.Min(distanceR, distanceL)) >= 0.399f) || state.path == null || state.path.done) {
                    // if (MiControlClient.main.GetSafetyValues()[2] == 1 ) {
                    break;
                }
                yield return new WaitForEndOfFrame();

            }
            Profiler.BeginSample("Set Velocity 2");
            AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);
            Profiler.EndSample();

            Profiler.BeginSample("SwitchSafetyFieldSets 11");
            //DriveConnection.main.SwitchSafetyFieldSets(1, 1);
            AgvInterface.main.setSafetyState(SafetyState.Wide);
            Profiler.EndSample();

            evadingSafetyRegion = false;

            Profiler.BeginSample("replan");
            if (state.path != null || !state.path.done) {
                state.path.Replan();
            }
            Profiler.EndSample();
        }

        float RectSqrDistance(Rect rect, Vector2 p) {
            var dx = Mathf.Max(rect.min.x - p.x, 0, p.x - rect.max.x);
            var dy = Mathf.Max(rect.min.y - p.y, 0, p.y - rect.max.y);
            return dx * dx + dy * dy;
        }

        public float LinePointDistance(Vector2 origin, Vector2 end, Vector2 point) {
            //Get heading
            Vector2 heading = (end - origin);
            float magnitudeMax = heading.magnitude;
            heading.Normalize();
            //Do projection from the point but clamp it
            Vector2 lhs = point - origin;
            float dotP = Vector2.Dot(lhs, heading);
            dotP = Mathf.Clamp(dotP, 0f, magnitudeMax);
            return (origin + heading * dotP - point).magnitude;
        }



        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        public void DebugDraw() {
            //Footprint
            NavigationDebug.DrawCircle(state.position, state.radius, Color.blue);
            NavigationDebug.DrawRect(state.position, new Vector2(-state.forward.y, state.forward.x) * state.footprintRect.width / 2, state.forward * state.footprintRect.height / 2, Color.blue);

            //Laserpoints
            for (int i = 0; i < state.laserPoints.Count - 1; i++) {
                if ((state.laserPoints[i] - state.laserPoints[i + 1]).sqrMagnitude < 0.1f * 0.1f) {
                    NavigationDebug.DrawLine(state.laserPoints[i], state.laserPoints[i + 1], Color.cyan);
                }
            }


        }



        public IEnumerator MoveForward(float t_finalDistance, float factor_speed) {
            Debug.Log("ForwardMovement");
            
            float velMultiplierBackup = settings.velocityMultiplyer;
            bool replanBackup = NavigationMap.main.enableObstacles;
            SetMaxVelocityMultiplyer(factor_speed);
            NavigationMap.main.enableObstacles = false;
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();

            var navigationHandle = MoveOnPath(new List<Vector2>() { state.position, state.forward * t_finalDistance + state.position }, false);

            while (!navigationHandle.done) {
                yield return new WaitForEndOfFrame();
            }
            NavigationMap.main.enableObstacles = replanBackup;
            SetMaxVelocityMultiplyer(velMultiplierBackup);
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();
        }

        public IEnumerator MoveBackward(float t_finalDistance, float factor_speed) {
            Debug.Log("BackwardMovement");

            float velMultiplierBackup = settings.velocityMultiplyer;
            bool replanBackup = Navigation.NavigationMap.main.enableObstacles;
            SetMaxVelocityMultiplyer(factor_speed);
            Navigation.NavigationMap.main.enableObstacles = false;
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();

            var navigationHandle = MoveOnPath(new List<Vector2>() { state.position, -state.forward * t_finalDistance + state.position }, true);

            while (!navigationHandle.done) {
                yield return new WaitForEndOfFrame();
            }
            Navigation.NavigationMap.main.enableObstacles = replanBackup;
            SetMaxVelocityMultiplyer(velMultiplierBackup);
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();
        }

    }
}