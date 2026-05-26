using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Buffers.Binary;
using System.Collections;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Net.NetworkInformation;
using TruOS.Shared;
public class SickCola2Driver : Driver, ILidarDriver {

    [Configurable]
    public LidarDevice lidarDevice;
    // ── CONFIG ────────────────────────────────────────────────────────────────
    [Configurable]
    public string ScannerIp = "192.168.12.12";
    [Configurable]
    public string LocalIp = "192.168.12.107";
    [Configurable]
    public int TcpPort = 2122;
    [Configurable]
    public int UdpPort = 5000;

    [Configurable]
    public byte Timeout = 30;                // sec before session idle‑close
    [Configurable]
    public Vector2 angleClamp = new Vector2(0,360);
    // ── STATE ────────────────────────────────────────────────────────────────
    static TcpClient _tcp; static NetworkStream _ns;
    static uint _session;                       // big‑endian in header
    static ushort _req = 1;


    Thread receiveThread;



    public Scan currentScan;
    // ── MAIN ─────────────────────────────────────────────────────────────────
    public override void Initialize() {
        base.Initialize();

        if(Ownership != Ownership.Local) { return; }

        // 3) UDP listen -------------------------------------------------------
        receiveThread = new Thread(ListenUdp);
        receiveThread.Start();
    }

    public bool debugDraw;
    protected override void Update() {
        base.Update();
        if (debugDraw) {
            var s = currentScan;
            var p = currentScan.ToCartesian(angleClamp);
            for (int i = 0; i < p.Count - 1; i++) {
                var rssi = s.Rssi[i];
                Debug.DrawLine(p[i], p[i + 1], new Color32(rssi, rssi, rssi, 255));
            }
        }
    }
    protected override void OnApplicationQuit() {
        base.OnApplicationQuit();   
        receiveThread?.Abort();
    }
    // ── BUILDERS ─────────────────────────────────────────────────────────────
    byte[] BuildOX() {
        // payload = Timeout(1) + ClientID(2×0x00)
        byte[] payload = { Timeout, 0x00, 0x00 };
        return Envelope('O', 'X', payload);
    }

    byte[] BuildMI() {
        byte[] ip = IPAddress.Parse(LocalIp).GetAddressBytes(); Array.Reverse(ip); // LE
        byte[] p = new byte[2 + 40]; int o = 0;
        p[o++] = 0xB0; p[o++] = 0x00;          // index
        p[o++] = 0x00; o += 3;                 // channel + reserved
        p[o++] = 0x01;                       // oEnabled
        p[o++] = 0x04;                       // eInterfaceType = 4 (non‑secure Eth)
        o += 2;                              // reserved
        Array.Copy(ip, 0, p, o, 4); o += 4;      // tReceiverAddress LE
        p[o++] = (byte)(UdpPort & 0xFF); p[o++] = (byte)(UdpPort >> 8);
        p[o++] = 0x01; p[o++] = 0x00;          // u16PublishingFreq = 1
        o += 8;                              // start/stop angle = 0
        p[o++] = 0x3F; p[o++] = 0x00;          // tFeatures = all blocks
        o += 2;                              // reserved
        return Envelope('M', 'I', p);
    }

    // ── ENVELOPE ─────────────────────────────────────────────────────────────
    static byte[] Envelope(char cmd, char mode, byte[] payload) {
        int len = 1/*Hub*/+ 1/*NoC*/+ 4/*SID*/+ 2/*Req*/+ 1/*Cmd*/+ 1/*Mode*/ + payload.Length;
        byte[] t = new byte[4 + 4 + len]; int i = 0;
        for (; i < 4; ++i) t[i] = 0x02;                                   // STX
        BitConverter.GetBytes((int)len).CopyTo(t, 4);              // length BE (big‑endian)
        if (BitConverter.IsLittleEndian) Array.Reverse(t, 4, 4);
        i = 8;
        t[i++] = 0x00; t[i++] = 0x00;                                 // HubCntr, NoC
        byte[] sidBytes = BitConverter.GetBytes(_session); if (BitConverter.IsLittleEndian) Array.Reverse(sidBytes);
        Array.Reverse(sidBytes);
        Buffer.BlockCopy(sidBytes, 0, t, i, 4); i += 4;
        t[i++] = (byte)(_req >> 8); t[i++] = (byte)_req; ++_req;        // ReqID BE
        t[i++] = (byte)cmd; t[i++] = (byte)mode;
        Buffer.BlockCopy(payload, 0, t, i, payload.Length);
        Dump(t, " TX");
        return t;
    }

