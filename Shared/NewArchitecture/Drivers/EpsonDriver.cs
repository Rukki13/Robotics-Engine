using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public class EpsonDriver : Driver, IArmDriver {

    [Configurable]
    public ArmDevice armDevice;
    [Configurable]
    public string _epsonIp;  
    [Configurable]
    public int _epsonRemotePort;

    public enum MoveType { Tcp, Joint };
    public enum Power { High, Low };

    public EpsonStatus Status => _status;

    private Socket _socket;
    private Encoding _encoding = Encoding.UTF8;

    private CancellationTokenSource _connectionCancel = new();
    [SerializeField]
    private EpsonStatus _status;
    public Transformation tcpPosition;

    private Task sendTask = null;
    private CancellationTokenSource sendCancel = null;
    private readonly TimeSpan sendTaskWait = TimeSpan.FromMilliseconds(5);
    private readonly string sendTaskName = "Epson Send";

    private readonly ConcurrentQueue<(string msg, Action<string> responseCb)> _msgQueue = new();

    private readonly string _targetPointName = "P100";
    private readonly string _localCoordinateOriginName = "P101";
    private readonly string _localCoordinatesIndex = "1";
    private readonly string _toolIndex = "1";
    private readonly string _robotIndex = "1";

    string[] IArmDriver.programNames => throw new NotImplementedException();

    bool connected = false;


    public override void Initialize() {
        base.Initialize();
        if(ownership == Ownership.Local) {
            StartCoroutine(OpenConnection());

        }

    }
    protected override void Update() {
        base.Update();
        if (ownership == Ownership.Local) {
            armDevice._tcpTransformation = tcpPosition;
        }
    }

    private void OnApplicationQuit()
    {
        CloseConnection();
    }

    public bool isConnected
    {
        get { return connected; }
    }

    private IEnumerator OpenConnection()
    {
        IPEndPoint endpoint = new(IPAddress.Parse(_epsonIp), _epsonRemotePort);

        Debug.Log($"Epson Trying to connect to {endpoint}");

        Task connectTask = Task.Run(() =>
        {

            while (!connected && !_connectionCancel.IsCancellationRequested)
            {
                _socket = new(endpoint.AddressFamily, SocketType.Stream, ProtocolType.Tcp)
                {
                    SendTimeout = 500,
                    ReceiveTimeout = 500
                };

                IAsyncResult result = _socket.BeginConnect(endpoint, null, null);
                result.AsyncWaitHandle.WaitOne(TimeSpan.FromMilliseconds(250), true);
                if (_socket.Connected)
                {
                    _socket.EndConnect(result);
                    connected = true;
                }
                else
                {
                    try { _socket.Close(); } catch { }
                }
            }
        }, _connectionCancel.Token);

        yield return new WaitUntil(() => { return connectTask.IsCompleted; });

        Debug.Log($"Connected to {endpoint}");

        StartSendTask();

        yield return Login();
        //yield return ResetError();

        string currentRobot = null;
        yield return GetCurrentRobot((r) => { currentRobot = r; });

        if (currentRobot != _robotIndex)
        {
            Debug.LogError($"Current robot is {currentRobot}, not {_robotIndex}");
        }

        yield return TurnMotorsOn();
        yield return SetPower(Power.High);

        StartCoroutine(StatusLoop());
    }

    public IEnumerator ResetError()
    {
        string answer = string.Empty;
        yield return SendMessage((s) => { answer = s; }, "Reset");
        Debug.Log($"Reset error");
    }

    public IEnumerator GetCurrentRobot(Action<string> resultCb)
    {
        string answer = string.Empty;
        yield return SendMessage((s) => { answer = s; }, "GetCurRobot");

        string[] split = answer.Split(',');
        resultCb(split[1]);
    }

    public IEnumerator GetCurrentBasePosition(Action<EpsonPosition> resultCb, bool throwException = true)
    {
        string answer = string.Empty;
        yield return SendMessage((s) => { answer = s; }, "Execute", $"\"Print RealPos\"");

        try
        {
            string[] split = answer.Split(',');
            resultCb(ParsePosition(split[1]));
        }
        catch (Exception ex)
        {
            if (throwException)
            {
                throw new Exception($"Could not parse position message \"{answer}\": {ex}");
            }
            else
            {
                Debug.LogError($"Could not parse position message \"{answer}\": {ex}");
            }
        }
    }

    public IEnumerator GetCurrentLocalPosition(Action<EpsonPosition> resultCb)
    {
        string answer = string.Empty;
        yield return SendMessage((s) => { answer = s; }, $"Print RealPos @{_localCoordinatesIndex}");

        try
        {
            string[] split = answer.Split(',');
            resultCb(ParsePosition(split[1]));
        }
        catch (Exception ex)
        {
            throw new Exception($"Could not parse position message \"{answer}\": {ex}");
        }
    }

    private EpsonPosition ParsePosition(string robotResponse)
    {
        //" X: -265.448 Y: -229.151 Z:  645.323 U:  154.852 V:   16.317 W: -147.142 /R /A /NF /J6F0 /J4F0 /0"
        string[] split = robotResponse.Trim('\"').Trim().Split(" ", StringSplitOptions.RemoveEmptyEntries);

        return (new Vector3()
        {
            x = float.Parse(split[1]),
            y = float.Parse(split[3]),
            z = float.Parse(split[5])
        }, new Vector3()
        {
            x = float.Parse(split[7]),
            y = float.Parse(split[9]),
            z = float.Parse(split[11])
        });
    }

    public IEnumerator TurnMotorsOn()
    {
        yield return SendMessage(null, "SetMotorsOn", _robotIndex);
        Debug.Log($"Turned motor on");
        yield return new WaitForSecondsRealtime(1.0f);
    }

    public IEnumerator TurnMotorsOff()
    {
        yield return SendMessage(null, "SetMotorsOff", _robotIndex);
        Debug.Log($"Turned motor off");
    }

    public IEnumerator SetPower(Power power)
    {
        yield return SendMessage(null, "Execute", $"\"Power {power}\"");
        Debug.Log($"Set Power to {power}");
    }

    public IEnumerator MoveToLocalCoordinate(EpsonPosition position, MoveType moveType)
    {
        yield return SendMessage(null, "Execute", $"\"" +
            $"{_targetPointName} = XY(" +
            $"{position.translation.x:F4}, {position.translation.y:F4}, {position.translation.z:F4}, " +
            $"{position.rotation.x:F4}, {position.rotation.y:F4}, {position.rotation.z:F4}" +
            $")\"");

        string moveCommand = moveType switch
        {
            MoveType.Tcp => "Move",
            MoveType.Joint => "Go",
            _ => throw new Exception(),
        };

        string rot = string.Empty;
        if (moveType == MoveType.Tcp)
        {
            EpsonPosition pos = new();
            yield return GetCurrentBasePosition((p) => { pos = p; });
            if ((pos.translation - position.translation).magnitude < 0.001f)
            {
                rot = $" ROT";
            }
        }

        string answer = null;
        yield return SendMessage((s) => { answer = s; }, "Execute",
            $"\"{moveCommand} {_targetPointName} /{_localCoordinatesIndex}{rot}\"");

        if (answer.StartsWith("!"))
        {
            throw new Exception($"Robot refused to execute movment to {position} with move type {moveType}");
        }

        Debug.Log($"Moved to local {position} with move type {moveType}");
    }

    public IEnumerator MoveToBaseCoordinate(EpsonPosition position, MoveType moveType, bool throwException = true, string AccelerationFrame = null)
    {
        yield return SendMessage(null, "Execute", $"\"" +
            $"{_targetPointName} = XY(" +
            $"{position.translation.x:F4}, {position.translation.y:F4}, {position.translation.z:F4}, " +
            $"{position.rotation.x:F4}, {position.rotation.y:F4}, {position.rotation.z:F4}" +
            $")\"");

        string moveCommand = moveType switch
        {
            MoveType.Tcp => "Move",
            MoveType.Joint => "Go",
            _ => throw new Exception(),
        };

        string rot = string.Empty;

        if (moveType == MoveType.Tcp)
        {
            if (AccelerationFrame != null)
            {
                if (AccelerationFrame == "ROT")
                {
                    rot = $" ROT";
                }
            }
            else
            {
                EpsonPosition pos = new();
                yield return GetCurrentBasePosition((p) => { pos = p; });
                if ((pos.translation - position.translation).magnitude < 0.001f)
                {
                    rot = $" ROT";
                }
            }
        }

        string answer = null;
        yield return SendMessage((s) => { answer = s; }, "Execute",
            $"\"{moveCommand} {_targetPointName}{rot}\"");

        if (answer.StartsWith("!"))
        {
            if (throwException)
            {
                throw new Exception($"Robot refused to execute movment to {position} with Move Type {moveType}");

            }
            else
            {
                Debug.LogError($"Robot refused to execute movment to {position} with Move Type {moveType}");

            }
        }
        Debug.Log($"Moved to {position} with move type {moveType} answer: {answer}");
    }

    public IEnumerator SetTcpSpeed(float speed_mm_per_s)
    {
        yield return null;
        yield return 1;
        if (speed_mm_per_s < 0.1f)
        {
            throw new ArgumentException($"Minimum speed is 0.1 mm/s");
        }

        if (speed_mm_per_s > 2000)
        {
            throw new ArgumentException($"Maximum speed is 2000 mm/s");
        }

        yield return SendMessage(null, "Execute", $"\"SpeedS {speed_mm_per_s:F4}\"");

        Debug.Log($"Set tcp speed to {speed_mm_per_s}mm/s");
    }

    // Note that this setting is only used for movements which only change the tcp orientation, without any linear motion
    public IEnumerator SetTcpRotationSpeed(float speed_mm_per_s)
    {
        if (speed_mm_per_s < 0.1f)
        {
            throw new ArgumentException($"Minimum tcp rotation speed is 0.1 mm/s");
        }

        if (speed_mm_per_s > 1000)
        {
            throw new ArgumentException($"Maximum tcp rotation speed is 1000 mm/s");
        }

        yield return SendMessage(null, "Execute", $"\"SpeedR {speed_mm_per_s:F4}\"");

        Debug.Log($"Set tcp rotation speed to {speed_mm_per_s}mm/s");
    }

    public IEnumerator SetTcpAccel(float accel_mm_per_s2)
    {
        yield return SetTcpAccel(accel_mm_per_s2, accel_mm_per_s2);
    }

    public IEnumerator SetTcpAccel(float accel_mm_per_s2, float decel_mm_per_s2)
    {
        if (accel_mm_per_s2 < 0.1f || decel_mm_per_s2 < 0.1f)
        {
            throw new ArgumentException($"Minimum acceleration is 0.1 mm/s^2");
        }

        if (accel_mm_per_s2 > 10000 || decel_mm_per_s2 > 10000)
        {
            throw new ArgumentException($"Maximum acceleration is 10000 mm/s^2");
        }

        yield return SendMessage(null, "Execute", $"\"AccelS {accel_mm_per_s2:F4}, {decel_mm_per_s2:F4}\"");

        Debug.Log($"Set tcp acceleration to {accel_mm_per_s2}mm/s^2 and deceleration to {decel_mm_per_s2}mm/s^2");
    }

    // Note that this setting is only used for movements which only change the tcp orientation, without any linear motion
    public IEnumerator SetTcpRotationAccel(float accel_mm_per_s2)
    {
        yield return SetTcpRotationAccel(accel_mm_per_s2, accel_mm_per_s2);
    }

    // Note that this setting is only used for movements which only change the tcp orientation, without any linear motion
    public IEnumerator SetTcpRotationAccel(float accel_mm_per_s2, float decel_mm_per_s2)
    {
        if (accel_mm_per_s2 < 0.1f || decel_mm_per_s2 < 0.1f)
        {
            throw new ArgumentException($"Minimum rotation acceleration is 0.1 mm/s^2");
        }

        if (accel_mm_per_s2 > 1000 || decel_mm_per_s2 > 1000)
        {
            throw new ArgumentException($"Maximum rotation acceleration is 1000 mm/s^2");
        }

        yield return SendMessage(null, "Execute", $"\"AccelR {accel_mm_per_s2:F4}, {decel_mm_per_s2:F4}\"");

        Debug.Log($"Set tcp rotation acceleration to {accel_mm_per_s2}mm/s^2 and deceleration to {decel_mm_per_s2}mm/s^2");
    }

    public IEnumerator SetJointSpeed(int speedPercent)
    {
        if (speedPercent < 1)
        {
            throw new ArgumentException($"Minimum speed is 1%");
        }

        if (speedPercent > 100)
        {
            throw new ArgumentException($"Maximum speed is 100%");
        }

        yield return SendMessage(null, "Execute", $"\"Speed {speedPercent}\"");

        Debug.Log($"Set joint speed to {speedPercent}%");
    }

    public IEnumerator SetJointAccel(int accelerationPercent)
    {
        yield return SetJointAccel(accelerationPercent, accelerationPercent);
    }

    public IEnumerator SetJointAccel(int accelerationPercent, int decelerationPercent)
    {
        if (accelerationPercent < 1 || decelerationPercent < 1)
        {
            throw new ArgumentException($"Minimum acceleration is 1%");
        }

        if (accelerationPercent > 100 || decelerationPercent > 100)
        {
            throw new ArgumentException($"Maximum acceleration is 100%");
        }

        yield return SendMessage(null, "Execute", $"\"Accel {accelerationPercent}, {decelerationPercent}\"");

        Debug.Log($"Set joint acceleration to {accelerationPercent}% and deceleration to {decelerationPercent}%");
    }

    public IEnumerator ConfigureTool(Vector3 translation, Vector3 rotation)
    {
        yield return SendMessage(null, "Execute", $"\"" +
            $"TLSet {_toolIndex}, XY(" +
            $"{translation.x:F4}, {translation.y:F4}, {translation.z:F4}, " +
            $"{rotation.x:F4}, {rotation.y:F4}, {rotation.z:F4}" +
            $")\"");
        yield return SendMessage(null, "Execute", $"\"Tool {_toolIndex}\"");

        Debug.Log($"Configured tool to {translation:F4}/{rotation:F4}");
    }

    public IEnumerator SetLocalCoordinateOrigin(Vector3 translationFromBase, Vector3 rotation)
    {
        yield return SendMessage(null, "Execute", $"\"" +
            $"{_localCoordinateOriginName} = XY(" +
            $"{translationFromBase.x:F4}, {translationFromBase.y:F4}, {translationFromBase.z:F4}, " +
            $"{rotation.x:F4}, {rotation.y:F4}, {rotation.z:F4}" +
            $")\"");
        yield return SendMessage(null, "Execute",
            $"\"Local {_localCoordinatesIndex}, {_localCoordinateOriginName}\"");

        Debug.Log($"Placed the origin of the local coordinate system at {translationFromBase:F4}{rotation:F4}");
    }

    private IEnumerator Login()
    {
        string answer = string.Empty;
        yield return SendMessage((s) => { answer = s; }, "Login", "");
        //Debug.Log($"Login answer: {answer}");
    }

    private IEnumerator StatusLoop()
    {
        string status = string.Empty;
        while (true)
        {
            yield return SendMessage((s) => { status = s; }, "GetStatus");
            _status = new EpsonStatus(status);
            EpsonPosition pos = new();
            yield return GetCurrentBasePosition((p) => { pos = p; });
            tcpPosition = new Transformation(pos.translation * 0.001f, pos.rotation);
            yield return new WaitForSecondsRealtime(0.1f);

        }
    }

    public IEnumerator SendMessage(Action<string> resultCb, string command, params string[] parameters)
    {
        Task<string> sendTask = SendMessageTask(command, parameters);
        yield return 2;
        //yield return new WaitUntil(() => { return sendTask.IsCompleted; });
        while (!sendTask.IsCompleted) {
            yield return true;
        }
        resultCb?.Invoke(sendTask.Result);
    }

    public Task<string> SendMessageTask(string command, params string[] parameters)
    {
        string msg;
        if (parameters.Length == 0)
        {
            msg = $"${command}\r\n";
        }
        else
        {
            msg = $"${command},{string.Join(" ", parameters)}\r\n";
        }
        Debug.Log(msg);
        string response = null;
        _msgQueue.Enqueue((msg, (r) => { response = r; }));

        return Task.Run(() =>
        {
            try
            {
                while (response == null && !_connectionCancel.IsCancellationRequested)
                {
                    Thread.Sleep(TimeSpan.FromMilliseconds(5));
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"Problem while waiting for response to \"{msg}\": {ex}");
            }

            if (response.StartsWith("!"))
            {
                Debug.LogError($"Robot answered \"{response}\" to \"{msg.Replace("\r", "").Replace("\n", "").Trim()}\"");
            }

            return response;
        }, _connectionCancel.Token);
    }

    private void CloseConnection()
    {
        StartCoroutine(SendMessage(null, "Logout"));
        Thread.Sleep(TimeSpan.FromMilliseconds(100));
        _connectionCancel.Cancel();
        StopSendTask();
        try
        {
            _socket.Close();
        }
        catch { }
    }

    private void StartSendTask()
    {
        sendCancel = new CancellationTokenSource();
        CancellationToken token = sendCancel.Token;

        sendTask = Task.Run(async () =>
        {
            Debug.Log($"Starting {sendTaskName} task");

            while (!token.IsCancellationRequested)
            {
                try
                {
                    bool succ = _msgQueue.TryDequeue(out (string msg, Action<string> responseCb) msg);
                    if (succ)
                    {
                        byte[] buffer = new byte[1024];

                        _socket.Send(_encoding.GetBytes(msg.msg));
                        int received = await _socket.ReceiveAsync(buffer, SocketFlags.None, token);

                        if (received > 0)
                        {
                            byte[] resp = new byte[received];
                            Array.Copy(buffer, 0, resp, 0, received);
                            msg.responseCb?.Invoke(
                                _encoding.GetString(resp)
                                .Replace("\r", "")
                                .Replace("\n", "")
                                .Trim()
                                );
                        }
                        else
                        {
                            Debug.LogError($"Robot closed connection.");
                            break;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Error is Send Task: {ex}");
                }
                await Task.Delay(sendTaskWait);
            }

            Debug.Log($"Stopped {sendTaskName} task");
        }, token);
    }

    private void StopSendTask()
    {
        sendCancel?.Cancel();

        if (sendTask != null)
        {
            bool success = sendTask.Wait(TimeSpan.FromMilliseconds(sendTaskWait.TotalMilliseconds * 10));
            if (!success)
            {
                Debug.LogError($"{sendTaskName} task did not finish.");
            }
            sendTask = null;
        }

        sendCancel?.Dispose();
        sendCancel = null;
    }

    void IArmDriver.JogJoints(float[] angularVelocities, float angularAcceleration)
    {
        throw new NotImplementedException();
    }

    void IArmDriver.JogCartesian(Vector3 linearVelocity, Vector3 angularVelocity, float accelerationLinear, float accelerationAngular)
    {
        throw new NotImplementedException();
    }

    void IArmDriver.JogJointsTarget(float[] targetAngles, float angularVelocity, float angularAcceleration)
    {
        throw new NotImplementedException();
    }

    void IArmDriver.JogCartesianTarget(Vector3 targetPosition, Vector3 targetRotation, float linearVelocity, float angularVelocity, float accelerationLinear, float accelerationAngular)
    {
        throw new NotImplementedException();
    }

    void IArmDriver.MoveJoints(float[] angles, float angularVelocity, float angularAcceleration)
    {
        throw new NotImplementedException();
    }

    void IArmDriver.MoveCartesian(Vector3 position, Vector3 rotation, float linearVelocity, float angularVelocity, float accelerationLinear, float accelerationAngular)
    {
        ExecuteEnumerator(SetTcpSpeed(linearVelocity * 1000));
        ExecuteEnumerator(SetTcpRotationSpeed(angularVelocity * 1000));
        ExecuteEnumerator(SetTcpAccel(accelerationLinear * 1000));
        ExecuteEnumerator(SetTcpRotationAccel(accelerationAngular * 1000));
        ExecuteEnumerator(MoveToBaseCoordinate(new(position * 1000, rotation), MoveType.Tcp));
    }

    void IArmDriver.PlayProgram(string programName)
    {
        throw new NotImplementedException();
    }

    void IArmDriver.Pause()
    {
        ExecuteEnumerator(SendMessage((s) => { Debug.Log($"Epson Pause: {s}"); }, "Pause"));
    }

    void IArmDriver.Continue()
    {
        ExecuteEnumerator(SendMessage((s) => { Debug.Log($"Epson Continue: {s}"); }, "Continue"));
    }

    void IArmDriver.Stop()
    {
        ExecuteEnumerator(SendMessage((s) => { Debug.Log($"Epson Abort: {s}");  }, "Abort"));
    }

    private void ExecuteEnumerator(IEnumerator enumerator)
    {

            while (enumerator.MoveNext()) {
            var current = enumerator.Current;
                if (enumerator.Current is CustomYieldInstruction unityYield) {
                    while (unityYield.keepWaiting) {
                        Thread.Sleep(1);
                    }
                } else {
                    //throw new Exception("Strange Coroutine (not Unity?)");
                }
            }

    }

    public static void RunCoroutineInThread(IEnumerator routine) {
        try {
            while (routine.MoveNext()) {
                var current = routine.Current;

                // Optional sleep if yielding an int (ms)
                if (current is int waitMs) {
                    Thread.Sleep(waitMs);
                }

                // Extend this block for custom yield handling if needed.
            }
        } catch (Exception ex) {
            Console.WriteLine($"Coroutine execution error: {ex}");
        }
    }

    [Serializable]
    public readonly struct EpsonStatus
    {
        public readonly bool test;
        public readonly bool teach;
        public readonly bool auto;
        public readonly bool warning;
        public readonly bool sError;
        public readonly bool safeguard;
        public readonly bool eStop;
        public readonly bool error;
        public readonly bool paused;
        public readonly bool running;
        public readonly bool ready;
        public readonly string errorCode;

        public EpsonStatus(string getStatusResponse)
        {
            try
            {
                //#GetStatus,00100000001,0000
                string[] split = getStatusResponse.Split(new char[] { ',' });

                char[] chars = split[1].ToCharArray();

                test = chars[0] == '1';
                teach = chars[1] == '1';
                auto = chars[2] == '1';
                warning = chars[3] == '1';
                sError = chars[4] == '1';
                safeguard = chars[5] == '1';
                eStop = chars[6] == '1';
                error = chars[7] == '1';
                paused = chars[8] == '1';
                running = chars[9] == '1';
                ready = chars[10] == '1';
                errorCode = split[2];
            }
            catch (Exception ex)
            {
                Debug.LogError($"Bad status message: \"{getStatusResponse}\"; Problem: {ex}");

                test = false;
                teach = false;
                auto = false;
                warning = false;
                sError = false;
                safeguard = false;
                eStop = false;
                error = false;
                paused = false;
                running = false;
                ready = false;
                errorCode = "BadStatus";
            }
        }

        public override string ToString()
        {
            return $"" +
                $"Test: {test} -- " +
                $"Teach: {teach} -- " +
                $"Auto: {auto} -- " +
                $"Warning: {warning}\n" +
                $"SError: {sError} -- " +
                $"Safeguard: {safeguard} -- " +
                $"EStop: {eStop} -- " +
                $"Error: {error}\n" +
                $"Paused: {paused} -- " +
                $"Running: {running} -- " +
                $"Ready: {ready} -- " +
                $"ErrorCode: {errorCode}" +
                $"";
        }
    }
}

[Serializable]
public struct EpsonPosition
{
    public Vector3 translation;
    public Vector3 rotation;

    public EpsonPosition(Vector3 translation, Vector3 rotation)
    {
        this.translation = translation;
        this.rotation = rotation;
    }

    public override bool Equals(object obj)
    {
        return obj is EpsonPosition other &&
               translation.Equals(other.translation) &&
               rotation.Equals(other.rotation);
    }

    public override readonly int GetHashCode()
    {
        return HashCode.Combine(translation, rotation);
    }

    public readonly void Deconstruct(out Vector3 translation, out Vector3 rotation)
    {
        translation = this.translation;
        rotation = this.rotation;
    }

    public override readonly string ToString()
    {
        return $"{translation:F4}/{rotation:F4}";
    }

    public static implicit operator (Vector3 translation, Vector3 rotation)(EpsonPosition value)
    {
        return (value.translation, value.rotation);
    }

    public static implicit operator EpsonPosition((Vector3 translation, Vector3 rotation) value)
    {
        return new EpsonPosition(value.translation, value.rotation);
    }
}