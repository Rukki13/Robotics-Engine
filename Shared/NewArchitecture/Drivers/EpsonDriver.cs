using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TruOS.Features.TransformationSpaces;
using TruOS.Shared;
using UnityEngine;

public class EpsonDriver : Driver, IArmDriver
{
    [Configurable]
    public ArmDevice armDevice;
    [Configurable]
    public string _epsonIp;
    [Configurable]
    public int _epsonRemotePort;

    [SerializeField] private TransformationSpace _transformationSpace;
    public TransformationSpace TransformationSpace => _transformationSpace;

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
    Thread operationThread;

    public bool isConnected { get { return connected; } }

    private readonly object _sendReceiveLock = new();

    protected override void Update()
    {
        base.Update();
        if (ownership == Ownership.Local)
        {
            armDevice._tcpTransformation = tcpPosition;
        }
    }

    protected override void OnApplicationQuit()
    {
        if (ownership == Ownership.Local)
        {
            CloseConnection();
        }
    }

    public override void Initialize()
    {
        base.Initialize();
        if (ownership == Ownership.Local)
        {
            operationThread = new Thread(OpenConnection);
            operationThread.Start();
        }
    }

    private void OpenConnection()
    {
        IPEndPoint endpoint = new(IPAddress.Parse(_epsonIp), _epsonRemotePort);

        Debug.Log($"Epson Trying to connect to {endpoint}");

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

        Debug.Log($"Epson: Connected to {endpoint}");

        StartSendTask();

        Login();
        ResetError();

        string currentRobot = GetCurrentRobot();

        if (currentRobot != _robotIndex)
        {
            Debug.LogError($"Epson: Current robot is {currentRobot}, not {_robotIndex}");
        }

        TurnMotorsOn();
        SetPower(Power.High);
        SetSpeedFactor(100);

        StatusLoop();
    }

    public void ResetError()
    {
        SendMessage("Reset");
        Debug.Log($"Epson: Reset error");
    }

    public string GetCurrentRobot()
    {
        string answer = SendMessage("GetCurRobot");

        string[] split = answer.Split(',');
        return split[1];
    }

    public EpsonPosition? GetCurrentBasePosition(bool throwException = true)
    {
        string answer = SendMessage("Execute", $"\"Print RealPos\"");
        try
        {
            string[] split = answer.Split(',');
            return ParsePosition(split[1]);
        }
        catch (Exception ex)
        {
            if (throwException)
            {
                throw new Exception($"Epson: Could not parse position message \"{answer}\": {ex}");
            }
            else
            {
                Debug.LogError($"Epson: Could not parse position message \"{answer}\": {ex}");
            }

            return null;
        }
    }

