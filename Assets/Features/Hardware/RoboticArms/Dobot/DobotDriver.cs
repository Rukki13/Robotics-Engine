using System;
using System.Globalization;
using System.Net;
using System.Threading.Tasks;
using UnityEngine;
using TruOS.Shared;   // ExportFunction / ExportParameter attributes

namespace TruOS.Features.Hardware.RoboticArms
{
    /// <summary>
    /// Driver for Dobot CR-series collaborative arms, against this project's
    /// <see cref="IArmDriver"/> over the Dobot TCP-IP remote-control protocol
    /// (dashboard commands + real-time feedback), wrapped by <see cref="DobotControl"/>.
    ///
    /// Ported from the trubase NewArchitecture DobotDriver and refitted to robotics-engine:
    /// pose is exposed as <see cref="TcpPosition"/>/<see cref="TcpEuler"/> (this project reads
    /// the pose from the driver, not from ArmDevice); <c>MoveCartesian</c> carries the extra
    /// <c>moveL</c> flag; the read-only feedback poll runs on the base <see cref="Driver"/>'s
    /// async routine (it never touches the command socket, so it can't race main-thread commands).
    ///
    /// Dobot-specific actions (enable, power, program control, freedrive, speed, DO) are surfaced
    /// as [ExportFunction]s through <see cref="DobotDevice"/>, which calls the public methods here.
    /// </summary>
    public class DobotDriver : Driver, IArmDriver
    {
        [SerializeField] private string _dobotIp = "192.168.201.1";

        /// <summary>The ArmDevice that owns this driver (inspector-wired).</summary>
        public ArmDevice arm;

        [UnityEngine.Tooltip("Feedback poll period (ms).")]
        [SerializeField] private int _feedbackIntervalMs = 20;

        /// <summary>Toggle drag / freedrive. Applied immediately via SetFreedrive().</summary>
        public bool freeDrive;

        private DobotControl _dobot;
        private volatile bool _connected;
        private readonly float[] _angles = new float[6];

        // IArmDriver pose — base frame; Dobot reports mm + degrees.
        public Vector3 TcpPosition { get; private set; }
        public Vector3 TcpEuler { get; private set; }
        public float[] Angles => _angles;

        private static readonly string[] JointAxisIds = { "J1", "J2", "J3", "J4", "J5", "J6" };
        private static readonly string[] CartesianAxisIds = { "X", "Y", "Z", "Rx", "Ry", "Rz" };

        #region Lifecycle

        // Initialized by DobotDriverBootstrap.Awake() (mirrors FairinoDriverBootstrap) — no
        // self-init in Start(), so wiring a bootstrap doesn't double-open the connection.
        [ExportFunction("Initialize")]
        public override void Initialize()
        {
            if (arm == null)
                Debug.LogError("[Dobot] ArmDevice reference is null.");

            IPAddress ip = IPAddress.Parse(_dobotIp);
            _dobot = new DobotControl(ip);

            // DobotControl.Start() blocks until the command socket connects; run it off the main
            // thread so an offline / missing controller can't freeze Unity during startup.
            Task.Run(() =>
            {
                try { _dobot.Start(); _connected = true; }
                catch (Exception ex) { Debug.LogError($"[Dobot] Start failed: {ex.Message}"); }
            });

            // Read-only feedback poll on the base Driver's background thread. It only reads
            // DobotControl.State (fed by a separate info socket) and never sends a command, so it
            // cannot race the main-thread command traffic.
            StartAsyncRoutine(_feedbackIntervalMs, PollState);
        }

        private void PollState()
        {
            if (_dobot == null) return;
            DobotState state = _dobot.State;
            if (state.messageSize != DobotState.STATE_MSG_EXPECTED_SIZE) return;   // DobotState is a struct

            if (state.qActual != null)
                for (int i = 0; i < 6 && i < state.qActual.Length; i++)
                    _angles[i] = (float)state.qActual[i];

            if (state.toolVectorActual != null && state.toolVectorActual.Length >= 6)
            {
                var t = state.toolVectorActual;
                TcpPosition = new Vector3((float)t[0], (float)t[1], (float)t[2]);   // mm
                TcpEuler = new Vector3((float)t[3], (float)t[4], (float)t[5]);       // deg
            }
        }

        public override void StopExecution()
        {
            base.StopExecution();
            SendCommand("MoveJog()");    // stop any continuous jog
            SendCommand("Stop()");       // stop queued motion
        }

        protected override void OnApplicationQuit()
        {
            base.OnApplicationQuit();    // base stops the async routine
            _connected = false;
            _dobot?.Stop();
        }

        #endregion

        #region Dobot-specific commands (surfaced via DobotDevice)

        public void EnableRobot() => SendCommand("EnableRobot()");
        public void DisableRobot() => SendCommand("DisableRobot()");
        public void PowerOn() => SendCommand("PowerOn()");
        public void PauseProgram() => SendCommand("Pause()");
        public void ContinueProgram() => SendCommand("Continue()");
        public void StopProgram() => SendCommand("Stop()");
        public void StopMotion() { SendCommand("MoveJog()"); SendCommand("Stop()"); }
        public void ClearError() => SendCommand("ClearError()");
        public void EmergencyStop() => SendCommand("EmergencyStop(1)");
        public void SetSpeedFactor(float percent) => SendCommand($"SpeedFactor({Percent(percent)})");
        public void SetDigitalOutput(int index, bool value) => SendCommand($"DO({index},{(value ? 1 : 0)})");

