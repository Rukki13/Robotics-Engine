using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TruOS.Shared;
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

    #region Serialized Fields
    [SerializeField] protected OperationState _operationState;
    [SerializeField] private Ownership _ownership;
    #endregion

    #region Public Properties
    public OperationState OperationState { get { return _operationState; } protected set { _operationState = value; } }
    public Ownership Ownership { get { _ownership = OwnerShipManager.GetOwnership(this); return _ownership == Ownership.Undefined ? throw new("Ownership not defined!") : _ownership; } }
    #endregion

    #region Public Fields
    [Configurable]
    public string Name
    {
        get { return gameObject.name; }
        set
        {
            gameObject.name = value;
            SetDirty();
        }
    }
    public string Id = null;
    [Configurable(permissionLevel = TruOS.Shared.Configurable.PermissionLevel.Developer)]
    public string OwnerId;
    public bool Controllable = true;
    public bool Configurable = true;
    [Configurable(permissionLevel = TruOS.Shared.Configurable.PermissionLevel.Developer)]
    public long LastChange;
    [Configurable(permissionLevel = TruOS.Shared.Configurable.PermissionLevel.Developer)]
    public int InitializationOrder;
    public bool IsDirty;
    #endregion

    #region Unity Lifecycle
    protected virtual void Update()
    { }

    protected virtual void OnEnable()
    { }

    protected virtual void OnDisable()
    {
        if (RealtimeControllManager.main)
            RealtimeControllManager.main.RemoveFromRealtimeInfo(this);
    }

    protected virtual void OnDestroy()
    { }

    protected virtual void OnApplicationQuit()
    { }
    #endregion

    public RobotObject()
    {

    }

    public virtual void Initialize()
    {
        Id ??= GetType().FullName + Guid.NewGuid().ToString();
        Name ??= GetType().Name;

        _robotTransform = GetComponent<RobotTransform>();
        if (_robotTransform == null)
        {
            Debug.LogError("Could not find a robottransform attached!");
        }
        // _ownership = OwnerShipManager.GetOwnership(this);
        _ownership = Ownership.Local;
        LastChange = DateTime.Now.Ticks;

        FieldInfo[] persistentFields = this.GetType().GetFields().Where(val => val.GetCustomAttribute(typeof(Persistent)) != null).ToArray();
        //todo load persistent values But in configuartionmanager
    }

    public virtual void OnReltimeUpdate()
    { }

    public virtual void SetDirty()
    {
        lock (EnvironmentManager.main.activeEnvironment.dirtyObjects)
        {
            if (!IsDirty)
            {
                IsDirty = true;
                EnvironmentManager.main.activeEnvironment.dirtyObjects.Add(this);
                try { OnSetDirty(); } catch (Exception e) { Debug.LogException(e); }
            }
        }
    }

    protected virtual void OnSetDirty()
    { }
}


[Serializable]
public class RobotError
{
    public string id;
    public RobotBehaviour behaviour;
    public string message;
    public string details;

    public bool cleared { get { return _cleared; } }
    Action onClear;
    public RobotError()
    {

    }
    public RobotError(RobotBehaviour behaviour, Exception e, Action onClear = null) : this(behaviour, e.Message, e.StackTrace, onClear)
    {
    }
    public RobotError(RobotBehaviour behaviour, string message, string details, Action onClear = null)
    {
        id = Guid.NewGuid().ToString();
        this.behaviour = behaviour;
        this.message = message;
        this.details = details;
        this.onClear = onClear;
        behaviour.ConfigurationRoot.errors.Add(this);
    }
    bool _cleared;
    public void Clear()
    {
        if (!_cleared)
        {
            _cleared = true;
            behaviour.ConfigurationRoot.errors.Remove(this);
            onClear?.Invoke();
        }
    }
}
public abstract class RobotBehaviour : RobotObject
{
    private RobotConrigurationRoot _conrigurationRoot;
    public RobotConrigurationRoot ConfigurationRoot { get { return _conrigurationRoot; } }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        _robotTransform?._RemoveRobotComponent(this);
    }

    public override void Initialize()
    {
        base.Initialize();

        if (RealtimeControllManager.main)
            RealtimeControllManager.main.AddRealtimeInfo(this);
        if (_robotTransform)
            _robotTransform._AddRobotComponent(this);
        _conrigurationRoot = robotTransform.FindComponentInParents<RobotConrigurationRoot>();
    }

    public virtual void StopExecution()
    { }
}

public class RobotDevice : RobotBehaviour
{
    [Configurable]
    public Driver driver;
}
