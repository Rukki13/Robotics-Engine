
using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UnityEngine;
using UnityEngine.Networking;
using TMPro;
#if ROBOT
using TruMirManager;
#endif
[ModuleName("Knorr", "#9FA93A")]
public class KnorrModule : Module {
    public override ModuleRealtimeInfo _realtimeInfo { get { throw new NotImplementedException(); } }

#if ROBOT

    public MirModule mir;
    public LifterModule lifter;


   
    private void Start() {
     
    }

    private void Update() {
      
    }




    private void OnApplicationQuit() {
        OnStop();
    }


    Coroutine mirDockingRoutine;
    Thread actionThread;
    public  IEnumerator DockLifter(MapMarker marker, float height, Mission context) {

        mirDockingRoutine = StartCoroutine(mir.Docking(marker, context));

        Vector2 startPos = new Vector2(MIRMainController.main.mirStatusData.position.x, MIRMainController.main.mirStatusData.position.y);
        Debug.Log("Knorr Start Undock");
        yield return new WaitForSecondsRealtime(1);
        //while (!MIRManager.main.mission_text.ToLower().Contains("moving") && !MIRManager.main.mission_text.ToLower().Contains("docking")) {
        while((startPos - new Vector2(MIRMainController.main.mirStatusData.position.x, MIRMainController.main.mirStatusData.position.y)).magnitude < 0.2f) { 
            yield return new WaitForEndOfFrame();
        }
        Debug.Log("Knorr End Undock");

        StopCoroutine(mirDockingRoutine);
        mir.OnStop();
        Debug.Log("Knorr Set Lifter");

        yield return lifter.SetLifterHeight(0.1f, context);
        Debug.Log("Knorr  start Move");

        mirDockingRoutine = StartCoroutine(mir.Docking(marker, context));

        while (!MIRManager.main.mission_text.ToLower().Contains("docking")) {
            yield return new WaitForEndOfFrame();
        }
        Debug.Log("Knorr  Docking");

        StopCoroutine(mirDockingRoutine);
        mir.OnStop();
        Debug.Log("Knorr Set Lifter 2");
        yield return lifter.SetLifterHeight( height, context);
        Debug.Log("Knorr Set Lifter Done");

        yield return mir.Docking(marker, context);
        Debug.Log("Knorr Done");

    }


    public override void OnStop() {
        base.OnStop();
        StopAllCoroutines();
    }





#endif


    #region commands 


    [CommandCathegory("Knorr")]
    [CommandName("Dock Lifter")]
    public class DockLifterCommand : MissionCommand {
        [BlockParameter("meters", BlockParameterType.Float)]
        [SerializeParameter(0)]
        public float lifterHeight;
        [SerializeParameter(1)]
        public string markerGuid;
        public DockLifterCommand() {

        }
        public DockLifterCommand(string markerGuid, float lifterHeight) {
            this.markerGuid = markerGuid;
            this.lifterHeight = lifterHeight;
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

            yield return FindObjectOfType<KnorrModule>().DockLifter(marker, lifterHeight, context);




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
    #endregion


}
