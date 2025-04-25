
using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using UnityEngine.UIElements;

[Serializable]
public class AgvModuleRealtimeInfo : ModuleRealtimeInfo {
    [ModuleRealtimeLevel(ModuleRealtimeInfoLevel.Always)]
    public Vector2 position;
    [ModuleRealtimeLevel(ModuleRealtimeInfoLevel.Always)]
    public float rotation;
    [ModuleRealtimeLevel(ModuleRealtimeInfoLevel.Always)]
    public string mapId;
    [ModuleRealtimeLevel(ModuleRealtimeInfoLevel.Always)]
    public Rect footprintRect;
    [ModuleRealtimeLevel(ModuleRealtimeInfoLevel.Always)]
    public AgvState state;
    [ModuleRealtimeLevel(ModuleRealtimeInfoLevel.Always)]
    public NavigationStatus navStatus;
    [ModuleRealtimeLevel(ModuleRealtimeInfoLevel.Full)]
    public MappingStatus mappingStatus;
    [ModuleRealtimeLevel(ModuleRealtimeInfoLevel.Always)]
    public bool emergencyStop;
    [ModuleRealtimeLevel(ModuleRealtimeInfoLevel.Always)]
    public int batteryPercentage;
    [ModuleRealtimeLevel(ModuleRealtimeInfoLevel.Always)]
    public bool charging;
    [ModuleRealtimeLevel(ModuleRealtimeInfoLevel.View)]
    public List<Vector2> laserPointsDownsampled;
    [ModuleRealtimeLevel(ModuleRealtimeInfoLevel.View)]
    public List<Vector2> navigationPath;

    public List<float> armJoints;
    public Vector3 armPos;
    public Vector3 armRot;

}


public class AgvRealtimeControll : ModuleRealtimeControll {
    public Vector2 velocity;
    public bool safety;
}


[ModuleName("Agv", "#25EC7D")]
public abstract class AgvModule : Module<AgvModuleRealtimeInfo, AgvRealtimeControll> {

    
#if ROBOT
    public static AgvModule main;
    public SafetyState safetyState;

    private void Awake() {
        base.Awake();
        main = this;
    }

    protected void Update()
    {
        lock (manualMoveStopwatch)
        {
            if (manualMove && manualMoveStopwatch.ElapsedMilliseconds > 300) {
                manualMove = false;
                StopManualMove();
            }
        }
    }
    public abstract MapMarker dockedMarker { get; }
    public abstract IEnumerator MoveOnPath(List<Vector2> pathPoints, bool backwards, float? finalRotation = null, Mission context = null);

    public abstract IEnumerator RelativeMove(float relative, Mission context = null);
    public abstract IEnumerator MoveTo(Vector2 position, float rotation, Mission context = null);
    public abstract IEnumerator Docking(MapMarker marker, Mission context = null);
    public abstract IEnumerator Undocking(Mission context = null);
    public abstract IEnumerator SetFootprint(Rect footprint, Mission context = null);
    public abstract IEnumerator SetSpeed(float speed, Mission context = null);
    public abstract IEnumerator ChangeMap(Map map, Mission context = null);
    public IEnumerator AreaFree(MapArea area, CoroutineReturnValue<bool> returnVal,  Mission context = null) {
        returnVal.value = true;

        var points = AgvInterface.main.sensorFront.worldPoints.Concat(AgvInterface.main.sensorBack.worldPoints).ToArray();
        for (int i = 0; i < points.Length; i++) {
            if (area.ContainsPoint(points[i])){
                returnVal.value = false;
                break;
            }
        }
        yield return null;
    }

    public virtual IEnumerator TryDetectMarker(MapMarker marker, CoroutineReturnValue<bool> returnVal, Mission context = null) {
        yield return context.WaitForErrorResolve("Not Implemented");
    }


    public abstract void SetSeedPosition(Vector2 pos, float rot);

    System.Diagnostics.Stopwatch manualMoveStopwatch = new System.Diagnostics.Stopwatch();
    bool manualMove = false;
    public void ManualMove(ManualMoveCommand cmd)
    {
        lock (manualMoveStopwatch)
        {
            if((DateTime.Now - new DateTime(cmd.datetime) ).TotalMilliseconds < 300) {//+ TimeSpan.FromSeconds(3)
                manualMoveStopwatch.Restart();
                manualMove = true;
                OnManualMove(cmd);
            }
        }
    }

    public abstract void OnManualMove(ManualMoveCommand cmd);
    public abstract void StopManualMove();
#endif

    #region commands 


    [CommandCathegory("Agv")][CommandName("Relative Movement")]
    public class RelativeMoveCommand : MissionCommand {
        [BlockParameter("meters", BlockParameterType.Float)]
        [SerializeParameter(0)]
        public float relative;
        public RelativeMoveCommand() { }
        public RelativeMoveCommand(float relative) {
            this.relative = relative;
        }

#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {
            yield return AgvModule.main.RelativeMove(relative, context);
        }
#endif

        protected override void SerializeContent(JsonTextWriter writer) {
            
        }


        protected override void DeserializeContent(JsonReader reader) {

        }
#if UI

        public override void Compile() {
            base.Compile();
        }

        public override void Decompile() {
            base.Decompile();
        }
#endif
    }


    [System.Serializable]
    [CommandCathegory("Agv")]
    [CommandName("Move To Custom")]
    public class MoveToCustomCommand : MissionCommand {
        [BlockParameter("x", BlockParameterType.Float)]
    [SerializeParameter(0)]
        public float translationX;
        [BlockParameter("y", BlockParameterType.Float)]
    [SerializeParameter(1)]
        public float translationY;
        [BlockParameter("rotation", BlockParameterType.Float)]
    [SerializeParameter(2)]
        public float rotation;
        public MoveToCustomCommand() { }
        public MoveToCustomCommand(Vector2 translation, float rotation) {
            this.translationX = translation.x;
            this.translationY = translation.y;
            this.rotation = rotation;
        }

#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {
            Debug.Log("Marker = " + StartTruOS.main.parametersTruOS.isDocked + " " + ((StartTruOS.main.parametersTruOS.dockedMarker != null) ? StartTruOS.main.parametersTruOS.dockedMarker.markerType : ""));
            if (StartTruOS.main.parametersTruOS.isDocked && StartTruOS.main.parametersTruOS.dockedMarker.markerType != MapMarkerType.Rack) {
                yield return new UndockCommand().Execute(context);
            }

            while (LocalizationModule.main.localizationState != LocalizationModule.LocalizationState.Localized) {
                yield return context.WaitForErrorResolve("Not localized!");
            }
            //float velMultiplierBackup = Navigation.NavigationAgent.main.settings.velocityMultiplyer;
            var navHandle = Navigation.NavigationAgent.main.GoTo(new Vector2(translationX, translationY), (Vector2)(Quaternion.Euler(0, 0, rotation) * new Vector3(0, 1, 0)), true, true, context);

            while (!navHandle.done) {
                yield return new WaitForEndOfFrame();
            }
            //Navigation.NavigationAgent.main.SetMaxVelocityMultiplyer(velMultiplierBackup);
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();

        }
