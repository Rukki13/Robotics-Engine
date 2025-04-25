using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
[Serializable]
public class MissionOrder {
    public string missionName;
    public System.DateTime time;
    public int priority;
    public AgvInfo executingAgv;
    public MissionStatus status;
    public MissionError error;
    public string statusText;
    public string guid = Guid.NewGuid().ToString();
    public bool assigning;
    public string targetAgvGuid;
    public string missionSerialized;
    public MissionOrder(string missionName, int priority = 0, string targetAgvGuid = "") {
        this.missionName = missionName;
        this.priority = priority;
        this.targetAgvGuid = targetAgvGuid;
        time = System.DateTime.Now;
        status = MissionStatus.Queued;
    }
   
}
