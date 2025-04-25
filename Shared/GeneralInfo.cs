using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine; 
//[Serializable]
//public class GeneralInfo 
//{
//    public string version;
//    public List<AgvInfo> agvInfos = new List<AgvInfo>();
//    public List<MapInfo> mapInfos = new List<MapInfo>();
//    
//}


[Serializable]
public class ManualMoveCommand {
    public Vector2 velocity = Vector2.zero;
    public bool safety = true;
    public bool lifter = false;
    public long datetime = DateTime.Now.Ticks;

    public ManualMoveCommand(long datetimeOffset, Vector2 velocity, bool safety, bool lifter) {
        datetime = DateTime.Now.Ticks + datetimeOffset;
        this.velocity = velocity;
        this.safety = safety;
        this.lifter = lifter;
    }

    



}


[Serializable]
public class ArmManualMoveCommand {
    public float[] cmd;
    public double timestamp;
    public float gripperState = -1;
    public ArmManualMoveCommand() { timestamp = System.DateTime.Now.TimeOfDay.TotalMilliseconds; }
    public ArmManualMoveCommand(double timeOffset) {
        timestamp = System.DateTime.Now.TimeOfDay.TotalMilliseconds + timeOffset;
    }
}
[Serializable]
public class AgvInfo {
    public string id = Guid.NewGuid().ToString();
    public string name;
    public string ip;
    public bool autoMissions;


    public AgvInfo() { }
    public AgvInfo(string id, string name, string ip, bool autoMissions) {
        this.id = id;
        this.name = name;
        this.ip = ip;
        this.autoMissions = autoMissions;
    }
}


[Serializable]
public class AutoMissionConfig {
    public string agvId;
    public List<Automission> automissions = new List<Automission>();
    
}
[Serializable]
public class Automission {
    public string name;
    public string missionName;
    public bool enabled = true;

    public Condition condition = new Condition();

    [Serializable]
    public class Condition {
        public AutoMissionCondition compType;
        public string compRef;
        public CompareOperator compOperator;
        public string compValue;
    }

}

[Serializable]
public enum AutoMissionCondition {
    Startup,
    Battery,
    Idle,
    Variable,
}
[Serializable]
public class MapInfo {
    public string id;
    public string name;
    public Vector2 size;
    public Vector2Int resolution;
    public Vector2 offset;
}


[Serializable]
public class MapPreview {
    public string name;
    public string mapImageBase64;
}


[Serializable]
public class MapPosition {
    public string mapId;
    public string guid;
    public string name;
    public float x;
    public float y;
    public float r;
}

[Serializable]
public class MapPath {
    public string guid = Guid.NewGuid().ToString();
    public string mapId;
    public bool forward = true;
    public string p0;
    public string p1;
}

[Serializable]
public class MapPathPoint {
    public float x;
    public float y;
    public float r;
    public bool forward;
}


[Serializable]
public class MapMarker : MapPosition {
    public MapMarkerType markerType;

    public Vector2 offsetTranslation;
    public float offsetRotation;
    public Vector2 entryPos;

    public MapMarker() {
        entryPos = new Vector2(0, 1);
    }

    public bool isFrontMarker { get { return Mathf.Abs(offsetRotation - 180) < 90; } }
}
public enum MapMarkerType {
    Rack = 0,
    L = 1,
    VL = 2,
    LVL = 3,
    Charger = 4,
    Trailer = 5,
}
[Serializable]
public class Variable {
    public string name;
    public string value;

    public Variable() {
    }

    public Variable(string name, string value) {
        this.name = name;
        this.value = value;
    }
}