    // ── NETWORK ──────────────────────────────────────────────────────────────
    static void Send(byte[] tg) { _ns.Write(tg, 0, tg.Length); }
    static byte[] ReadTg() { byte[] h = ReadBytes(8); int len = ReadIntBE(h, 4); byte[] body = ReadBytes(len); return Concat(h, body); }
    static byte[] ReadBytes(int n) { byte[] b = new byte[n]; int o = 0; while (o < n) { int r = _ns.Read(b, o, n - o); if (r <= 0) throw new Exception("EOF"); o += r; } return b; }
    static int ReadIntBE(byte[] b, int o) { return (b[o] << 24) | (b[o + 1] << 16) | (b[o + 2] << 8) | b[o + 3]; }
    static byte[] Concat(byte[] a, byte[] b) { byte[] c = new byte[a.Length + b.Length]; Buffer.BlockCopy(a, 0, c, 0, a.Length); Buffer.BlockCopy(b, 0, c, a.Length, b.Length); return c; }

    // ── UDP LISTENER ─────────────────────────────────────────────────────────
    void ListenUdp() {
        if (string.IsNullOrEmpty(LocalIp)) {
            LocalIp = GetBestLocalIp(ScannerIp);
        }


        Debug.Log($"Connecting to {ScannerIp}:{TcpPort} …");
        _tcp = new TcpClient(); _tcp.Connect(ScannerIp, TcpPort); _ns = _tcp.GetStream();
        Debug.Log(" TCP connected\n");

        // 1) OX (open session) ------------------------------------------------
        Send(BuildOX()); var oa = ReadTg();
        if (!IsCmd(oa, 'O', 'A')) throw new Exception("OX failed ⇒ " + Dump(oa));
        _session = BitConverter.ToUInt32(oa, 8 + 2); // skip Hub+NoC (2B)
        Debug.Log($" SessionID = 0x{_session:X8}\n");

        // 2) MI (NavData_ChangeCommSettings) --------------------------------
        Debug.Log($" configure udp {LocalIp} {UdpPort} …\n");

        Send(BuildMI()); var ans = ReadTg();
        if (IsCmd(ans, 'A', 'I') && ans[22] == 0) {
            Debug.Log(" nav‑data enabled (AI eResult=0)\n");

        } else {
            Debug.Log("  unexpected answer  " + Dump(ans));
        }

        using var u = new UdpClient(UdpPort);
        var ep = new IPEndPoint(IPAddress.Any, 0);
        Debug.Log($" Listening UDP {LocalIp} {UdpPort} …\n");
        Reassembler _reasm = new Reassembler();
        while (true) {
            byte[] d = u.Receive(ref ep);
            //Debug.Log($"  {d.Length} B {ep.Address}"); //if (d.Length >= 6 && Encoding.ASCII.GetString(d, 0, 6) == "MS3 MD")
            // inside UDP loop
            if (_reasm.Feed(d, out var inst)) {
                var scan = NanoScanParser.ParseInstance(inst.Span);
                //Debug.Log(scan.DistanceMm.Length);
                lidarDevice.SetLocalPoints(scan.ToCartesian(angleClamp));
                currentScan = scan;

                // …use scan.DistanceMm / scan.Rssi / scan.Status here
            }
        }
    }

    // <summary>Return the first local IPv4 on the same subnet as <paramref name="remote"/>.
    /// If none, return the first non-loopback IPv4.  Null if nothing found.</summary>
    static string GetBestLocalIp(string remote) {
        IPAddress remoteIp = IPAddress.Parse(remote);

        foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces()) {
            if (ni.OperationalStatus != OperationalStatus.Up) continue;
            foreach (UnicastIPAddressInformation ua in ni.GetIPProperties().UnicastAddresses) {
                if (ua.Address.AddressFamily != AddressFamily.InterNetwork) continue;   // IPv4 only
                if (ua.IPv4Mask == null) continue;

                // First pass: same subnet as scanner
                if (IsSameSubnet(ua.Address, remoteIp, ua.IPv4Mask))
                    return ua.Address.ToString();
            }
        }

