using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using UnityEngine;
using Debug = UnityEngine.Debug;


namespace TruOS.Shared.Drivers.FanucCRX
{
    public enum FanucConnectionMode
    {
        FTP,
        JStream,
        TruComm
    }

    public class FanucCRXDriver : Driver, IArmDriver
    {
        #region Public Properties

        /// <summary>Live TCP position from the robot (X, Y, Z in mm).</summary>
        public Vector3 TcpPositionLive { get; private set; }

        /// <summary>Live TCP rotation from the robot (W, P, R in degrees).</summary>
        public Vector3 TcpRotationLive { get; private set; }

        /// <summary>True if servo power is enabled.</summary>
        public bool ServoOn { get; private set; }

        /// <summary>Active fault code, 0 if none.</summary>
        public int FaultCode { get; private set; }

        /// <summary>TP program run state: 0=idle, 1=running, 2=paused.</summary>
        public int ProgramRunning { get; private set; }

        /// <summary>Controller mode: 1=T1, 2=T2, 3=AUTO.</summary>
        public int RobotMode { get; private set; }

        /// <summary>True if the emergency stop is active.</summary>
        public bool EStopActive { get; private set; }

        /// <summary>Current speed override percentage (1–100).</summary>
        public int SpeedOverride { get; private set; }

        string[] IArmDriver.programNames => Array.Empty<string>();

        #endregion

        #region Serialized Fields

        /// <summary>IP address of the FANUC controller.</summary>
        [Configurable]
        public string FanucIp;

        /// <summary>Reference to the ArmDevice that receives joint/TCP data.</summary>
        [Configurable]
        public ArmDevice Arm;

        /// <summary>Communication mode: FTP (read-only), JStream (joints-only), or TruComm (bidirectional).</summary>
        [Configurable]
        public FanucConnectionMode ConnectionMode = FanucConnectionMode.FTP;

        /// <summary>FTP polling interval in milliseconds. Only used in FTP mode.</summary>
        [Configurable]
        public int PollIntervalMs = 300;

        /// <summary>TCP port for the state stream socket (TRUCOMM KAREL program).</summary>
        [Configurable]
        public int StatePort = 59002;

        /// <summary>TCP port for the command socket (TRUCMDRX KAREL program).</summary>
        [Configurable]
        public int CommandPort = 59003;

        [SerializeField]
        private Vector3 _tcpPosition;

        [SerializeField]
        private Vector3 _tcpRotation;

        [SerializeField]
        private int _tcpSpeed = 50;

        #endregion

        #region Private Fields

        private const string CMD_MOVEJ = "1";
        private const string CMD_MOVEL = "2";
        private const string CMD_JOGJ = "3";
        private const string CMD_JOGL = "4";
        private const string CMD_RUNPROG = "5";
        private const string CMD_STOP = "6";
        private const string CMD_RESET = "7";
        private const string CMD_SETSPEED = "8";
        private const string CMD_HEARTBEAT = "9";

        private static readonly Regex _jointRegex = new(
            @"Joint\s+(\d):\s+([\d\.\-]+)", RegexOptions.Compiled);
        private static readonly Regex _cartRegex = new(
            @"^([XYZWPR]):\s+([\d\.\-]+)", RegexOptions.Compiled | RegexOptions.Multiline);

        private TcpClient _stateClient;
        private NetworkStream _stateStream;
        private string _stateBuffer = "";

        private TcpClient _cmdClient;
        private NetworkStream _cmdStream;
        private string _cmdBuffer = "";
        private readonly object _cmdLock = new();
        private Thread _cmdThread;
        private volatile bool _running;

        private readonly Stopwatch _lastStateTime = new();
        private bool _loggedFirstPoll;
        private bool _tcpInitialized;

        #endregion

        #region Unity Lifecycle

        protected override void Update()
        {
            base.Update();
            if (ConnectionMode != FanucConnectionMode.TruComm) return;
            if (operationState != OperationState.Ready) return;

            if (!_tcpInitialized)
            {
                if (TcpPositionLive.sqrMagnitude < 0.001f) return;
                _tcpPosition = TcpPositionLive;
                _tcpRotation = TcpRotationLive;
                _tcpInitialized = true;
            }
        }

        protected override void OnApplicationQuit()
        {
            _running = false;
            if (ConnectionMode == FanucConnectionMode.TruComm)
                try { SendCommand(CMD_STOP, 500); } catch { }
            DisconnectState();
            DisconnectCmd();
            _cmdThread?.Join(1000);
            base.OnApplicationQuit();
        }

