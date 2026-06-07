using System;
using System.Threading.Tasks;
using TruOS.Features.Utilities.Logging;
using TruOS.Features.Drivers.Fairino;
using UnityEngine;
using TruOS.Features;
using TruOS.Features.Utilities.Connections;
using TruOS.Features.Hardware.RoboticArms;
using TruOS.Shared;

/// <summary>
/// Robot operating mode.
/// </summary>
public enum RobotOperatingMode
{
    /// <summary>Accepts movement commands from SDK/external control.</summary>
    Auto = 0,
    /// <summary>Accepts movement from teach pendant only.</summary>
    Manual = 1
}

/// <summary>
/// Robot motion state.
/// </summary>
public enum RobotMotionState
{
    /// <summary>No active motion.</summary>
    Stopped = 1,
    /// <summary>Executing a motion command.</summary>
    Running = 2,
    /// <summary>Motion paused, can be resumed.</summary>
    Paused = 3,
    /// <summary>Drag-teach mode active (manual guidance).</summary>
    Dragging = 4
}

/// <summary>
/// Robot program execution state.
/// </summary>
public enum RobotProgramState
{
    /// <summary>No program running.</summary>
    Stopped = 1,
    /// <summary>Program executing.</summary>
    Running = 2,
    /// <summary>Program paused, can be resumed.</summary>
    Paused = 3
}

/// <summary>
/// JOG coordinate reference frame.
/// </summary>
public enum JogRefFrame
{
    /// <summary>Move individual joints directly.</summary>
    Joint = 0,
    /// <summary>Move in the robot's base coordinate frame.</summary>
    Base = 2,
    /// <summary>Move relative to the current tool frame.</summary>
    Tool = 4,
    /// <summary>Move relative to the active workpiece frame.</summary>
    Workpiece = 8
}

/// <summary>
/// Axis for JOG movement.
/// </summary>
public enum JogAxis
{
    /// <summary>X translation or Joint 1.</summary>
    X_J1 = 1,
    /// <summary>Y translation or Joint 2.</summary>
    Y_J2 = 2,
    /// <summary>Z translation or Joint 3.</summary>
    Z_J3 = 3,
    /// <summary>Rotation about X or Joint 4.</summary>
    RX_J4 = 4,
    /// <summary>Rotation about Y or Joint 5.</summary>
    RY_J5 = 5,
    /// <summary>Rotation about Z or Joint 6.</summary>
    RZ_J6 = 6
}

/// <summary>
/// Driver for the Fairino FR20 V6.0 collaborative robot.
/// Connection is managed via the Fairino SDK's Robot class, which uses
/// three communication channels, each tracked by a <see cref="ManagedConnection"/>:
///   - State streaming (port 20004) — real-time robot state
///   - Instant commands (port 8080) — StopMotion and similar
///   - XML-RPC (port 20003) — JOG, Mode, Enable, movement commands
/// </summary>
public class FairinoFR20Driver : Driver, IArmDriver
{
    #region Serialized Fields

    [Header("Connection")]
    [Configurable]
    public string _robotIp = "192.168.58.2";
    [Configurable]
    public bool _connectOnStart = true;

    [Header("Reconnection Policy")]
    [Configurable]
    public ManagedConnection.Policy _reconnectionPolicy = new()
    {
        MaxRetries = 5,
        RetryDelay = 3f,
        BackoffMultiplier = 1.5f,
        MaxRetryDelay = 30f,
        HeartbeatTimeout = 0f,
    };

    [Header("State Polling")]
    [UnityEngine.Tooltip("How many times per second to poll the state struct and fire events.")]
    [Configurable]
    public int _stateUpdateRate = 30;

    [Header("Defaults")]
    [Configurable]
    public float _defaultJogVelocity = 20f;
    [Configurable]
    public float _defaultJogAcceleration = 100f;

    [Header("Logging")]
    [SerializeField] private MyLogger<FairinoFR20Driver> _logger;

    #endregion

    #region Public Properties

    /// <summary>Whether all communication channels are connected.</summary>
    public bool IsConnected => _robot != null && _robot.IsFullyConnected();

