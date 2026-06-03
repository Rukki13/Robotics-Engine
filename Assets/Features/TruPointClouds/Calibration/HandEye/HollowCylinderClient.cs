using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;
using Newtonsoft.Json;
using UnityEngine;

namespace TruOS.Features.TruPointClouds.Calibration.HandEye
{
    /// <summary>
    /// Blocking TCP client for the Python hollow-cylinder server ("HCYL" protocol).
    /// All methods block, so call them from a worker thread (never the Unity main
    /// thread). See HollowCylinder/server.py for the wire format.
    /// </summary>
    public class HollowCylinderClient : IDisposable
    {
        private const uint Magic = 0x4843594C; // "HCYL"
        private const int HeaderSize = 13;     // magic(4)+type(1)+seq(4)+len(4)

        private const byte MsgDetectReq = 0x01;
        private const byte MsgSolveReq = 0x02;
        private const byte MsgPing = 0x03;
        private const byte MsgDetectResp = 0x81;
        private const byte MsgSolveResp = 0x82;
        private const byte MsgPong = 0x83;
        private const byte MsgError = 0xFF;

        private readonly string _host;
        private readonly int _port;
        private readonly int _connectTimeoutMs;
        private Socket _socket;
        private uint _seq;

        public HollowCylinderClient(string host, int port, int connectTimeoutMs = 4000)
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

        /// <summary>Run hollow-cylinder detection on a point cloud (camera frame, metres).</summary>
        public HcDetectDto Detect(byte[] cloudFloat32, int byteLength)
        {
            EnsureConnected();
            uint seq = NextSeq();
            SendMessage(MsgDetectReq, seq, cloudFloat32, byteLength);
            byte[] body = ReadExpected(MsgDetectResp);
            return JsonConvert.DeserializeObject<HcDetectDto>(Encoding.UTF8.GetString(body));
        }

        /// <summary>Run the Phase A eye-in-hand solve over the full sample set.</summary>
        public HcSolveDto Solve(IReadOnlyList<HcSampleDto> samples, float dirWeightM = 0.05f)
        {
            EnsureConnected();
            uint seq = NextSeq();
            string json = JsonConvert.SerializeObject(new HcSolveRequest
            {
                samples = new List<HcSampleDto>(samples),
                dir_weight_m = dirWeightM
            });
            SendMessage(MsgSolveReq, seq, Encoding.UTF8.GetBytes(json));
            byte[] body = ReadExpected(MsgSolveResp);
            return JsonConvert.DeserializeObject<HcSolveDto>(Encoding.UTF8.GetString(body));
        }

        // ── framing ──────────────────────────────────────────────────────

        private uint NextSeq() => ++_seq;

        private byte[] ReadExpected(byte expected)
        {
            ReadMessage(out byte type, out _, out byte[] body);
            if (type == MsgError)
            {
                var err = JsonConvert.DeserializeObject<HcErrorDto>(Encoding.UTF8.GetString(body));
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

    // ── wire DTOs (snake_case to match the server JSON) ────────────────────

    [Serializable]
    public class HcSampleDto
    {
        public float[] arm_pos_m;       // [x,y,z] metres, base frame
        public float[] arm_euler_deg;   // [rx,ry,rz] fixed-axis degrees
        public float[] axis_point;      // [x,y,z] camera frame, metres
        public float[] axis_direction;  // unit, camera frame
    }

    [Serializable]
    public class HcSolveRequest
    {
        public List<HcSampleDto> samples;
        public float dir_weight_m;
    }

    [Serializable]
    public class HcDetectDto
    {
        public bool ok;
        public string reason;
        public float radius;
        public float inner_radius;
        public float diameter;
        public float inner_diameter;
        public int n_points;
        public int n_rim_points;
        public int n_inliers;
        public float rms;
        public float[] axis_point;       // null when not detected
        public float[] axis_direction;   // null when not detected
        public float elapsed_ms;
    }

    [Serializable]
    public class HcSolveDto
    {
        public bool ok;
        public string reason;
        public int n_samples;
        public HcCamToFlangeDto camera_to_flange;
        public HcMarkerDto marker;
        public HcResidualsDto residuals;
        public float coverage;
        public HcStabilityDto stability;
        public float score;
        public string band;
        public List<HcPerSampleDto> per_sample;
        public float elapsed_ms;
    }

    [Serializable]
    public class HcCamToFlangeDto
    {
        public float[][] matrix;         // 4x4 row-major
        public float[] translation_m;
        public float[] rpy_deg;
    }

    [Serializable]
    public class HcMarkerDto
    {
        public float[] point_base_m;
        public float[] direction_base;
    }

    [Serializable]
    public class HcResidualsDto
    {
        public float pos_rms_mm;
        public float dir_rms_deg;
        public float pos_max_mm;
        public float dir_max_deg;
    }

    [Serializable]
    public class HcStabilityDto
    {
        public float? loo_rotation_deg;
        public float? loo_translation_mm;
    }

    [Serializable]
    public class HcPerSampleDto
    {
        public int index;
        public float pos_err_mm;
        public float dir_err_deg;
    }

    [Serializable]
    public class HcErrorDto
    {
        public int code;
        public string message;
    }
}
