using System.Collections.Generic;
using System;
using UnityEngine;
using System.Collections;

public class MissionController : RobotController {


    [Realtime(Realtime.RealtimeLevel.Always)]
    public string activeMission;
    [Realtime(Realtime.RealtimeLevel.Always)]
    public string[] queue;
    
    //[RealtimeControll("Play", ValueDisplayType.Default)]
    //[Realtime(Realtime.RealtimeLevel.Always)]
    //public bool play { get }


    


    //[RealtimeControll("Stop", ValueDisplayType.Default)]
    //public bool stop { set {  }  }


    [RealtimeControll("Step", ValueDisplayType.Default)]
    public bool step;


    //[Realtime(Realtime.RealtimeLevel.Always)]
    //public MissionStatus missionStatus;
    //
    //
    //[Serializable]
    //public class MissionStatus {
    //    public string activeMission;
    //    public string[] queue;
    //}


    [ExportFunction("Pause")]
    public IEnumerator Pause() {
        yield return null;
    }
  
    [ExportFunction("Show Popup")]
    public IEnumerator ShowPopup([ExportParameter("Title")] string title, [ExportParameter("Message")] string message) {

        yield return null;
    }

    [ExportFunction("Show Popup with Image")]
    public IEnumerator ShowPopupImage([ExportParameter("Title")] string title, [ExportParameter("Message")] string message, [ExportParameter("Image")] Texture2D image) {
        yield return null;
    }



}