#endif

        protected override void SerializeContent(JsonTextWriter writer) {
        }


        protected override void DeserializeContent(JsonReader reader) {
        }

#if UI
        public override void Decompile() {
            base.Decompile();
            uiBlock.blockName.text = "Move to";
        }
#endif

    }

    [System.Serializable]
    [CommandCathegory("Agv")]
    [CommandName("Move To Position")]
    public class MoveToPositionCommand : MissionCommand {
       
        [SerializeParameter(0)]
        public string positionGuid;
        public MoveToPositionCommand() { }

#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {

        MapPosition position = null;
        bool found = false;
        while (!found) {
                //using (UnityWebRequest webRequest = UnityWebRequest.Get("http://" + AgvServer.main.fleetIp + "/GetPosition?positionGuid=" + positionGuid)) {
                //    yield return webRequest.SendWebRequest();
                //    switch (webRequest.result) {
                //        case UnityWebRequest.Result.ConnectionError:
                //        case UnityWebRequest.Result.DataProcessingError:
                //        case UnityWebRequest.Result.ProtocolError:
                //            
                //            yield return context.WaitForErrorResolve("Connectionerror to Server(" + AgvServer.main.fleetIp + ")! " + webRequest.error);
                //
                //            break;
                //        case UnityWebRequest.Result.Success:
                //            try {
                //                position = JsonUtility.FromJson<HttpResponse<MapPosition>>(webRequest.downloadHandler.text).result;
                //                if(position.guid == positionGuid) {
                //                    found = true;
                //                    break;
                //                } else {
                //                    Debug.LogError("Didnt find position with guid " + positionGuid);
                //                }
                //
                //            } catch (Exception e) {
                //                Debug.LogException(e);
                //            }
                //            break;
                //    }
                //}
                position  = MapManager.main.GetPosition(positionGuid);
                found = position != null;
            if (!found) {
                yield return context.WaitForErrorResolve("Could not retrieve position with guid " + positionGuid + " from server!");
            }
        }

        Debug.Log("TODO check if mapid matches current map");


        yield return new MoveToCustomCommand(new Vector2(position.x, position.y), position.r).Execute(context);
       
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


    [System.Serializable]
    [CommandCathegory("Agv")]
    [CommandName("Move On Path")]
    public class MoveOnPathCommand : MissionCommand {

        [SerializeParameter(0)]
        public string startPositionGuid;

        [SerializeParameter(1)]
        public string endPositionGuid;


        public MoveOnPathCommand() { }

#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {

            List<MapPathPoint> path = null;
            bool found = false;
            while (!found) {
                using (UnityWebRequest webRequest = UnityWebRequest.Get("http://" + AgvServer.main.fleetIp + "/GetPath?x=" + AgvModule.main.realtimeInfo.position.x + "&y=" + AgvModule.main.realtimeInfo.position.y + "&r=" + AgvModule.main.realtimeInfo.rotation + "&startPositionGuid=" + startPositionGuid + "&endPositionGuid=" + endPositionGuid)) {
                    yield return webRequest.SendWebRequest();
                    switch (webRequest.result) {
                        case UnityWebRequest.Result.ConnectionError:
                        case UnityWebRequest.Result.DataProcessingError:
                        case UnityWebRequest.Result.ProtocolError:

                            yield return context.WaitForErrorResolve("Connectionerror to Server(" + AgvServer.main.fleetIp + ")! " + webRequest.error);

                            break;
                        case UnityWebRequest.Result.Success:
                            try {
                                path = JsonUtility.FromJson<HttpResponse<List<MapPathPoint>>>(webRequest.downloadHandler.text).result;
                                if (path.Count > 0) {
                                    found = true;
                                    break;
                                } else {
                                    Debug.LogError("Didnt find a valid path");
                                }

                            } catch (Exception e) {
                                Debug.LogException(e);
                            }
                            break;
                    }
                }
                if (!found) {
                    yield return context.WaitForErrorResolve("Could not retrieve position with guid " + startPositionGuid + " from server!");
                }
            }
            if ((AgvModule.main.realtimeInfo.position - new Vector2(path[0].x, path[0].y)).magnitude > 0.1f || Vector2.Angle((Vector2)(Quaternion.Euler(0, 0, path[0].r) * new Vector3(0, 1, 0)), (Vector2)(Quaternion.Euler(0, 0, AgvModule.main.realtimeInfo.rotation) * new Vector3(0, 1, 0))) > 15) {
                yield return new MoveToCustomCommand(new Vector2(path[0].x, path[0].y), path[0].r).Execute(context);
            }


            bool endReached = false;
            int currentIndex = 0;
            while (!endReached) {
                List<MapPathPoint> currentSubgoals = new List<MapPathPoint>();
                if (currentIndex >= path.Count) {
                    break;
                }
                currentSubgoals.Add(path[currentIndex]);
                bool currentFwd = true;
                if (currentIndex + 1 <= path.Count) {
                    currentFwd = path[currentIndex + 1].forward;

                } else {
                    endReached = true;
                    break;
                }
                while (true) {
                    currentIndex++;
                    if (currentIndex >= path.Count) {
                        break;
                    }
                    var currentSubgoal = path[currentIndex];
                    if (currentFwd != currentSubgoal.forward) {
                        currentIndex--;
                        break;
                    }

                    currentSubgoals.Add(currentSubgoal);
                }

                List<Vector2> currentSegment = new List<Vector2>();
                currentSegment.Add(new Vector2(currentSubgoals[0].x, currentSubgoals[0].y));
                for (int i = 0; i < currentSubgoals.Count - 1; i++) {
                    var p0 = currentSubgoals[i];
                    var p1 = currentSubgoals[i + 1];
                    var position0 = new Vector2(p0.x, p0.y);
                    var position1 = new Vector2(p1.x, p1.y);
                    Vector2 n0 = (Vector2)(Quaternion.Euler(0, 0, currentSubgoals[i].r) * new Vector3(0, 1, 0));
                    Vector2 n1 = (Vector2)(Quaternion.Euler(0, 0, currentSubgoals[i + 1].r) * new Vector3(0, 1, 0));

                    float length = (position0 - position1).magnitude;
                    int segments = Mathf.CeilToInt(length / 0.1f) + 1;
                    for (int j = 1; j <= segments; j++) {

                        Vector2 pi = GetPointBicubic((j / (float)segments), position0, position0 + n0 * length * 0.5f * (currentFwd ? 1 : -1), position1 - n1 * length * 0.5f * (currentFwd ? 1 : -1), position1);
                        currentSegment.Add(pi);
                    }
                }
                yield return AgvModule.main.MoveOnPath(currentSegment, !currentFwd, currentSubgoals[currentSubgoals.Count - 1].r, context);
            }
            
            Debug.Log("TODO check if mapid matches current map");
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

        protected override void SerializeContent(JsonTextWriter writer) {
        }
        protected override void DeserializeContent(JsonReader reader) {


        }


#if UI
        public TMP_Dropdown startPostionDropdown;
        public TMP_Dropdown endPostionDropdown;

        public override void Compile() {
            base.Compile();
            try {
                startPositionGuid = startPostionDropdown.value > 0 ? MissionEditor.main.mapPositionsAlphabetic[startPostionDropdown.value -1].guid : "";
                endPositionGuid = MissionEditor.main.mapPositionsAlphabetic[endPostionDropdown.value].guid;
            } catch (Exception e) {
                Debug.LogException(e);
            }
        }

        public override void Decompile() {
            base.Decompile();
            try {
                startPostionDropdown = uiBlock.AddDrowdownField(null, MissionEditor.main.mapPositionsAlphabetic.Select(val => val.name).Prepend("Closest").ToArray(), MissionEditor.main.mapPositionsAlphabetic.FindIndex(val => val.guid == startPositionGuid) +1);
                endPostionDropdown = uiBlock.AddDrowdownField(null, MissionEditor.main.mapPositionsAlphabetic.Select(val => val.name).ToArray(), MissionEditor.main.mapPositionsAlphabetic.FindIndex(val => val.guid == endPositionGuid));
            } catch (Exception e) {
                Debug.LogException(e);
            }
        }

#endif
    }


    [System.Serializable]
    [CommandCathegory("Agv")]
    [CommandName("Move On Path Relative")]
    public class MoveOnPathRelativeCommand : MissionCommand {

        [SerializeParameter(0)]
        public string startPositionGuid;

        [SerializeParameter(1)]
        public string endPositionGuid;

        [SerializeParameter(2)]
        public string transformPositionGuid;

        public MoveOnPathRelativeCommand() { }

#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {


            if (!string.IsNullOrEmpty(startPositionGuid)) {
                List<MapPathPoint> path = null;
                bool found = false;
                while (!found) {
                    using (UnityWebRequest webRequest = UnityWebRequest.Get("http://" + AgvServer.main.fleetIp + "/GetPath?x=" + AgvModule.main.realtimeInfo.position.x + "&y=" + AgvModule.main.realtimeInfo.position.y + "&r=" + AgvModule.main.realtimeInfo.rotation + "&startPositionGuid=" + startPositionGuid + "&endPositionGuid=" + endPositionGuid)) {
                        yield return webRequest.SendWebRequest();
                        switch (webRequest.result) {
                            case UnityWebRequest.Result.ConnectionError:
                            case UnityWebRequest.Result.DataProcessingError:
                            case UnityWebRequest.Result.ProtocolError:

                                yield return context.WaitForErrorResolve("Connectionerror to Server(" + AgvServer.main.fleetIp + ")! " + webRequest.error);

                                break;
                            case UnityWebRequest.Result.Success:
                                try {
                                    path = JsonUtility.FromJson<HttpResponse<List<MapPathPoint>>>(webRequest.downloadHandler.text).result;
                                    if (path.Count > 0) {
                                        found = true;
                                        break;
                                    } else {
                                        Debug.LogError("Didnt find a valid path");
                                    }

                                } catch (Exception e) {
                                    Debug.LogException(e);
                                }
                                break;
                        }
                    }
                    if (!found) {
                        yield return context.WaitForErrorResolve("Could not retrieve position with guid " + startPositionGuid + " from server!");
                    }
                }


                MapPosition startPosition = null;
                found = false;
                while (!found) {
                    using (UnityWebRequest webRequest = UnityWebRequest.Get("http://" + AgvServer.main.fleetIp + "/GetPosition?positionGuid=" + startPositionGuid)) {
                        yield return webRequest.SendWebRequest();
                        switch (webRequest.result) {
                            case UnityWebRequest.Result.ConnectionError:
                            case UnityWebRequest.Result.DataProcessingError:
                            case UnityWebRequest.Result.ProtocolError:

                                yield return context.WaitForErrorResolve("Connectionerror to Server(" + AgvServer.main.fleetIp + ")! " + webRequest.error);

                                break;
                            case UnityWebRequest.Result.Success:
                                try {
                                    startPosition = JsonUtility.FromJson<HttpResponse<MapPosition>>(webRequest.downloadHandler.text).result;
                                    if (startPosition.guid == startPositionGuid) {
                                        found = true;
                                        break;
                                    } else {
                                        Debug.LogError("Didnt find position with guid " + startPositionGuid);
                                    }

                                } catch (Exception e) {
                                    Debug.LogException(e);
                                }
                                break;
                        }
                    }
                    if (!found) {
                        yield return context.WaitForErrorResolve("Could not retrieve position with guid " + startPositionGuid + " from server!");
                    }
                }
                MapPosition transformPosition = null;
                found = false;
                while (!found) {
                    using (UnityWebRequest webRequest = UnityWebRequest.Get("http://" + AgvServer.main.fleetIp + "/GetPosition?positionGuid=" + transformPositionGuid)) {
                        yield return webRequest.SendWebRequest();
                        switch (webRequest.result) {
                            case UnityWebRequest.Result.ConnectionError:
                            case UnityWebRequest.Result.DataProcessingError:
                            case UnityWebRequest.Result.ProtocolError:

                                yield return context.WaitForErrorResolve("Connectionerror to Server(" + AgvServer.main.fleetIp + ")! " + webRequest.error);

                                break;
                            case UnityWebRequest.Result.Success:
                                try {
                                    transformPosition = JsonUtility.FromJson<HttpResponse<MapPosition>>(webRequest.downloadHandler.text).result;
                                    if (transformPosition.guid == transformPositionGuid) {
                                        found = true;
                                        break;
                                    } else {
                                        Debug.LogError("Didnt find position with guid " + transformPositionGuid);
                                    }

                                } catch (Exception e) {
                                    Debug.LogException(e);
                                }
                                break;
                        }
                    }
                    if (!found) {
                        yield return context.WaitForErrorResolve("Could not retrieve position with guid " + transformPositionGuid + " from server!");
                    }
                }

                Matrix4x4 startMatrix = Matrix4x4.TRS(new Vector3(startPosition.x, startPosition.y, 0), Quaternion.Euler(0, 0, startPosition.r), Vector3.one).inverse;
                Matrix4x4 transformMatrix = Matrix4x4.TRS(new Vector3(transformPosition.x, transformPosition.y, 0), Quaternion.Euler(0, 0, transformPosition.r), Vector3.one);
                for (int i = 0; i < path.Count; i++) {
                    var pathPoint = path[i];
                    Vector3 p = transformMatrix.MultiplyPoint(startMatrix.MultiplyPoint(new Vector3(pathPoint.x, pathPoint.y, 0)));
                    pathPoint.r = pathPoint.r - startPosition.r + transformPosition.r;
                    pathPoint.x = p.x;
                    pathPoint.y = p.y;
                }

               //while (true) {
               //    for (int i = 0; i < path.Count - 1; i++) {
               //        Debug.DrawLine(new Vector3(path[i].x, 0, path[i].y), new Vector3(path[i + 1].x, 0, path[i + 1].y));
               //    }
               //    yield return null;
               //}



                if ((AgvModule.main.realtimeInfo.position - new Vector2(path[0].x, path[0].y)).magnitude > 0.1f || Vector2.Angle((Vector2)(Quaternion.Euler(0, 0, path[0].r) * new Vector3(0, 1, 0)), (Vector2)(Quaternion.Euler(0, 0, AgvModule.main.realtimeInfo.rotation) * new Vector3(0, 1, 0))) > 15) {
                    yield return new MoveToCustomCommand(new Vector2(path[0].x, path[0].y), path[0].r).Execute(context);
                }


                bool endReached = false;
                int currentIndex = 0;
                while (!endReached) {
                    List<MapPathPoint> currentSubgoals = new List<MapPathPoint>();
                    if (currentIndex >= path.Count) {
                        break;
                    }
                    currentSubgoals.Add(path[currentIndex]);
                    bool currentFwd = true;
                    if (currentIndex + 1 <= path.Count) {
                        currentFwd = path[currentIndex + 1].forward;

                    } else {
                        endReached = true;
                        break;
                    }
                    while (true) {
                        currentIndex++;
                        if (currentIndex >= path.Count) {
                            break;
                        }
                        var currentSubgoal = path[currentIndex];
                        if (currentFwd != currentSubgoal.forward) {
                            currentIndex--;
                            break;
                        }

                        currentSubgoals.Add(currentSubgoal);
                    }

                    List<Vector2> currentSegment = new List<Vector2>();
                    currentSegment.Add(new Vector2(currentSubgoals[0].x, currentSubgoals[0].y));
                    for (int i = 0; i < currentSubgoals.Count - 1; i++) {
                        var p0 = currentSubgoals[i];
                        var p1 = currentSubgoals[i + 1];
                        var position0 = new Vector2(p0.x, p0.y);
                        var position1 = new Vector2(p1.x, p1.y);
                        Vector2 n0 = (Vector2)(Quaternion.Euler(0, 0, currentSubgoals[i].r) * new Vector3(0, 1, 0));
                        Vector2 n1 = (Vector2)(Quaternion.Euler(0, 0, currentSubgoals[i + 1].r) * new Vector3(0, 1, 0));

                        float length = (position0 - position1).magnitude;
                        int segments = Mathf.CeilToInt(length / 0.1f) + 1;
                        for (int j = 1; j <= segments; j++) {

                            Vector2 pi = GetPointBicubic((j / (float)segments), position0, position0 + n0 * length * 0.5f * (currentFwd ? 1 : -1), position1 - n1 * length * 0.5f * (currentFwd ? 1 : -1), position1);
                            currentSegment.Add(pi);
                        }
                    }
                    yield return AgvModule.main.MoveOnPath(currentSegment, !currentFwd, currentSubgoals[currentSubgoals.Count - 1].r, context);
                }
            }
            Debug.Log("TODO check if mapid matches current map");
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

        protected override void SerializeContent(JsonTextWriter writer) {
        }
        protected override void DeserializeContent(JsonReader reader) {


        }


#if UI
        public TMP_Dropdown startPostionDropdown;
        public TMP_Dropdown endPostionDropdown;
        public TMP_Dropdown transformPostionDropdown;

        public override void Compile() {
            base.Compile();
            try {
                startPositionGuid = startPostionDropdown.value > 0 ? MissionEditor.main.mapPositionsAlphabetic[startPostionDropdown.value -1].guid : "";
                endPositionGuid = MissionEditor.main.mapPositionsAlphabetic[endPostionDropdown.value].guid;
                transformPositionGuid = MissionEditor.main.mapPositionsAlphabetic[transformPostionDropdown.value].guid;
            } catch (Exception e) {
                Debug.LogException(e);
            }
        }

        public override void Decompile() {
            base.Decompile();
            try {
                startPostionDropdown = uiBlock.AddDrowdownField(null, MissionEditor.main.mapPositionsAlphabetic.Select(val => val.name).Prepend("Closest").ToArray(), MissionEditor.main.mapPositionsAlphabetic.FindIndex(val => val.guid == startPositionGuid) +1);
                endPostionDropdown = uiBlock.AddDrowdownField(null, MissionEditor.main.mapPositionsAlphabetic.Select(val => val.name).ToArray(), MissionEditor.main.mapPositionsAlphabetic.FindIndex(val => val.guid == endPositionGuid));
                transformPostionDropdown = uiBlock.AddDrowdownField(null, MissionEditor.main.mapPositionsAlphabetic.Select(val => val.name).ToArray(), MissionEditor.main.mapPositionsAlphabetic.FindIndex(val => val.guid == transformPositionGuid));
            } catch (Exception e) {
                Debug.LogException(e);
            }
        }

#endif
    }


    [System.Serializable]
    [CommandCathegory("Agv")]
    [CommandName("Change Map", "#44805F")]
    public class ChangeMapCommand : MissionCommand {
    [SerializeParameter(0)]
        public string mapId;
        public ChangeMapCommand() { }
#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {

        while (true) {
            bool foundMap = false;
                //using (UnityWebRequest webRequest = UnityWebRequest.Get("http://" + AgvServer.main.fleetIp + "/GetMapFullInfo?id=" + mapId)) {
                //    yield return webRequest.SendWebRequest();
                //    switch (webRequest.result) {
                //        case UnityWebRequest.Result.ConnectionError:
                //        case UnityWebRequest.Result.DataProcessingError:
                //        case UnityWebRequest.Result.ProtocolError:
                //            yield return context.WaitForErrorResolve("Connectionerror to Server(" + AgvServer.main.fleetIp + ")! " + webRequest.error);
                //
                //            Debug.LogError("Could not reach fleet server at " + AgvServer.main.fleetIp);
                //            break;
                //        case UnityWebRequest.Result.Success:
                //            Map map = null;
                //            try {
                //
                //                map = JsonUtility.FromJson<HttpResponse<Map>>(webRequest.downloadHandler.text).result;
                //
                //                foundMap = true;
                //
                //                Debug.Log(map.info.id);
                //             
                //
                //            } catch (Exception e) {
                //                Debug.LogException(e);
                //            }
                //
                //            if(map != null) {
                //                if (map.info.id == mapId) {
                //                    yield return StartTruOS.main.LoadMap(map);
                //                    Debug.Log("Changed map to " + map.info.name);
                //                    break;
                //                } else {
                //                    Debug.LogError("Didnt find map with id " + mapId);
                //                }
                //            }
                //            break;
                //    }
                //}
                var map = MapManager.main.GetMap(mapId);
                foundMap = map != null;
            if (!foundMap) {
                yield return context.WaitForErrorResolve("Could not retrieve map with id " + mapId + " from server!");
            } else {

                    yield return StartTruOS.main.LoadMap(map);

                    break;
            }

        }




        }
#endif

        protected override void SerializeContent(JsonTextWriter writer) {
            
        }
        protected override void DeserializeContent(JsonReader reader) {
            
        }
#if UI

        public TMP_Dropdown mapDropdown;
        public override void Compile() {
            base.Compile();
            try {
                mapId = MissionEditor.main.maps[mapDropdown.value].id;

            } catch (Exception e) {
                Debug.LogException(e);
            }
        }

       
     
         public override void Decompile() {
            base.Decompile();
            try {
                mapDropdown = uiBlock.AddDrowdownField("", MissionEditor.main.maps.Select(val => val.name).ToArray(), MissionEditor.main.maps.FindIndex(val => val.id == mapId));
            } catch (Exception e) {
                Debug.LogException(e);
            }
        }
#endif

    }



    [System.Serializable]
    [CommandCathegory("Agv")]
    [CommandName("Charging")]
    [VDA5050Able]
    public class ChargingCommand : MissionCommand {
        [BlockParameter("Min Charge", BlockParameterType.Int)]
    [SerializeParameter(0)]
        public int minCharge;
    [SerializeParameter(1)]
        public string markerGuid;
    
        public ChargingCommand() { }
#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {
            if (AgvInterface.main.battery.isCharging) {
                yield break;
            }
            if(StartTruOS.main.parametersTruOS.dockedToCharger && AgvInterface.main.battery.batteryPercentage >= 95) {
                yield break;
            }
            bool retryCharging = true;
            while (retryCharging) {
                retryCharging = false;


                yield return new UndockCommand().Execute(context);


                string targetMarkerGuid = markerGuid;
               //bool found = false;
               //while (!found) {
               //    
               //
               //    //if (!string.IsNullOrWhiteSpace(markerGuid)) {
               //    //    targetMarkerGuid = markerGuid;
               //    //    found = true;
               //    //} else {
               //    //    using (UnityWebRequest webRequest = UnityWebRequest.Get("http://" + AgvServer.main.fleetIp + "/GetMarkers?mapId=" + StartTruOS.main.parametersTruOS.map.info.id)) {
               //    //        yield return webRequest.SendWebRequest();
               //    //        switch (webRequest.result) {
               //    //            case UnityWebRequest.Result.ConnectionError:
               //    //            case UnityWebRequest.Result.DataProcessingError:
               //    //            case UnityWebRequest.Result.ProtocolError:
               //    //                yield return context.WaitForErrorResolve("Connectionerror to Server(" + AgvServer.main.fleetIp + ")! " + webRequest.error);
               //    //
               //    //                break;
               //    //            case UnityWebRequest.Result.Success:
               //    //                try {
               //    //                    var markers = JsonUtility.FromJson<HttpResponse<List<MapMarker>>>(webRequest.downloadHandler.text).result;
               //    //                    if (markers.Count > 0) {
               //    //                        markers = markers.Where(val => val.markerType == MapMarkerType.Charger).ToList();
               //    //                        if (markers.Count > 0) {
               //    //                            markers = markers.OrderBy(val => val.entryPos - AgvInterface.main.transform.position.AsVector2()).ToList();
               //    //                            //marker = markers[0];
               //    //                            targetMarkerGuid = markers[0].guid;
               //    //                            found = true;
               //    //                            break;
               //    //                        }
               //    //                    }
               //    //
               //    //                } catch (Exception e) {
               //    //                    Debug.LogException(e);
               //    //                }
               //    //                if (!found) {
               //    //                    yield return context.WaitForErrorResolve("Didnt find any charginstation!");
               //    //                }
               //    //                break;
               //    //        }
               //    //    }
               //    //}
               //    //if (!found) {
               //    //    yield return new WaitForSeconds(3);
               //    //}
               //
               //    if (!found) {
               //        yield return context.WaitForErrorResolve("Could not find Maker!");
               //    }
               //}

                Debug.Log("TODO check if mapid matches current map");


                yield return new DockingCommand(targetMarkerGuid).Execute(context);

                yield return new WaitForSeconds(30);
                if (!AgvInterface.main.battery.isCharging) {
                    retryCharging = true;
                    AgvModule.main.LogEvent("Retry Charging");
                    continue;
                } else {
                    AgvModule.main.LogEvent("Success Charging");

                }
                while (AgvInterface.main.battery.batteryPercentage <= Mathf.Min(minCharge, 99)) {
                    yield return new WaitForSeconds(1);
                    if (!AgvInterface.main.battery.isCharging) {
                        retryCharging = true;
                        AgvModule.main.LogEvent("Retry Charging");
                        break;
                    }
                }
            }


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
                    markerGuid = AgvClient.main.mapMarkers.Where(val => val.markerType == MapMarkerType.Charger).ToArray()[markerDropdown.value - 1].guid;
                } else {
                    markerGuid = "";
                }
            } catch (Exception e) {
                Debug.LogException(e);
            }
        }

        public override void Decompile() {
            base.Decompile();
            uiBlock.AddLabel("%");

            try {
                markerDropdown = uiBlock.AddDrowdownField("", MissionEditor.main.mapMarkers.Where(val => val.markerType == MapMarkerType.Charger).Select(val => val.name).Prepend("Nearest").ToArray(), 
                                                              MissionEditor.main.mapMarkers.Where(val => val.markerType == MapMarkerType.Charger).ToList().FindIndex(val => val.guid == markerGuid) + 1);
            } catch (Exception e) {
                Debug.LogException(e);
            }

        }
