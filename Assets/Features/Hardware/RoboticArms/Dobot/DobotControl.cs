using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public class DobotControl
{
    public DobotState State => _state;

    private IPAddress _ip;
    private int _dobotCommandPort = 29999;
    //private int _dobotInformationPort = 30004;  // every 8ms
    private int _dobotInformationPort = 30005;  // every 200ms

    private Socket _dobotCommandSocket = null;
    private Socket _dobotInformationSocket = null;

    private readonly string _infoTaskName = "Dobot Info";

    private CancellationTokenSource _dobotCancel = null;
    private CancellationToken _token;

    private DobotState _state = new();
    private readonly byte[] buffer = new byte[1024];

    // Serializes the send->receive->decode transaction: the command socket and the shared
    // read buffer are single-owner, so concurrent callers (main-thread Update + the box-pick
    // worker thread) would otherwise interleave requests and corrupt replies.
    private readonly object _sendLock = new();

    public DobotControl(IPAddress ip)
    {
        _ip = ip;
    }

    public void Start()
    {
        _dobotCancel ??= new CancellationTokenSource();
        _token = _dobotCancel.Token;

        ConnectSocket(_dobotCommandPort, ref _dobotCommandSocket);
        StartInfoTask();

        SendRequest("RequestControl()");
        SendRequest("PowerOn()");
        SendRequest("ClearError()");
        SendRequest("EnableRobot()");
    }

    public void Stop()
    {
        _dobotCancel?.Cancel();
        _dobotCancel = null;

        CloseSocket(ref _dobotInformationSocket);
        CloseSocket(ref _dobotCommandSocket);
    }

    public void SendRequest(string request)
    {
        SendRequest(request, out _);
    }

    public void SendRequest(string request, out string answer)
    {
        answer = string.Empty;

        string msgStr = $"{request}".Replace(" ", "");
        byte[] msg = Encoding.ASCII.GetBytes(msgStr);

        lock (_sendLock)
        {
            _dobotCommandSocket.Send(msg);

            int received = _dobotCommandSocket.Receive(buffer);

            if (received > 0)
            {
                (DobotErrorMesssage errorMesssage, string requestAnswer, string requestMethod) = DecodeDobotAnswer(Encoding.ASCII.GetString(buffer, 0, received));

                if (requestMethod != msgStr)
                {
                    Debug.LogError($"{DateTime.Now} - Dobot: Sent {request} and Dobot answered to wrong request: {requestMethod}\n" +
                        $"Answer: {requestAnswer}" +
                        $"Error: {errorMesssage.errorDescription} / {errorMesssage.errorDetails}\n" +
                        $"");
                }

                if (errorMesssage.errorCode == 0)
                {
                    answer = requestAnswer;
                }
                else
                {
                    Debug.LogError($"{DateTime.Now} - Dobot: Sent {request} and Dobot answered with error " +
                        $"message: {errorMesssage.errorDescription} / {errorMesssage.errorDetails}");
                }
            }
            else
            {
                Debug.LogError($"{DateTime.Now} - Dobot: Sent {request} and Dobot closed the socket.");
            }
        }
    }

    private void StartInfoTask()
    {
        CancellationToken token = _dobotCancel.Token;

        Task.Run(() =>
        {
            Debug.Log($"{DateTime.Now} - Dobot: Starting {_infoTaskName} task");

            ConnectSocket(_dobotInformationPort, ref _dobotInformationSocket);

            byte[] buffer = new byte[DobotState.STATE_MSG_EXPECTED_SIZE];
            while (!token.IsCancellationRequested)
            {
                try
                {
                    int received = _dobotInformationSocket.Receive(buffer);
                    if (received == 0)
                    {
                        ConnectSocket(_dobotInformationPort, ref _dobotInformationSocket);
                    }
                    else
                    {
                        _state = DobotState.FromBytes(buffer);
                    }
                }
                catch (Exception ex)
                {
                    if (!token.IsCancellationRequested)
                    {
                        Debug.LogError($"{DateTime.Now} - Dobot: Information socket problem: {ex}");
                    }
                }
            }

            Debug.Log($"{DateTime.Now} - Dobot: Stopped {_infoTaskName} task");
        }, token);
    }

    private void ConnectSocket(int port, ref Socket socket)
    {
        if (socket != null)
        {
            CloseSocket(ref socket);
        }

        Socket newSocket = new(_ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
        IPEndPoint endPoint = new(_ip, port);
        bool connected = false;

        while (!connected && !_token.IsCancellationRequested)
        {
            try
            {
                newSocket.ConnectAsync(endPoint).Wait(500, _token);
                connected = newSocket.Connected;
            }
            catch (Exception ex)
            {
                Debug.LogError($"{DateTime.Now} - Dobot: Could not connect to {endPoint}: {ex}");
                connected = false;
            }
        }

        if (connected)
        {
            Debug.Log($"{DateTime.Now} - Dobot: Connected to {endPoint}");
            socket = newSocket;
        }
        else
        {
            if (!_token.IsCancellationRequested)
            {
                throw new Exception($"{DateTime.Now} - Dobot: Socket to {endPoint} not connected!");
            }
        }
    }

    private void CloseSocket(ref Socket socket)
    {
        if (socket != null)
        {
            EndPoint endPoint = socket.RemoteEndPoint;
            try
            {
                socket.Shutdown(SocketShutdown.Both);
            }
            catch { }
            try
            {
                socket.Close();
            }
            catch { }

            Debug.Log($"{DateTime.Now} - Dobot: Disconnected from {endPoint}");
        }
        socket = null;
    }

    private (DobotErrorMesssage, string, string) DecodeDobotAnswer(string dobotMsg)
    {
        int firstComma = dobotMsg.IndexOf(',');
        int lastOpenParen = dobotMsg.LastIndexOf("(");
        int lastComma = dobotMsg.LastIndexOf(',');

        if (lastOpenParen != -1 && lastComma > lastOpenParen)
        {
            lastComma = dobotMsg[..lastOpenParen].LastIndexOf(',');
        }

        if (firstComma == -1 || lastComma == -1 || !dobotMsg.EndsWith(";"))
        {
            throw new Exception($"{DateTime.Now} - Dobot: Bad message received: {dobotMsg}");
        }

        string partOne = dobotMsg[..firstComma];
        string partTwo = dobotMsg.Substring(firstComma + 1, lastComma - firstComma - 1);
        string partThree = dobotMsg.Substring(lastComma + 1, dobotMsg.Length - lastComma - 2);

        return (new DobotErrorMesssage(partOne), partTwo, partThree);
    }
}
