using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
[Serializable]
public class LifterModuleRealtimeInfo : ModuleRealtimeInfo {
    [ModuleRealtimeLevel(ModuleRealtimeInfoLevel.Always)]
    public float height;

}
[ModuleName("Lifter", "#94E239")]
public abstract class LifterModule : Module<LifterModuleRealtimeInfo, ModuleRealtimeControllPlaceholder> {
    public static LifterModule main;
    private void Awake() {
        main = this;
    }
#if ROBOT
    public abstract IEnumerator SetLifterHeight(float height, Mission context);
    public abstract float GetLifterHeight();
    public abstract void SetLifterSpeed(float speed, Mission context);

    public abstract IEnumerator Homing(Mission context);

    public override void OnStop() {
        SetLifterSpeed(0, null);
    }


#endif

    #region commands
    [CommandCathegory("Lifter")]
    [CommandName("LifterHeight")]
    public class SetLifterHeightCommand : MissionCommand {
        [BlockParameter("meters", BlockParameterType.Float)]
        [SerializeParameter(0)]
        public float height;
        public SetLifterHeightCommand() { }
        public SetLifterHeightCommand(float height) {
            this.height = height;
        }
#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {
            yield return LifterModule.main.SetLifterHeight(height, context);
        }
#endif


#if UI
        public TMP_InputField heightField;

        public override void Compile() {
            base.Compile();
            //height = float.Parse(heightField.text);
        }

        public override void Decompile() {
            base.Decompile();
            //heightField = uiBlock.AddFloatField("Height", height);
        }

#endif





    }


    [CommandCathegory("Lifter")]
    [CommandName("LifterSpeed")]
    public class SetLifterSpeedCommand : MissionCommand {
        [BlockParameter("speed", BlockParameterType.Float)]
        [SerializeParameter(0)]
        public float speed;
        public SetLifterSpeedCommand() { }
        public SetLifterSpeedCommand(float speed) {
            this.speed = speed;
        }
#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {
            LifterModule.main.SetLifterSpeed(speed, context);
            yield return new WaitForEndOfFrame();
        }
#endif


#if UI
        public TMP_InputField heightField;

        public override void Compile() {
            base.Compile();
            //height = float.Parse(heightField.text);
        }

        public override void Decompile() {
            base.Decompile();
            //heightField = uiBlock.AddFloatField("Height", height);
        }

#endif





    }

    [CommandCathegory("Lifter")]
    [CommandName("LifterHoming")]
    public class SetLifterHomingCommand : MissionCommand {
        public SetLifterHomingCommand() { }
      
#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {
            yield return LifterModule.main.Homing(context);
        }
#endif


#if UI
       
        public override void Compile() {
            base.Compile();
        }

        public override void Decompile() {
            base.Decompile();
        }

