using System;
using TruOS.Shared;
using UnityEngine;

[Serializable]
public abstract class EnvironmentObject : RobotBehaviour
{
    [Configurable]
    public bool movableInEnvironment = true;

    public override void Initialize()
    {
        base.Initialize();
    }
}


[Serializable]
public abstract class EnvironmentObject2D : EnvironmentObject
{
    [Configurable]
    public Vector2 position { get { return robotTransform.localPosition.AsVector2(); } set { robotTransform.localPosition = value.AsVector3(); } }
    [Configurable]
    public float rotation { get { return robotTransform.localRotation.eulerAngles.y; } set { robotTransform.localRotation = Quaternion.Euler(0, value, 0); } }

    public override void Initialize()
    {
        base.Initialize();
        LastChange = DateTime.Now.Ticks;
    }

    protected override void OnSetDirty()
    {
        base.OnSetDirty();
        robotTransform.SetDirty();
    }
}

[Serializable]
public abstract class EnvironmentObject3D : EnvironmentObject
{
    [Configurable]
    public Vector3 position { get { return robotTransform.localPosition; } set { robotTransform.localPosition = value; } }
    [Configurable]
    public Vector3 rotation { get { return robotTransform.localRotation.eulerAngles; } set { robotTransform.localRotation = Quaternion.Euler(value); } }

    public override void Initialize()
    {
        base.Initialize();
        LastChange = DateTime.Now.Ticks;
        transform.name = Id;
        transform.localPosition = position;
        transform.localRotation = Quaternion.Euler(rotation);
    }

    protected override void OnSetDirty()
    {
        base.OnSetDirty();
        robotTransform.SetDirty();
    }
}

[Serializable]
public abstract class EnvironmentMarker : EnvironmentObject2D
{
    [Configurable]
    public EnvironmentMarkerRelativePosition entryPosition;
    [Configurable]
    public EnvironmentMarkerRelativePosition targetPosition;

    public EnvironmentMarker()
    {

    }
}

[EnvironmentObjectCreateMenuAttr("General/StationMarker")]
public class MobileStationMarker : EnvironmentMarker
{
    public MobileStationMarker()
    {
    }
}


[Serializable]
public class EnvironmentDoor : EnvironmentObject2D
{
    public EnvironmentDoor()
    {
    }
    public Vector3 knobPosition;
}




