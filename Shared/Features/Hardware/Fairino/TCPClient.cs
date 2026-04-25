using System;
using System.Net;
using System.Net.Sockets;
using TruOS.Shared.Features.Utilities.Connections;

namespace TruOS.Shared.Drivers.Fairino
{
    /// <summary>
    /// TCP client for the Fairino robot instant command port (8080).
    /// Connection lifecycle is delegated to <see cref="Connection"/>.
    /// Thread-safe: socket mutations are guarded by <see cref="_socketLock"/>.
    /// Blocking I/O (Send/Receive) snapshots the socket under the lock, then operates outside it
    /// so that <see cref="Dispose"/> can close the socket and unblock the caller immediately.
    /// </summary>
    internal class TCPClient
    {
        private readonly string _ip;
        private readonly int _port;
        private readonly object _socketLock = new object();

        public ManagedConnection Connection { get; }

        private Socket _socket;
        private Fairino.Log _log;
        private int _connectTimeoutMs = 500;

        public TCPClient(string ip, int port, ManagedConnection.Policy policy)
        {
            _ip = ip;
            _port = port;
            Connection = new ManagedConnection($"Cmd:{port}", policy);
        }

        public void SetLog(Fairino.Log logger) => _log = logger;

        public void SetConnectTimeout(int ms) => _connectTimeoutMs = ms;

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

                    Connection.NotifyConnected();
                    _log?.LogInfo($"TCPClient connected to {_ip}:{_port}");
                    return true;
                }
                catch (Exception ex)
                {
                    _log?.LogError($"TCPClient connect failed: {ex.Message}");
                    try { _socket?.Close(); } catch { }
                    _socket = null;
                    Connection.NotifyFailure(ex.Message);
                    return false;
                }
            }
        }

        /// <summary>
        /// Close the socket and transition ManagedConnection to Disconnected.
        /// Safe to call from any thread — does not deadlock with ongoing Send/Receive.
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
        /// Send data. Returns bytes sent, or -1 on failure.
        /// </summary>
        public int Send(byte[] data)
        {
            Socket sock;
            lock (_socketLock)
            {
                sock = _socket;
                if (sock == null || !sock.Connected)
                    return -1;
            }

            try
            {
                int sent = sock.Send(data);
                if (sent > 0)
                    Connection.NotifyHeartbeat();
                return sent;
            }
            catch (ObjectDisposedException)
            {
                return -1; // socket was closed by Dispose — expected during shutdown
            }
            catch (Exception ex)
            {
                _log?.LogError($"TCPClient send error: {ex.Message}");
                lock (_socketLock) { CloseSocketLocked(); }
                Connection.NotifyDisconnected();
                return -1;
            }
        }

        /// <summary>
        /// Receive data. Returns bytes received, or -1 on failure.
        /// The blocking Receive call runs outside the lock so Dispose can interrupt it.
        /// </summary>
        public int Receive(byte[] buffer)
        {
            Socket sock;
            lock (_socketLock)
            {
                sock = _socket;
                if (sock == null || !sock.Connected)
                    return -1;
            }

            try
            {
                int received = sock.Receive(buffer);
                if (received == 0)
                {
                    _log?.LogError("TCPClient: remote host closed connection");
                    lock (_socketLock) { CloseSocketLocked(); }
                    Connection.NotifyDisconnected();
                    return -1;
                }
                Connection.NotifyHeartbeat();
                return received;
            }
            catch (ObjectDisposedException)
            {
                return -1; // socket was closed by Dispose — expected during shutdown
            }
            catch (Exception ex)
            {
                _log?.LogError($"TCPClient recv error: {ex.Message}");
                lock (_socketLock) { CloseSocketLocked(); }
                Connection.NotifyDisconnected();
                return -1;
            }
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
