using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;



[Serializable]
public abstract class EnvironmentObject : RobotComponent
{
    //public string environmentId;
    [Configurable]
    public string name;
    [Configurable]
    public long lastChange;
    [Configurable]
    public Vector3 position;
    [Configurable]
    public Vector3 rotation;

    public bool floored;

    public override void Initialize() {
        base.Initialize();
        lastChange = DateTime.Now.Ticks;
        transform.name = id;
        transform.localPosition = position;
        transform.localRotation = Quaternion.Euler(rotation);
    }

}

[Serializable]
public class MarkerRelativePosition : EnvironmentObject {
    public MarkerRelativePosition() {
        floored = true;
    }
    public void Update() {
        //transform.position = position;
        //transform.rotation = Quaternion.Euler(rotation);
    }
}

[Serializable]
public abstract class EnvironmentMarker : EnvironmentObject {

    public MarkerRelativePosition entryPosition;
    public MarkerRelativePosition targetPosition;

    public EnvironmentMarker() {
        floored = true;
    }
    // Start is called before the first frame update
    void Start() {

    }

    // Update is called once per frame
    void Update() {

    }
}
[EnvironmentObjectCreateMenuAttr("General/LVLMarker")]
public abstract class EnvironmentLVLMarker : EnvironmentMarker {

    public EnvironmentLVLMarker() {
        floored = true;
    }
    // Start is called before the first frame update
    void Start() {

    }

    // Update is called once per frame
    void Update() {

    }
}
[EnvironmentObjectCreateMenuAttr("General/StationMarker")]
public abstract class MobileStationMarker : EnvironmentMarker {

    public MobileStationMarker() {
        floored = true;
    }
    // Start is called before the first frame update
    void Start() {

    }

    // Update is called once per frame
    void Update() {

    }
}

[EnvironmentObjectCreateMenuAttr("General/Charger")]
public abstract class ChargerMarker : EnvironmentMarker {

    public ChargerMarker() {
        floored = true;
    }
    // Start is called before the first frame update
    void Start() {

    }

    // Update is called once per frame
    void Update() {

    }
}


[Serializable]
public class EnvironmentDoor : EnvironmentObject {
    public EnvironmentDoor() {
        floored = true;
    }
    public Vector3 knobPosition;
    // Start is called before the first frame update
    void Start() {

    }

    // Update is called once per frame
    void Update() {

    }
}