    public EpsonPosition GetCurrentLocalPosition()
    {
        string answer = SendMessage($"Print RealPos @{_localCoordinatesIndex}");

        try
        {
            string[] split = answer.Split(',');
            return ParsePosition(split[1]);
        }
        catch (Exception ex)
        {
            throw new Exception($"Epson: Could not parse position message \"{answer}\": {ex}");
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

    public void TurnMotorsOn()
    {
        SendMessage("SetMotorsOn", _robotIndex);
        Debug.Log($"Epson: Turned motor on");
        Thread.Sleep(1);
    }

    public void TurnMotorsOff()
    {
        SendMessage("SetMotorsOff", _robotIndex);
        Debug.Log($"Epson: Turned motor off");
        Thread.Sleep(1);
    }

    public void SetPower(Power power)
    {
        SendMessage("Execute", $"\"Power {power}\"");
        Debug.Log($"Epson: Set Power to {power}");
    }

    // Percentage of max value.
    public void SetSpeedFactor(int speedFactor)
    {
        SendMessage("Execute", $"\"SpeedFactor {speedFactor}\"");
        Debug.Log($"Epson: Set SpeedFactor to {speedFactor}");
    }

    /// <summary>
    /// There are different settings for Low and High Power modes. Max torque for High Power cannot be set to a lower value than
    /// max torque for Low Power. If you try that, the robot just sets the High Power values equal to the Low Power 
    /// values, instead of what you specified.
    /// <para/>
    /// If you use this, you might also want to turn on <see cref="SetLimitTorqueStop"/>.
    /// <para/>
    /// Note that this setting is reset to 100% when an error is reset.
    /// </summary>
    /// <param name="torquePercentage"></param>
    /// <param name="lowPower"></param>
    /// <exception cref="ArgumentException"></exception>
    public void SetTorqueLimit(int torquePercentage, bool lowPower = false)
    {
        if (torquePercentage < 5)
        {
            throw new ArgumentException($"Epson: Torque is given as percentage (must be above 5%).");
        }

        if (torquePercentage > 100)
        {
            throw new ArgumentException($"Epson: Torque is given as percentage.");
        }

        string cmd = $"\"LimitTorque{(lowPower ? "LP" : "")} {torquePercentage}\"";
        string answer = SendMessage("Execute", cmd);
        Debug.Log($"Epson: Set LimitTorque{(lowPower ? "LP" : "")} to {torquePercentage} -> {answer}");
    }

    public int[] GetTorqueLimit(bool lowPower = false, bool throwException = true)
    {
        string cmd = $"\"LimitTorque{(lowPower ? "LP" : "")}\"";
        string answer = SendMessage("Execute", cmd);

        try
        {
            int startIdx = answer.IndexOf('\"') + 1;
            int stopIdx = answer.LastIndexOf('\"');

            string subs = answer.Substring(startIdx, stopIdx - startIdx);

            string[] split = subs.Split(',');

            if (split.Length != 4 && split.Length != 6)
            {
                if (throwException)
                {
                    throw new Exception($"Epson: Could not parse {cmd} message \"{answer}\". Wrong number of elements.");
                }
                else
                {
                    Debug.LogError($"Epson: Could not parse {cmd} message \"{answer}\". Wrong number of elements.");
                }

                return null;
            }

            int[] result = new int[split.Length];
            for (int i = 0; i < result.Length; i++)
            {
                result[i] = int.Parse(split[i]);
            }
            return result;
        }
        catch (Exception ex)
        {
            if (throwException)
            {
                throw new Exception($"Epson: Could not parse {cmd} message \"{answer}\": {ex}");
            }
            else
            {
                Debug.LogError($"Epson: Could not parse {cmd} message \"{answer}\": {ex}");
            }

            return null;
        }
    }

    /// <summary>
    /// Turn this on to stop when the max torque is reached.
    /// </summary>
    /// <param name="on"></param>
    /// <param name="lowPower"></param>
    public void SetLimitTorqueStop(bool on, bool lowPower = false)
    {
        string cmd = $"\"LimitTorqueStop{(lowPower ? "LP" : "")} {(on ? "On" : "Off")}\"";
        string answer = SendMessage("Execute", cmd);
        Debug.Log($"Epson: {cmd} -> {answer}");
    }

    public void MoveToLocalCoordinate(EpsonPosition position, MoveType moveType)
    {
        SendMessage("Execute", $"\"" +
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
            EpsonPosition? pos = GetCurrentBasePosition() ?? throw new Exception("Epson: Could not get position");
            if ((pos.Value.translation - position.translation).magnitude < 0.001f)
            {
                rot = $" ROT";
            }
        }

        string answer = SendMessage("Execute", $"\"{moveCommand} {_targetPointName} /{_localCoordinatesIndex}{rot}\"");

        if (answer.StartsWith("!"))
        {
            throw new Exception($"Epson: Robot refused to execute movment to {position} with move type {moveType}");
        }

        Debug.Log($"Epson: Moved to local {position} with move type {moveType}");
    }

    public void MoveToBaseCoordinate(EpsonPosition position, MoveType moveType, bool throwException = true, string AccelerationFrame = null)
    {
        SendMessage("Execute", $"\"" +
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
                EpsonPosition? pos = GetCurrentBasePosition() ?? throw new Exception("Could not get position");
                if ((pos.Value.translation - position.translation).magnitude < 0.1f)
                {
                    rot = $" ROT";
                }
            }
        }

        string answer = SendMessage("Execute", $"\"{moveCommand} {_targetPointName}{rot}\"");

        if (answer.StartsWith("!"))
        {
            if (throwException)
            {
                throw new Exception($"Epson: Robot refused to execute movment to {position} with Move Type {moveType}");

            }
            else
            {
                Debug.LogError($"Epson: Robot refused to execute movment to {position} with Move Type {moveType}");

            }
        }
        Debug.Log($"Epson: Moved to {position} with move type {moveType} answer: {answer}");
    }

    public void SetTcpSpeed(float speed_mm_per_s)
    {
        if (speed_mm_per_s < 0.1f)
        {
            throw new ArgumentException($"Epson: Minimum speed is 0.1 mm/s");
        }

        if (speed_mm_per_s > 2000)
        {
            throw new ArgumentException($"Epson: Maximum speed is 2000 mm/s");
        }

        SendMessage("Execute", $"\"SpeedS {speed_mm_per_s:F4}\"");

        Debug.Log($"Epson: Set tcp speed to {speed_mm_per_s}mm/s");
    }

    // Note that this setting is only used for movements which only change the tcp orientation, without any linear motion
    public void SetTcpRotationSpeed(float speed_mm_per_s)
    {
        if (speed_mm_per_s < 0.1f)
        {
            throw new ArgumentException($"Epson: Minimum tcp rotation speed is 0.1 mm/s");
        }

        if (speed_mm_per_s > 1000)
        {
            throw new ArgumentException($"Epson: Maximum tcp rotation speed is 1000 mm/s");
        }

        SendMessage("Execute", $"\"SpeedR {speed_mm_per_s:F4}\"");

        Debug.Log($"Epson: Set tcp rotation speed to {speed_mm_per_s}mm/s");
    }

    public void SetTcpAccel(float accel_mm_per_s2)
    {
        SetTcpAccel(accel_mm_per_s2, accel_mm_per_s2);
    }

    public void SetTcpAccel(float accel_mm_per_s2, float decel_mm_per_s2)
    {
        if (accel_mm_per_s2 < 0.1f || decel_mm_per_s2 < 0.1f)
        {
            throw new ArgumentException($"Epson: Minimum acceleration is 0.1 mm/s^2");
        }

        if (accel_mm_per_s2 > 10000 || decel_mm_per_s2 > 10000)
        {
            throw new ArgumentException($"Epson: Maximum acceleration is 10000 mm/s^2");
        }

        SendMessage("Execute", $"\"AccelS {accel_mm_per_s2:F4}, {decel_mm_per_s2:F4}\"");

        Debug.Log($"Epson: Set tcp acceleration to {accel_mm_per_s2}mm/s^2 and deceleration to {decel_mm_per_s2}mm/s^2");
    }

    // Note that this setting is only used for movements which only change the tcp orientation, without any linear motion
    public void SetTcpRotationAccel(float accel_mm_per_s2)
    {
        SetTcpRotationAccel(accel_mm_per_s2, accel_mm_per_s2);
    }

    // Note that this setting is only used for movements which only change the tcp orientation, without any linear motion
    public void SetTcpRotationAccel(float accel_mm_per_s2, float decel_mm_per_s2)
    {
        if (accel_mm_per_s2 < 0.1f || decel_mm_per_s2 < 0.1f)
        {
            throw new ArgumentException($"Epson: Minimum rotation acceleration is 0.1 mm/s^2");
        }

        if (accel_mm_per_s2 > 1000 || decel_mm_per_s2 > 1000)
        {
            throw new ArgumentException($"Epson: Maximum rotation acceleration is 1000 mm/s^2");
        }

        SendMessage("Execute", $"\"AccelR {accel_mm_per_s2:F4}, {decel_mm_per_s2:F4}\"");

        Debug.Log($"Epson: Set tcp rotation acceleration to {accel_mm_per_s2}mm/s^2 and deceleration to {decel_mm_per_s2}mm/s^2");
    }

    public void SetJointSpeed(int speedPercent)
    {
        if (speedPercent < 1)
        {
            throw new ArgumentException($"Epson: Minimum speed is 1%");
        }

        if (speedPercent > 100)
        {
            throw new ArgumentException($"Epson: Maximum speed is 100%");
        }

        SendMessage("Execute", $"\"Speed {speedPercent}\"");

        Debug.Log($"Epson: Set joint speed to {speedPercent}%");
    }

    public void SetJointAccel(int accelerationPercent)
    {
        SetJointAccel(accelerationPercent, accelerationPercent);
    }

    public void SetJointAccel(int accelerationPercent, int decelerationPercent)
    {
        if (accelerationPercent < 1 || decelerationPercent < 1)
        {
            throw new ArgumentException($"Epson: Minimum acceleration is 1%");
        }

        if (accelerationPercent > 100 || decelerationPercent > 100)
        {
            throw new ArgumentException($"Epson: Maximum acceleration is 100%");
        }

        SendMessage("Execute", $"\"Accel {accelerationPercent}, {decelerationPercent}\"");

        Debug.Log($"Epson: Set joint acceleration to {accelerationPercent}% and deceleration to {decelerationPercent}%");
    }

    public void ConfigureTool(Vector3 translation, Vector3 rotation)
    {
        SendMessage("Execute", $"\"" +
           $"TLSet {_toolIndex}, XY(" +
           $"{translation.x:F4}, {translation.y:F4}, {translation.z:F4}, " +
           $"{rotation.x:F4}, {rotation.y:F4}, {rotation.z:F4}" +
           $")\"");
        SendMessage("Execute", $"\"Tool {_toolIndex}\"");

        Debug.Log($"Epson: Configured tool to {translation:F4}/{rotation:F4}");
    }

    public void SetLocalCoordinateOrigin(Vector3 translationFromBase, Vector3 rotation)
    {
        SendMessage("Execute", $"\"" +
          $"{_localCoordinateOriginName} = XY(" +
          $"{translationFromBase.x:F4}, {translationFromBase.y:F4}, {translationFromBase.z:F4}, " +
          $"{rotation.x:F4}, {rotation.y:F4}, {rotation.z:F4}" +
          $")\"");
        SendMessage("Execute",
          $"\"Local {_localCoordinatesIndex}, {_localCoordinateOriginName}\"");

        Debug.Log($"Epson: Placed the origin of the local coordinate system at {translationFromBase:F4}{rotation:F4}");
    }

    private void Login()
    {
        SendMessage("Login", "");
    }

    private void StatusLoop()
    {
        EpsonPosition? pos;
        Debug.Log("Epson: Starting status loop");
        while (true)
        {
            try
            {
                _status = new EpsonStatus(SendMessage("GetStatus"));
                pos = GetCurrentBasePosition() ?? throw new Exception("Could not get position");
                tcpPosition = new Transformation(pos.Value.translation * 0.001f, pos.Value.rotation);
                Thread.Sleep(10);
            }
            // BS: Without this catch, stopping the program caused around half a million (+- 100000) exceptions to be thrown,
            // which meant that the log file for that run was always 2+GB big.
            catch (AggregateException agEx)
            {
                foreach (Exception ex in agEx.Flatten().InnerExceptions)
                {
                    if (ex is TaskCanceledException)
                    {
                        break;
                    }
                    else
                    {
                        Debug.LogException(ex);
                    }
                }
            }
            catch (TaskCanceledException)
            {
                break;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }
        Debug.Log("Epson: Stopped status loop");
    }

    public string SendMessage(string command, params string[] parameters)
    {
        Task<string> sendTask = SendMessageTask(command, parameters);

        return sendTask.Result;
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
                Debug.LogError($"Epson: Problem while waiting for response to \"{msg}\": {ex}");
            }

            if (response.StartsWith("!"))
            {
                Debug.LogError($"Epson: Robot answered \"{response}\" to \"{msg.Replace("\r", "").Replace("\n", "").Trim()}\"");
            }

            return response;
        }, _connectionCancel.Token);
    }

    private void CloseConnection()
    {

        Thread.Sleep(TimeSpan.FromMilliseconds(100));
        _connectionCancel.Cancel();
        StopSendTask();
        operationThread?.Abort();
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
            Debug.Log($"Epson: Starting {sendTaskName} task");

            while (!token.IsCancellationRequested)
            {
                try
                {
                    bool succ = _msgQueue.TryDequeue(out (string msg, Action<string> responseCb) msg);
                    if (succ)
                    {
                        byte[] buffer = new byte[1024];

                        //_socket.Send(_encoding.GetBytes(msg.msg));
                        //int received = await _socket.ReceiveAsync(buffer, SocketFlags.None, token);
                        int received;
                        lock (_sendReceiveLock)
                        {
                            _socket.Send(_encoding.GetBytes(msg.msg));
                            received = _socket.ReceiveAsync(buffer, SocketFlags.None, token).Result;
                        }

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
                            Debug.LogError($"Epson: Robot closed connection.");
                            break;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Epson: Error is Send Task: {ex}");
                }
                await Task.Delay(sendTaskWait);
            }
            {
                byte[] buffer = new byte[1024];

                _socket.Send(_encoding.GetBytes("Logout"));
                int received = await _socket.ReceiveAsync(buffer, SocketFlags.None, token);

                if (received > 0)
                {
                    byte[] resp = new byte[received];
                    Array.Copy(buffer, 0, resp, 0, received);
                    Debug.Log($"Epson: Logout: {_encoding.GetString(resp).Replace("\r", "").Replace("\n", "").Trim()}");
                }
                else
                {
                    Debug.LogError($"Epson: Robot closed connection.");
                }
            }
            Debug.Log($"Epson: Stopped {sendTaskName} task");
        }, token);
    }

    private void StopSendTask()
    {
        sendCancel?.Cancel();

        if (sendTask != null)
        {
            bool success = sendTask.Wait(TimeSpan.FromMilliseconds(2000));
            if (!success)
            {
                Debug.LogError($"Epson: {sendTaskName} task did not finish.");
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
        Transformation current = tcpPosition;

        current.translation.x += linearVelocity.x / 100.0f;
        current.translation.y += linearVelocity.y / 100.0f;
        current.translation.z += linearVelocity.z / 100.0f;

        current.rotation.x += angularVelocity.x / 100.0f;
        current.rotation.y += angularVelocity.y / 100.0f;
        current.rotation.z += angularVelocity.z / 100.0f;

        ((IArmDriver)this).MoveCartesian(current.translation, current.rotation, linearVelocity.magnitude, angularVelocity.magnitude, accelerationLinear, accelerationAngular);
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
        ResetError();
        SetPower(Power.High);
        SetTorqueLimit(50);
        SetLimitTorqueStop(true);

        SetTcpSpeed(linearVelocity * 1000);
        SetTcpRotationSpeed(angularVelocity * 360);
        SetTcpAccel(accelerationLinear * 1000);
        SetTcpRotationAccel(accelerationAngular * 360);
        MoveToBaseCoordinate(new(position * 1000, rotation), MoveType.Tcp);
    }

    void IArmDriver.PlayProgram(string programName)
    {
        throw new NotImplementedException();
    }

    void IArmDriver.Pause()
    {
        string answer = SendMessage("Pause");
        Debug.Log($"Epson Pause: {answer}");
    }

    void IArmDriver.Continue()
    {
        string answer = SendMessage("Continue");
        Debug.Log($"Epson Continue: {answer}");
    }

    void IArmDriver.Stop()
    {
        JustStop();
    }

    public override void StopExecution()
    {
        base.StopExecution();
        JustStop();
    }

    private void JustStop()
    {
        string answer1 = SendMessage("Abort");
        string answer2 = SendMessage("Stop");
        Debug.Log($"Epson Abort/Stop: {answer1}/{answer2}");

        // This does not abort the motion :(
        //string answer3 = SendMessage("Execute", $"\"AbortMotion {_robotIndex}\"");
        //Debug.Log($"Epson AbortMotion: {answer3}");
        ResetError();
    }

    private void ExecuteEnumerator(IEnumerator enumerator)
    {
        while (enumerator.MoveNext())
        {
            if (enumerator.Current is WaitForSeconds)
            {
                throw new Exception($"WaitForSeconds not supported. Use WaitForSecondsRealtime.");
            }
            else if (enumerator.Current is WaitForSecondsRealtime unityWaitRt)
            {
                Thread.Sleep((int)(unityWaitRt.waitTime * 1000));
            }
            else if (enumerator.Current is WaitForEndOfFrame)
            {
                // Let's just assume 60 FPS
                Thread.Sleep(16);
            }
            else if (enumerator.Current is WaitForFixedUpdate)
            {
                // Let's just assume 60 FPS and hope for the best
                Thread.Sleep(16);
            }
            else if (enumerator.Current is CustomYieldInstruction unityYield)
            {
                while (unityYield.keepWaiting)
                {
                    Thread.Sleep(1);
                }
            }
            else if (enumerator.Current is IEnumerator ienum)
            {
                ExecuteEnumerator(ienum);
            }
            else
            {
                throw new Exception($"Strange Coroutine (not Unity?). Type: {enumerator.Current.GetType()}");
            }
        }
    }

    void IArmDriver.Reset()
    {
        throw new NotImplementedException();
    }

    [Serializable]
    public struct EpsonStatus
    {
        public bool test;
        public bool teach;
        public bool auto;
        public bool warning;
        public bool sError;
        public bool safeguard;
        public bool eStop;
        public bool error;
        public bool paused;
        public bool running;
        public bool ready;
        public string errorCode;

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
                Debug.LogError($"Epson: Bad status message: \"{getStatusResponse}\"; Problem: {ex}");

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

        public override readonly string ToString()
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