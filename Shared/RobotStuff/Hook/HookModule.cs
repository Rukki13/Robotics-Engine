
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
public class HookModuleRealtimeInfo : ModuleRealtimeInfo{
    [ModuleRealtimeLevel(ModuleRealtimeInfoLevel.Always)]
    public bool extended;
    [ModuleRealtimeLevel(ModuleRealtimeInfoLevel.View)]
    public MapMarker dockedStation;

}

[ModuleName("Hook", "#94E239")]
public abstract class HookModule : Module<HookModuleRealtimeInfo, ModuleRealtimeControllPlaceholder> {

#if ROBOT
    public static HookModule main;

    public FormFactor formFactor;
    public enum FormFactor {
        A,
        B,
        C
    }

    private void Awake() {
        main = this;
    }
    public abstract void SetHookNow(bool extend);
    public abstract bool GetHookNow();

    public abstract IEnumerator SetHook(bool extend, Mission context = null);
   
    public virtual IEnumerator DockRack(MapMarker marker, Mission context = null) {
        bool success = false;
        int i = 0;
        while (!success) {
            if (StartTruOS.main.parametersTruOS.hasStation) {
                yield return UndockRack(context);
            }
            yield return AgvModule.main.Undocking(context);

            if (i > 3) {
                yield return context.WaitForErrorResolve("Docking failed 3 times!");
            }
            if (marker.markerType != MapMarkerType.Rack) {
                while (true) {
                    yield return context.WaitForErrorResolve("Markertype has to be rack!");
                }
            }


            if (formFactor != FormFactor.A) {
                yield return context.WaitForErrorResolve("Formfactor of hook does not match!");
            }

            yield return AgvModule.main.MoveTo(new Vector2(marker.x, marker.y) + (Vector2)(Quaternion.Euler(0, 0, marker.r) * marker.entryPos), marker.r, context);
            //yield return DockingManager.main.DockRack(new Vector2(marker.x, marker.y), new Vector3(marker.offsetTranslation.x, marker.offsetTranslation.y, marker.offsetRotation), context);
            yield return DockingManager.main.DockGeneralMarker(marker, "rack", context);
            StartTruOS.main.SetDockedStation(marker);

            yield return SetHook(true);
            
            success = GetHookNow();
            i++;
            LogEvent("could not extend hook fully. docking failed. retry " + i);
          
        }
    }

    public virtual IEnumerator UndockRack(Mission context = null) {
        if (StartTruOS.main.parametersTruOS.hasStation) {
            yield return SetHook(false);
            yield return AgvModule.main.RelativeMove((StartTruOS.main.parametersTruOS.dockedStation.isFrontMarker ? -1 : 1) * StartTruOS.main.parametersTruOS.dockedStation.entryPos.y, context);
            StartTruOS.main.SetDockedStation(null);
            StartTruOS.main.SetDockedMarker(null);
            AgvInterface.main.setSafetyState(SafetyState.Wide);
        } else {
            yield return context.WaitForErrorResolve("No rack is Docked!");
        }
    }

    public virtual IEnumerator ParkRack(MapMarker marker, Mission context = null) {
        if (StartTruOS.main.parametersTruOS.hasStation) {
            yield return AgvModule.main.Undocking(context);

            yield return AgvModule.main.MoveTo(new Vector2(marker.x, marker.y) + (Vector2)(Quaternion.Euler(0, 0, marker.r) * marker.entryPos), marker.r, context);
            //yield return AgvModule.main.RelativeMove((marker.isFrontMarker ? -1 : 1) * marker.entryPos.y);
            yield return AgvModule.main.MoveOnPath(new List<Vector2>() { Navigation.NavigationAgent.main.state.position, new Vector2(marker.x, marker.y) + (Vector2)(Quaternion.Euler(0, 0, marker.r) * marker.offsetTranslation) }, !marker.isFrontMarker, null, context);
            yield return UndockRack(context);
        } else {
            yield return context.WaitForErrorResolve("No rack is Docked!");
        }
    }




#endif



    #region commands

    [CommandCathegory("Hook")]
    [CommandName("Set Hook")]
    public class SetHookCommand : MissionCommand {

        [SerializeParameter(0)]
        [BlockParameter("extend", BlockParameterType.Toggle)]
        public bool extended;

        public SetHookCommand() { }
        public SetHookCommand(bool extended) {
            this.extended = extended;
        }

#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {

            yield return HookModule.main.SetHook(extended, context);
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



    [CommandCathegory("Hook")]
    [CommandName("Park Rack")]
    public class ParkRackCommand : MissionCommand {
        [SerializeParameter(0)]
        public string markerGuid;
        public ParkRackCommand() { }
        public ParkRackCommand(string markerGuid) {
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

            yield return HookModule.main.ParkRack(marker, context);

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
                    var rackMarkers = MissionEditor.main.mapMarkers.Where(val => val.markerType == MapMarkerType.Rack).ToList();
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
                var rackMarkers = MissionEditor.main.mapMarkers.Where(val => val.markerType == MapMarkerType.Rack).ToList();
                List<string> rackMarkersNames = rackMarkers.Select(val => val.name).Prepend("None").ToList();
                markerDropdown = uiBlock.AddDrowdownField(null, rackMarkersNames.ToArray(), rackMarkers.FindIndex(val => val.guid == markerGuid) + 1);
            } catch (Exception e) {
                Debug.LogException(e);
            }
        }
#endif

    }


    [CommandCathegory("Hook")]
    [CommandName("Dock Rack")]
    public class DockRackCommand : MissionCommand {

    [SerializeParameter(0)]
        public string markerGuid;

        public DockRackCommand() { }
        public DockRackCommand(string markerGuid) {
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

            yield return HookModule.main.DockRack(marker, context);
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
                    var rackMarkers = MissionEditor.main.mapMarkers.Where(val => val.markerType == MapMarkerType.Rack).ToList();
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
                var rackMarkers = MissionEditor.main.mapMarkers.Where(val => val.markerType == MapMarkerType.Rack).ToList();
                List<string> rackMarkersNames = rackMarkers.Select(val => val.name).Prepend("None").ToList();
                markerDropdown = uiBlock.AddDrowdownField(null, rackMarkersNames.ToArray(), rackMarkers.FindIndex(val => val.guid == markerGuid) + 1);
            } catch (Exception e) {
                Debug.LogException(e);
            }
        }


     

#endif
    }



    [CommandCathegory("Hook")]
    [CommandName("Undock Rack")]
    public class UndockRackCommand : MissionCommand {

        public UndockRackCommand() { }
        

#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {
            yield return HookModule.main.UndockRack(context);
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