        #endregion

        #region Public Methods

        /// <inheritdoc/>
        public override void Initialize()
        {
            base.Initialize();
            if (Arm == null)
                Debug.LogError("[FanucCRX] ArmDevice reference is null.");

            Debug.Log($"[FanucCRX] Initialize: Ownership={ownership}, IP={FanucIp}, Mode={ConnectionMode}");

            if (ownership != Ownership.Local) return;

            _running = true;
            operationState = OperationState.Connecting;

            switch (ConnectionMode)
            {
                case FanucConnectionMode.FTP:
                    StartAsyncRoutine(PollIntervalMs, PollFtp);
                    break;
                case FanucConnectionMode.JStream:
                    StartAsyncRoutine(0, PollJStream);
                    break;
                case FanucConnectionMode.TruComm:
                    StartAsyncRoutine(0, PollTruCommState);
                    _cmdThread = new Thread(CmdAckLoop) { IsBackground = true, Name = "FanucCmdRx" };
                    _cmdThread.Start();
                    break;
            }
        }

        /// <inheritdoc/>
        public override void StopExecution()
        {
            _running = false;
            if (ConnectionMode == FanucConnectionMode.TruComm)
                try { SendCommand(CMD_STOP, 500); } catch { }
            DisconnectState();
            DisconnectCmd();
            (this as IArmDriver).Stop();
        }

        /// <summary>Sets the controller speed override (1–100%).</summary>
        public void SetSpeedOverride(int percent)
        {
            int spd = Mathf.Clamp(percent, 1, 100);
            SendCommand($"{CMD_SETSPEED} {spd}");
        }

        /// <summary>Sends a MoveL command to the robot using the inspector TCP position/rotation fields.</summary>
        [UnityEngine.ContextMenu("Send TCP Target Now")]
        public void SendTcpTargetNow()
        {
            if (ConnectionMode != FanucConnectionMode.TruComm) return;
            int spd = Mathf.Clamp(_tcpSpeed, 1, 2000);
            string cmd = string.Format(CultureInfo.InvariantCulture,
                CMD_MOVEL + " {0:F3} {1:F3} {2:F3} {3:F3} {4:F3} {5:F3} {6} {7}",
                _tcpPosition.x, _tcpPosition.y, _tcpPosition.z,
                _tcpRotation.x, _tcpRotation.y, _tcpRotation.z, spd, 50);
            Debug.Log($"[FanucCRX] Sending MoveL: pos={_tcpPosition}, rot={_tcpRotation}, speed={spd}");
            new Thread(() =>
            {
                int result = SendCommand(cmd);
                Debug.Log($"[FanucCRX] MoveL ack: {result}");
            })
            { IsBackground = true }.Start();
        }

        /// <summary>Copies the live TCP position/rotation into the inspector target fields.</summary>
        [UnityEngine.ContextMenu("Snap TCP Target to Current")]
        public void SnapTcpToCurrent()
        {
            _tcpPosition = TcpPositionLive;
            _tcpRotation = TcpRotationLive;
        }

        void IArmDriver.MoveJoints(float[] angles, float angularVelocity, float angularAcceleration)
        {
            int spd = Mathf.Clamp(Mathf.RoundToInt(angularVelocity), 1, 100);
            int acc = Mathf.Clamp(Mathf.RoundToInt(angularAcceleration), 1, 100);
            string cmd = string.Format(CultureInfo.InvariantCulture,
                CMD_MOVEJ + " {0:F3} {1:F3} {2:F3} {3:F3} {4:F3} {5:F3} {6} {7}",
                angles[0], angles[1], angles[2], angles[3], angles[4], angles[5], spd, acc);
            int result = SendCommand(cmd);
            if (result != 0)
                Debug.LogWarning($"[FanucCRX] MoveJoints ack status: {result}");
        }

        void IArmDriver.MoveCartesian(Vector3 position, Vector3 rotation,
            float linearVelocity, float angularVelocity,
            float accelerationLinear, float accelerationAngular)
        {
            int spd = Mathf.Clamp(Mathf.RoundToInt(linearVelocity), 1, 2000);
            int acc = Mathf.Clamp(Mathf.RoundToInt(accelerationLinear), 1, 100);
            string cmd = string.Format(CultureInfo.InvariantCulture,
                CMD_MOVEL + " {0:F3} {1:F3} {2:F3} {3:F3} {4:F3} {5:F3} {6} {7}",
                position.x, position.y, position.z, rotation.x, rotation.y, rotation.z, spd, acc);
            int result = SendCommand(cmd);
            if (result != 0)
                Debug.LogWarning($"[FanucCRX] MoveCartesian ack status: {result}");
        }

