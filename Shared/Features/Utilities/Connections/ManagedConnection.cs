using System;

namespace TruOS.Shared.Features.Utilities.Connections
{
    [Serializable]
    /// <summary>
    /// Protocol-agnostic connection lifecycle state machine.
    /// Tracks state, enforces reconnection policy (delays, retries, backoff),
    /// monitors liveness via heartbeats, and fires events so the owner can perform actual I/O.
    /// Must be ticked via <see cref="Update"/> (Unity Update or thread loop).
    /// </summary>
    public class ManagedConnection
    {
        public enum State
        {
            Disconnected,
            Connecting,
            Connected,
            Reconnecting,
            Failed
        }

        [Serializable]
        public struct Policy
        {
            /// <summary>Maximum reconnection attempts. -1 for infinite.</summary>
            public int MaxRetries;
            /// <summary>Delay in seconds before the first reconnection attempt.</summary>
            public float RetryDelay;
            /// <summary>Multiplier applied to delay after each failed attempt. 1 = no backoff.</summary>
            public float BackoffMultiplier;
            /// <summary>Maximum delay in seconds after backoff. 0 = no cap.</summary>
            public float MaxRetryDelay;
            /// <summary>Seconds without a heartbeat before the connection is considered dead. 0 = disabled.</summary>
            public float HeartbeatTimeout;

            public static Policy Default => new()
            {
                MaxRetries = 5,
                RetryDelay = 3f,
                BackoffMultiplier = 1f,
                MaxRetryDelay = 0f,
                HeartbeatTimeout = 0f,
            };
        }

        /// <summary>Fired when a connection attempt should be performed by the owner.</summary>
        public event Action OnConnectRequested;

        /// <summary>Fired when the owner should tear down the connection.</summary>
        public event Action OnDisconnectRequested;

        /// <summary>Fired on every state transition. Args: (oldState, newState).</summary>
        public event Action<ManagedConnection, State, State> OnStateChanged;

        public string Name { get; }
        public State CurrentState { get; private set; } = State.Disconnected;
        public Policy CurrentPolicy { get; set; }
        public int RetryCount { get; private set; }
        public bool IsConnected => CurrentState == State.Connected;

        private float _retryTimer;
        private float _currentRetryDelay;
        private float _heartbeatTimer;

        public ManagedConnection(string name, Policy policy)
        {
            Name = name;
            CurrentPolicy = policy;
            _currentRetryDelay = policy.RetryDelay;
        }

        public ManagedConnection(string name) : this(name, Policy.Default) { }

        /// <summary>
        /// Tick internal timers. Call from Unity Update (with deltaTime) or from a thread loop.
        /// </summary>
        public void Update(float deltaTime)
        {
            // Heartbeat timeout detection
            if (CurrentState == State.Connected && CurrentPolicy.HeartbeatTimeout > 0f)
            {
                _heartbeatTimer += deltaTime;
                if (_heartbeatTimer >= CurrentPolicy.HeartbeatTimeout)
                {
                    TransitionTo(State.Reconnecting);
                    ScheduleRetry();
                    return;
                }
            }

            // Retry timer countdown
            if (CurrentState == State.Reconnecting && _retryTimer > 0f)
            {
                _retryTimer -= deltaTime;
                if (_retryTimer <= 0f)
                {
                    TransitionTo(State.Connecting);
                    OnConnectRequested?.Invoke();
                }
            }
        }

        /// <summary>
        /// Request that a connection be established. Transitions to Connecting and fires OnConnectRequested.
        /// </summary>
        public void RequestConnect()
        {
            if (CurrentState == State.Connecting || CurrentState == State.Connected)
                return;

            RetryCount = 0;
            _currentRetryDelay = CurrentPolicy.RetryDelay;
            TransitionTo(State.Connecting);
            OnConnectRequested?.Invoke();
        }

        /// <summary>
        /// Request that the connection be torn down. Transitions to Disconnected and fires OnDisconnectRequested.
        /// </summary>
        public void RequestDisconnect()
        {
            if (CurrentState == State.Disconnected)
                return;

            TransitionTo(State.Disconnected);
            OnDisconnectRequested?.Invoke();
        }

        /// <summary>
        /// Notify that a connection attempt succeeded.
        /// </summary>
        public void NotifyConnected()
        {
            RetryCount = 0;
            _currentRetryDelay = CurrentPolicy.RetryDelay;
            _heartbeatTimer = 0f;
            TransitionTo(State.Connected);
        }

        /// <summary>
        /// Notify that the connection was lost (e.g. socket closed, receive returned 0).
        /// Begins reconnection attempts according to policy.
        /// </summary>
        public void NotifyDisconnected()
        {
            if (CurrentState == State.Disconnected || CurrentState == State.Failed)
                return;

            TransitionTo(State.Reconnecting);
            ScheduleRetry();
        }

        /// <summary>
        /// Notify that a connection or reconnection attempt failed.
        /// Increments retry count and either schedules another attempt or transitions to Failed.
        /// </summary>
        public void NotifyFailure(string reason = null)
        {
            RetryCount++;

            if (CurrentPolicy.MaxRetries >= 0 && RetryCount >= CurrentPolicy.MaxRetries)
            {
                TransitionTo(State.Failed);
                return;
            }

            if (CurrentState != State.Reconnecting)
                TransitionTo(State.Reconnecting);

            // Apply backoff
            if (CurrentPolicy.BackoffMultiplier > 1f)
            {
                _currentRetryDelay *= CurrentPolicy.BackoffMultiplier;
                if (CurrentPolicy.MaxRetryDelay > 0f && _currentRetryDelay > CurrentPolicy.MaxRetryDelay)
                    _currentRetryDelay = CurrentPolicy.MaxRetryDelay;
            }

            ScheduleRetry();
        }

        /// <summary>
        /// Signal that data was received or the link is alive. Resets the heartbeat timer.
        /// </summary>
        public void NotifyHeartbeat()
        {
            _heartbeatTimer = 0f;

            // If we were reconnecting but data is flowing again, we're connected
            if (CurrentState == State.Reconnecting)
                NotifyConnected();
        }

        /// <summary>
        /// Reset to Disconnected, clearing all retry state.
        /// </summary>
        public void Reset()
        {
            RetryCount = 0;
            _retryTimer = 0f;
            _currentRetryDelay = CurrentPolicy.RetryDelay;
            _heartbeatTimer = 0f;
            TransitionTo(State.Disconnected);
        }

        private void ScheduleRetry()
        {
            _retryTimer = _currentRetryDelay;
        }

        private void TransitionTo(State newState)
        {
            if (CurrentState == newState)
                return;

            State oldState = CurrentState;
            CurrentState = newState;
            OnStateChanged?.Invoke(this, oldState, newState);
        }
    }
}