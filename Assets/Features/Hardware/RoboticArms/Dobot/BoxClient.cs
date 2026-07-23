using System;
using System.Net.Sockets;
using System.Text;
using Newtonsoft.Json;
using UnityEngine;

/// <summary>
/// Blocking TCP client for the Python box server (open-crate rim detection).
/// Speaks the "BOX?" binary protocol (see CityCleanDetection/box/server.py),
/// default port 9880. All methods block, so call them from a worker thread
/// (never the Unity main thread).
///
/// NOTE: the magic here is 0x424F583F ("BOX?") — the current box_server.py
/// protocol. Do NOT use the stale 0x54505657 ("TPVW") constant from the old
/// robotics-engine TopViewClient; port 9880 now serves box rim detection.
/// </summary>
public class BoxClient : IDisposable
{
    private const uint Magic = 0x424F583F; // "BOX?"
    private const int HeaderSize = 13;     // magic(4)+type(1)+seq(4)+len(4)

    private const byte MsgDetectReq = 0x01;
    private const byte MsgPing = 0x03;
    private const byte MsgDetectResp = 0x81;
    private const byte MsgPong = 0x83;
    private const byte MsgError = 0xFF;

    private readonly string _host;
    private readonly int _port;
    private readonly int _connectTimeoutMs;
    private Socket _socket;
    private uint _seq;

    public BoxClient(string host, int port = 9880, int connectTimeoutMs = 4000)
    {
        _host = host;
        _port = port;
        _connectTimeoutMs = connectTimeoutMs;
    }

    public bool IsConnected => _socket != null && _socket.Connected;

    /// <summary>Open the connection. Throws on failure.</summary>
    public void Connect()
    {
        Close();
        var sock = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        sock.NoDelay = true;
        var ar = sock.BeginConnect(_host, _port, null, null);
        if (!ar.AsyncWaitHandle.WaitOne(_connectTimeoutMs, true))
        {
            sock.Close();
            throw new TimeoutException($"Connect to {_host}:{_port} timed out");
        }
        sock.EndConnect(ar);
        sock.ReceiveTimeout = 30000;
        sock.SendTimeout = 30000;
        _socket = sock;
    }

    private void EnsureConnected()
    {
        if (!IsConnected) Connect();
    }

    /// <summary>Liveness check. Returns true if the server replies with PONG.</summary>
    public bool Ping()
    {
        EnsureConnected();
        uint seq = NextSeq();
        SendMessage(MsgPing, seq, Array.Empty<byte>());
        ReadMessage(out byte type, out _, out _);
        return type == MsgPong;
    }

    /// <summary>
    /// Run box rim detection on a point cloud. Points must be in the CAMERA
    /// frame, metres (the frame the detector was tuned on).
    /// </summary>
    public BoxDto Detect(Vector3[] points)
    {
        return Detect(points, points?.Length ?? 0);
    }

    /// <summary>
    /// Run box rim detection on the first <paramref name="count"/> points of a reusable
    /// buffer (camera frame, metres) — so a large pooled array can be sent without
    /// shipping its unused tail.
    /// </summary>
    public BoxDto Detect(Vector3[] points, int count)
    {
        if (points == null || count <= 0) throw new ArgumentException("empty point cloud");
        if (count > points.Length) count = points.Length;
        byte[] payload = PackFloat32(points, count);
        return Detect(payload, payload.Length);
    }

    /// <summary>
    /// Trigger-only detection: send NO cloud (empty payload) and the server grabs a
    /// frame from its own camera (Vzense), runs box detection, and returns the result.
    /// Use this for the eye-in-hand pick with the arm stationary at the pose — Unity
    /// never touches the camera or a point cloud. Requires the server's empty-payload
    /// branch (box/server.py).
    /// </summary>
    public BoxDto Detect()
    {
        EnsureConnected();
        uint seq = NextSeq();
        SendMessage(MsgDetectReq, seq, Array.Empty<byte>(), 0);
        byte[] body = ReadExpected(MsgDetectResp);
        return JsonConvert.DeserializeObject<BoxDto>(Encoding.UTF8.GetString(body));
    }