#endif

    }


    [CommandCathegory("Agv")]
    [CommandName("Undocking")]
    [VDA5050Able]
    public class UndockCommand : MissionCommand {

#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {

           
            Debug.Log("Undocking " + StartTruOS.main.parametersTruOS.isDocked);

            if (StartTruOS.main.parametersTruOS.isDocked) {
                while (LocalizationModule.main.localizationState != LocalizationModule.LocalizationState.Localized) {
                    yield return context.WaitForErrorResolve("Not localized!");
                }
                //if(FindObjectOfType<HookModule>() != null) {
                //    yield return FindObjectOfType<HookModule>().SetHook(false);
                //}
                //AgvInterface.main.SetLifter(false);
                //yield return new WaitForSecondsRealtime(3);
                Debug.Log("Undocking " + ((StartTruOS.main.parametersTruOS.dockedMarker.isFrontMarker ? -1 : 1) * StartTruOS.main.parametersTruOS.dockedMarker.entryPos.y));

                yield return new RelativeMoveCommand((StartTruOS.main.parametersTruOS.dockedMarker.isFrontMarker ? -1 : 1) * 0.8f).Execute(context);

                //if (StartTruOS.main.parametersTruOS.dockedMarker.isFrontMarker) {
                //    yield return FollowUnityPath.main.BackwardMovement(StartTruOS.main.parametersTruOS.dockedMarker.entryPos.y, 1);
                //} else {
                //    yield return FollowUnityPath.main.ForwardMovement(StartTruOS.main.parametersTruOS.dockedMarker.entryPos.y, 1);
                //}
                StartTruOS.main.SetDockedMarker(null);
                AgvInterface.main.setSafetyState(SafetyState.Wide);
            }
            yield return null;

        }
