using System;
using UnityEngine;

[Serializable]
public class MissionEntry {
    public string missionName;
    [NonSerialized]
    public Mission mission;
    public string guid;
    public MissionStatus status;
    public string statusInfo;
    public string errorInfo;
    public int priority;

    public MissionEntry() { }
    public MissionEntry(Mission mission, string guid, MissionStatus status) {
        this.missionName = mission.name;
        this.mission = mission;
        this.guid = guid;
        this.status = status;
    }

}