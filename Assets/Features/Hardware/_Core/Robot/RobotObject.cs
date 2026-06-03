using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TruOS.Features;
using TruOS.Shared;
using UnityEngine;
using static TruOS.Shared.Configurable;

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
    #endregion

    #region Public Properties
    public OperationState OperationState { get { return _operationState; } protected set { _operationState = value; } }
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
    [Configurable(permissionLevel = PermissionLevel.Developer)]
    public string OwnerId;
    public bool Controllable = true;
    public bool Configurable = true;
    [Configurable(permissionLevel = PermissionLevel.Developer)]
    public long LastChange;
    [Configurable(permissionLevel = PermissionLevel.Developer)]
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
        LastChange = DateTime.Now.Ticks;

        FieldInfo[] persistentFields = this.GetType().GetFields().Where(val => val.GetCustomAttribute(typeof(Persistent)) != null).ToArray();
        //todo load persistent values But in configuartionmanager
    }

    public virtual void OnReltimeUpdate()
    { }

    public virtual void SetDirty()
    {

    }

    protected virtual void OnSetDirty()
    { }
}