#endif


        protected override void SerializeContent(JsonTextWriter writer) {
        }

        protected override void DeserializeContent(JsonReader reader) {
        }
    }


    [CommandCathegory("Agv")]
    [CommandName("Docking")]
    public class DockingCommand : MissionCommand {
        [SerializeParameter(0)]
        public string markerGuid;
        public DockingCommand() { }

        public DockingCommand(string markerGuid) {
            this.markerGuid = markerGuid;
        }

#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {


            yield return new UndockCommand().Execute(context);


            MapMarker marker = null;
            bool found = false;
            while (!found) {
                //using (UnityWebRequest webRequest = UnityWebRequest.Get("http://" + AgvServer.main.fleetIp + "/GetMarker?markerGuid=" + markerGuid)) {
                //    yield return webRequest.SendWebRequest();
                //    switch (webRequest.result) {
                //        case UnityWebRequest.Result.ConnectionError:
                //        case UnityWebRequest.Result.DataProcessingError:
                //        case UnityWebRequest.Result.ProtocolError:
                //            yield return context.WaitForErrorResolve("Connectionerror to Server(" + AgvServer.main.fleetIp + ")! " + webRequest.error);
                //            break;
                //        case UnityWebRequest.Result.Success:
                //            try {
                //                marker = JsonUtility.FromJson<HttpResponse<MapMarker>>(webRequest.downloadHandler.text).result;
                //                if(marker.guid == markerGuid) {
                //                    found = true;
                //                } else {
                //                    Debug.LogError("Didnt find position with guid " + markerGuid);
                //                }
                //
                //            } catch (Exception e) {
                //                Debug.LogException(e);
                //            }
                //            break;
                //    }
                //}
                marker = MapManager.main.markers.FirstOrDefault(val => val.guid == markerGuid);
                found = marker != null;
                if (!found) {
                    yield return context.WaitForErrorResolve("Could not retrieve marker with guid " + markerGuid + " from server!");
                }
            }
            Debug.Log("TODO check if mapid matches current map");
            yield return AgvModule.main.Docking(marker, context);
    
        //yield return new MoveToCustomCommand(new Vector2(marker.x, marker.y) + (Vector2)(Quaternion.Euler(0, 0, marker.r) * marker.entryPos), marker.r).Execute(context);
        //
        //
        //switch (marker.markerType) {
        //    case MapMarkerType.Rack:
        //        yield return DockingManager.main.DockRack(new Vector2(marker.x, marker.y), new Vector3(marker.offsetTranslation.x, marker.offsetTranslation.y, marker.offsetRotation), context);
        //        AgvInterface.main.SetLifter(true);
        //        yield return new WaitForSecondsRealtime(3);
        //
        //        break;
        //    case MapMarkerType.L:
        //        break;
        //    case MapMarkerType.VL:
        //        break;
        //    case MapMarkerType.LVL:
        //    case MapMarkerType.Charger:
        //        yield return DockingManager.main.DockLVLMarker(new Vector2(marker.x, marker.y), marker.isFrontMarker, marker.offsetTranslation, context);
        //        break;
        //    default:
        //        break;
        //}

        //StartTruOS.main.SetDockedMarker(marker);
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
                markerGuid = MissionEditor.main.mapMarkers.ToArray()[markerDropdown.value].guid;

            } catch (Exception e) {
                Debug.LogException(e);
            }
        }

        public override void Decompile() {
            base.Decompile();

            try {
                markerDropdown = uiBlock.AddDrowdownField("", MissionEditor.main.mapMarkers.Select(val => val.name).ToArray(), MissionEditor.main.mapMarkers.ToList().FindIndex(val => val.guid == markerGuid));
            } catch (Exception e) {
                Debug.LogException(e);
            }

        }
