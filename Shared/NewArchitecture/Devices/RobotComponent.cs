using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using UnityEngine;

public abstract class RobotComponent : MonoBehaviour {

    public RobotTransform _robotTransform;
    public RobotTransform robotTransform { get { return _robotTransform; } }


    //public string environmentId;
    [Configurable(permissionLevel = Configurable.PermissionLevel.Developer)]
    public string ownerId;
    [SerializeField]
    private Ownership _ownership;
    public Ownership ownership { get { _ownership = OwnerShipManager.GetOwnership(this); return _ownership == Ownership.Undefined ? throw new Exception("Ownership not defined!") : _ownership; } }
    public string id = Guid.NewGuid().ToString();


    [Configurable]
    public string name;
    [Configurable]
    public long lastChange;
    public bool controllable = true;
    public bool configurable = true;
    [Configurable(permissionLevel = Configurable.PermissionLevel.Developer)]
    public int initializationOrder;
    public RobotComponent() {
        id = GetType().FullName + Guid.NewGuid().ToString();
    }

    public virtual void Initialize() {
        _robotTransform = GetComponent<RobotTransform>();
        if(_robotTransform == null) {
            Debug.LogError("Could not find a robottransform attached!");
        }
        _ownership = OwnerShipManager.GetOwnership(this);
        lastChange = DateTime.Now.Ticks;

        RealtimeControllManager.main?.AddRealtimeInfo(this);



    }

    protected virtual void Update() {

    }

    protected virtual void OnEnable() {
        var persistentFields = this.GetType().GetFields().Where(val => val.GetCustomAttribute(typeof(Persistent)) != null).ToArray();
        //todo load persistent values

    }



    protected virtual void OnDisable() {
        RealtimeControllManager.main?.RemoveFromRealtimeInfo(this);

    }

    public virtual void OnReltimeUpdate() {

    }

    public bool isDirty;
    public virtual void SetDirty() {
        lock (EnvironmentManager.main.activeEnvironment.dirtyComponents) {
            if (!isDirty) {
                isDirty = true;
                EnvironmentManager.main.activeEnvironment.dirtyComponents.Add(this);
                try { OnSetDirty(); }catch(Exception e) { Debug.LogException(e); }
            }
        }
    }

    protected virtual void OnSetDirty() {

    }



    protected virtual void OnDestroy() {

    }

    protected virtual void OnApplicationQuit() {

    }

}


public abstract class RobotBehaviour : RobotComponent {





    public override void Initialize() {
        base.Initialize();
        _robotTransform = GetComponent<RobotTransform>();
        _robotTransform._AddRobotComponent(this);
    }

    protected override void OnDestroy() {
        base.OnDestroy();
        _robotTransform?._RemoveRobotComponent(this);
    }



    public virtual void StopExecution() {

    }


}

public class RobotDevice : RobotBehaviour {


    [Configurable]
    public Driver driver;

    public DeviceState deviceState;
    public enum DeviceState {
        Off,
        Initializing,
        Ready,
        Fault,
    }





    public List<ComponentError> errors = new List<ComponentError>();
    [Serializable]
    public class ComponentError {
        public string code;
        public string message;

        public ComponentError() {
        }

        public ComponentError(string code, string message) {
            this.code = code;
            this.message = message;
        }
    }
}
