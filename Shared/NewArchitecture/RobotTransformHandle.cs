using System;
using TruOS.Shared;

public class RobotTransformHandle : RobotBehaviour
{
    [Configurable(TruOS.Shared.Configurable.PermissionLevel.Developer)]
    public TransfromSpace transfromSpace;
    [Configurable(TruOS.Shared.Configurable.PermissionLevel.Developer)]
    public RobotTransform relativeSpaceReference;

    [Configurable(TruOS.Shared.Configurable.PermissionLevel.Developer)]
    public Vector3Bool translationConstraints = Vector3Bool.Enabled;
    [Configurable(TruOS.Shared.Configurable.PermissionLevel.Developer)]
    public Vector3Bool rotationConstraints = Vector3Bool.Enabled;

    [Configurable(TruOS.Shared.Configurable.PermissionLevel.Developer)]
    public bool delayed;
    [Configurable(TruOS.Shared.Configurable.PermissionLevel.Developer)]
    public bool ghost;
    [Configurable(TruOS.Shared.Configurable.PermissionLevel.Developer)]
    public bool floored;
    [Configurable(TruOS.Shared.Configurable.PermissionLevel.Developer)]
    public bool constantSize;
    [Configurable(TruOS.Shared.Configurable.PermissionLevel.Developer)]
    public float size = 1;
    public RobotTransfromHandleModel transformHandleModel;

    [Flags]
    public enum TransfromSpace
    {
        Local,
        Global,
        Relative,
    }

    public bool active;

    public void Activate()
    {
        active = true;
        transformHandleModel = Instantiate(EnvironmentView.main.transformHandleModel);
        transformHandleModel.Initialize(this);
    }

    public void Deactivate()
    {
        active = false;
        Destroy(transformHandleModel.gameObject);

    }

    [Configurable(TruOS.Shared.Configurable.PermissionLevel.Developer)]
    public RobotEvent<RobotTransformHandle> onChangeEvent;
    public void OnChange()
    {
        if (onChangeEvent.listeners.Count > 0)
        {
            onChangeEvent.Invoke(this);
        }
    }
}

[Serializable]
public struct Vector3Bool
{
    public bool x;
    public bool y;
    public bool z;

    public readonly static Vector3Bool Enabled = new Vector3Bool(true, true, true);
    public readonly static Vector3Bool Disabled = new Vector3Bool(false, false, false);

    public Vector3Bool(bool x, bool y, bool z)
    {
        this.x = x;
        this.y = y;
        this.z = z;
    }
}
