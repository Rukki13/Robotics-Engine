using System;
using System.Collections.Concurrent;
using UnityEngine;

public class FanucCRXDriver : Driver, IArmDriver
{
    #region Serialized Fields

    [Configurable] public string FanucIp = "192.168.12.183";
    [Configurable] public ArmDevice Arm;
    [Configurable] public int RegServerPort = 59003;
    [Configurable] public int StateBroadcasterPort = 59002;

    #endregion

    #region Public State

    /// <summary>Latest state from STATE_BROADCASTER. Updated on the main thread at ~20Hz.</summary>
    public StateBroadcasterClient.RobotState LatestState { get; private set; }

    #endregion

    #region Private Fields

    private RegServerClient _regServer;
    private StateBroadcasterClient _stateBroadcaster;
    private readonly ConcurrentQueue<Action> _mainThreadQueue = new();

    #endregion

    #region Unity Lifecycle

    protected override void Update()
    {
        base.Update();
        while (_mainThreadQueue.TryDequeue(out var action))
        {
            try { action(); }
            catch (Exception ex) { Debug.LogException(ex); }
        }
    }

    protected override void OnApplicationQuit()
    {
        _regServer?.Dispose();
        _stateBroadcaster?.Dispose();
        base.OnApplicationQuit();
    }

    #endregion

    #region Lifecycle

    public override void Initialize()
    {
        //base.Initialize();
        if (ownership != Ownership.Local) return;

        operationState = OperationState.Connecting;

        try
        {
            _regServer = new RegServerClient(FanucIp, RegServerPort, _mainThreadQueue);
            _regServer.Connect();

            _stateBroadcaster = new(FanucIp, StateBroadcasterPort, _mainThreadQueue)
            {
                OnStateReceived = OnStateBroadcast
            };
            _stateBroadcaster.Connect();

            operationState = OperationState.Ready;
            Debug.Log($"[FanucCRX] Initialized — REG_SERVER:{RegServerPort}, STATE_BROADCASTER:{StateBroadcasterPort}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[FanucCRX] Failed to initialize: {ex.Message}");
            operationState = OperationState.Fault;
        }
    }

    public override void StopExecution()
    {
        _regServer?.Dispose();
        _regServer = null;
        _stateBroadcaster?.Dispose();
        _stateBroadcaster = null;
    }

    #endregion

    #region Register Access (delegates to RegServerClient)

    public int ReadRegister(int index) => _regServer.ReadRegister(index);
    public void WriteRegister(int index, int value) => _regServer.WriteRegister(index, value);

    public bool ReadFlag(int index) => _regServer.ReadFlag(index);
    public void WriteFlag(int index, bool value) => _regServer.WriteFlag(index, value);

    public float[] ReadPositionRegister(int index) => _regServer.ReadPositionRegister(index);
    public void WritePositionRegister(int index, float[] values) => _regServer.WritePositionRegister(index, values);

    public float[] ReadJointPositionRegister(int index) => _regServer.ReadJointPositionRegister(index);
    public void WriteJointPositionRegister(int index, float[] values) => _regServer.WriteJointPositionRegister(index, values);

    public void Heartbeat() => _regServer.Heartbeat();

    public RegServerClient.Subscription Subscribe(RegServerClient.RegisterType type, int index,
        Action<object> callback, int intervalMs = 50)
        => _regServer.Subscribe(type, index, callback, intervalMs);

    #endregion

    #region State Broadcast

    private void OnStateBroadcast(StateBroadcasterClient.RobotState state)
    {
        LatestState = state;

        if (Arm != null)
        {
            for (int i = 0; i < 6 && i < state.JointAngles.Length; i++)
                Arm._jointAngles[i] = state.JointAngles[i];
            Arm._tcpTransformation = new Transformation(state.TcpPosition, state.TcpRotation);
        }

        if (state.FaultCode != 0 || state.EStopActive)
            operationState = OperationState.Fault;
        else if (operationState != OperationState.Ready)
            operationState = OperationState.Ready;
    }

    #endregion

    #region IArmDriver (not implemented)

    string[] IArmDriver.programNames => Array.Empty<string>();

    void IArmDriver.MoveJoints(float[] angles, float angularVelocity, float angularAcceleration)
        => throw new NotImplementedException();

    void IArmDriver.MoveCartesian(Vector3 position, Vector3 rotation,
        float linearVelocity, float angularVelocity,
        float accelerationLinear, float accelerationAngular)
        => throw new NotImplementedException();

    void IArmDriver.JogJoints(float[] angularVelocities, float angularAcceleration)
        => throw new NotImplementedException();

    void IArmDriver.JogCartesian(Vector3 linearVelocity, Vector3 angularVelocity,
        float accelerationLinear, float accelerationAngular)
        => throw new NotImplementedException();

    void IArmDriver.JogJointsTarget(float[] targetAngles, float angularVelocity, float angularAcceleration)
        => throw new NotImplementedException();

    void IArmDriver.JogCartesianTarget(Vector3 targetPosition, Vector3 targetRotation,
        float linearVelocity, float angularVelocity,
        float accelerationLinear, float accelerationAngular)
        => throw new NotImplementedException();

    void IArmDriver.PlayProgram(string programName)
        => throw new NotImplementedException();

    void IArmDriver.Pause()
        => throw new NotImplementedException();

    void IArmDriver.Continue()
        => throw new NotImplementedException();

    void IArmDriver.Stop()
        => throw new NotImplementedException();

    void IArmDriver.Reset()
        => throw new NotImplementedException();

    #endregion
}
