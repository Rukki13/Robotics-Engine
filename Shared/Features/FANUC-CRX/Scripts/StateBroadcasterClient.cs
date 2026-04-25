using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using TruOS.Shared.Features.Utilities.Connections;
using UnityEngine;

/// <summary>
/// Client for the FANUC STATE_BROADCASTER Karel program.
/// Connects to a TCP socket and receives a continuous stream of CSV lines
/// containing robot state at ~20Hz. Parses each line and dispatches an
/// <see cref="OnStateReceived"/> callback on the Unity main thread.
///
/// Connection lifecycle is managed by <see cref="ManagedConnection"/>.
/// </summary>
public class StateBroadcasterClient : IDisposable
{
    public struct RobotState
    {
        public int CycleCount;
        public float[] JointAngles;  // 6 values, degrees
        public Vector3 TcpPosition;  // X, Y, Z in mm
        public Vector3 TcpRotation;  // W, P, R in degrees
        public bool ServoOn;
        public int FaultCode;
        public int ProgramRunning;   // 0=idle, 1=running, 2=paused
        public int RobotMode;        // 1=T1, 2=T2, 3=AUTO
        public bool EStopActive;
        public int SpeedOverride;    // 1-100
    }

    public Action<RobotState> OnStateReceived;

    private readonly string _host;
    private readonly int _port;

    private TcpClient _client;
    private NetworkStream _stream;
    private string _readBuffer = "";

    private volatile bool _running;
    private Thread _readThread;
    private readonly ConcurrentQueue<Action> _callbackQueue;

    public ManagedConnection Connection { get; }

    public StateBroadcasterClient(string host, int port, ConcurrentQueue<Action> callbackQueue)
    {
        _host = host;
        _port = port;
        _callbackQueue = callbackQueue;

        Connection = new ManagedConnection($"StateBroadcaster({host}:{port})", new ManagedConnection.Policy
        {
            MaxRetries = -1,
            RetryDelay = 3f,
            BackoffMultiplier = 1.5f,
            MaxRetryDelay = 30f,
            HeartbeatTimeout = 10f,
        });
        Connection.OnConnectRequested += () => ThreadPool.QueueUserWorkItem(_ => DoConnect());
        Connection.OnDisconnectRequested += () =>
        {
            _running = false;
            Disconnect();
        };
    }

    #region Lifecycle

    public void Connect() => Connection.RequestConnect();

    private void DoConnect()
    {
        try
        {
            _running = false;
            _readThread?.Join(2000);
            _readThread = null;

            Disconnect();

            _client = new TcpClient();
            _client.Connect(_host, _port);
            _client.ReceiveTimeout = 5000;
            _stream = _client.GetStream();
            _readBuffer = "";

            _running = true;
            _readThread = new Thread(ReadLoop) { IsBackground = true, Name = "FanucStateBroadcast" };
            _readThread.Start();

            Debug.Log($"[FanucCRX] StateBroadcasterClient connected to {_host}:{_port}");
            _callbackQueue.Enqueue(() => Connection.NotifyConnected());
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[FanucCRX] StateBroadcasterClient connection failed: {ex.Message}");
            _callbackQueue.Enqueue(() => Connection.NotifyFailure(ex.Message));
        }
    }

    public void Dispose()
    {
        _running = false;
        Connection.RequestDisconnect();
        _readThread?.Join(2000);
        _readThread = null;
    }

    private void Disconnect()
    {
        try { _stream?.Close(); } catch { }
        try { _client?.Close(); } catch { }
        _stream = null;
        _client = null;
        _readBuffer = "";
    }

    #endregion

    #region Read Loop

    private void ReadLoop()
    {
        byte[] buf = new byte[2048];

        while (_running)
        {
            try
            {
                int n = _stream.Read(buf, 0, buf.Length);
                if (n == 0)
                {
                    Debug.LogWarning("[FanucCRX] STATE_BROADCASTER closed the connection.");
                    break;
                }

                _callbackQueue.Enqueue(() => Connection.NotifyHeartbeat());

                _readBuffer += Encoding.ASCII.GetString(buf, 0, n);

                // Process all complete lines, keep only the last one to stay current
                string lastLine = null;
                int idx;
                while ((idx = _readBuffer.IndexOf('\n')) >= 0)
                {
                    string line = _readBuffer.Substring(0, idx).TrimEnd('\r');
                    _readBuffer = _readBuffer.Substring(idx + 1);
                    if (!string.IsNullOrWhiteSpace(line))
                        lastLine = line;
                }

                if (lastLine != null && TryParseLine(lastLine, out var state))
                {
                    var s = state;
                    _callbackQueue.Enqueue(() => OnStateReceived?.Invoke(s));
                }
            }
            catch (IOException) when (!_running)
            {
                break;
            }
            catch (Exception ex)
            {
                if (!_running) break;
                Debug.LogWarning($"[FanucCRX] STATE_BROADCASTER read error: {ex.Message}");
                break;
            }
        }

        if (_running)
        {
            Debug.Log("[FanucCRX] STATE_BROADCASTER disconnected, will reconnect via ManagedConnection.");
            _callbackQueue.Enqueue(() => Connection.NotifyDisconnected());
        }
    }

    #endregion

    #region Parsing

    // Line format: S,cycle_cnt,j1,j2,j3,j4,j5,j6,X,Y,Z,W,P,R,servo_on,fault_num,tp_running,mode,e_stop,speed_ovr
    private static bool TryParseLine(string line, out RobotState state)
    {
        state = default;
        string[] parts = line.Split(',');

        int offset = 0;
        if (parts.Length > 0 && parts[0].Trim() == "S")
            offset = 1;

        // Need: cycle_cnt + 6 joints + 6 tcp + 6 status = 19 fields after 'S'
        if (parts.Length < offset + 19) return false;

        if (!int.TryParse(parts[offset].Trim(), out int cycle)) return false;

        float[] joints = new float[6];
        for (int i = 0; i < 6; i++)
            if (!TryParseFloat(parts[offset + 1 + i], out joints[i])) return false;

        if (!TryParseFloat(parts[offset + 7], out float x)) return false;
        if (!TryParseFloat(parts[offset + 8], out float y)) return false;
        if (!TryParseFloat(parts[offset + 9], out float z)) return false;
        if (!TryParseFloat(parts[offset + 10], out float w)) return false;
        if (!TryParseFloat(parts[offset + 11], out float p)) return false;
        if (!TryParseFloat(parts[offset + 12], out float r)) return false;

        state = new RobotState
        {
            CycleCount = cycle,
            JointAngles = joints,
            TcpPosition = new Vector3(x, y, z),
            TcpRotation = new Vector3(w, p, r),
            ServoOn = ParseBool(parts[offset + 13]),
            FaultCode = ParseInt(parts[offset + 14]),
            ProgramRunning = ParseInt(parts[offset + 15]),
            RobotMode = ParseInt(parts[offset + 16]),
            EStopActive = ParseBool(parts[offset + 17]),
            SpeedOverride = ParseInt(parts[offset + 18])
        };

        return true;
    }

    private static bool TryParseFloat(string s, out float val) =>
        float.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out val);

    private static int ParseInt(string s) =>
        int.TryParse(s.Trim(), out int val) ? val : 0;

    private static bool ParseBool(string s)
    {
        string t = s.Trim().ToUpperInvariant();
        return t == "TRUE" || t == "1" || t == "ON";
    }

    #endregion
}
