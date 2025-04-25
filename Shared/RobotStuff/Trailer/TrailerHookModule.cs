using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;
using static AgvModule;
#if ROBOT 
using Navigation;
#endif
[Serializable]
public class TrailerHookModuleRealtimeInfo : ModuleRealtimeInfo {

}

[ModuleName("TrailerHook", "#94E239")]
public  class TrailerHookModule : Module<TrailerHookModuleRealtimeInfo, ModuleRealtimeControllPlaceholder> {

#if ROBOT
    public static TrailerHookModule main;

    public OutPinAddress extendPin;
    public OutPinAddress closePin;
    public InPinAddress contactPin;

    public float trailerAngle;
    public float angleOffset;
    public SerialPortClient angleSerialportClient;
    Thread angleThread;

    public NavigationAgent agent;

    protected override void Awake() {
        base.Awake();
        main = this;
        angleThread = new Thread(AngleThread);
        angleThread.Start();
        
    }
    protected override void OnApplicationQuit() {
        base.OnApplicationQuit();
        angleThread?.Abort();
    }
    public override void OnStop() {
        base.OnStop();
        StopAllCoroutines();
        AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);
    }

    void AngleThread() {
        angleSerialportClient.Connect();
        while (true) {
            try {
                float.TryParse(angleSerialportClient.ReadLine(), out trailerAngle);
                trailerAngle -= angleOffset;
                angleSerialportClient.WriteLine(" ");
            } catch(Exception e) {
                Debug.LogException(e);
                Thread.Sleep(100);
            }
        }
    }
    public float trailerDirectionSmoothingTimeframe;
    public float trailerMarkerDistance = 0.7f;
    public float lastAnglesensorToMarkerAngleOffset;
    private void Update() {
        //StationDocking.main.ExtractLines(AgvInterface.main.sensorBack.points, out var lines, out _);
        //lines = lines.Where(val => (val.center - AgvInterface.main.transform.position.AsVector2()).magnitude < 1).ToList();
        //lines = lines.OrderBy(val => val.length).ToList();
        //var line = lines[0];
        //
        //var tangent = new Vector2(-line.direction.y, line.direction.x);
        //tangent = tangent * Mathf.Sign(Vector2.Dot(tangent, line.center - AgvInterface.main.transform.position.AsVector2()));
        //Debug.DrawLine(AgvInterface.main.transform.position, line.center.AsVector3());
        //NavigationSystemDebug.DrawRect((AgvInterface.main.transform.position.AsVector2() + 0.7f * tangent) + tangent * 0.6f, tangent * 0.6f, line.direction * 0.4f, Color.green);

        if (StartTruOS.main.parametersTruOS.hasTrailer) {


            var angleSensorDirection = AgvInterface.main.transform.TransformDirection(Quaternion.Euler(0, trailerAngle, 0) * new Vector3(0, 0, 1)).AsVector2().normalized;
            var newTrailerDirection = angleSensorDirection;
            trailerPosition = AgvInterface.main.transform.position.AsVector2() - newTrailerDirection * trailerAxisLength;
            NavigationSystemDebug.DrawRect(trailerPosition, newTrailerDirection * trailerFootprintLength * 0.5f, new Vector2(-newTrailerDirection.y, newTrailerDirection.x) * trailerFootprintWidth * 0.5f, Color.yellow);

            Vector2 trailerMarkerPosition = AgvInterface.main.transform.position.AsVector2() - newTrailerDirection * trailerMarkerDistance;
            var points = AgvInterface.main.sensorFront.worldPoints.Concat(AgvInterface.main.sensorBack.worldPoints).Where(val => (val - trailerMarkerPosition).magnitude < 0.5f).ToList();
            var testFoundMarker = DockingManager.main.newMarkerDetection.DetectMarker("trailer", points, Matrix4x4.TRS(trailerMarkerPosition.AsVector3(), Quaternion.Euler(0,-Vector2.SignedAngle(new Vector2(0,1), -newTrailerDirection),0), Vector3.one), out var resultTranform);
            if (testFoundMarker) {


                var markerDirection = (resultTranform.rotation * new Vector3(0, 0, 1)).AsVector2().normalized;
                if (Vector2.Dot(markerDirection, resultTranform.GetPosition().AsVector2() - NavigationAgent.main.state.position) > 0) {
                    markerDirection = -markerDirection;
                }
                lastAnglesensorToMarkerAngleOffset = Vector2.SignedAngle(markerDirection, angleSensorDirection);
                newTrailerDirection = markerDirection;
            } else {
                newTrailerDirection = (Quaternion.Euler(0, lastAnglesensorToMarkerAngleOffset, 0) * angleSensorDirection.AsVector3()).AsVector2().normalized;
            }

            trailerDirection = Vector2.Lerp(trailerDirection, newTrailerDirection, Mathf.Clamp01(Time.deltaTime / Mathf.Max(trailerDirectionSmoothingTimeframe, 0.000001f))).normalized;

            trailerPosition = AgvInterface.main.transform.position.AsVector2() - trailerDirection * trailerAxisLength;

        }
        NavigationSystemDebug.DrawRect(trailerPosition, trailerDirection * trailerFootprintLength * 0.5f, new Vector2(-trailerDirection.y, trailerDirection.x) * trailerFootprintWidth * 0.5f, Color.green);

        //trailerDirection = AgvInterface.main.transform.TransformDirection(Quaternion.Euler(0, trailerAngle, 0) * new Vector3(0, 0, 1)).AsVector2();

    }
    public Vector2 trailerPosition;
    public Vector2 trailerDirection;
    public float trailerAxisLength;
    public float trailerFootprintWidth = 1.4f;
    public float trailerFootprintLength = 1.7f;


    public virtual IEnumerator DockTrailer(MapMarker marker, Mission context = null) {
        //if (StartTruOS.main.parametersTruOS.hasStation) {
        //    yield return UndockTrailer(context);
        //}
        //yield return AgvModule.main.Undocking(context);
        closePin.value = false;
        extendPin.value = false;

        if (marker.markerType != MapMarkerType.Trailer) {
            while (true) {
                yield return context.WaitForErrorResolve("Markertype has to be Trailer!");
            }
        }
        AgvInterface.main.setSafetyState(SafetyState.Narrow);

        yield return AgvModule.main.MoveTo(new Vector2(marker.x, marker.y) + (Vector2)(Quaternion.Euler(0, 0, marker.r) * marker.entryPos), marker.r, context);
        yield return DockingManager.main.DockGeneralMarker(marker, "trailer", context);
        //yield return DockingManager.main.DockLVLMarker(new Vector2(marker.x, marker.y), marker.isFrontMarker, new Vector3(marker.offsetTranslation.x, marker.offsetTranslation.y, marker.offsetRotation), context);
        StartTruOS.main.SetDockedTrailer(marker);

        extendPin.value = true;
        yield return new WaitForSecondsRealtime(10);

        while (contactPin.value) {
            yield return new WaitForEndOfFrame();
        }
        closePin.value = true;
        yield return new WaitForSecondsRealtime(3);

    }

    public virtual IEnumerator UndockTrailer(Mission context = null) {


        if (StartTruOS.main.parametersTruOS.hasTrailer) {
            AgvInterface.main.setSafetyState(SafetyState.Narrow);

            while (Mathf.Abs(Vector2.SignedAngle(trailerDirection, NavigationAgent.main.state.forward)) > 2) {
                float currentSteeringAngle = Vector2.SignedAngle(trailerDirection, NavigationAgent.main.state.forward);
                float steeringError = currentSteeringAngle;
                float angularSpeed = Mathf.Clamp(steeringError * 0.03f, -0.1f, 0.1f);
                AgvInterface.main.differentialDrive.SetTargetVelocity(0, -angularSpeed * debugSpeedFactor);
                yield return null;
            }
            AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);

            closePin.value = false;
            yield return new WaitForSecondsRealtime(3);
            extendPin.value = false;
            yield return new WaitForSecondsRealtime(10);



            yield return AgvModule.main.RelativeMove((StartTruOS.main.parametersTruOS.dockedTrailer.isFrontMarker ? -1 : 1) * 0.3f, context);
            StartTruOS.main.SetDockedTrailer(null);
            StartTruOS.main.SetDockedMarker(null);
            AgvInterface.main.setSafetyState(SafetyState.Wide);
        } else {
            yield return context.WaitForErrorResolve("No rack is Docked!");
        }
    }
    public AnimationCurve angleErrorToAgvRotationFraction;


    public float debugTargetAngleError;
    public float debugInAngleError;
    public float debugSpeedFactor;

    public float smoothedAngleError;


    public float crossTrackErrorStrength;
    public float steeringStrength;


    

    public virtual IEnumerator ParkTrailer(MapPosition targetPosition, Mission context) {
        while (LocalizationModule.main.localizationState != LocalizationModule.LocalizationState.Localized) {
            yield return context.WaitForErrorResolve("Not localized!");
        }

        yield return null;
        while (!StartTruOS.main.parametersTruOS.hasTrailer) {
            yield return context.WaitForErrorResolve("No trailer attached!");
        }
        Vector2 targetPos = new Vector2(targetPosition.x, targetPosition.y);
        Vector2 targetDir = (Vector2)(Quaternion.Euler(0, 0, targetPosition.r) * new Vector3(0, 1, 0));
        bool currentFwd = false;
        float bSign = currentFwd ? 1 : -1;
        //calculatePath
        float length = (trailerPosition -targetPos).magnitude;
        int segments = Mathf.CeilToInt(length / 0.1f) + 1;
        List<Vector2> positions = new List<Vector2>();
        for (int j = 1; j <= segments; j++) {
            Vector2 pi = GetPointBicubic((j / (float)segments), trailerPosition, trailerPosition + trailerDirection * length * 0.5f * (currentFwd ? 1 : -1), targetPos - targetDir * length * 0.5f * (currentFwd ? 1 : -1), targetPos);
            positions.Add(pi);
        }

        var path = new NavigationPath(targetPos, agent, positions, targetDir, false);
        while (!path.targetReached) {
            var pathPoint = path.GetCurrentPathPoint(trailerPosition);

            Vector2 vel = DebugTrailerDocking.TrailerMove(crossTrackErrorStrength, steeringStrength, pathPoint, trailerPosition, trailerDirection, NavigationAgent.main.state.forward) * debugSpeedFactor;
            AgvInterface.main.differentialDrive.SetTargetVelocity(-vel.x, -vel.y);

//            Vector2 tangent = new Vector2(-pathPoint.dir.y, pathPoint.dir.x);
//
//            float crossTrackError = Vector2.Dot(tangent, trailerPosition - pathPoint.pos);
//            float correctionAngle = Mathf.Atan(-crossTrackError * 3) * Mathf.Rad2Deg;
//            float angleError = Vector2.SignedAngle(bSign * trailerDirection, pathPoint.dir) + correctionAngle;
//
//
//
//            //Convert angle error to agv rotation and velocity
//            float rotationVelocityFraction = angleErrorToAgvRotationFraction.Evaluate(angleError);
//
//
//            //float velocity = (1 - rotationVelocityFraction);
//            debugInAngleError = Mathf.Clamp(angleError * 0.5f, -90, 90) + Vector2.SignedAngle(trailerDirection, AgvInterface.main.transform.forward.AsVector2());
//            debugTargetAngleError = debugInAngleError;
//            
//            float agvAngleError = debugTargetAngleError;//; angleError + Vector2.SignedAngle(trailerDirection, AgvInterface.main.transform.forward.AsVector2());
//            smoothedAngleError = smoothedAngleError * (1 - Time.deltaTime * 3) + agvAngleError * Time.deltaTime * 3;// Mathf.Lerp(, angleError, Time.deltaTime * 3);
//            agvAngleError = smoothedAngleError + pathPoint.anglesPerMeter;
//            
//            if (float.IsNaN(agvAngleError)) {
//                AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);
//                yield return new WaitForSeconds(2);
//                Debug.Log("NAN");
//            } else {
//
//                float angularSpeed = Mathf.Clamp(-agvAngleError * 0.03f, -0.1f, 0.1f);
//                float linearSpeed = 0.1f - Mathf.Abs(angularSpeed);
//                linearSpeed *= debugLinearSpeeedFactor;
//                AgvInterface.main.differentialDrive.SetTargetVelocity(-linearSpeed, angularSpeed);
//            }
//            //float pathSpeed = Mathf.Max(Vector2.Dot(pathPoint.dir, bSign * AgvInterface.main.transform.forward.AsVector2() * bSign * AgvInterface.main.differentialDrive.linearCurrent), 0);
//            //float pathAngularVelocity = pathSpeed * pathPoint.anglesPerMeter * Mathf.Deg2Rad * Mathf.Max(Mathf.Cos(angleError * Mathf.Deg2Rad), 0);//
//            //
//            //float velRatio = agent.settings.velocityMultiplyer;
//            //AgvInterface.main.differentialDrive.SetTargetVelocity(bSign * velRatio * Mathf.Min(1,
//            //                    Mathf.Min((bSign * AgvInterface.main.differentialDrive.linearCurrent / velRatio) + agent.settings.linearAcceleration * Time.deltaTime,
//            //                        pathPoint.maxVelocity * Mathf.Max(Mathf.Cos(angleError * Mathf.Deg2Rad), 0))),
//            //            Mathf.Clamp(angleError * agent.settings.speedToAngleCorrectionStiffness.Evaluate(bSign * AgvInterface.main.differentialDrive.linearCurrent) * Mathf.Clamp(pathSpeed * 4, 0.1f, 1), -2, 2) + pathAngularVelocity);
//
//
//#if UNITY_EDITOR
//            if (NavigationDebug.DebugDraw) {
//                NavigationDebug.DrawLine(pathPoint.pos, pathPoint.pos + tangent * crossTrackError, Color.red);
//                NavigationDebug.DrawLine(pathPoint.pos, pathPoint.pos + (Vector2)(Quaternion.Euler(0, 0, correctionAngle) * pathPoint.dir), Color.green);
//                NavigationDebug.DrawLine(pathPoint.pos, pathPoint.pos - AgvInterface.main.transform.forward.AsVector2(), Color.yellow);
//                NavigationDebug.DrawLine(pathPoint.pos, pathPoint.pos + pathPoint.dir, Color.blue);
//                NavigationDebug.DrawLine(AgvInterface.main.transform.position.AsVector2(), pathPoint.pos, Color.red);
//
                for (int i = 0; i < path.positions.Count-1; i++) {
                    NavigationDebug.DrawLine(path.positions[i], path.positions[i+1], Color.gray);
                }
//            }
//#endif
            yield return null;
        }
        if(Vector2.SignedAngle(path.targetDirection, trailerDirection) > 0) {
            float startSteeringAngle = Vector2.SignedAngle(trailerDirection, NavigationAgent.main.state.forward);
            if(startSteeringAngle > 0) {
                while (Vector2.SignedAngle(path.targetDirection, trailerDirection) > 2) {
                    float currentSteeringAngle = Vector2.SignedAngle(trailerDirection, NavigationAgent.main.state.forward);
                    float steeringError = currentSteeringAngle - 90;
                    float angularSpeed = Mathf.Clamp(steeringError * 0.03f, -0.1f, 0.1f);
                    float linearSpeed = 0.1f - Mathf.Abs(Mathf.Clamp(steeringError * 0.03f, -0.1f, 0.1f));

                    float trailerAngleToTarget = Vector2.SignedAngle(path.targetDirection, trailerDirection);
                    //Debug.Log("trailer target to angle " + trailerAngleToTarget + " speed " + Mathf.Clamp01(Mathf.Abs(trailerAngleToTarget) / 10));
                    linearSpeed *= Mathf.Clamp01(Mathf.Abs(trailerAngleToTarget) / 10);
                    AgvInterface.main.differentialDrive.SetTargetVelocity(-linearSpeed * debugSpeedFactor, -angularSpeed * debugSpeedFactor);
                    yield return null;
                }
            } else {
                while (Vector2.SignedAngle(path.targetDirection, trailerDirection) > 2) {
                    float currentSteeringAngle = Vector2.SignedAngle(trailerDirection, NavigationAgent.main.state.forward);
                    float steeringError = currentSteeringAngle + 90;
                    float angularSpeed = Mathf.Clamp(steeringError * 0.03f, -0.1f, 0.1f);
                    float linearSpeed = 0.1f - Mathf.Abs(Mathf.Clamp(steeringError * 0.03f, -0.1f, 0.1f));

                    float trailerAngleToTarget = Vector2.SignedAngle(path.targetDirection, trailerDirection);
                    //Debug.Log("trailer target to angle " + trailerAngleToTarget + " speed " + Mathf.Clamp01(Mathf.Abs(trailerAngleToTarget) / 10));
                    linearSpeed *= Mathf.Clamp01(Mathf.Abs(trailerAngleToTarget) / 10);
                    AgvInterface.main.differentialDrive.SetTargetVelocity(linearSpeed * debugSpeedFactor, -angularSpeed * debugSpeedFactor);
                    yield return null;
                }
            }


           
        } else {
            float startSteeringAngle = Vector2.SignedAngle(trailerDirection, NavigationAgent.main.state.forward);
            if (startSteeringAngle > 0) {
                while (Vector2.SignedAngle(path.targetDirection, trailerDirection) < -2) {
                    float currentSteeringAngle = Vector2.SignedAngle(trailerDirection, NavigationAgent.main.state.forward);
                    float steeringError = currentSteeringAngle - 90;
                    float angularSpeed = Mathf.Clamp(steeringError * 0.03f, -0.1f, 0.1f);
                    float linearSpeed = 0.1f - Mathf.Abs(Mathf.Clamp(steeringError * 0.03f, -0.1f, 0.1f));
                    float trailerAngleToTarget = Vector2.SignedAngle(path.targetDirection, trailerDirection);
                    //Debug.Log("trailer target to angle " + trailerAngleToTarget + " speed " + Mathf.Clamp01(Mathf.Abs(trailerAngleToTarget) / 10));
                    linearSpeed *= Mathf.Clamp01(Mathf.Abs(trailerAngleToTarget) / 10);
                    AgvInterface.main.differentialDrive.SetTargetVelocity(linearSpeed * debugSpeedFactor, -angularSpeed * debugSpeedFactor);
                    yield return null;
                }
            } else {
                while (Vector2.SignedAngle(path.targetDirection, trailerDirection) < -2) {
                    float currentSteeringAngle = Vector2.SignedAngle(trailerDirection, NavigationAgent.main.state.forward);
                    float steeringError = currentSteeringAngle + 90;
                    float angularSpeed = Mathf.Clamp(steeringError * 0.03f, -0.1f, 0.1f);
                    float linearSpeed = 0.1f - Mathf.Abs(Mathf.Clamp(steeringError * 0.03f, -0.1f, 0.1f));
                    float trailerAngleToTarget = Vector2.SignedAngle(path.targetDirection, trailerDirection);
                    //Debug.Log("trailer target to angle " + trailerAngleToTarget + " speed " + Mathf.Clamp01(Mathf.Abs(trailerAngleToTarget) / 10));
                    linearSpeed *= Mathf.Clamp01(Mathf.Abs(trailerAngleToTarget) / 10);
                    AgvInterface.main.differentialDrive.SetTargetVelocity(-linearSpeed * debugSpeedFactor, -angularSpeed * debugSpeedFactor);
                    yield return null;
                }
            }
            
        }


        AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);

    }
    private Vector2 GetPointBicubic(float t, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3) {
        float cx = 3 * (p1.x - p0.x);
        float cy = 3 * (p1.y - p0.y);
        float bx = 3 * (p2.x - p1.x) - cx;
        float by = 3 * (p2.y - p1.y) - cy;
        float ax = p3.x - p0.x - cx - bx;
        float ay = p3.y - p0.y - cy - by;
        float Cube = t * t * t;
        float Square = t * t;

        float resX = (ax * Cube) + (bx * Square) + (cx * t) + p0.x;
        float resY = (ay * Cube) + (by * Square) + (cy * t) + p0.y;

        return new Vector2(resX, resY);
    }