    /// <summary>Whether the state channel is connected.</summary>
    public bool IsStateConnected => _robot?.StateConnection?.IsConnected ?? false;

    /// <summary>Whether the command channel is connected.</summary>
    public bool IsCommandConnected => _robot?.CommandConnection?.IsConnected ?? false;

    /// <summary>Whether the RPC channel is connected.</summary>
    public bool IsRpcConnected => _robot?.RpcConnection?.IsConnected ?? false;

    /// <summary>Current joint positions in degrees (6 joints).</summary>
    public float[] Angles { get; private set; } = new float[6];

    /// <summary>Current joint torques (6 joints).</summary>
    public double[] JointTorques { get; private set; } = new double[6];

    /// <summary>Current joint velocities in deg/s (6 joints).</summary>
    public double[] JointVelocities { get; private set; } = new double[6];

    /// <summary>Robot mode: Auto or Manual.</summary>
    public RobotOperatingMode OperatingMode { get; private set; }

    /// <summary>Robot motion state.</summary>
    public RobotMotionState MotionState { get; private set; }

    /// <summary>Program execution state.</summary>
    public RobotProgramState ProgramState { get; private set; }

    /// <summary>Current main error code (0 = no error).</summary>
    public int MainErrorCode { get; private set; }

    /// <summary>Current sub error code (0 = no error).</summary>
    public int SubErrorCode { get; private set; }

    /// <summary>Whether the robot has any active error.</summary>
    public bool HasError => MainErrorCode != 0 || SubErrorCode != 0;

    /// <summary>Whether the robot is enabled (servo on).</summary>
    public bool IsEnabled { get; private set; }

    /// <summary>Whether an emergency stop is active.</summary>
    public bool IsEmergencyStopped { get; private set; }

    /// <summary>Whether a collision was detected.</summary>
    public bool IsCollisionDetected { get; private set; }

    /// <summary>Whether the robot has reached its target (motion done).</summary>
    public bool IsMotionDone { get; private set; }

    /// <summary>Whether a safety stop signal is active.</summary>
    public bool IsSafetyStopped { get; private set; }

    #endregion

    #region Events

    /// <summary>Fired every state update with current joint positions (deg) and TCP pose.</summary>
    public event Action<float[], Vector3, Vector3> OnStateUpdated;

    /// <summary>Fired when an error occurs (main_code, sub_code). Not fired for code 0.</summary>
    public event Action<int, int> OnError;

    /// <summary>Fired when the error clears (transitions from error to no error).</summary>
    public event Action OnErrorCleared;

    /// <summary>Fired when emergency stop state changes.</summary>
    public event Action<bool> OnEmergencyStopChanged;

    /// <summary>Fired when collision detection state changes.</summary>
    public event Action<bool> OnCollisionDetected;

    /// <summary>Fired when any connection channel state changes. Args: (channelName, oldState, newState).</summary>
    public event Action<string, ManagedConnection.State, ManagedConnection.State> OnConnectionStateChanged;

    /// <summary>Fired when robot motion completes (motion_done transitions to 1).</summary>
    public event Action OnMotionDone;

    /// <summary>Fired when robot mode changes.</summary>
    public event Action<RobotOperatingMode> OnModeChanged;

    /// <summary>Fired when program execution state changes.</summary>
    public event Action<RobotProgramState> OnProgramStateChanged;

    #endregion

    #region Private Fields

    private Robot _robot;
    private float _stateUpdateInterval;
    private float _timeSinceLastUpdate;
    private float _noConnectionLogTimer;

    private int _prevMainErrorCode;
    private int _prevSubErrorCode;
    private bool _prevEmergencyStop;
    private bool _prevCollision;
    private int _prevMotionDone;
    private RobotOperatingMode _prevRobotMode = (RobotOperatingMode)(-1);
    private RobotProgramState _prevProgramState = (RobotProgramState)(-1);

    private ArmDevice _armDevice;

    // Background connection result fields
    private volatile bool _connectFinished;
    private volatile bool _connectSuccess;
    private volatile int _connectError;
    private volatile Exception _connectException;