#endif

    }




    [CommandCathegory("Agv")]
    [CommandName("Set Speed")]
    public class SetSpeedCommand : MissionCommand {
        [SerializeParameter(0)]
        public float multiplier;
        public SetSpeedCommand() { }

#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {
        Navigation.NavigationAgent.main.SetMaxVelocityMultiplyer(Mathf.Clamp01(multiplier));
        yield return new WaitForEndOfFrame();
        }
#endif


        protected override void SerializeContent(JsonTextWriter writer) {
            
        }


        protected override void DeserializeContent(JsonReader reader) {
        }
#if UI
        public UnityEngine.UI.Slider velocityMulitplier;

        public override void Compile() {
            base.Compile();
            multiplier = Mathf.Clamp01(velocityMulitplier.value);
        }

        public override void Decompile() {
            base.Decompile();
            velocityMulitplier = uiBlock.AddSliderField("", multiplier, 0, 1);
        }

#endif
    }


    [CommandCathegory("Agv")]
    [CommandName("Change Footprint")]
    public class FootprintCommand : MissionCommand {
        [BlockParameter("X", BlockParameterType.Float)]
    [SerializeParameter(0)]
        public float sizeX = 0.8f;
        [BlockParameter("Y", BlockParameterType.Float)]
    [SerializeParameter(1)]
        public float sizeY = 0.6f;
        public FootprintCommand() { }

#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {
      
        FollowUnityPath.main.SetSizeFootPrint(new Vector4(0, (sizeX - 0.8f) / 2, 0, (sizeY - 0.6f) / 2), new Vector2(0.8f,0.6f));
        yield return new WaitForSecondsRealtime(1);
        }
