using System;
using System.Net;
using System.Net.Sockets;
using TruOS.Shared.Features.Utilities.Connections;
using TruOS.Shared.Utilities.Logging;

namespace TruOS.Shared.Drivers.Fairino
{
    /// <summary>
    /// TCP client for the Fairino robot real-time state port (20004).
    /// Connection lifecycle (reconnection, retries, backoff) is delegated to <see cref="Connection"/>.
    /// This class only handles raw socket I/O and binary packet reception.
    /// Blocking I/O snapshots the socket reference so that <see cref="Dispose"/> can close it
    /// and unblock the caller immediately without deadlocking.
    /// </summary>
    internal class StatusTCPClient
    {
        private readonly string _ip;
        private readonly int _port;
        private readonly object _socketLock = new object();

        public ManagedConnection Connection { get; }

        private Socket _socket;
        private Log _log;
        private int _connectTimeoutMs = 2000;
        // Must be finite: if the robot drops ungracefully (no TCP FIN), Receive() would block forever,
        // preventing Update() from being called and stopping reconnection entirely.
        // The robot streams at ~100 Hz, so 5 s of silence definitively means a dead connection.
        private int _receiveTimeoutMs = 5000;
        private int _sendTimeoutMs = 2000;

        public StatusTCPClient(string ip, int port, ManagedConnection.Policy policy)
        {
            _ip = ip;
            _port = port;
            Connection = new ManagedConnection($"State:{port}", policy);
        }

        public void SetLog(Fairino.Log logger) => _log = logger;

        public void SetTimeouts(int connectMs, int sendRecvMs)
        {
            _connectTimeoutMs = connectMs;
            _receiveTimeoutMs = sendRecvMs;
            _sendTimeoutMs = sendRecvMs;
        }

        /// <summary>
        /// Attempt a single TCP connect. Returns true on success.
        /// Call this from the <see cref="ManagedConnection.OnConnectRequested"/> handler.
        /// </summary>
        public bool TryConnect()
        {
            lock (_socketLock)
            {
                if (_socket != null && _socket.Connected)
                {
                    Connection.NotifyConnected();
                    return true;
                }

                CloseSocketLocked();

                _socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                IPEndPoint ep = new IPEndPoint(IPAddress.Parse(_ip), _port);

                try
                {
                    IAsyncResult result = _socket.BeginConnect(ep, null, null);
                    bool success = result.AsyncWaitHandle.WaitOne(_connectTimeoutMs, true);

                    if (!success)
                    {
                        _socket.Close();
                        _socket = null;
                        Connection.NotifyFailure("connect timed out");
                        return false;
                    }

                    _socket.EndConnect(result);
                    _socket.ReceiveTimeout = _receiveTimeoutMs;
                    _socket.SendTimeout = _sendTimeoutMs;
                    _socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);

                    Connection.NotifyConnected();
                    _log?.LogInfo($"StatusTCPClient connected to {_ip}:{_port}");
                    return true;
                }
                catch (Exception ex)
                {
                    _log?.LogError($"StatusTCPClient connect failed: {ex.Message}");
                    try { _socket?.Close(); } catch { }
                    _socket = null;
                    Connection.NotifyFailure(ex.Message);
                    return false;
                }
            }
        }

        /// <summary>
        /// Close the socket and transition ManagedConnection to Disconnected.
        /// Safe to call from any thread — unblocks any pending RecvPkg immediately.
        /// </summary>
        public void Dispose()
        {
            lock (_socketLock)
            {
                CloseSocketLocked();
            }
            Connection.RequestDisconnect();
        }

