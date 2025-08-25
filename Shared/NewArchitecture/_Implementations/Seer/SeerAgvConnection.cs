using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SeerApi
{
    internal class SeerAgvConnection
    {
        //private readonly static NLog.Logger logger = NLog.LogManager.GetCurrentClassLogger();

        internal static readonly Encoding encoding = Encoding.ASCII;

        public readonly IPAddress agvIp;
        public enum ApiType { Status, Control, Navigation, Config, Other }

        private ushort _messageNumber = 0;
        private readonly byte[] _buffer = new byte[65536];

        private readonly IPEndPoint _statusEndPoint;
        private readonly IPEndPoint _controlEndPoint;
        private readonly IPEndPoint _navigationEndPoint;
        private readonly IPEndPoint _configEndPoint;
        private readonly IPEndPoint _otherEndPoint;

        private Socket? _statusSocket = null;
        private Socket? _controlSocket = null;
        private Socket? _navigationSocket = null;
        private Socket? _configSocket = null;
        private Socket? _otherSocket = null;

        private DateTime _lastSendReceive = DateTime.Now;

        private readonly object _sendReceiveLock = new object();
        private bool _sending = false;

        internal SeerAgvConnection(IPAddress agvIp)
        {
            this.agvIp = agvIp;

            // Each component of the Seer TCP API has its own socket.
            _statusEndPoint = new IPEndPoint(this.agvIp, 19204);
            _controlEndPoint = new IPEndPoint(this.agvIp, 19205);
            _navigationEndPoint = new IPEndPoint(this.agvIp, 19206);
            _configEndPoint = new IPEndPoint(this.agvIp, 19207);
            _otherEndPoint = new IPEndPoint(this.agvIp, 19210);
        }

        internal SeerAgvConnection(string agvIp) : this(IPAddress.Parse(agvIp)) { }

        public void Connect()
        {
            ConnectApiSocket(ApiType.Status);
            ConnectApiSocket(ApiType.Control);
            ConnectApiSocket(ApiType.Navigation);
            ConnectApiSocket(ApiType.Config);
            ConnectApiSocket(ApiType.Other);
        }

        public void Disconnect()
        {
            DisconnectSocket(ref _statusSocket);
            DisconnectSocket(ref _controlSocket);
            DisconnectSocket(ref _navigationSocket);
            DisconnectSocket(ref _configSocket);
            DisconnectSocket(ref _otherSocket);
        }

        internal Task<TcpApiMessage?> SendTcpApiMessage(ushort msgType, ApiType api, CancellationToken token)
        {
            return SendTcpApiMessage(msgType, api, string.Empty, token);
        }
        public static int msgIntervalLimit = 33;
        internal Task<TcpApiMessage?> SendTcpApiMessage(ushort msgType, ApiType api, string data, CancellationToken token)
        {
            return Task.Run(() =>
            {
                Socket? socket = api switch
                {
                    ApiType.Status => _statusSocket,
                    ApiType.Control => _controlSocket,
                    ApiType.Navigation => _navigationSocket,
                    ApiType.Config => _configSocket,
                    ApiType.Other => _otherSocket,
                    _ => throw new Exception($"Unknown API type: {api}"),
                } ?? throw new Exception($"{api}-API socket not connected");

                TcpApiMessage msg = new TcpApiMessage
                {
                    m_type = msgType,
                    data = data,
                    m_number = GetMsgNumber()
                };

                byte[] msgBytes = msg.ToBytes();

                UnityEngine.Debug.Log($"Sending 0x{msgType:X4}{(data != null ? $" -- {data}" : "")} to {api}-API socket");

                // Continue sending until successful, or its clear it will never be successful
                while (!token.IsCancellationRequested)
                {
                    if (_sending)
                    {
                        UnityEngine.Debug.LogWarning($"Attempted message frequency too high. Messages are only sent once per 100ms." +
                            $" Trying to send them faster could slow down your application.");
                    }

                    lock (_sendReceiveLock)
                    {
                        _sending = true;

                        // According to the documentation, message frequency should be limited to about
                        // one message per 100ms.
                        TimeSpan potentialWait = DateTime.Now - _lastSendReceive;
                        if (potentialWait < TimeSpan.FromMilliseconds(msgIntervalLimit))
                        {
                            Thread.Sleep(TimeSpan.FromMilliseconds(msgIntervalLimit) - potentialWait);
                        }

                        try
                        {
                            if (token.IsCancellationRequested)
                            {
                                return null;
                            }

                            socket.Send(msgBytes);
                            int received = socket.Receive(_buffer);

                            if (received > 0)
                            {
                                uint data_length;
                                if (BitConverter.IsLittleEndian)
                                {
                                    Array.Reverse(_buffer, 4, sizeof(uint));
                                    data_length = BitConverter.ToUInt32(_buffer, 4);
                                    Array.Reverse(_buffer, 4, sizeof(uint));
                                }
                                else
                                {
                                    data_length = BitConverter.ToUInt32(_buffer, 4);
                                }

                                byte[] responseBytes = new byte[data_length + 16];
                                Array.Copy(_buffer, 0, responseBytes, 0, received);
                                int receivedSum = received;
                                while (receivedSum < responseBytes.Length && !token.IsCancellationRequested)
                                {
                                    received = socket.Receive(_buffer);
                                    Array.Copy(_buffer, 0, responseBytes, receivedSum, received);
                                    receivedSum += received;
                                }

                                return TcpApiMessage.FromBytes(responseBytes);
                            }
                            else
                            {
                                UnityEngine.Debug.LogError($"AGV closed socket after we sent 0x{msgType:X4}{(data != null ? $" -- {data}" : "")} to {api}-API socket");
                                return null;
                            }
                        }
                        catch (SocketException sockEx)
                        {
                            if (sockEx.SocketErrorCode == SocketError.TimedOut)
                            {
                                UnityEngine.Debug.LogError($"Connection timed out while sending 0x{msgType:X4}{(data != null ? $" -- {data}" : "")} to {api}-API socket. Trying to reestablish connection.");
                                ConnectApiSocket(api);
                            }
                            else
                            {
                                UnityEngine.Debug.LogError($"Socket error while sending 0x{msgType:X4}{(data != null ? $" -- {data}" : "")} to {api}-API socket");
                                return null;
                            }
                        }
                        finally
                        {
                            _lastSendReceive = DateTime.Now;
                            _sending = false;
                        }
                    }
                }

                return null;
            }, token);
        }


        private void ConnectApiSocket(ApiType api)
        {
            switch (api)
            {
                case ApiType.Status:
                    ConnectSocket(ref _statusSocket, _statusEndPoint);
                    break;
                case ApiType.Control:
                    ConnectSocket(ref _controlSocket, _controlEndPoint);
                    break;
                case ApiType.Navigation:
                    ConnectSocket(ref _navigationSocket, _navigationEndPoint);
                    break;
                case ApiType.Config:
                    ConnectSocket(ref _configSocket, _configEndPoint);
                    break;
                case ApiType.Other:
                    ConnectSocket(ref _otherSocket, _otherEndPoint);
                    break;
                default:
                    throw new Exception("Unknown API type");
            }
        }

        private void ConnectSocket(ref Socket? socket, IPEndPoint endPoint)
        {
            if (socket != null)
            {
                DisconnectSocket(ref socket);
            }

            socket = new Socket(endPoint.AddressFamily, SocketType.Stream, ProtocolType.Tcp)
            {
                SendTimeout = 1000,
                ReceiveTimeout = 1000
            };

            socket.Connect(endPoint);
            UnityEngine.Debug.Log($"Connected to: {endPoint}");
        }

        private void DisconnectSocket(ref Socket? socket)
        {
            if (socket != null)
            {
                EndPoint oldEp = socket.RemoteEndPoint;
                try { socket.Shutdown(SocketShutdown.Both); } catch { }
                try { socket.Close(); } catch { }
                socket = null;
                UnityEngine.Debug.Log($"Closed socket to {oldEp}");
            }
        }

        private ushort GetMsgNumber()
        {
            if (_messageNumber == ushort.MaxValue)
            {
                _messageNumber = 0;
            }
            else
            {
                _messageNumber++;
            }

            return _messageNumber;
        }
    }
}