#endif


        protected override void SerializeContent(JsonTextWriter writer) {
        }


        protected override void DeserializeContent(JsonReader reader) {
        }
#if UI
        public override void Compile() {
            base.Compile();
        }
        public override void Decompile() {
            base.Decompile();
        }

#endif
    }


    [CommandCathegory("Agv")]
    [CommandName("Safetyfield")]
    public class SafetyFieldCommand : MissionCommand {
        [BlockParameter("Enable", BlockParameterType.Toggle)]
        [SerializeParameter(0)]
        public bool setEnabled = true;
       
        public SafetyFieldCommand() { }

#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {
            AgvInterface.main?.setSafetyState(setEnabled ? SafetyState.Wide : SafetyState.Narrow);
            yield return new WaitForSecondsRealtime(1);
        }
#endif


        protected override void SerializeContent(JsonTextWriter writer) {
        }


        protected override void DeserializeContent(JsonReader reader) {
        }
#if UI
        public override void Compile() {
            base.Compile();
        }
        public override void Decompile() {
            base.Decompile();
        }

#endif
    }




    [System.Serializable]
    [CommandCathegory("Agv")]
    [CommandName("TryDetectMarker")]
    public class TryDetectMarkerCommand : MissionCommand {
        public List<MissionCommand> ifCommands = new List<MissionCommand>();
        public List<MissionCommand> elseCommands = new List<MissionCommand>();
        [SerializeParameter(0)]
        public string markerGuid;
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
                if (!found) {
                    yield return context.WaitForErrorResolve("Could not retrieve marker with guid " + markerGuid + " from server!");
                }
            }

            var returnVal = new CoroutineReturnValue<bool>();
            yield return AgvModule.main.TryDetectMarker(marker, returnVal, context);
            if (returnVal.value) {
                for (int i = 0; i < ifCommands.Count; i++) {
                    yield return ifCommands[i].Execute(context);
                    if (context.returnCalled) { break; }
                }
            } else {
                for (int i = 0; i < elseCommands.Count; i++) {
                    yield return elseCommands[i].Execute(context);
                    if (context.returnCalled) { break; }
                }
            }
            yield return null;
        }

