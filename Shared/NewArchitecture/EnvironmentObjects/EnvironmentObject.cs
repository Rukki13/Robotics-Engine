using Newtonsoft.Json.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;



[Serializable]
public abstract class EnvironmentObject : RobotBehaviour {

    public override void Initialize() {
        base.Initialize();
    }
}


[Serializable]
public abstract class EnvironmentObject2D : EnvironmentObject {
    


    [Configurable]
    public Vector2 position { get { return robotTransform.localPosition.AsVector2(); } set{ robotTransform.localPosition = value.AsVector3(); } }
    [Configurable]
    public float rotation { get { return robotTransform.localRotation.eulerAngles.y; } set{ robotTransform.localRotation = Quaternion.Euler(0, value, 0); } }


   

    public override void Initialize() {
        base.Initialize();
        lastChange = DateTime.Now.Ticks;
        //transform.name = id;
        transform.localPosition = position.AsVector3();
        transform.localRotation = Quaternion.Euler(0,rotation,0);
    }
}

[Serializable]
public abstract class EnvironmentObject3D : EnvironmentObject {

    [Configurable]
    public Vector3 position { get { return robotTransform.localPosition; } set { robotTransform.localPosition = value; } }
    [Configurable]
    public Vector3 rotation { get { return robotTransform.localRotation.eulerAngles; } set { robotTransform.localRotation = Quaternion.Euler(value); } }


    public override void Initialize() {
        base.Initialize();
        lastChange = DateTime.Now.Ticks;
        transform.name = id;
        transform.localPosition = position;
        transform.localRotation = Quaternion.Euler(rotation);
    }
}

[Serializable]
public class MarkerRelativePosition : EnvironmentObject2D {
    public MarkerRelativePosition() {
        
    }
    public void Update() {
        //transform.position = position;
        //transform.rotation = Quaternion.Euler(rotation);
    }
}

[Serializable]
public abstract class EnvironmentMarker : EnvironmentObject2D {

    public MarkerRelativePosition entryPosition;
    public MarkerRelativePosition targetPosition;

    public EnvironmentMarker() {
       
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
    }
    // Start is called before the first frame update
    void Start() {

    }

    // Update is called once per frame
    void Update() {

    }
}


[Serializable]
public class EnvironmentDoor : EnvironmentObject2D {
    public EnvironmentDoor() {
    }
    public Vector3 knobPosition;
    // Start is called before the first frame update
    void Start() {

    }

    // Update is called once per frame
    void Update() {

    }
}