        // Second pass: just give the first usable (non-loopback) IPv4
        foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces()) {
            if (ni.OperationalStatus != OperationalStatus.Up) continue;
            foreach (UnicastIPAddressInformation ua in ni.GetIPProperties().UnicastAddresses) {
                if (ua.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                if (IPAddress.IsLoopback(ua.Address)) continue;
                return ua.Address.ToString();
            }
        }
        return null;    // nothing suitable found
    }
    /// <summary>Returns true if <paramref name="a"/> and <paramref name="b"/>
    /// lie in the same IPv4 subnet defined by <paramref name="mask"/>.</summary>
    static bool IsSameSubnet(IPAddress a, IPAddress b, IPAddress mask) {
        byte[] ab = a.GetAddressBytes();
        byte[] bb = b.GetAddressBytes();
        byte[] mb = mask.GetAddressBytes();
        for (int i = 0; i < 4; i++)
            if ((ab[i] & mb[i]) != (bb[i] & mb[i]))
                return false;
        return true;
    }

    // ── UTIL ─────────────────────────────────────────────────────────────────
    static bool IsCmd(byte[] tg, char c, char m) { return tg.Length >= 8 + 2 + 4 + 2 + 2 && tg[8 + 2 + 4 + 2] == (byte)c && tg[8 + 2 + 4 + 2 + 1] == (byte)m; }
    static string Dump(byte[] d) { var sb = new StringBuilder(); for (int i = 0; i < d.Length; ++i) { if (i % 16 == 0) sb.AppendFormat("\n{0:X4}  ", i); sb.AppendFormat("{0:X2} ", d[i]); } return sb.ToString(); }
    static string Dump(byte[] d, string cap) { var s = Dump(d); Debug.Log(cap + " (" + d.Length + " B)" + s + "\n"); return s; }



}


/*
   nanoScan3 UDP data enable – **spec‐accurate** CoLa‑2 telegrams
   ───────────────────────────────────────────────────────────────────────────────
   • Adds missing HubCntr/NoC bytes in every telegram (always 0).
   • Sends a proper OX with Timeout + ClientID (3 bytes → length = 0x0D).
   • Writes/reads SessionID in **big‑endian** (command header is BE).
   • Keeps payload in little‑endian (device data area is LE).
*/



/// <summary>24‑byte extra header that precedes every UDP fragment (see IM0083701, Table 4).</summary>
public struct DatagramHdr {
    public string Marker;      // "MS3 "
    public string Protocol;    // "MD"
    public byte VerMaj;
    public byte VerMin;
    public uint TotalLen;    // length of *data‑output instance* (without 24‑byte hdr)
    public uint Ident;       // groups fragments that belong together
    public uint FragOffset; // byte offset of this fragment inside the instance

    public DatagramHdr(string marker, string protocol, byte verMaj, byte verMin, uint totalLen, uint ident, uint fragOffset) {
        Marker = marker;
        Protocol = protocol;
        VerMaj = verMaj;
        VerMin = verMin;
        TotalLen = totalLen;
        Ident = ident;
        FragOffset = fragOffset;
    }
}
/// <summary>Re‑assembles fragmented “MS3 MD” datagrams into complete data‑output instances.</summary>
public sealed class Reassembler {

    private readonly struct Slot {
        public readonly uint Total;
        public readonly byte[] Buffer;
        public readonly BitArray Got;
        public Slot(uint total, byte[] buffer, BitArray got) => (Total, Buffer, Got) = (total, buffer, got);
    }

    private readonly Dictionary<uint, Slot> _map = new();

    /// <summary>Feed a raw UDP payload; returns <c>true</c> and the concatenated instance when complete.</summary>
    public bool Feed(ReadOnlySpan<byte> datagram, out ReadOnlyMemory<byte> instance) {
        instance = default;
        if (!TryParseHdr(datagram, out var h)) return false;

        var payload = datagram.Slice(24); // skip extra hdr
        if (!_map.TryGetValue(h.Ident, out var slot)) {
            slot = new Slot(h.TotalLen, new byte[h.TotalLen], new BitArray((int)((h.TotalLen + 1023) / 1024)));
            _map[h.Ident] = slot;
        }

        payload.CopyTo(slot.Buffer.AsSpan((int)h.FragOffset));
        int i0 = (int)(h.FragOffset / 1024);
        int i1 = (int)((h.FragOffset + (uint)payload.Length - 1) / 1024);
        for (int i = i0; i <= i1; ++i) slot.Got[i] = true;

        foreach (bool b in slot.Got) if (!b) return false;
        _map.Remove(h.Ident);
        instance = slot.Buffer;
        return true;
    }