#endif
        protected override void SerializeContent(JsonTextWriter writer) {
            writer.WritePropertyName("if");
            writer.WriteStartArray();
            for (int i = 0; i < ifCommands.Count; i++) {
                ifCommands[i].Serialize(writer);
            }
            writer.WriteEndArray();
            writer.WritePropertyName("else");
            writer.WriteStartArray();
            for (int i = 0; i < elseCommands.Count; i++) {
                elseCommands[i].Serialize(writer);
            }
            writer.WriteEndArray();
        }


        protected override void DeserializeContent(JsonReader reader) {
            string propname = reader.Value as string;
            reader.Read();
            switch (propname) {
                case "if":
                    if (reader.TokenType == JsonToken.StartArray) {

                        reader.Read();
                        while (reader.TokenType != JsonToken.EndArray && reader.TokenType != JsonToken.None) {
                            ifCommands.Add(MissionCommand.Deserialize(reader));
                            reader.Read();
                        }

                    } else {
                        Debug.Log("does not work");
                    }
                    break;
                case "else":
                    if (reader.TokenType == JsonToken.StartArray) {

                        reader.Read();
                        while (reader.TokenType != JsonToken.EndArray && reader.TokenType != JsonToken.None) {
                            elseCommands.Add(MissionCommand.Deserialize(reader));
                            reader.Read();
                        }

                    } else {
                        Debug.Log("does not work");
                    }
                    break;
            }

        }


#if UI



        public RectTransform ifChildContainer;
        public RectTransform elseChildContainer;


        public TMP_Dropdown markerDropdown;
       
        public override void Compile() {
            base.Compile();
            try {
                markerGuid = MissionEditor.main.mapMarkers.ToArray()[markerDropdown.value].guid;

            } catch (Exception e) {
                Debug.LogException(e);
            }

            ifCommands.Clear();
            for (int i = 0; i < ifChildContainer.childCount; i++) {
                var childBlock = ifChildContainer.GetChild(i).GetComponent<MissionUIBlock>();
                if (childBlock != null) {
                    ifCommands.Add(childBlock.cmd);
                    childBlock.cmd.Compile();
                }
            }

            elseCommands.Clear();
            for (int i = 0; i < elseChildContainer.childCount; i++) {
                var childBlock = elseChildContainer.GetChild(i).GetComponent<MissionUIBlock>();
                if (childBlock != null) {
                    elseCommands.Add(childBlock.cmd);
                    childBlock.cmd.Compile();
                }
            }
        }

        public override void Decompile() {
            base.Decompile();
            try {
                markerDropdown = uiBlock.AddDrowdownField("", MissionEditor.main.mapMarkers.Select(val => val.name).ToArray(), MissionEditor.main.mapMarkers.ToList().FindIndex(val => val.guid == markerGuid));
            } catch (Exception e) {
                Debug.LogException(e);
            }
            uiBlock.blockName.text = "If Marker detected";

            ifChildContainer = uiBlock.AddChildContainer();

            for (int i = 0; i < ifCommands.Count; i++) {
                var currentCmd = ifCommands[i];
                GameObject.Instantiate(MissionEditor.main.blockPrefab, ifChildContainer).Initialize(currentCmd);
            }
            uiBlock.AddChildContainerSeperator("Else");

            elseChildContainer = uiBlock.AddChildContainer();

            for (int i = 0; i < elseCommands.Count; i++) {
                var currentCmd = elseCommands[i];
                GameObject.Instantiate(MissionEditor.main.blockPrefab, elseChildContainer).Initialize(currentCmd);
            }
            uiBlock.AddChildContainerSeperator("");
        }




