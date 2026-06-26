using System;
using System.Collections.Concurrent;
using TruOS.Features.Hardware.RoboticArms;
using TruOS.Features.TransformationSpaces;
using TruOS.Features.Utilities.Connections;
using TruOS.Features;
using UnityEngine;
using TruOS.Shared;

namespace TruOS.Features.Hardware.RoboticArms.Fanuc
{
    public class FanucCRXDriver : Driver, IArmDriver
    {
        #region Serialized Fields
        [Configurable] public string FanucIp = "192.168.12.183";
        [Configurable] public ArmDevice Arm;
        [Configurable] public int RegServerPort = 59003;
        [Configurable] public int StateBroadcasterPort = 59002;
        [SerializeField] private TransformationSpace _transformationSpace;
        #endregion

        #region Public Properties
        /// <summary>Latest state from STATE_BROADCASTER. Updated on the main thread at ~20Hz.</summary>
        public StateBroadcasterClient.RobotState LatestState { get; private set; }
        public TransformationSpace TransformationSpace => _transformationSpace;
        #endregion

        #region Private Fields
        private RegServerClient _regServer;
        public RegServerClient RegServer => _regServer; // Expose for testing/debugging
        private StateBroadcasterClient _stateBroadcaster;
        private readonly ConcurrentQueue<Action> _mainThreadQueue = new();

        public ManagedConnection RegServerConnection => _regServer?.Connection;
        public ManagedConnection StateBroadcasterConnection => _stateBroadcaster?.Connection;

        public Vector3 TcpPosition => throw new NotImplementedException();

        public Vector3 TcpEuler => throw new NotImplementedException();

        public float[] Angles => throw new NotImplementedException();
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

            _regServer?.Connection.Update(Time.deltaTime);
            _stateBroadcaster?.Connection.Update(Time.deltaTime);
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
            // if (ownership != Ownership.Local) return;

            OperationState = OperationState.Connecting;

            _regServer = new RegServerClient(FanucIp, RegServerPort, _mainThreadQueue);
            _regServer.Connection.OnStateChanged += OnConnectionStateChanged;
            _regServer.Connect();

            _stateBroadcaster = new(FanucIp, StateBroadcasterPort, _mainThreadQueue)
            {
                OnStateReceived = OnStateBroadcast
            };
            _stateBroadcaster.Connection.OnStateChanged += OnConnectionStateChanged;
            _stateBroadcaster.Connect();

            Debug.Log($"[FanucCRX] Connecting — REG_SERVER:{RegServerPort}, STATE_BROADCASTER:{StateBroadcasterPort}");
        }

        public override void StopExecution()
        {
            _regServer?.Dispose();
            _regServer = null;
            _stateBroadcaster?.Dispose();
            _stateBroadcaster = null;
        }

        #endregion

        #region Connection State

        private void OnConnectionStateChanged(ManagedConnection connection, ManagedConnection.State oldState, ManagedConnection.State newState)
        {
            bool regConnected = _regServer?.Connection.IsConnected == true;
            bool stateConnected = _stateBroadcaster?.Connection.IsConnected == true;

            if (regConnected && stateConnected)
            {
                OperationState = OperationState.Ready;
                Debug.Log("[FanucCRX] Both connections established.");
            }
            else if (newState == ManagedConnection.State.Failed)
            {
                OperationState = OperationState.Fault;
            }
            else if (OperationState == OperationState.Ready &&
                     (newState == ManagedConnection.State.Reconnecting || newState == ManagedConnection.State.Disconnected))
            {
                OperationState = OperationState.Connecting;
            }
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
                    Arm.Joints[i].Angle = state.JointAngles[i];
            }
            else
            {
                Debug.LogWarning("[FanucCRXDriver] State received but 'Arm' reference is null - joint angles will not update. Assign the ArmDevice in the Inspector.");
            }

            if (state.FaultCode != 0 || state.EStopActive)
                OperationState = OperationState.Fault;
            else if (OperationState != OperationState.Ready)
                OperationState = OperationState.Ready;
        }

        #endregion

        #region IArmDriver (not implemented)
        void IArmDriver.MoveJoints(float[] angles, float angularVelocity, float angularAcceleration)
            => throw new NotImplementedException();

        void IArmDriver.MoveCartesian(Vector3 position, Vector3 rotation,
            float linearVelocity, float angularVelocity,
            float accelerationLinear, float accelerationAngular, bool moveL)
            => throw new NotImplementedException();

        float[] IArmDriver.GetInverseKinematics(Vector3 position, Vector3 rotation) => null;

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
}