#endif



    #region commands

    [CommandCathegory("TrailerHook")]
    [CommandName("Dock Trailer")]
    public class DockTrailerCommand : MissionCommand {

        [SerializeParameter(0)]
        public string markerGuid;

        public DockTrailerCommand() { }
        public DockTrailerCommand(string markerGuid) {
            this.markerGuid = markerGuid;
        }

#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {

            MapMarker marker = null;
            bool found = false;
            while (!found) {
                using (UnityWebRequest webRequest = UnityWebRequest.Get("http://" + AgvServer.main.fleetIp + "/GetMarker?markerGuid=" + markerGuid)) {
                    yield return webRequest.SendWebRequest();
                    switch (webRequest.result) {
                        case UnityWebRequest.Result.ConnectionError:
                        case UnityWebRequest.Result.DataProcessingError:
                        case UnityWebRequest.Result.ProtocolError:
                            yield return context.WaitForErrorResolve("Connectionerror to Server(" + AgvServer.main.fleetIp + ")! " + webRequest.error);
                            break;
                        case UnityWebRequest.Result.Success:
                            try {
                                marker = JsonUtility.FromJson<HttpResponse<MapMarker>>(webRequest.downloadHandler.text).result;
                                if (marker.guid == markerGuid) {
                                    found = true;
                                } else {
                                    Debug.LogError("Didnt find position with guid " + markerGuid);
                                }

                            } catch (Exception e) {
                                Debug.LogException(e);
                            }
                            break;
                    }
                }
            }
            Debug.Log("TODO check if mapid matches current map");

            yield return TrailerHookModule.main.DockTrailer(marker, context);
        }
