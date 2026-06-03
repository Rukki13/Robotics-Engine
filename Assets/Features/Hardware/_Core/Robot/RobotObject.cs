using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TruOS.Features;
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
    [Configurable(permissionLevel = TruOS.Features.Configurable.PermissionLevel.Developer)]
    public string OwnerId;
    public bool Controllable = true;
    public bool Configurable = true;
    [Configurable(permissionLevel = TruOS.Features.Configurable.PermissionLevel.Developer)]
    public long LastChange;
    [Configurable(permissionLevel = TruOS.Features.Configurable.PermissionLevel.Developer)]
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