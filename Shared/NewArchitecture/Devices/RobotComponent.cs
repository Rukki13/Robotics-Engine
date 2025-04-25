using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using UnityEngine;

public class RobotComponent : MonoBehaviour
{
    public string id = Guid.NewGuid().ToString();
    public bool controllable = true;
    public bool configurable = true;
    [Configurable(permissionLevel = Configurable.PermissionLevel.Developer)]
    public int initializationOrder;
    public RobotComponent() {
        id = GetType().FullName + Guid.NewGuid().ToString();
    }

    public virtual void Initialize() {
        RealtimeControllManager.main?.AddRealtimeInfo(this);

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

}

public class RobotDevice : RobotComponent {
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