    #endregion

    #region Lifecycle

    public override void Initialize()
    {
        try { base.Initialize(); }
        catch (Exception e) { Debug.LogWarning($"Base initialization incomplete (missing RobotTransform): {e.Message}"); }

        _logger ??= new MyLogger<FairinoFR20Driver>();

        if (_connectOnStart)
            Connect();
    }

    protected override void Update()
    {
        base.Update();

        if (_connectFinished)
        {
            _connectFinished = false;
            IsConnecting = false;
            HandleConnectResult();

            // Diagnostic: if connection "failed" but _robot is non-null, something is very wrong
            if (OperationState == OperationState.Fault && _robot != null)
                _logger.LogWarning($"BUG: operationState is Fault but _robot is non-null (IsFullyConnected={_robot.IsFullyConnected()})");
        }

        if (_robot == null)
        {
            _noConnectionLogTimer += Time.unscaledDeltaTime;
            if (_noConnectionLogTimer >= 2f)
            {
                _noConnectionLogTimer = 0f;
            }
            return;
        }

        _timeSinceLastUpdate += Time.unscaledDeltaTime;
        if (_timeSinceLastUpdate < _stateUpdateInterval) return;
        _timeSinceLastUpdate = 0f;

        PollState();
    }

    protected override void OnDestroy()
    {
        Disconnect();
        base.OnDestroy();
    }

    protected override void OnApplicationQuit()
    {
        Disconnect();
        base.OnApplicationQuit();
    }

    #endregion

    #region Public Methods

    /// <summary>Whether a connection attempt is currently in progress.</summary>
    public bool IsConnecting { get; private set; }

    public Vector3 TcpPosition { get; private set; }

    public Vector3 TcpEuler { get; private set; }

    /// <summary>
    /// Start connecting to the robot controller at the configured IP.
    /// The blocking SDK call runs on a background thread.
    /// </summary>
    public void Connect()
    {
        if (IsConnected)
        {
            _logger.LogWarning($"Already connected.");
            return;
        }

        if (IsConnecting)
        {
            _logger.LogWarning($"Connection already in progress.");
            return;
        }

        // Ensure any leftover state from a previous session is cleaned up.
        // This handles the case where Unity domain reload is disabled or
        // the previous CloseRPC didn't fully complete before the process was killed.
        if (_robot != null)
        {
            _logger.LogWarning("Cleaning up stale Robot instance from previous session.");
            try { _robot.CloseRPC(); } catch { }
            _robot = null;
        }

        // Reset volatile handshake fields in case they're stale
        _connectFinished = false;
        _connectSuccess = false;
        _connectError = 0;
        _connectException = null;

        _stateUpdateInterval = 1f / _stateUpdateRate;
        IsConnecting = true;
        OperationState = OperationState.Connecting;

        Task.Run(() =>
        {
            try
            {
                var robot = new Robot();
                robot.SetReconnectPolicy(_reconnectionPolicy);

                _logger.Log($"Connecting to {_robotIp}...");
                int result = robot.RPC(_robotIp);

                if (result == 0)
                {
                    _robot = robot;
                    _connectSuccess = true;
                }
                else
                {
                    _connectError = result;
                    _logger.LogError($"RPC() returned {result}, cleaning up.");
                    try { robot.CloseRPC(); } catch { }
                }
            }
            catch (Exception e)
            {
                _connectException = e;
            }
            finally
            {
                _connectFinished = true;
            }
        });
    }

    /// <summary>
    /// Disconnect from the robot controller.
    /// </summary>
    public void Disconnect()
    {
        // Cancel any in-progress connection attempt
        IsConnecting = false;

        if (_robot != null)
        {
            _logger.Log($"Disconnecting from {_robotIp}...");
            _robot.CloseRPC();
            _logger.Log($"Disconnected.");
        }

        _robot = null;
        _connectFinished = false;
        _connectSuccess = false;
        _connectError = 0;
        _connectException = null;
        OperationState = OperationState.Off;
    }