    /// <summary>Run detection on a pre-packed N*3 float32 little-endian cloud.</summary>
    public BoxDto Detect(byte[] cloudFloat32, int byteLength)
    {
        EnsureConnected();
        uint seq = NextSeq();
        SendMessage(MsgDetectReq, seq, cloudFloat32, byteLength);
        byte[] body = ReadExpected(MsgDetectResp);
        return JsonConvert.DeserializeObject<BoxDto>(Encoding.UTF8.GetString(body));
    }

    // ── framing ──────────────────────────────────────────────────────

    private uint NextSeq() => ++_seq;

    private byte[] ReadExpected(byte expected)
    {
        ReadMessage(out byte type, out _, out byte[] body);
        if (type == MsgError)
        {
            var err = JsonConvert.DeserializeObject<BoxErrorDto>(Encoding.UTF8.GetString(body));
            throw new Exception($"Server error {err?.code}: {err?.message}");
        }
        if (type != expected)
            throw new Exception($"Unexpected response type 0x{type:X2} (wanted 0x{expected:X2})");
        return body;
    }

    private void SendMessage(byte type, uint seq, byte[] payload, int length = -1)
    {
        if (length < 0) length = payload?.Length ?? 0;
        var header = new byte[HeaderSize];
        WriteUInt32(header, 0, Magic);
        header[4] = type;
        WriteUInt32(header, 5, seq);
        WriteUInt32(header, 9, (uint)length);
        SendAll(header, header.Length);
        if (length > 0) SendAll(payload, length);
    }

    private void ReadMessage(out byte type, out uint seq, out byte[] payload)
    {
        byte[] header = ReadExact(HeaderSize);
        uint magic = ReadUInt32(header, 0);
        if (magic != Magic) throw new Exception($"Bad magic 0x{magic:X8}");
        type = header[4];
        seq = ReadUInt32(header, 5);
        uint len = ReadUInt32(header, 9);
        payload = len > 0 ? ReadExact((int)len) : Array.Empty<byte>();
    }

    private void SendAll(byte[] data, int length)
    {
        int sent = 0;
        while (sent < length)
            sent += _socket.Send(data, sent, length - sent, SocketFlags.None);
    }

    private byte[] ReadExact(int count)
    {
        var buf = new byte[count];
        int read = 0;
        while (read < count)
        {
            int n = _socket.Receive(buf, read, count - read, SocketFlags.None);
            if (n <= 0) throw new Exception("Connection closed by server");
            read += n;
        }
        return buf;
    }

    /// <summary>Pack the first <paramref name="count"/> points as N*3 float32, little-endian (matches the server).</summary>
    private static byte[] PackFloat32(Vector3[] points, int count)
    {
        var floats = new float[count * 3];
        for (int i = 0; i < count; i++)
        {
            floats[i * 3] = points[i].x;
            floats[i * 3 + 1] = points[i].y;
            floats[i * 3 + 2] = points[i].z;
        }
        var bytes = new byte[floats.Length * sizeof(float)];
        Buffer.BlockCopy(floats, 0, bytes, 0, bytes.Length);
        return bytes;
    }

    private static void WriteUInt32(byte[] b, int off, uint v)
    {
        b[off] = (byte)(v & 0xFF);
        b[off + 1] = (byte)((v >> 8) & 0xFF);
        b[off + 2] = (byte)((v >> 16) & 0xFF);
        b[off + 3] = (byte)((v >> 24) & 0xFF);
    }

    private static uint ReadUInt32(byte[] b, int off) =>
        (uint)(b[off] | (b[off + 1] << 8) | (b[off + 2] << 16) | (b[off + 3] << 24));

    public void Close()
    {
        try { _socket?.Close(); } catch { /* ignore */ }
        _socket = null;
    }

    public void Dispose() => Close();
}

// ── wire DTOs (snake_case to match box_summary in box/box.py) ──────────────

[Serializable]
public class BoxDto
{
    public bool found;
    public float confidence;
    public int n_points;
    public BoxGeometryDto box;   // null when found == false
    public float elapsed_ms;
}

[Serializable]
public class BoxGeometryDto
{
    public float[][] corners;    // 4 rim corners, camera frame (m)
    public float[] center;       // rim centre (m)
    public float yaw_deg;
    public float[] normal;       // rim-plane normal (approach axis)
    public float[] long_axis;
    public float[] short_axis;
    public float[] dimensions;   // [long, short] side lengths (m)
}

[Serializable]
public class BoxErrorDto
{
    public int code;
    public string message;
}