#endif

        protected override void SerializeContent(JsonTextWriter writer) {

        }


        protected override void DeserializeContent(JsonReader reader) {


        }
#if UI
        public TMP_Dropdown markerDropdown;

        public override void Compile() {
            base.Compile();
            try {
                if (markerDropdown.value > 0) {
                    var rackMarkers = MissionEditor.main.mapMarkers.Where(val => val.markerType == MapMarkerType.Trailer).ToList();
                    markerGuid = rackMarkers[markerDropdown.value - 1].guid;
                } else {
                    markerGuid = "";
                }
            } catch (Exception e) {
                Debug.LogException(e);
            }

        }

        public override void Decompile() {
            base.Decompile();
            try {
                var rackMarkers = MissionEditor.main.mapMarkers.Where(val => val.markerType == MapMarkerType.Trailer).ToList();
                List<string> rackMarkersNames = rackMarkers.Select(val => val.name).Prepend("None").ToList();
                markerDropdown = uiBlock.AddDrowdownField(null, rackMarkersNames.ToArray(), rackMarkers.FindIndex(val => val.guid == markerGuid) + 1);
            } catch (Exception e) {
                Debug.LogException(e);
            }
        }


     

#endif
    }



    [CommandCathegory("TrailerHook")]
    [CommandName("Undock Trailer")]
    public class UndockTrailerCommand : MissionCommand {

        public UndockTrailerCommand() { }


#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {
            yield return TrailerHookModule.main.UndockTrailer(context);
        }