    /// <summary>
    /// Switch robot to auto mode, clear errors, and enable servos.
    /// Call this before sending any movement commands.
    /// </summary>
    public int PrepareForMotion()
    {
        if (!EnsureConnected()) return -1;

        int err = _robot.ResetAllError();
        if (err != 0)
        {
            _logger.LogError($"ResetAllError failed: {RobotErrorHelper.Describe(err)}");
            return err;
        }

        err = _robot.Mode(0);
        if (err != 0)
        {
            _logger.LogError($"Mode(Auto) failed: {RobotErrorHelper.Describe(err)}");
            return err;
        }

        err = _robot.RobotEnable(1);
        if (err != 0)
        {
            _logger.LogError($"RobotEnable failed: {RobotErrorHelper.Describe(err)}");
            return err;
        }

        return 0;
    }

    /// <summary>
    /// Jog a single axis by a specified distance (mm or deg).
    /// </summary>
    public int Jog(JogRefFrame refFrame, JogAxis axis, double distance, float vel = -1f, float acc = -1f)
    {
        if (!EnsureConnected()) return -1;

        if (vel < 0) vel = _defaultJogVelocity;
        if (acc < 0) acc = _defaultJogAcceleration;

        int dir = distance >= 0 ? 1 : 0;
        float absDist = (float)Math.Abs(distance);

        return _robot.StartJOG((int)refFrame, (int)axis, dir, vel, acc, absDist);
    }

    /// <summary>
    /// Move TCP by offsets in base coordinates (mm).
    /// </summary>
    public int MoveTCPOffset(double dx, double dy, double dz, float vel = -1f, float acc = -1f)
    {
        if (!EnsureConnected()) return -1;

        if (vel < 0) vel = _defaultJogVelocity;
        if (acc < 0) acc = _defaultJogAcceleration;

        return _robot.MoveTCPOffset(dx, dy, dz, vel, acc);
    }

    /// <summary>
    /// Immediately stop all JOG motion.
    /// </summary>
    public int StopJOG()
    {
        if (!EnsureConnected()) return -1;
        return _robot.ImmStopJOG();
    }

    /// <summary>
    /// Stop all robot motion (uses the instant command channel).
    /// </summary>
    public int StopMotion()
    {
        if (!EnsureConnected()) return -1;
        return _robot.StopMotion();
    }

    /// <summary>
    /// Clear all robot errors.
    /// </summary>
    public int ResetErrors()
    {
        if (!EnsureConnected()) return -1;
        return _robot.ResetAllError();
    }

    /// <summary>
    /// Enable or disable the robot servos.
    /// </summary>
    public int SetEnabled(bool enabled)
    {
        if (!EnsureConnected()) return -1;
        return _robot.RobotEnable(enabled ? (byte)1 : (byte)0);
    }

    /// <summary>
    /// Switch robot operating mode.
    /// </summary>
    public int SetMode(RobotOperatingMode mode)
    {
        if (!EnsureConnected()) return -1;
        return _robot.Mode((int)mode);
    }

    /// <summary>
    /// Start or resume program execution.
    /// </summary>
    public int ProgramRun()
    {
        if (!EnsureConnected()) return -1;
        return _robot.ProgramRun();
    }

    /// <summary>
    /// Pause the currently running program.
    /// </summary>
    public int ProgramPause()
    {
        if (!EnsureConnected()) return -1;
        return _robot.ProgramPause();
    }

    /// <summary>
    /// Stop program execution.
    /// </summary>
    public int ProgramStop()
    {
        if (!EnsureConnected()) return -1;
        return _robot.ProgramStop();
    }

    /// <summary>
    /// Get direct access to the underlying Robot SDK instance for advanced operations.
    /// </summary>
    public Robot GetRobotSDK() => _robot;

    #endregion

    #region Exported Program Functions

