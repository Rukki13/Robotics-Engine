using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using UnityEngine;

public abstract class RobotComponent : MonoBehaviour {
    
    protected RobotTransform _robotTransform;
    public RobotTransform robotTransform { get { if (_robotTransform == null) { _robotTransform = GetComponent<RobotTransform>(); } return _robotTransform; } }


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
            }
        }
    }



    public virtual void OnDestroy() {
        
    }
}



public abstract class RobotBehaviour : RobotComponent {

    public override void Initialize() {
        base.Initialize();
        _robotTransform = GetComponent<RobotTransform>();
        _robotTransform._AddRobotComponent(this);
    }

    public override void OnDestroy() {
        base.OnDestroy();
        _robotTransform._RemoveRobotComponent(this);
    }
}

public class RobotDevice : RobotBehaviour {
    [Configurable]
    public RobotComponent driver;

    public ComponentState state;
    public enum ComponentState {
        NotReadyToSwitchOn,
        SwitchOnDisabled,
        ReadyToSwitchOn,
        SwitchedOn,
        OperationEnabled,
        QuickStopActive,
        FaultReactionActive,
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