        public void SetFreedrive(bool enabled)
        {
            freeDrive = enabled;
            SendCommand(enabled ? "StartDrag()" : "StopDrag()");
        }

        #endregion

        #region IArmDriver — Motion

        void IArmDriver.MoveJoints(float[] angles, float angularVelocity, float angularAcceleration)
        {
            if (angles == null || angles.Length < 6) return;
            SendCommand($"MovJ(joint={{{F(angles[0])},{F(angles[1])},{F(angles[2])}," +
                $"{F(angles[3])},{F(angles[4])},{F(angles[5])}}},v={Percent(angularVelocity)})");
        }

        void IArmDriver.MoveCartesian(Vector3 position, Vector3 rotation,
            float linearVelocity, float angularVelocity, float accelerationLinear,
            float accelerationAngular, bool moveL)
        {
            if (moveL) MoveLinear(position, rotation, linearVelocity);
            else MoveJointPose(position, rotation, linearVelocity);
        }

        /// <summary>Linear (MovL) move to a base-frame pose. Position mm, rotation deg, speed 1-100 %.</summary>
        public void MoveLinear(Vector3 positionMm, Vector3 rotationDeg, float speedPercent)
            => SendCommand($"MovL(pose={{{F(positionMm.x)},{F(positionMm.y)},{F(positionMm.z)}," +
                $"{F(rotationDeg.x)},{F(rotationDeg.y)},{F(rotationDeg.z)}}},v={Percent(speedPercent)})");

        /// <summary>Joint-interpolated (MovJ) move to a base-frame pose.</summary>
        public void MoveJointPose(Vector3 positionMm, Vector3 rotationDeg, float speedPercent)
            => SendCommand($"MovJ(pose={{{F(positionMm.x)},{F(positionMm.y)},{F(positionMm.z)}," +
                $"{F(rotationDeg.x)},{F(rotationDeg.y)},{F(rotationDeg.z)}}},v={Percent(speedPercent)})");

        /// <summary>Block until the motion queue empties (Dobot Sync). Call between a move and dependent IO.</summary>
        public void Sync() => SendCommand("Sync()");

        void IArmDriver.JogJointsTarget(float[] targetAngles, float angularVelocity, float angularAcceleration)
            => (this as IArmDriver).MoveJoints(targetAngles, angularVelocity, angularAcceleration);

        void IArmDriver.JogCartesianTarget(Vector3 targetPosition, Vector3 targetRotation,
            float linearVelocity, float angularVelocity, float accelerationLinear, float accelerationAngular)
            => (this as IArmDriver).MoveCartesian(targetPosition, targetRotation,
                linearVelocity, angularVelocity, accelerationLinear, accelerationAngular, true);

        void IArmDriver.JogJoints(float[] angularVelocities, float angularAcceleration)
        {
            if (angularVelocities == null) return;
            string axis = DominantAxis(angularVelocities, JointAxisIds);
            SendCommand(axis == null ? "MoveJog()" : $"MoveJog({axis})");
        }

        void IArmDriver.JogCartesian(Vector3 linearVelocity, Vector3 angularVelocity,
            float accelerationLinear, float accelerationAngular)
        {
            float[] velocities =
            {
                linearVelocity.x, linearVelocity.y, linearVelocity.z,
                angularVelocity.x, angularVelocity.y, angularVelocity.z,
            };
            string axis = DominantAxis(velocities, CartesianAxisIds);
            SendCommand(axis == null ? "MoveJog()" : $"MoveJog({axis},coordtype=2)");   // coordtype=2 = cartesian jog
        }

        float[] IArmDriver.GetInverseKinematics(Vector3 position, Vector3 rotation) => null;

        #endregion

        #region IArmDriver — Program & Execution

        void IArmDriver.PlayProgram(string programName) => SendCommand($"RunScript({programName})");
        void IArmDriver.Pause() => SendCommand("Pause()");
        void IArmDriver.Continue() => SendCommand("Continue()");
        void IArmDriver.Stop() => SendCommand("MoveJog()");
        void IArmDriver.Reset() => SendCommand("ClearError()");

        #endregion

        #region Helpers

        private void SendCommand(string request)
        {
            if (!_connected || _dobot == null) return;
            try { _dobot.SendRequest(request); }
            catch (Exception ex) { Debug.LogWarning($"[Dobot] '{request}' failed: {ex.Message}"); }
        }

        // Largest-magnitude axis -> signed axis id (e.g. "J2-", "X+"), or null when input is ~zero.
        private static string DominantAxis(float[] velocities, string[] axisIds)
        {
            int best = -1;
            float bestMagnitude = 0.0001f;
            for (int i = 0; i < velocities.Length && i < axisIds.Length; i++)
            {
                float magnitude = Mathf.Abs(velocities[i]);
                if (magnitude > bestMagnitude) { bestMagnitude = magnitude; best = i; }
            }
            return best < 0 ? null : axisIds[best] + (velocities[best] >= 0 ? "+" : "-");
        }

        private static int Percent(float value) => Mathf.RoundToInt(Mathf.Clamp(value, 1f, 100f));

        // Invariant formatting is mandatory: the command grammar is comma-separated, so a locale
        // that uses ',' as the decimal separator would corrupt every numeric argument.
        private static string F(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);

        #endregion
    }
}
