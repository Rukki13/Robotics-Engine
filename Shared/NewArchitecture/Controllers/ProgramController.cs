using System.Collections.Generic;
using System;
using UnityEngine;
using System.Collections;
using Newtonsoft.Json.Linq;
using System.ComponentModel;
using System.Linq;
using System.Security.Cryptography;

[Serializable]
public class ProgramControll {
    //public bool playing { get { return target.IsPlaying(); } }
    //
    //public bool play { set { } }
    //public bool pause { set { } }
    //public bool stop { set { } }
    //
    //
    //public List<string> queue { get { return target.Queue(); } }
    //
    //public List<string> availablePrograms { get { return target.AvailablePrograms(); } }
    //
    //public string activeProgram;
    //
    //public ProgramControll() {
    //
    //}
    //
    //IProgramControll target;
    //
    //public ProgramControll(IProgramControll target) {
    //    this.target = target;
    //}


}


public interface IProgramControll {

    public bool IsPlaying();
    public void Play();
    public void Pause();

    public List<string> AvailablePrograms();
    public List<string> GetQueue();

    public void ClearQueue();
    public void AddProgramToQueueByName(string name);

    public string Status();

    public string ActiveProgram();
}


[Serializable]
public class ProgramRequest {
    public string name;
    public string serialized;
}
public class ProgramController : RobotController , IProgramControll {

    RobotProgram activeProgram;


    [RealtimeControll("Add Program To Queue", ValueDisplayType.None)]
    public string addProgramToQueue { set { lock (queue) { queue.Add(value); } } }
    [RealtimeControll("Add Program To Queue By Name", ValueDisplayType.None)]
    public string addProgramToQueueByName { set { lock (queue) { queue.Add(value); } } }

    [RealtimeControll("Play", ValueDisplayType.Default)]
    public bool play { set { isPlaying = value; } }


    [RealtimeControll("", ValueDisplayType.Default)]
    public ProgramControll programControll;

    [Realtime(Realtime.RealtimeLevel.Always)]
    public List<string> queue = new List<string>();

    [Realtime(Realtime.RealtimeLevel.Always)]
    public List<string> availablePrograms;

    [Realtime(Realtime.RealtimeLevel.Always)]
    public string activeProgramName;
    [Realtime(Realtime.RealtimeLevel.Always)]
    public bool isPlaying;

    [Realtime(Realtime.RealtimeLevel.Always)]
    public string programStatus;

    

    public List<string> GetAvailablePrograms() {
        return availablePrograms;
    }


    bool IProgramControll.IsPlaying() {
        return isPlaying;
    }

    public void Play() {
        AgvClient.main.StartCoroutine(AgvClient.main.RealtimeCommand(new RealtimeControllCommand<bool>(id, nameof(play), true)));
    }

    public void Pause() {
        if(ownership == Ownership.Remote) {
            AgvClient.main.StartCoroutine(AgvClient.main.RealtimeCommand(new RealtimeControllCommand<bool>(id, nameof(play), false)));
        }
    }

    void IProgramControll.ClearQueue() {
        throw new NotImplementedException();
    }

    public void AddProgramToQueueByName(string programName) {
        if (ownership == Ownership.Remote) {
            AgvClient.main.StartCoroutine(AgvClient.main.RealtimeCommand(new RealtimeControllCommand<string>(id, nameof(addProgramToQueueByName), programName)));
        }
    }
    List<string> IProgramControll.AvailablePrograms() {
        return availablePrograms;
    }

    List<string> IProgramControll.GetQueue() {
        return queue;
    }


    string IProgramControll.Status() {
        return programStatus;
    }

    string IProgramControll.ActiveProgram() {
        return activeProgramName;
    }



    void Update() {

        //if (DEBUG_deserialize) {
        //    DEBUG_deserialize = false;
        //    program = RobotProgram.Deserialize(serializedProgram);
        //}
        //if (DEBUG_execute) {
        //    DEBUG_execute = false;
        //
        //    StartCoroutine(ProgramRoutine(program, configuration));
        //}
        if(activeProgram == null) {
            lock (queue) { 
                if(queue.Count > 0) {
                    string nextProgramName = queue[0];
                    queue.RemoveAt(0);
                    StartCoroutine(ProgramRoutine(nextProgramName));
                }
            }
        }

        if(ownership == Ownership.Local) { //todo add watch to program folder
            availablePrograms = FileManager.main.ListFiles("Programs", new string[] { "tpp" }).files.Select(val => val.name).ToList();
        }
    }



    public IEnumerator ProgramRoutine(string programName) {
        try {
            activeProgram = RobotProgram.Deserialize(  FileManager.main.LoadFile("Programs/" + programName + ".tpp") );
        }catch(Exception e) {
            Debug.LogException(e);
        }
        activeProgramName = programName;
        yield return activeProgram.Execute(GetComponent<RobotConrigurationRoot>());

        activeProgram = null;
        activeProgramName = "";
    }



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
    public IEnumerator PauseProgram() {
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