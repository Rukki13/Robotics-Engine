using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;


public enum OperationState
{
    Off,
    Connecting,
    Initializing,
    Ready,
    Fault,
}

public abstract class RobotObject : MonoBehaviour
{
    public RobotTransform _robotTransform;
    public RobotTransform robotTransform { get { return _robotTransform; } }

    [SerializeField]
    protected OperationState _operationState;
    public OperationState operationState { get { return _operationState; } protected set { _operationState = value; } }


    [Configurable]
    public string name;

    public string id = Guid.NewGuid().ToString();


    [Configurable(permissionLevel = Configurable.PermissionLevel.Developer)]
    public string ownerId;

    [SerializeField]
    private Ownership _ownership;
    public Ownership ownership { get { _ownership = OwnerShipManager.GetOwnership(this); return _ownership == Ownership.Undefined ? throw new Exception("Ownership not defined!") : _ownership; } }

    [Configurable]
    public long lastChange;
    public bool controllable = true;
    public bool configurable = true;

    [Configurable(permissionLevel = Configurable.PermissionLevel.Developer)]
    public int initializationOrder;


    public RobotObject()
    {
        id = GetType().FullName + Guid.NewGuid().ToString();
        name = GetType().Name;
    }


    public virtual void Initialize()
    {
        _robotTransform = GetComponent<RobotTransform>();
        if (_robotTransform == null)
        {
            Debug.LogError("Could not find a robottransform attached!");
        }
        _ownership = OwnerShipManager.GetOwnership(this);
        lastChange = DateTime.Now.Ticks;

        var persistentFields = this.GetType().GetFields().Where(val => val.GetCustomAttribute(typeof(Persistent)) != null).ToArray();
        //todo load persistent values But in configuartionmanager
    }

    protected virtual void OnDisable()
    {
        RealtimeControllManager.main?.RemoveFromRealtimeInfo(this);
    }

    public virtual void OnReltimeUpdate()
    {

    }

    public bool isDirty;
    public virtual void SetDirty()
    {
        lock (EnvironmentManager.main.activeEnvironment.dirtyObjects)
        {
            if (!isDirty)
            {
                isDirty = true;
                EnvironmentManager.main.activeEnvironment.dirtyObjects.Add(this);
                try { OnSetDirty(); } catch (Exception e) { Debug.LogException(e); }
            }
        }
    }

    protected virtual void OnSetDirty()
    {

    }


    protected virtual void Update()
    {

    }

    protected virtual void OnEnable()
    {

    }

    protected virtual void OnDestroy()
    {

    }

    protected virtual void OnApplicationQuit()
    {

    }

}


public abstract class RobotBehaviour : RobotObject
{

    [Realtime(Realtime.RealtimeLevel.Always)]
    public List<string> errors = new List<string>();
    //[Serializable]
    //public class ComponentError {
    //    public string code;
    //    public string message;
    //
    //    public ComponentError() {
    //    }
    //
    //    public ComponentError(string code, string message) {
    //        this.code = code;
    //        this.message = message;
    //    }
    //}

    public override void Initialize()
    {
        base.Initialize();
        _robotTransform = GetComponent<RobotTransform>();
        _robotTransform._AddRobotComponent(this);
        RealtimeControllManager.main?.AddRealtimeInfo(this);

    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        _robotTransform?._RemoveRobotComponent(this);
    }



    public virtual void StopExecution()
    {

    }
}

public class RobotDevice : RobotBehaviour
{
    [Configurable]
    public Driver driver;
}