#endif

        protected override void SerializeContent(JsonTextWriter writer) {

        }


        protected override void DeserializeContent(JsonReader reader) {


        }
#if UI
        public TMP_Dropdown markerDropdown;

        public override void Compile() {
            base.Compile();

        }

        public override void Decompile() {
            base.Decompile();
        }

#endif
    }


    [CommandCathegory("TrailerHook")]
    [CommandName("Park Trailer")]
    public class ParkTrailerCommand : MissionCommand {
        [SerializeParameter(0)]
        public string positionGuid;
        public ParkTrailerCommand() { }


#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {

            MapPosition position = null;
            bool found = false;
            while (!found) {
                using (UnityWebRequest webRequest = UnityWebRequest.Get("http://" + AgvServer.main.fleetIp + "/GetPosition?positionGuid=" + positionGuid)) {
                    yield return webRequest.SendWebRequest();
                    switch (webRequest.result) {
                        case UnityWebRequest.Result.ConnectionError:
                        case UnityWebRequest.Result.DataProcessingError:
                        case UnityWebRequest.Result.ProtocolError:

                            yield return context.WaitForErrorResolve("Connectionerror to Server(" + AgvServer.main.fleetIp + ")! " + webRequest.error);

                            break;
                        case UnityWebRequest.Result.Success:
                            try {
                                position = JsonUtility.FromJson<HttpResponse<MapPosition>>(webRequest.downloadHandler.text).result;
                                if (position.guid == positionGuid) {
                                    found = true;
                                    break;
                                } else {
                                    Debug.LogError("Didnt find position with guid " + positionGuid);
                                }

                            } catch (Exception e) {
                                Debug.LogException(e);
                            }
                            break;
                    }
                }
                if (!found) {
                    yield return context.WaitForErrorResolve("Could not retrieve position with guid " + positionGuid + " from server!");
                }
            }

            Debug.Log("TODO check if mapid matches current map");


            yield return TrailerHookModule.main.ParkTrailer(position, context);
        }