    [ExportFunction("Jog Axis")]
    public void ExportJog(
        [ExportParameter("Frame")] JogRefFrame refFrame,
        [ExportParameter("Axis")] JogAxis axis,
        [ExportParameter("Distance (mm/deg)")] float distance,
        [ExportParameter("Velocity", detail = true, defaultValue = 20f)] float velocity,
        [ExportParameter("Acceleration", detail = true, defaultValue = 100f)] float acceleration)
    {
        int err = PrepareForMotion();
        if (err != 0) return;

        float vel = velocity > 0 ? velocity : _defaultJogVelocity;
        float acc = acceleration > 0 ? acceleration : _defaultJogAcceleration;
        err = Jog(refFrame, axis, distance, vel, acc);
        if (err != 0)
            _logger.LogError($"Jog failed: {RobotErrorHelper.Describe(err)}");
    }

    [ExportFunction("Move TCP Offset")]
    public void ExportMoveTCPOffset(
        [ExportParameter("X (mm)")] float dx,
        [ExportParameter("Y (mm)")] float dy,
        [ExportParameter("Z (mm)")] float dz,
        [ExportParameter("Velocity", detail = true, defaultValue = 20f)] float velocity,
        [ExportParameter("Acceleration", detail = true, defaultValue = 100f)] float acceleration)
    {
        int err = PrepareForMotion();
        if (err != 0) return;

        float vel = velocity > 0 ? velocity : _defaultJogVelocity;
        float acc = acceleration > 0 ? acceleration : _defaultJogAcceleration;
        err = MoveTCPOffset(dx, dy, dz, vel, acc);
        if (err != 0)
            _logger.LogError($"MoveTCPOffset failed: {RobotErrorHelper.Describe(err)}");
    }

    [ExportFunction("Stop Motion")]
    public void ExportStopMotion()
    {
        StopMotion();
        StopJOG();
    }

    [ExportFunction("Reset Errors")]
    public void ExportResetErrors()
    {
        int err = ResetErrors();
        if (err != 0)
            _logger.LogError($"ResetErrors failed: {RobotErrorHelper.Describe(err)}");
    }

    [ExportFunction("Enable Robot")]
    public void ExportEnable()
    {
        int err = PrepareForMotion();
        if (err != 0)
            _logger.LogError($"Enable failed: {RobotErrorHelper.Describe(err)}");
    }

    [ExportFunction("Disable Robot")]
    public void ExportDisable()
    {
        if (!EnsureConnected()) return;
        int err = _robot.RobotEnable(0);
        if (err != 0)
            _logger.LogError($"Disable failed: {RobotErrorHelper.Describe(err)}");
    }

    [ExportFunction("Set Mode")]
    public void ExportSetMode(
        [ExportParameter("Mode")] RobotOperatingMode mode)
    {
        int err = SetMode(mode);
        if (err != 0)
            _logger.LogError($"SetMode failed: {RobotErrorHelper.Describe(err)}");
    }

    [ExportFunction("Program Run")]
    public void ExportProgramRun()
    {
        int err = ProgramRun();
        if (err != 0)
            _logger.LogError($"ProgramRun failed: {RobotErrorHelper.Describe(err)}");
    }

    [ExportFunction("Program Pause")]
    public void ExportProgramPause()
    {
        int err = ProgramPause();
        if (err != 0)
            _logger.LogError($"ProgramPause failed: {RobotErrorHelper.Describe(err)}");
    }

    [ExportFunction("Program Stop")]
    public void ExportProgramStop()
    {
        int err = ProgramStop();
        if (err != 0)
            _logger.LogError($"ProgramStop failed: {RobotErrorHelper.Describe(err)}");
    }

    #endregion

    #region Context Menu (Editor Testing)

    [UnityEngine.ContextMenu("Prepare For Motion")]
    private void ContextPrepareForMotion()
    {
        int err = PrepareForMotion();
        _logger.Log($"PrepareForMotion => {err}");
    }

    [UnityEngine.ContextMenu("Move TCP Up 3cm")]
    private void ContextMoveTCPUp()
    {
        int prep = PrepareForMotion();
        if (prep != 0) return;
        int err = MoveTCPOffset(0, 0, 30);
        _logger.Log(err == 0 ? $"Moving TCP up 30mm" : $"MoveTCPOffset failed: {err}");
    }