    private static bool TryParseHdr(ReadOnlySpan<byte> buf, out DatagramHdr h) {
        h = default;
        if (buf.Length < 24) return false;
        string marker = Encoding.ASCII.GetString(buf[..4]);
        string protocol = Encoding.ASCII.GetString(buf.Slice(4, 2));
        if (marker != "MS3 " || protocol != "MD") return false;

        h = new DatagramHdr(marker, protocol, buf[6], buf[7],
                            BinaryPrimitives.ReadUInt32LittleEndian(buf.Slice(8, 4)),
                            BinaryPrimitives.ReadUInt32LittleEndian(buf.Slice(12, 4)),
                            BinaryPrimitives.ReadUInt32LittleEndian(buf.Slice(16, 4)));
        return true;
    }
}

/// <summary>One full laser scan with geometry + measurement data.</summary>
[Serializable]
public struct Scan {
    public uint Seq;
    public uint ScanNr;
    public double StartAngleDeg;
    public double AngleStepDeg;
    public ushort[] DistanceMm;
    public byte[] Rssi;
    public byte[] Status;

    public Scan(uint seq, uint scanNr, double startAngleDeg, double angleStepDeg, ushort[] distanceMm, byte[] rssi, byte[] status) {
        Seq = seq;
        ScanNr = scanNr;
        StartAngleDeg = startAngleDeg;
        AngleStepDeg = angleStepDeg;
        DistanceMm = distanceMm;
        Rssi = rssi;
        Status = status;
    }
}
/// <summary>Parses a complete data‑output instance (IM0083701, Table 5 + 9).</summary>
public static class NanoScanParser {
    public static Scan ParseInstance(ReadOnlySpan<byte> inst) {
        uint seq = BinaryPrimitives.ReadUInt32LittleEndian(inst.Slice(16, 4));
        uint scanNr = BinaryPrimitives.ReadUInt32LittleEndian(inst.Slice(20, 4));

        ushort cfgOff = BinaryPrimitives.ReadUInt16LittleEndian(inst.Slice(36, 2));
        ushort measOff = BinaryPrimitives.ReadUInt16LittleEndian(inst.Slice(40, 2));

        double startAng = BinaryPrimitives.ReadInt32LittleEndian(inst.Slice(cfgOff + 8, 4)) / 4194304.0;
        double angRes = BinaryPrimitives.ReadInt32LittleEndian(inst.Slice(cfgOff + 12, 4)) / 4194304.0;

        int ptr = measOff;
        uint n = BinaryPrimitives.ReadUInt32LittleEndian(inst.Slice(ptr, 4));
        ptr += 4;

        var dist = new ushort[n];
        var rssi = new byte[n];
        var stat = new byte[n];
        for (int i = 0; i < n; ++i) {
            dist[i] = BinaryPrimitives.ReadUInt16LittleEndian(inst.Slice(ptr, 2));
            rssi[i] = inst[ptr + 2];
            stat[i] = inst[ptr + 3];
            ptr += 4;
        }
        return new Scan(seq, scanNr, startAng, angRes, dist, rssi, stat);
    }
}
/// <summary>Extension helpers for Scan.</summary>
public static class ScanExtensions {
    /// <summary>Converts a Scan to a list of <see cref="Vector2"/> in Cartesian coordinates.
    /// Optionally convert millimetres to metres.</summary>
    /// <param name="scan">The laser scan.</param>
    /// <param name="metres">true → output metres (default), false → keep millimetres.</param>
    /// <param name="filterInvalid">Skip beams that have “no echo” flag set (bit 1).</param>
    public static List<Vector2> ToCartesian(this Scan scan, Vector2 angleClamp, bool metres = true, bool filterInvalid = true) {
        int n = scan.DistanceMm.Length;
        var pts = new List<Vector2>(n);
        double factor = metres ? 0.001 : 1.0;          // mm → m if requested
        double deg2rad = Math.PI / 180.0;
        for (int i = 0; i < n; ++i) {
            if (filterInvalid && (scan.Status[i] & 0x02) != 0) continue; // bit 1 = no echo
            double r = scan.DistanceMm[i] * factor;
            double ang = (scan.StartAngleDeg + i * scan.AngleStepDeg) * deg2rad;
            float x = (float)(r * Math.Cos(ang));
            float y = (float)(r * Math.Sin(ang));
            if (angleClamp.x < ang && angleClamp.y > ang) {
                pts.Add(new Vector2(x, y));
            }

        }
        return pts;
    }
}