#endif

        protected override void SerializeContent(JsonTextWriter writer) {

        }


        protected override void DeserializeContent(JsonReader reader) {


        }
#if UI
        public TMP_Dropdown markerDropdown;

        public override void Compile() {
            base.Compile();
            try {
                positionGuid = MissionEditor.main.mapPositionsAlphabetic[markerDropdown.value].guid;
            } catch (Exception e) {
                Debug.LogException(e);
            }

        }

        public override void Decompile() {
            base.Decompile();
            try {
                markerDropdown = uiBlock.AddDrowdownField(null, MissionEditor.main.mapPositionsAlphabetic.Select(val => val.name).ToArray(), MissionEditor.main.mapPositionsAlphabetic.FindIndex(val => val.guid == positionGuid));
            } catch (Exception e) {
                Debug.LogException(e);
            }
        }

#endif
    }



    [CommandCathegory("TrailerHook")]
    [CommandName("Set Trailer Params")]
    public class SetTrailerParamsCommand : MissionCommand {
        [SerializeParameter(0)]
        [BlockParameter("axisLength", BlockParameterType.Float)]
        public float axisLength;
        [SerializeParameter(1)]
        [BlockParameter("Footprint width", BlockParameterType.Float)]
        public float footprintWidth; 
        [SerializeParameter(2)]
        [BlockParameter("Footprint length", BlockParameterType.Float)]
        public float footprintLength;
        public SetTrailerParamsCommand() { }


#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {
            TrailerHookModule.main.trailerAxisLength = axisLength;
            TrailerHookModule.main.trailerFootprintWidth = footprintWidth;
            TrailerHookModule.main.trailerFootprintLength = footprintLength;
            yield return null;
        }
#endif

        protected override void SerializeContent(JsonTextWriter writer) {

        }


        protected override void DeserializeContent(JsonReader reader) {


        }
#if UI
        public TMP_Dropdown markerDropdown;

        public override void Compile() {
            base.Compile();

        }

        public override void Decompile() {
            base.Decompile();
        }

#endif
    }
    #endregion
}