#endif





    }
    //    [CommandCathegory("Lifter")]
    //    [CommandName("Dock Conveyor")]
    //    public class Pickup : MissionCommand {
    //        [BlockParameter("Height", BlockParameterType.Float)]
    //    [SerializeParameter(0)]
    //        public float height;
    //    [SerializeParameter(1)]
    //        public string markerGuid;
    //#if ROBOT
    //
    //        protected override IEnumerator ExecuteSelf(Mission context) {
    //            MapMarker marker = null;
    //            bool found = false;
    //            while (!found) {
    //                using (UnityWebRequest webRequest = UnityWebRequest.Get("http://" + AgvServer.main.fleetIp + "/GetMarker?markerGuid=" + markerGuid)) {
    //                    yield return webRequest.SendWebRequest();
    //                    switch (webRequest.result) {
    //                        case UnityWebRequest.Result.ConnectionError:
    //                        case UnityWebRequest.Result.DataProcessingError:
    //                        case UnityWebRequest.Result.ProtocolError:
    //                            yield return context.WaitForErrorResolve("Connectionerror to Server(" + AgvServer.main.fleetIp + ")! " + webRequest.error);
    //                            break;
    //                        case UnityWebRequest.Result.Success:
    //                            try {
    //                                marker = JsonUtility.FromJson<HttpResponse<MapMarker>>(webRequest.downloadHandler.text).result;
    //                                if (marker.guid == markerGuid) {
    //                                    found = true;
    //                                } else {
    //                                    Debug.LogError("Didnt find position with guid " + markerGuid);
    //                                }
    //
    //                            } catch (Exception e) {
    //                                Debug.LogException(e);
    //                            }
    //                            break;
    //                    }
    //                }
    //            }
    //
    //            yield return LifterModule.main.DockConveyor(marker, height, context);
    //    }
    //#endif
    //
    //#if UI
    //        public TMP_Dropdown markerDropdown;
    //
    //        public override void Compile() {
    //            if (markerDropdown.value > 0) {
    //                markerGuid = MissionEditor.main.mapMarkers[markerDropdown.value - 1].guid;
    //            } else {
    //                markerGuid = "";
    //            }
    //        }
    //
    //        public override void Decompile() {
    //
    //            try {
    //                markerDropdown = uiBlock.AddDrowdownField("Marker", MissionEditor.main.mapMarkers.Select(val => val.name).Prepend("None").ToArray(), MissionEditor.main.mapMarkers.FindIndex(val => val.guid == markerGuid) + 1);
    //            } catch (Exception e) {
    //                Debug.LogException(e);
    //            }
    //
    //        }
    //#endif
    //    }
    //
    //    [CommandCathegory("Lifter")]
    //    [CommandName("Load")]
    //    public class Load : MissionCommand {
    //        [BlockParameter("Height", BlockParameterType.Float)]
    //        [SerializeParameter(0)]
    //        public float height;
    //        [BlockParameter("Offset", BlockParameterType.Float)]
    //        [SerializeParameter(1)]
    //        public float offset;
    //#if ROBOT
    //
    //        protected override IEnumerator ExecuteSelf(Mission context) {
    //            yield return new WaitForEndOfFrame();
    //            //throw new NotImplementedException();
    //            //MapMarker marker = null;
    //            //bool found = false;
    //            //while (!found) {
    //            //    using (UnityWebRequest webRequest = UnityWebRequest.Get("http://" + AgvServer.main.fleetIp + "/GetMarker?markerGuid=" + markerGuid)) {
    //            //        yield return webRequest.SendWebRequest();
    //            //        switch (webRequest.result) {
    //            //            case UnityWebRequest.Result.ConnectionError:
    //            //            case UnityWebRequest.Result.DataProcessingError:
    //            //            case UnityWebRequest.Result.ProtocolError:
    //            //                yield return context.WaitForErrorResolve("Connectionerror to Server(" + AgvServer.main.fleetIp + ")! " + webRequest.error);
    //            //                break;
    //            //            case UnityWebRequest.Result.Success:
    //            //                try {
    //            //                    marker = JsonUtility.FromJson<HttpResponse<MapMarker>>(webRequest.downloadHandler.text).result;
    //            //                    if (marker.guid == markerGuid) {
    //            //                        found = true;
    //            //                    } else {
    //            //                        Debug.LogError("Didnt find position with guid " + markerGuid);
    //            //                    }
    //            //
    //            //                } catch (Exception e) {
    //            //                    Debug.LogException(e);
    //            //                }
    //            //                break;
    //            //        }
    //            //    }
    //            //}
    //            //
    //            //yield return LifterModule.main.DockConveyor(marker, height, context);
    //        }
    //#endif
    //
    //#if UI
    //        public TMP_Dropdown markerDropdown;
    //
    //        public override void Compile() {
    //            base.Compile();
    //        }
    //
    //        public override void Decompile() {
    //            base.Decompile();
    //
    //
    //        }
    //#endif
    //    }
    //
    //    [CommandCathegory("Lifter")]
    //    [CommandName("Unload")]
    //    public class Unload : MissionCommand {
    //        [BlockParameter("Height", BlockParameterType.Float)]
    //        [SerializeParameter(0)]
    //        public float height;
    //        [BlockParameter("Offset", BlockParameterType.Float)]
    //        [SerializeParameter(1)]
    //        public float offset;
    //#if ROBOT
    //
    //        protected override IEnumerator ExecuteSelf(Mission context) {
    //            yield return new WaitForEndOfFrame();
    //
    //            //throw new NotImplementedException();
    //            //MapMarker marker = null;
    //            //bool found = false;
    //            //while (!found) {
    //            //    using (UnityWebRequest webRequest = UnityWebRequest.Get("http://" + AgvServer.main.fleetIp + "/GetMarker?markerGuid=" + markerGuid)) {
    //            //        yield return webRequest.SendWebRequest();
    //            //        switch (webRequest.result) {
    //            //            case UnityWebRequest.Result.ConnectionError:
    //            //            case UnityWebRequest.Result.DataProcessingError:
    //            //            case UnityWebRequest.Result.ProtocolError:
    //            //                yield return context.WaitForErrorResolve("Connectionerror to Server(" + AgvServer.main.fleetIp + ")! " + webRequest.error);
    //            //                break;
    //            //            case UnityWebRequest.Result.Success:
    //            //                try {
    //            //                    marker = JsonUtility.FromJson<HttpResponse<MapMarker>>(webRequest.downloadHandler.text).result;
    //            //                    if (marker.guid == markerGuid) {
    //            //                        found = true;
    //            //                    } else {
    //            //                        Debug.LogError("Didnt find position with guid " + markerGuid);
    //            //                    }
    //            //
    //            //                } catch (Exception e) {
    //            //                    Debug.LogException(e);
    //            //                }
    //            //                break;
    //            //        }
    //            //    }
    //            //}
    //            //
    //            //yield return LifterModule.main.DockConveyor(marker, height, context);
    //        }
    //#endif
    //
    //#if UI
    //        public TMP_Dropdown markerDropdown;
    //
    //        public override void Compile() {
    //            base.Compile();
    //        }
    //
    //        public override void Decompile() {
    //            base.Decompile();
    //
    //
    //        }
    //#endif
    //    }
    #endregion

}
