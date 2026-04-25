using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using TruOS.Shared.Features.Utilities.Connections;
using UnityEngine;

/// <summary>
/// Client for the FANUC REG_SERVER Karel program.
/// Single TCP connection, request/response protocol for reading and writing
/// integer registers (R[]), flags (F[]), position registers (PR[]), and
/// joint position registers (JP[]).
/// Thread-safe: all requests are serialized through a connection lock.
///
/// Karel's formatted READ consumes one full line (\r\n) per call, so each
/// field is sent as its own \r\n-terminated line.
///
/// Connection lifecycle is managed by <see cref="ManagedConnection"/>.
/// </summary>
public class RegServerClient : IDisposable
{
    public enum RegisterType { R, F, PR, JP }

    #region Subscription

    public class Subscription : IDisposable
    {
        public RegisterType Type { get; }
        public int Index { get; }

        internal readonly Action<object> Callback;
        internal readonly int IntervalMs;
        internal long NextFireTicks;
        internal volatile bool Active = true;

        private readonly RegServerClient _owner;

        internal Subscription(RegServerClient owner, RegisterType type, int index,
            Action<object> callback, int intervalMs)
        {
            _owner = owner;
            Type = type;
            Index = index;
            Callback = callback;
            IntervalMs = intervalMs;
        }

        public void Dispose()
        {
            Active = false;
            lock (_owner._subLock)
                _owner._subscriptions.Remove(this);
        }
    }

    #endregion

    private readonly string _host;
    private readonly int _port;

    private TcpClient _client;
    private NetworkStream _stream;
    private string _readBuffer = "";
    private readonly object _connLock = new();

    private volatile bool _running;
    private Thread _pollThread;
    private readonly List<Subscription> _subscriptions = new();
    internal readonly object _subLock = new();
    private readonly ConcurrentQueue<Action> _callbackQueue;

    public ManagedConnection Connection { get; }

    public RegServerClient(string host, int port, ConcurrentQueue<Action> callbackQueue)
    {
        _host = host;
        _port = port;
        _callbackQueue = callbackQueue;

        Connection = new ManagedConnection($"RegServer({host}:{port})", new ManagedConnection.Policy
        {
            MaxRetries = -1,
            RetryDelay = 3f,
            BackoffMultiplier = 1.5f,
            MaxRetryDelay = 30f,
            HeartbeatTimeout = 0f,
        });
        Connection.OnConnectRequested += () => ThreadPool.QueueUserWorkItem(_ => DoConnect());
        Connection.OnDisconnectRequested += Disconnect;
    }

    #region Lifecycle

    public void Connect()
    {
        _running = true;
        Connection.RequestConnect();
    }

    private void DoConnect()
    {
        try
        {
            lock (_connLock)
            {
                Disconnect();
                _client = new TcpClient();
                _client.Connect(_host, _port);
                _client.ReceiveTimeout = 5000;
                _client.SendTimeout = 3000;
                _client.NoDelay = true;
                _stream = _client.GetStream();
                _readBuffer = "";
            }

            Debug.Log($"[FanucCRX] RegServerClient connected to {_host}:{_port}");
            _callbackQueue.Enqueue(() => Connection.NotifyConnected());
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[FanucCRX] RegServerClient connection failed: {ex.Message}");
            _callbackQueue.Enqueue(() => Connection.NotifyFailure(ex.Message));
        }
    }

    public void Dispose()
    {
        _running = false;
        Connection.RequestDisconnect();
        _pollThread?.Join(2000);
        _pollThread = null;

        lock (_subLock)
        {
            foreach (var sub in _subscriptions)
                sub.Active = false;
            _subscriptions.Clear();
        }
    }

    private void Disconnect()
    {
        lock (_connLock)
        {
            try { _stream?.Close(); } catch { }
            try { _client?.Close(); } catch { }
            _stream = null;
            _client = null;
            _readBuffer = "";
        }
    }

    #endregion

    #region Register Access

