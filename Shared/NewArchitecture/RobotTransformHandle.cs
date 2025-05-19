using System;
using UnityEngine;
using UnityEngine.Events;

public class RobotTransformHandle : RobotBehaviour {


    [Configurable(Configurable.PermissionLevel.Developer)]
    public TransfromSpace transfromSpace;
    [Configurable(Configurable.PermissionLevel.Developer)]
    public RobotTransform relativeSpaceReference;

    [Configurable(Configurable.PermissionLevel.Developer)]
    public Vector3Bool translationConstraints = Vector3Bool.Enabled;
    [Configurable(Configurable.PermissionLevel.Developer)]
    public Vector3Bool rotationConstraints = Vector3Bool.Enabled;

    [Configurable(Configurable.PermissionLevel.Developer)]
    public bool delayed;
    [Configurable(Configurable.PermissionLevel.Developer)]
    public bool ghost;
    [Configurable(Configurable.PermissionLevel.Developer)]
    public bool floored;
    [Configurable(Configurable.PermissionLevel.Developer)]
    public bool constantSize;
    [Configurable(Configurable.PermissionLevel.Developer)]
    public float size = 1;
    public RobotTransfromHandleModel transformHandleModel;


    [System.Flags]
    public enum TransfromSpace {
        Local,
        Global,
        Relative,
    }


    public bool active;

    public void Activate() {
        active = true;
        transformHandleModel = Instantiate(EnvironmentView.main.transformHandleModel);
        transformHandleModel.Initialize(this);
    }

    public void Deactivate() {
        active = false;
        Destroy(transformHandleModel.gameObject);
       
    }

    [Configurable(Configurable.PermissionLevel.Developer)]
    public RobotEvent<RobotTransformHandle> onChangeEvent;
    public void OnChange() {
        if(onChangeEvent.listeners.Count > 0) {
            onChangeEvent.Invoke(this);
        } else {

        }
    }
    


    private void Update() {
        
        if (active) {
            
         
            //if (onChange.GetPersistentEventCount() == 0) {
            //
            //} else {
            //
            //}
        }
    }

}
[Serializable]
public struct Vector3Bool {
    public bool x;
    public bool y;
    public bool z;

    public readonly static Vector3Bool Enabled = new Vector3Bool(true, true, true);
    public readonly static Vector3Bool Disabled = new Vector3Bool(false, false, false);

    public Vector3Bool(bool x, bool y, bool z) {
        this.x = x;
        this.y = y;
        this.z = z;
    }
}