    [UnityEngine.ContextMenu("Move TCP Down 3cm")]
    private void ContextMoveTCPDown()
    {
        int prep = PrepareForMotion();
        if (prep != 0) return;
        int err = MoveTCPOffset(0, 0, -30);
        _logger.Log(err == 0 ? $"Moving TCP down 30mm" : $"MoveTCPOffset failed: {err}");
    }

    [UnityEngine.ContextMenu("Stop All Motion")]
    private void ContextStopMotion()
    {
        StopMotion();
        StopJOG();
        _logger.Log($"Stop command sent.");
    }

    [UnityEngine.ContextMenu("Log State")]
    private void ContextLogState()
    {
        _logger.Log($"TCP: ({TcpPosition.x:F2}, {TcpPosition.y:F2}, {TcpPosition.z:F2}) RPY: ({TcpEuler.x:F2}, {TcpEuler.y:F2}, {TcpEuler.z:F2})");
        _logger.Log($"Joints: {Angles[0]:F2}, {Angles[1]:F2}, {Angles[2]:F2}, {Angles[3]:F2}, {Angles[4]:F2}, {Angles[5]:F2}");
        _logger.Log($"Mode={OperatingMode} Motion={MotionState} Enabled={IsEnabled} EStop={IsEmergencyStopped} Error=({MainErrorCode},{SubErrorCode})");
        _logger.Log($"Channels: State={_robot?.StateConnection?.CurrentState} Cmd={_robot?.CommandConnection?.CurrentState} RPC={_robot?.RpcConnection?.CurrentState}");
    }

    #endregion

    #region Private Methods

    private void HandleConnectResult()
    {
        if (_connectException != null)
        {
            _logger.LogError($"Connection threw: {_connectException.Message}");
            OperationState = OperationState.Fault;
            _connectException = null;
            return;
        }

        if (_connectSuccess)
        {
            _connectSuccess = false;
            OperationState = OperationState.Ready;

            // Subscribe to per-channel state changes for logging and event forwarding
            SubscribeToConnectionEvents(_robot.StateConnection);
            SubscribeToConnectionEvents(_robot.CommandConnection);
            SubscribeToConnectionEvents(_robot.RpcConnection);

            string version = "";
            _robot.GetSDKVersion(ref version);
            _logger.Log($"Connected to {_robotIp} (SDK: {version})");
            _logger.Log($"  State:{_robot.StateConnection?.CurrentState}  Cmd:{_robot.CommandConnection?.CurrentState}  RPC:{_robot.RpcConnection?.CurrentState}");
        }
        else
        {
            _logger.LogError($"Connection failed (error {_connectError}): {RobotErrorHelper.Describe(_connectError)}");
            _logger.LogError($"  _robot assigned: {_robot != null}, _connectSuccess: {_connectSuccess}, _connectError: {_connectError}");
            OperationState = OperationState.Fault;
        }
    }

    private void SubscribeToConnectionEvents(ManagedConnection mc)
    {
        if (mc == null) return;

        mc.OnStateChanged += (connection, oldState, newState) =>
        {
            _logger.Log($"[{mc.Name}] {oldState} -> {newState}");

            OnConnectionStateChanged?.Invoke(mc.Name, oldState, newState);

            // Update driver operation state based on aggregate connection health
            if (newState == ManagedConnection.State.Failed)
                OperationState = OperationState.Fault;
            else if (newState == ManagedConnection.State.Reconnecting)
                OperationState = OperationState.Connecting;
            else if (_robot.IsFullyConnected())
                OperationState = OperationState.Ready;
        };
    }