    public int ReadRegister(int index)
    {
        string response = SendFields("R", "R", index.ToString());
        string[] parts = response.Split(',');
        if (parts.Length >= 4 && int.TryParse(parts[3].Trim(), out int val))
            return val;
        ThrowIfError(response, "R", index);
        throw new Exception($"[FanucCRX] Invalid response for R[{index}]: {response}");
    }

    public void WriteRegister(int index, int value)
    {
        string response = SendFields("W", "R", index.ToString(), value.ToString());
        ValidateWriteResponse(response, "R", index);
    }

    public bool ReadFlag(int index)
    {
        string response = SendFields("R", "F", index.ToString());
        string[] parts = response.Split(',');
        if (parts.Length >= 4 && int.TryParse(parts[3].Trim(), out int val))
            return val != 0;
        ThrowIfError(response, "F", index);
        throw new Exception($"[FanucCRX] Invalid response for F[{index}]: {response}");
    }

    public void WriteFlag(int index, bool value)
    {
        string response = SendFields("W", "F", index.ToString(), value ? "1" : "0");
        ValidateWriteResponse(response, "F", index);
    }

    public float[] ReadPositionRegister(int index)
    {
        string response = SendFields("R", "PR", index.ToString());
        return ParseFloatArrayResponse(response, "PR", index, 6);
    }

    /// <summary>
    /// Writes X,Y,Z,W,P,R to a position register.
    /// Config (F/N, U/D, T/B, turns) is preserved from whatever is already
    /// on the register — pre-set it on the Teach Pendant.
    /// </summary>
    public void WritePositionRegister(int index, float[] values)
    {
        if (values == null || values.Length != 6)
            throw new ArgumentException("PR requires exactly 6 values (X, Y, Z, W, P, R).");
        string response = SendFields("W", "PR", index.ToString(),
            values[0].ToString("F3", CultureInfo.InvariantCulture),
            values[1].ToString("F3", CultureInfo.InvariantCulture),
            values[2].ToString("F3", CultureInfo.InvariantCulture),
            values[3].ToString("F3", CultureInfo.InvariantCulture),
            values[4].ToString("F3", CultureInfo.InvariantCulture),
            values[5].ToString("F3", CultureInfo.InvariantCulture));
        ValidateWriteResponse(response, "PR", index);
    }

    public float[] ReadJointPositionRegister(int index)
    {
        string response = SendFields("R", "JP", index.ToString());
        return ParseFloatArrayResponse(response, "JP", index, 6);
    }

    public void WriteJointPositionRegister(int index, float[] values)
    {
        if (values == null || values.Length != 6)
            throw new ArgumentException("JP requires exactly 6 values (j1-j6).");
        string response = SendFields("W", "JP", index.ToString(),
            values[0].ToString("F3", CultureInfo.InvariantCulture),
            values[1].ToString("F3", CultureInfo.InvariantCulture),
            values[2].ToString("F3", CultureInfo.InvariantCulture),
            values[3].ToString("F3", CultureInfo.InvariantCulture),
            values[4].ToString("F3", CultureInfo.InvariantCulture),
            values[5].ToString("F3", CultureInfo.InvariantCulture));
        ValidateWriteResponse(response, "JP", index);
    }

    public void Heartbeat()
    {
        string response = SendFields("H");
        if (response.Trim() != "OK")
            throw new Exception($"[FanucCRX] Unexpected heartbeat response: {response}");
    }

    #endregion

    #region Subscriptions

    public Subscription Subscribe(RegisterType type, int index, Action<object> callback,
        int intervalMs = 50)
    {
        if (callback == null) throw new ArgumentNullException(nameof(callback));
        if (intervalMs < 10) intervalMs = 10;

        var sub = new Subscription(this, type, index, callback, intervalMs)
        {
            NextFireTicks = DateTime.UtcNow.Ticks
        };

        lock (_subLock)
            _subscriptions.Add(sub);

        EnsurePollThreadRunning();
        return sub;
    }

    private void EnsurePollThreadRunning()
    {
        if (_pollThread != null && _pollThread.IsAlive) return;
        _pollThread = new Thread(SubscriptionLoop) { IsBackground = true, Name = "FanucRegPoll" };
        _pollThread.Start();
    }

    #endregion

    #region Protocol