        void IArmDriver.JogJoints(float[] angularVelocities, float angularAcceleration)
        {
            int acc = Mathf.Clamp(Mathf.RoundToInt(angularAcceleration), 1, 100);
            string cmd = string.Format(CultureInfo.InvariantCulture,
                CMD_JOGJ + " {0:F3} {1:F3} {2:F3} {3:F3} {4:F3} {5:F3} {6}",
                angularVelocities[0], angularVelocities[1], angularVelocities[2],
                angularVelocities[3], angularVelocities[4], angularVelocities[5], acc);
            SendCommand(cmd, 1000);
        }

        void IArmDriver.JogCartesian(Vector3 linearVelocity, Vector3 angularVelocity,
            float accelerationLinear, float accelerationAngular)
        {
            int acc = Mathf.Clamp(Mathf.RoundToInt(accelerationLinear), 1, 100);
            string cmd = string.Format(CultureInfo.InvariantCulture,
                CMD_JOGL + " {0:F3} {1:F3} {2:F3} {3:F3} {4:F3} {5:F3} {6}",
                linearVelocity.x, linearVelocity.y, linearVelocity.z,
                angularVelocity.x, angularVelocity.y, angularVelocity.z, acc);
            SendCommand(cmd, 1000);
        }

        void IArmDriver.JogJointsTarget(float[] targetAngles, float angularVelocity, float angularAcceleration)
        {
            (this as IArmDriver).MoveJoints(targetAngles, angularVelocity, angularAcceleration);
        }

        void IArmDriver.JogCartesianTarget(Vector3 targetPosition, Vector3 targetRotation,
            float linearVelocity, float angularVelocity,
            float accelerationLinear, float accelerationAngular)
        {
            (this as IArmDriver).MoveCartesian(targetPosition, targetRotation,
                linearVelocity, angularVelocity, accelerationLinear, accelerationAngular);
        }

        void IArmDriver.PlayProgram(string programName)
        {
            int progId = 1;
            string cmd = $"{CMD_RUNPROG} {progId}";
            int result = SendCommand(cmd);
            if (result != 0)
                Debug.LogWarning($"[FanucCRX] PlayProgram ack status: {result}");
        }

        void IArmDriver.Pause()
        {
            SendCommand(CMD_STOP, 1000);
        }

        void IArmDriver.Continue()
        {
            Debug.LogWarning("[FanucCRX] Continue not supported via TruComm.");
        }

        void IArmDriver.Stop()
        {
            SendCommand(CMD_STOP, 1000);
        }

        void IArmDriver.Reset()
        {
            SendCommand(CMD_RESET, 1000);
        }

        #endregion

        #region Private Methods

        private void PollFtp()
        {
            try
            {
                string data = FtpDownloadString($"ftp://{FanucIp}/curpos.dg");
                if (data == null) return;

                ParseJointsFtp(data);
                ParseTcpFtp(data);
                LogFirstPoll();
                SetReady();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FanucCRX] FTP poll error: {ex.Message}");
                SetFault();
            }
        }

        private string FtpDownloadString(string url)
        {
            var request = (FtpWebRequest)WebRequest.Create(url);
            request.Method = WebRequestMethods.Ftp.DownloadFile;
            request.Credentials = new NetworkCredential("", "");
            request.Timeout = 3000;
            request.ReadWriteTimeout = 3000;
            request.UseBinary = true;
            request.UsePassive = true;

            using var response = (FtpWebResponse)request.GetResponse();
            using var stream = response.GetResponseStream();
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }

        private void ParseJointsFtp(string data)
        {
            foreach (Match m in _jointRegex.Matches(data))
            {
                int joint = int.Parse(m.Groups[1].Value) - 1;
                if (joint >= 0 && joint < 6)
                    if (float.TryParse(m.Groups[2].Value, NumberStyles.Float,
                        CultureInfo.InvariantCulture, out float val))
                        Arm._jointAngles[joint] = val;
            }
        }