    private void PollState()
    {
        ROBOT_STATE_PKG state = _robot.GetRobotStatePkg();

        if (state.jt_cur_pos == null)
            return;

        // Joints
        for(int i = 0; i < Angles.Length; i++)
        {
            if (i < state.jt_cur_pos.Length)
                Angles[i] = (float)state.jt_cur_pos[i];
        }

        // TCP Pose
        if (state.tl_cur_pos != null)
        {
            TcpPosition = new Vector3(
                (float)state.tl_cur_pos[0],
                (float)state.tl_cur_pos[1],
                (float)state.tl_cur_pos[2]
            );
            TcpEuler = new Vector3(
                (float)state.tl_cur_pos[3],
                (float)state.tl_cur_pos[4],
                (float)state.tl_cur_pos[5]
            );
        }

        // Torques & velocities
        if (state.jt_cur_tor != null) Array.Copy(state.jt_cur_tor, JointTorques, 6);
        if (state.actual_qd != null) Array.Copy(state.actual_qd, JointVelocities, 6);

        // Status fields
        OperatingMode = (RobotOperatingMode)state.robot_mode;
        MotionState = (RobotMotionState)state.robot_state;
        ProgramState = (RobotProgramState)state.program_state;
        MainErrorCode = state.main_code;
        SubErrorCode = state.sub_code;
        IsEnabled = state.rbtEnableState == 1;
        IsEmergencyStopped = state.EmergencyStop == 1;
        IsCollisionDetected = state.collisionState == 1;
        IsMotionDone = state.motion_done == 1;
        IsSafetyStopped = state.safety_stop0_state == 1 || state.safety_stop1_state == 1;

        // Fire state update event
        OnStateUpdated?.Invoke(Angles, TcpPosition, TcpEuler);

        // Feed ArmDevice
        if (_armDevice == null)
            _armDevice = FindFirstObjectByType<ArmDevice>();

        if (_armDevice == null)
        {
            _logger.LogWarning("No ArmDevice found in scene - joint angles will not be applied.");
        }
        else if (_armDevice.Joints.Count == 0)
        {
            _logger.LogWarning("ArmDevice.Joints is empty - populate the joints array in the Inspector so angles can be applied.");
        }
        else
        {
            for (int i = 0; i < Angles.Length; i++)
            {
                if (_armDevice.Joints.Count <= i)
                    break;
                _armDevice.Joints[i].Angle = Angles[i];
            }
        }

        // Change detection: errors
        if (HasError)
        {
            if (MainErrorCode != _prevMainErrorCode || SubErrorCode != _prevSubErrorCode)
                OnError?.Invoke(MainErrorCode, SubErrorCode);
        }
        else if (_prevMainErrorCode != 0 || _prevSubErrorCode != 0)
        {
            OnErrorCleared?.Invoke();
        }
        _prevMainErrorCode = MainErrorCode;
        _prevSubErrorCode = SubErrorCode;

        // Change detection: emergency stop
        if (IsEmergencyStopped != _prevEmergencyStop)
        {
            OnEmergencyStopChanged?.Invoke(IsEmergencyStopped);
            _prevEmergencyStop = IsEmergencyStopped;
        }

        // Change detection: collision
        if (IsCollisionDetected != _prevCollision)
        {
            OnCollisionDetected?.Invoke(IsCollisionDetected);
            _prevCollision = IsCollisionDetected;
        }

        // Change detection: motion done
        if (state.motion_done == 1 && _prevMotionDone != 1)
            OnMotionDone?.Invoke();
        _prevMotionDone = state.motion_done;

        // Change detection: mode
        if (OperatingMode != _prevRobotMode)
        {
            OnModeChanged?.Invoke(OperatingMode);
            _prevRobotMode = OperatingMode;
        }

        // Change detection: program state
        if (ProgramState != _prevProgramState)
        {
            OnProgramStateChanged?.Invoke(ProgramState);
            _prevProgramState = ProgramState;
        }
    }

    private bool EnsureConnected()
    {
        if (_robot == null)
        {
            _logger.LogError($"Not connected — Connect() not called or connection failed.");
            return false;
        }

        if (!_robot.IsFullyConnected())
        {
            var stateConn = _robot.StateConnection?.CurrentState;
            var cmdConn = _robot.CommandConnection?.CurrentState;
            var rpcConn = _robot.RpcConnection?.CurrentState;
            _logger.LogError($"Not fully connected — State:{stateConn} Cmd:{cmdConn} RPC:{rpcConn}");
            return false;
        }

        return true;
    }