        /// <summary>
        /// Receive a full state package. Returns 0 on success, negative on error.
        /// On error, notifies ManagedConnection so it can schedule reconnection.
        /// The blocking Receive runs outside the lock so Dispose can interrupt it.
        /// </summary>
        public int RecvPkg(byte[] recvBytes, int recvSize)
        {
            Array.Clear(recvBytes, 0, recvSize);
            int curRecvTotalSize = 0;
            byte[] allRecvBuf = new byte[4 * 1024];
            byte[] tmpRecvBuf = new byte[4 * 1024];

            while (recvSize - curRecvTotalSize > 0)
            {
                // Snapshot socket under lock, then receive outside it
                Socket sock;
                lock (_socketLock)
                {
                    sock = _socket;
                    if (sock == null)
                        return -1;
                }

                Array.Clear(tmpRecvBuf, 0, tmpRecvBuf.Length);

                try
                {
                    int tmpRecvSize = sock.Receive(tmpRecvBuf, recvSize - curRecvTotalSize, SocketFlags.None);

                    if (tmpRecvSize == 0)
                    {
                        MyLogger<StatusTCPClient>.StaticLogWarning("Remote host closed connection (Receive returned 0)");
                        lock (_socketLock) { CloseSocketLocked(); }
                        Connection.NotifyDisconnected();
                        return -1;
                    }
                    else if (tmpRecvSize < 0)
                    {
                        MyLogger<StatusTCPClient>.StaticLogWarning($"Receive returned negative: {tmpRecvSize}");
                        lock (_socketLock) { CloseSocketLocked(); }
                        Connection.NotifyDisconnected();
                        return -1;
                    }
                    else
                    {
                        Array.Copy(tmpRecvBuf, 0, allRecvBuf, curRecvTotalSize, tmpRecvSize);
                        curRecvTotalSize += tmpRecvSize;
                    }
                }
                catch (ObjectDisposedException)
                {
                    return -1; // socket closed by Dispose — expected during shutdown
                }
                catch (SocketException ex) when (ex.SocketErrorCode == SocketError.TimedOut)
                {
                    // No data for _receiveTimeoutMs while supposedly connected.
                    // The robot streams continuously; silence means the connection is dead.
                    lock (_socketLock) { CloseSocketLocked(); }
                    Connection.NotifyDisconnected();
                    return -1;
                }
                catch (SocketException ex)
                {
                    MyLogger<StatusTCPClient>.StaticLogWarning($"Socket error: {ex.SocketErrorCode} - {ex.Message}");
                    lock (_socketLock) { CloseSocketLocked(); }
                    Connection.NotifyDisconnected();
                    return -1;
                }
                catch (Exception ex)
                {
                    MyLogger<StatusTCPClient>.StaticLogWarning($"Unexpected error: {ex.GetType().Name} - {ex.Message}");
                    lock (_socketLock) { CloseSocketLocked(); }
                    Connection.NotifyDisconnected();
                    return -1;
                }

                if (recvSize == curRecvTotalSize)
                {
                    // Validate frame header (0x5A5A)
                    if (allRecvBuf[0] == 0x5A && allRecvBuf[1] == 0x5A)
                    {
                        UInt16 len = 0;
                        len = (UInt16)(len | allRecvBuf[4]);
                        len = (UInt16)(len << 8);
                        len = (UInt16)(len | allRecvBuf[3]);

                        if (len + 7 > recvSize)
                        {
                            if (len + 7 < 3 * recvSize)
                            {
                                recvSize = len + 7;
                                continue;
                            }
                            else
                            {
                                return -3;
                            }
                        }
                        else if (len + 7 == recvSize)
                        {
                            UInt16 checksum = 0;
                            UInt16 checkdata = 0;
                            checkdata = (UInt16)(checkdata | allRecvBuf[recvSize - 1]);
                            checkdata = (UInt16)(checkdata << 8);
                            checkdata = (UInt16)(checkdata | allRecvBuf[recvSize - 2]);

                            for (int j = 0; j < recvSize - 2; j++)
                                checksum += allRecvBuf[j];

                            if (checksum == checkdata)
                            {
                                Array.Copy(allRecvBuf, 0, recvBytes, 0, recvSize);
                                Connection.NotifyHeartbeat();
                                return 0;
                            }
                            else
                            {
                                return -2;
                            }
                        }
                        else
                        {
                            return -3;
                        }
                    }
                    else
                    {
                        return -4;
                    }
                }
            }
            return 0;
        }

        public bool IsConnected()
        {
            lock (_socketLock)
            {
                return _socket != null && _socket.Connected && Connection.IsConnected;
            }
        }

        /// <summary>Must be called under _socketLock.</summary>
        private void CloseSocketLocked()
        {
            if (_socket != null)
            {
                try { _socket.Shutdown(SocketShutdown.Both); } catch { }
                try { _socket.Close(); } catch { }
                _socket = null;
            }
        }
    }
}