        private void ParseTcpFtp(string data)
        {
            int worldIdx = data.IndexOf("CURRENT WORLD POSITION:");
            if (worldIdx < 0) return;
            string worldSection = data.Substring(worldIdx);

            Vector3 pos = Vector3.zero, rot = Vector3.zero;
            foreach (Match m in _cartRegex.Matches(worldSection))
            {
                if (!float.TryParse(m.Groups[2].Value, NumberStyles.Float,
                    CultureInfo.InvariantCulture, out float val)) continue;
                switch (m.Groups[1].Value)
                {
                    case "X": pos.x = val; break;
                    case "Y": pos.y = val; break;
                    case "Z": pos.z = val; break;
                    case "W": rot.x = val; break;
                    case "P": rot.y = val; break;
                    case "R": rot.z = val; break;
                }
            }
            Arm._tcpTransformation = new Transformation(pos, rot);
        }

        private void PollJStream()
        {
            try
            {
                EnsureStateConnected();
                string line = ReadStateLine();
                if (line == null) return;

                string[] parts = line.Split(',');
                if (parts.Length >= 6)
                {
                    for (int i = 0; i < 6; i++)
                        if (TryParseFloat(parts[i], out float val))
                            Arm._jointAngles[i] = val;
                    LogFirstPoll();
                    SetReady();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FanucCRX] JStream error: {ex.Message}");
                DisconnectState();
                SetFault();
                Thread.Sleep(1000);
            }
        }