    public void JogJoints(float[] angularVelocities, float angularAcceleration)
    {
        throw new NotImplementedException();
    }

    public void JogCartesian(Vector3 linearVelocity, Vector3 angularVelocity, float accelerationLinear, float accelerationAngular)
    {
        throw new NotImplementedException();
    }

    public void JogJointsTarget(float[] targetAngles, float angularVelocity, float angularAcceleration)
    {
        throw new NotImplementedException();
    }

    public void JogCartesianTarget(Vector3 targetPosition, Vector3 targetRotation, float linearVelocity, float angularVelocity, float accelerationLinear, float accelerationAngular)
    {
        throw new NotImplementedException();
    }

    public void MoveJoints(float[] angles, float angularVelocity, float angularAcceleration)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// Joint solution (deg, 6 axes) for an absolute Cartesian pose. <paramref name="position"/> is in mm
    /// and <paramref name="rotation"/> is the Fairino RPY (deg) — the same convention
    /// <see cref="TcpPosition"/> / <see cref="TcpEuler"/> report. The controller solves the IK (type 0 =
    /// absolute, config -1 = nearest the current joints); returns null on error. No motion is commanded.
    /// </summary>
    public float[] GetInverseKinematics(Vector3 position, Vector3 rotation)
    {
        if (!EnsureConnected()) return null;

        var desc = new DescPose(position.x, position.y, position.z, rotation.x, rotation.y, rotation.z);
        var joints = new JointPos(new double[6]);
        int err = _robot.GetInverseKin(0, desc, -1, ref joints);
        if (err != 0)
        {
            _logger.LogError($"GetInverseKinematics failed: {RobotErrorHelper.Describe(err)}");
            return null;
        }

        var result = new float[6];
        for (int i = 0; i < 6; i++) result[i] = (float)joints.jPos[i];
        return result;
    }

    /// <summary>
    /// Linear move of the TCP to an absolute Cartesian pose. <paramref name="position"/> is in mm and
    /// <paramref name="rotation"/> is the Fairino RPY (deg). Velocity/acceleration are treated as Fairino
    /// percentages (0-100); pass &lt;= 0 to use the driver defaults. Blocks until the SDK call returns.
    /// </summary>
    public void MoveCartesian(Vector3 position, Vector3 rotation, float linearVelocity, float angularVelocity, float accelerationLinear, float accelerationAngular)
    {
        int err = PrepareForMotion();
        if (err != 0)
        {
            _logger.LogError($"MoveCartesian prepare failed: {RobotErrorHelper.Describe(err)}");
            return;
        }

        var desc = new DescPose(position.x, position.y, position.z, rotation.x, rotation.y, rotation.z);

        // MoveL needs the target joint solution; solve IK seeded from the current configuration.
        var joints = new JointPos(new double[6]);
        err = _robot.GetInverseKin(0, desc, -1, ref joints);
        if (err != 0)
        {
            _logger.LogError($"MoveCartesian inverse-kin failed: {RobotErrorHelper.Describe(err)}");
            return;
        }

        float vel = linearVelocity > 0 ? linearVelocity : _defaultJogVelocity;
        float acc = accelerationLinear > 0 ? accelerationLinear : _defaultJogAcceleration;

        err = _robot.MoveL(joints, desc, tool: 0, user: 0, vel: vel, acc: acc, ovl: 100f,
                           blendR: -1f, blendMode: 0, epos: new ExaxisPos(0, 0, 0, 0),
                           search: 0, offset_flag: 0, offset_pos: new DescPose(0, 0, 0, 0, 0, 0));
        if (err != 0)
            _logger.LogError($"MoveCartesian MoveL failed: {RobotErrorHelper.Describe(err)}");
    }

    public void PlayProgram(string programName)
    {
        throw new NotImplementedException();
    }

    public void Pause()
    {
        throw new NotImplementedException();
    }

    public void Continue()
    {
        throw new NotImplementedException();
    }

    public void Stop()
    {
        throw new NotImplementedException();
    }

    public void Reset()
    {
        throw new NotImplementedException();
    }

    #endregion
}