    /// <summary>
    /// Sends each field as a separate \r\n-terminated line (one per Karel READ),
    /// then reads the single-line response.
    /// </summary>
    private string SendFields(params string[] fields)
    {
        lock (_connLock)
        {
            if (_client == null || _stream == null)
                throw new InvalidOperationException("[FanucCRX] RegServerClient is not connected.");

            foreach (string field in fields)
            {
                byte[] data = Encoding.ASCII.GetBytes(field + "\r\n");
                _stream.Write(data, 0, data.Length);
                _stream.Flush();
            }

            return ReadLine();
        }
    }

    private string ReadLine()
    {
        byte[] buf = new byte[1024];
        while (true)
        {
            int idx = _readBuffer.IndexOf('\n');
            if (idx >= 0)
            {
                string line = _readBuffer.Substring(0, idx).TrimEnd('\r');
                _readBuffer = _readBuffer.Substring(idx + 1);
                return line;
            }

            int n = _stream.Read(buf, 0, buf.Length);
            if (n == 0)
                throw new IOException("REG_SERVER closed the connection.");
            _readBuffer += Encoding.ASCII.GetString(buf, 0, n);
        }
    }

    #endregion

    #region Parsing

    private float[] ParseFloatArrayResponse(string response, string regType, int index, int count)
    {
        ThrowIfError(response, regType, index);
        string[] parts = response.Split(',');
        int offset = 3; // R,<type>,<idx>,v1,...
        if (parts.Length < offset + count)
            throw new Exception($"[FanucCRX] Invalid response for {regType}[{index}]: {response}");

        float[] result = new float[count];
        for (int i = 0; i < count; i++)
        {
            if (!float.TryParse(parts[offset + i].Trim(), NumberStyles.Float,
                CultureInfo.InvariantCulture, out result[i]))
                throw new Exception(
                    $"[FanucCRX] Failed to parse value {i} in {regType}[{index}] response: {response}");
        }
        return result;
    }

    private static void ValidateWriteResponse(string response, string regType, int index)
    {
        ThrowIfError(response, regType, index);
        if (response.Trim() != "OK")
            throw new Exception(
                $"[FanucCRX] Unexpected write response for {regType}[{index}]: {response}");
    }

    private static void ThrowIfError(string response, string regType, int index)
    {
        if (response.StartsWith("ERROR"))
            throw new Exception($"[FanucCRX] Error accessing {regType}[{index}]: {response}");
    }

    #endregion

    #region Subscription Loop

    private void SubscriptionLoop()
    {
        while (_running)
        {
            if (!Connection.IsConnected)
            {
                Thread.Sleep(100);
                continue;
            }

            Subscription[] snapshot;
            lock (_subLock)
                snapshot = _subscriptions.ToArray();

            if (snapshot.Length == 0)
            {
                Thread.Sleep(50);
                continue;
            }

            long nowTicks = DateTime.UtcNow.Ticks;
            bool didWork = false;

            foreach (var sub in snapshot)
            {
                if (!sub.Active || !_running) break;
                if (nowTicks < sub.NextFireTicks) continue;

                didWork = true;
                sub.NextFireTicks = nowTicks + sub.IntervalMs * TimeSpan.TicksPerMillisecond;

                try
                {
                    object value = sub.Type switch
                    {
                        RegisterType.R => ReadRegister(sub.Index),
                        RegisterType.F => ReadFlag(sub.Index),
                        RegisterType.PR => ReadPositionRegister(sub.Index),
                        RegisterType.JP => ReadJointPositionRegister(sub.Index),
                        _ => throw new ArgumentOutOfRangeException()
                    };

                    var callback = sub.Callback;
                    if (sub.Active)
                        _callbackQueue.Enqueue(() => callback(value));
                }
                catch (Exception ex)
                {
                    if (!_running) break;
                    Debug.LogWarning(
                        $"[FanucCRX] Subscription read failed for {sub.Type}[{sub.Index}]: {ex.Message}");
                    _callbackQueue.Enqueue(() => Connection.NotifyDisconnected());
                    break;
                }
            }

            if (!didWork)
                Thread.Sleep(5);
        }
    }

    #endregion
}