#endif

    }



    [System.Serializable]
    [CommandCathegory("Agv")]
    [CommandName("IsAreaFree")]
    public class IsAreaFreeCommand : MissionCommand {
        public List<MissionCommand> ifCommands = new List<MissionCommand>();
        public List<MissionCommand> elseCommands = new List<MissionCommand>();
        [SerializeParameter(0)]
        public string areaId;
#if ROBOT
    protected override IEnumerator ExecuteSelf(Mission context) {
            MapArea area = null;
            bool found = false;
            while (!found) {
                
                using (UnityWebRequest webRequest = UnityWebRequest.Get("http://" + AgvServer.main.fleetIp + "/GetArea?areaGuid=" + areaId)) {
                    yield return webRequest.SendWebRequest();
                    switch (webRequest.result) {
                        case UnityWebRequest.Result.ConnectionError:
                        case UnityWebRequest.Result.DataProcessingError:
                        case UnityWebRequest.Result.ProtocolError:
                            yield return context.WaitForErrorResolve("Connectionerror to Server(" + AgvServer.main.fleetIp + ")! " + webRequest.error);
                            break;
                        case UnityWebRequest.Result.Success:
                            try {
                                area = JsonUtility.FromJson<HttpResponse<MapArea>>(webRequest.downloadHandler.text).result;
                                if (area.id == areaId) {
                                    found = true;
                                } else {
                                    Debug.LogError("Didnt find area with guid " + areaId);
                                }

                            } catch (Exception e) {
                                Debug.LogException(e);
                            }
                            break;
                    }
                }
                if (!found) {
                    yield return context.WaitForErrorResolve("Could not retrieve area with guid " + areaId + " from server!");
                }
            }

            var returnVal = new CoroutineReturnValue<bool>();
            yield return AgvModule.main.AreaFree(area, returnVal, context);
            if (returnVal.value) {
                for (int i = 0; i < ifCommands.Count; i++) {
                    yield return ifCommands[i].Execute(context);
                    if (context.returnCalled) { break; }
                }
            } else {
                for (int i = 0; i < elseCommands.Count; i++) {
                    yield return elseCommands[i].Execute(context);
                    if (context.returnCalled) { break; }
                }
            }
            yield return null;
    }

#endif
        protected override void SerializeContent(JsonTextWriter writer) {
            writer.WritePropertyName("if");
            writer.WriteStartArray();
            for (int i = 0; i < ifCommands.Count; i++) {
                ifCommands[i].Serialize(writer);
            }
            writer.WriteEndArray();
            writer.WritePropertyName("else");
            writer.WriteStartArray();
            for (int i = 0; i < elseCommands.Count; i++) {
                elseCommands[i].Serialize(writer);
            }
            writer.WriteEndArray();
        }


        protected override void DeserializeContent(JsonReader reader) {
            string propname = reader.Value as string;
            reader.Read();
            switch (propname) {
                case "if":
                    if (reader.TokenType == JsonToken.StartArray) {

                        reader.Read();
                        while (reader.TokenType != JsonToken.EndArray && reader.TokenType != JsonToken.None) {
                            ifCommands.Add(MissionCommand.Deserialize(reader));
                            reader.Read();
                        }

                    } else {
                        Debug.Log("does not work");
                    }
                    break;
                case "else":
                    if (reader.TokenType == JsonToken.StartArray) {

                        reader.Read();
                        while (reader.TokenType != JsonToken.EndArray && reader.TokenType != JsonToken.None) {
                            elseCommands.Add(MissionCommand.Deserialize(reader));
                            reader.Read();
                        }

                    } else {
                        Debug.Log("does not work");
                    }
                    break;
            }

        }


#if UI



        public RectTransform ifChildContainer;
        public RectTransform elseChildContainer;


        public TMP_Dropdown markerDropdown;

       
        public override void Compile() {
            base.Compile();
            try {
                areaId = MissionEditor.main.mapAreas[markerDropdown.value].id;
            } catch (Exception e) {
                Debug.LogException(e);
            }

            ifCommands.Clear();
            for (int i = 0; i < ifChildContainer.childCount; i++) {
                var childBlock = ifChildContainer.GetChild(i).GetComponent<MissionUIBlock>();
                if (childBlock != null) {
                    ifCommands.Add(childBlock.cmd);
                    childBlock.cmd.Compile();
                }
            }

            elseCommands.Clear();
            for (int i = 0; i < elseChildContainer.childCount; i++) {
                var childBlock = elseChildContainer.GetChild(i).GetComponent<MissionUIBlock>();
                if (childBlock != null) {
                    elseCommands.Add(childBlock.cmd);
                    childBlock.cmd.Compile();
                }
            }
        }

        public override void Decompile() {
            base.Decompile();
            try {
                markerDropdown = uiBlock.AddDrowdownField(null, MissionEditor.main.mapAreas.Select(val => val.name).ToArray(), MissionEditor.main.mapAreas.FindIndex(val => val.id == areaId));
            } catch (Exception e) {
                Debug.LogException(e);
            }
            uiBlock.blockName.text = "If Area Free";

            ifChildContainer = uiBlock.AddChildContainer();

            for (int i = 0; i < ifCommands.Count; i++) {
                var currentCmd = ifCommands[i];
                GameObject.Instantiate(MissionEditor.main.blockPrefab, ifChildContainer).Initialize(currentCmd);
            }
            uiBlock.AddChildContainerSeperator("Else");

            elseChildContainer = uiBlock.AddChildContainer();

            for (int i = 0; i < elseCommands.Count; i++) {
                var currentCmd = elseCommands[i];
                GameObject.Instantiate(MissionEditor.main.blockPrefab, elseChildContainer).Initialize(currentCmd);
            }
            uiBlock.AddChildContainerSeperator("");
        }




#endif

    }


    #endregion
}