        private void PollTruCommState()
        {
            try
            {
                EnsureStateConnected();
                string line = ReadStateLine();
                if (line == null) return;

                string[] parts = line.Split(',');

                int offset = 0;
                if (parts.Length > 0 && parts[0].Trim() == "S")
                    offset = 1;

                if (parts.Length < offset + 18) return;

                for (int i = 0; i < 6; i++)
                    if (TryParseFloat(parts[offset + i], out float jval))
                        Arm._jointAngles[i] = jval;

                Vector3 pos = Vector3.zero, rot = Vector3.zero;
                if (TryParseFloat(parts[offset + 6], out float x)) pos.x = x;
                if (TryParseFloat(parts[offset + 7], out float y)) pos.y = y;
                if (TryParseFloat(parts[offset + 8], out float z)) pos.z = z;
                if (TryParseFloat(parts[offset + 9], out float w)) rot.x = w;
                if (TryParseFloat(parts[offset + 10], out float p)) rot.y = p;
                if (TryParseFloat(parts[offset + 11], out float r)) rot.z = r;
                Arm._tcpTransformation = new Transformation(pos, rot);
                TcpPositionLive = pos;
                TcpRotationLive = rot;

                ParseBool(parts[offset + 12], out bool srv); ServoOn = srv;
                ParseInt(parts[offset + 13], out int flt); FaultCode = flt;
                ParseInt(parts[offset + 14], out int run); ProgramRunning = run;
                ParseInt(parts[offset + 15], out int mode); RobotMode = mode;
                ParseBool(parts[offset + 16], out bool estop); EStopActive = estop;
                ParseInt(parts[offset + 17], out int spd); SpeedOverride = spd;

                _lastStateTime.Restart();
                LogFirstPoll();

                if (FaultCode != 0 || EStopActive)
                    SetFault();
                else
                    SetReady();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FanucCRX] TruComm state error: {ex.Message}");
                DisconnectState();
                SetFault();
                Thread.Sleep(1000);
            }
        }

        private void CmdAckLoop()
        {
            while (_running)
            {
                try
                {
                    EnsureCmdConnected();
                    Thread.Sleep(500);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[FanucCRX] Cmd connection error: {ex.Message}");
                    DisconnectCmd();
                    Thread.Sleep(2000);
                }
            }
        }

        private void EnsureStateConnected()
        {
            if (_stateClient != null && _stateClient.Connected) return;

            DisconnectState();
            Debug.Log($"[FanucCRX] Connecting state socket to {FanucIp}:{StatePort}...");
            _stateClient = new TcpClient();
            _stateClient.Connect(FanucIp, StatePort);
            _stateClient.ReceiveTimeout = 5000;
            _stateStream = _stateClient.GetStream();
            _stateBuffer = "";
            _lastStateTime.Restart();
            Debug.Log("[FanucCRX] State socket connected.");
        }

        private void EnsureCmdConnected()
        {
            if (_cmdClient != null && _cmdClient.Connected) return;

            DisconnectCmd();
            Debug.Log($"[FanucCRX] Connecting command socket to {FanucIp}:{CommandPort}...");
            _cmdClient = new TcpClient();
            _cmdClient.Connect(FanucIp, CommandPort);
            _cmdClient.ReceiveTimeout = 5000;
            _cmdClient.SendTimeout = 3000;
            _cmdStream = _cmdClient.GetStream();
            _cmdBuffer = "";
            Debug.Log("[FanucCRX] Command socket connected.");
        }

        private string ReadStateLine()
        {
            byte[] buf = new byte[2048];
            int n = _stateStream.Read(buf, 0, buf.Length);
            if (n == 0)
            {
                DisconnectState();
                return null;
            }

            _stateBuffer += Encoding.ASCII.GetString(buf, 0, n);

            string lastLine = null;
            int idx;
            while ((idx = _stateBuffer.IndexOf('\n')) >= 0)
            {
                string line = _stateBuffer.Substring(0, idx).TrimEnd('\r');
                _stateBuffer = _stateBuffer.Substring(idx + 1);
                if (!string.IsNullOrWhiteSpace(line))
                    lastLine = line;
            }
            return lastLine;
        }

        private void DisconnectState()
        {
            try { _stateStream?.Close(); } catch { }
            try { _stateClient?.Close(); } catch { }
            _stateStream = null;
            _stateClient = null;
            _stateBuffer = "";
        }

        private void DisconnectCmd()
        {
            try { _cmdStream?.Close(); } catch { }
            try { _cmdClient?.Close(); } catch { }
            _cmdStream = null;
            _cmdClient = null;
            _cmdBuffer = "";
        }

        private int SendCommand(string commandLine, int timeoutMs = 3000)
        {
            if (ConnectionMode != FanucConnectionMode.TruComm)
            {
                Debug.LogWarning("[FanucCRX] Commands only supported in TruComm mode.");
                return -1;
            }

            lock (_cmdLock)
            {
                try
                {
                    EnsureCmdConnected();

                    byte[] data = Encoding.ASCII.GetBytes(commandLine + "\n");
                    _cmdStream.Write(data, 0, data.Length);
                    _cmdStream.Flush();

                    var sw = Stopwatch.StartNew();
                    while (sw.ElapsedMilliseconds < timeoutMs)
                    {
                        if (_cmdStream.DataAvailable)
                        {
                            byte[] buf = new byte[256];
                            int n = _cmdStream.Read(buf, 0, buf.Length);
                            if (n > 0)
                            {
                                _cmdBuffer += Encoding.ASCII.GetString(buf, 0, n);
                                int idx = _cmdBuffer.IndexOf('\n');
                                if (idx >= 0)
                                {
                                    string ackLine = _cmdBuffer.Substring(0, idx).TrimEnd('\r');
                                    _cmdBuffer = _cmdBuffer.Substring(idx + 1);

                                    string[] parts = ackLine.Split(',');
                                    if (parts.Length >= 3 && parts[0].Trim() == "A")
                                    {
                                        ParseInt(parts[2], out int ackStatus);
                                        return ackStatus;
                                    }
                                }
                            }
                        }
                        Thread.Sleep(10);
                    }

                    Debug.LogWarning("[FanucCRX] Command ack timeout.");
                    return -2;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[FanucCRX] SendCommand error: {ex.Message}");
                    DisconnectCmd();
                    return -3;
                }
            }
        }

        private void LogFirstPoll()
        {
            if (_loggedFirstPoll) return;
            _loggedFirstPoll = true;
            Debug.Log($"[FanucCRX] Connected ({ConnectionMode})! Joints: " +
                $"[{Arm._jointAngles[0]:F1}, {Arm._jointAngles[1]:F1}, {Arm._jointAngles[2]:F1}, " +
                $"{Arm._jointAngles[3]:F1}, {Arm._jointAngles[4]:F1}, {Arm._jointAngles[5]:F1}]");
        }

        private void SetReady()
        {
            if (operationState != OperationState.Ready)
                operationState = OperationState.Ready;
        }

        private void SetFault()
        {
            if (operationState != OperationState.Fault)
                operationState = OperationState.Fault;
        }

        private static bool TryParseFloat(string s, out float val) =>
            float.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out val);

        private static bool ParseInt(string s, out int val) =>
            int.TryParse(s.Trim(), out val);

        private static bool ParseBool(string s, out bool val)
        {
            string t = s.Trim().ToUpperInvariant();
            val = t == "TRUE" || t == "1" || t == "ON";
            return true;
        }

        #endregion
    }
}