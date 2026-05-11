using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using CRI;
using TruOS.Features.TransformationSpaces;
using TruOS.Shared;
using UnityEngine;


public class RebelDriver : Driver, IArmDriver, IDIODriver
{
    public CRIClient cri;
    // Start is called before the first frame update
    [Configurable]
    public ArmDevice arm;

    public bool setMotionMode;
    public MotionMode mode;
    [Configurable]
    public int startupDelay;

    [SerializeField] private TransformationSpace _transformationSpace;
    public TransformationSpace TransformationSpace => _transformationSpace;

    RobotError error;
    // Update is called once per frame
    protected override void Update()
    {
        if (ownership == Ownership.Local)
        {
            cri.velocityScale = Mathf.RoundToInt(Mathf.Clamp(configurationRoot.speedMultiplier * 100, 1, 100));

            if (setMotionMode)
            {
                setMotionMode = false;
                cri.SetMotionMode(mode);
            }

            if (moveJoint)
            {
                moveJoint = false;
                Thread t = new Thread(delegate ()
                {
                    Debug.Log("Start Joint Move");
                    cri.MoveJointBlocking(jointTarget, new float[3], relative, 10);
                    Debug.Log("End Joint Move");
                });
                t.Start();
            }
            if (moveCart)
            {
                moveCart = false;
                Thread t = new Thread(delegate ()
                {
                    Debug.Log("Start Cart Move");
                    cri.MoveCartesianBlocking(cartTarget, new float[3], relative, tool, 10);
                    Debug.Log("End Cart Move");
                });
                t.Start();
            }
            if (playProgram)
            {
                playProgram = false;
                Thread t = new Thread(delegate ()
                {
                    Debug.Log("Start Program");
                    cri.ExecuteProgramBlocking(programName, CRI.ReplayMode.Single);
                    Debug.Log("End Program");
                });
                t.Start();
            }

            if (pause)
            {
                pause = false;
                cri.PauseProgram();
            }


            if (unpause)
            {
                unpause = false;
                cri.ContinueProgram();
            }

            if (cri != null && cri.IsConnected)
            {


                for (int i = 0; i < 6; i++)
                {
                    arm._jointAngles[i] = -cri.status.posJointCurrent[i];
                }
                arm._tcpTransformation = new Transformation(new Vector3(cri.status.posCartRobot[0], cri.status.posCartRobot[1], cri.status.posCartRobot[2]), new Vector3(cri.status.posCartRobot[3], cri.status.posCartRobot[4], cri.status.posCartRobot[5]));


                if (!string.IsNullOrWhiteSpace(cri.status.combinedError) && cri.status.combinedError.ToLower() != "noerror")
                {
                    if (error.cleared)
                    {
                        error = null;
                        new Thread(cri.Reset).Start();
                    }
                    if (error == null)
                    {
                        error = new RobotError(this, cri.status.combinedError, "");
                    }
                    error.message = cri.status.combinedError;
                }
                else
                {
                    if (error != null)
                    {
                        error.Clear();
                        error = null;
                    }
                }
            }

        }

    }
    public bool playProgram;
    public string programName;

    public bool relative;
    public bool tool;
    public float[] cartTarget;
    public bool moveCart;
    public float[] jointTarget;
    public bool moveJoint;
    public bool pause;
    public bool unpause;




    [Configurable]
    public string ip;

    string[] IArmDriver.programNames => throw new NotImplementedException();

    public bool[] inputs { get { return cri.status.din; } }
    public bool[] outputs { get { return cri.status.dout; } }

    bool initialized;
    public override void Initialize()
    {
        base.Initialize();
        if (ownership == Ownership.Local)
        {
            cri = new CRIClient();
            cri.startupDelay = startupDelay;
            cri.Connect(ip);
        }
        initialized = true;
    }





    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (initialized)
        {
            if (ownership == Ownership.Local)
            {
                cri.Disconnect();
            }
        }
    }


    public List<string> ListPrograms()
    {
        return cri.programList.ProgramNames.ToList();
    }


    public override void StopExecution()
    {
        base.StopExecution();
        cri.doreset = true;
        ((IArmDriver)this).Stop();
    }


    public void MoveJoints(float[] angles, float angularVelocity, float angularAcceleration)
    {
        //angularVelocity *= conrigurationRoot.speedMultiplier;
        //angularAcceleration *= conrigurationRoot.speedMultiplier;
        cri.MoveJointBlocking(angles.Select(val => -val).ToArray(), new float[3], false, angularVelocity * 100);
    }
    public void MoveCartesian(Vector3 position, Vector3 rotation, float linearVelocity, float angularVelocits, float accelerationLinear, float accelerationAngular)
    {
        //linearVelocity *= conrigurationRoot.speedMultiplier;
        //angularVelocits *= conrigurationRoot.speedMultiplier;
        //accelerationLinear *= conrigurationRoot.speedMultiplier;
        //accelerationAngular *= conrigurationRoot.speedMultiplier;

        cri.MoveCartesianBlocking(new float[] { position.x, position.y, position.z, rotation.x, rotation.y, rotation.z }, new float[3], false, false, linearVelocity);
    }


    void IArmDriver.JogJoints(float[] angularVelocities, float angularAcceleration)
    {
        //angularVelocities = angularVelocities.Select(val => val * conrigurationRoot.speedMultiplier).ToArray();
        cri.jogMode = MotionMode.Joint;
        cri.jogValues = angularVelocities.Select(val => -val).ToArray();
    }

    void IArmDriver.JogCartesian(Vector3 linearVelocity, Vector3 angularVelocity, float accelerationLinear, float accelerationAngular)
    {
        // linearVelocity *= conrigurationRoot.speedMultiplier;
        // angularVelocity *= conrigurationRoot.speedMultiplier;
        // accelerationLinear *= conrigurationRoot.speedMultiplier;
        // accelerationAngular *= conrigurationRoot.speedMultiplier;
        Debug.Log("JogCartTcpasdf" + angularVelocity);
        cri.jogMode = MotionMode.CartTool;
        cri.jogValues = new float[] { linearVelocity.x * 1000, linearVelocity.z * 1000, linearVelocity.y * 1000, angularVelocity.y, angularVelocity.z, angularVelocity.x };
    }

    void IArmDriver.JogJointsTarget(float[] targetAngles, float angularVelocity, float angularAcceleration)
    {
        //angularVelocity *= conrigurationRoot.speedMultiplier;
        //angularAcceleration *= conrigurationRoot.speedMultiplier;
        cri.jogMode = MotionMode.Joint;
        Debug.Log("targetAngles " + string.Join(",", targetAngles));
        cri.jogValues = targetAngles.Select((val, index) => (-val - cri.status.posJointCurrent[index])).ToArray();
    }

    void IArmDriver.JogCartesianTarget(Vector3 targetPosition, Vector3 targetRotation, float linearVelocity, float angularVelocity, float accelerationLinear, float accelerationAngular)
    {
        //linearVelocity *= conrigurationRoot.speedMultiplier;
        //angularVelocity *= conrigurationRoot.speedMultiplier;
        //accelerationLinear *= conrigurationRoot.speedMultiplier;
        //accelerationAngular *= conrigurationRoot.speedMultiplier;
        var currentTransformation = cri.status.posCartRobot;
        Vector3 linearVel = targetPosition - new Vector3(currentTransformation[0], currentTransformation[1], currentTransformation[2]) / 1000;
        //jogangularVelocity = (Quaternion.Inverse(Quaternion.Euler(iKSolver.rot)) * Quaternion.Euler(targetRotation)).eulerAngles;

        Quaternion q_1 = Quaternion.Euler(currentTransformation[3], currentTransformation[4], currentTransformation[5]).normalized;
        Quaternion q_2 = Quaternion.Euler(targetRotation).normalized;

        var q_ω = q_2 * Quaternion.Inverse(q_1);

        q_ω.ToAngleAxis(out float angle, out Vector3 axis);

        Vector3 angularVel = angle * axis * angularVelocity;
        cri.jogMode = MotionMode.CartBase;
        cri.jogValues = new float[] { linearVel.x, linearVel.y, linearVel.z, angularVel.x, angularVel.y, angularVel.z };
    }

    void IArmDriver.MoveJoints(float[] angles, float angularVelocity, float angularAcceleration)
    {
        //angularVelocity *= conrigurationRoot.speedMultiplier;
        //angularAcceleration *= conrigurationRoot.speedMultiplier;
        cri.MoveJointBlocking(angles.Select(val => -val).ToArray(), new float[3], false, angularVelocity * 100);
    }

    void IArmDriver.MoveCartesian(Vector3 position, Vector3 rotation, float linearVelocity, float angularVelocity, float accelerationLinear, float accelerationAngular)
    {
        //linearVelocity *= conrigurationRoot.speedMultiplier;
        //angularVelocity *= conrigurationRoot.speedMultiplier;
        //accelerationLinear *= conrigurationRoot.speedMultiplier;
        //accelerationAngular *= conrigurationRoot.speedMultiplier;
        cri.MoveCartesianBlocking(new float[] { position.x, position.y, position.z, rotation.x, rotation.y, rotation.z }, new float[3], false, false, linearVelocity);
    }

    void IArmDriver.PlayProgram(string programName)
    {
        cri.ExecuteProgramBlocking(programName, CRI.ReplayMode.Single);
    }

    void IArmDriver.Pause()
    {
        throw new NotImplementedException();
    }

    void IArmDriver.Continue()
    {
        throw new NotImplementedException();
    }

    void IArmDriver.Stop()
    {
        cri.jogValues = new float[6];
        cri.STOP = true;
        Debug.Log("Rebel Stop");
    }
    void IArmDriver.Reset()
    {
        cri.Reset();
    }
    void IDIODriver.SetOutput(int index, bool value)
    {
        cri.SetOutput(index, value);
    }


}


namespace CRI
{

    [Serializable]
    public class CRIClient
    {
        public int startupDelay;

        private TcpClient _client;
        private NetworkStream _stream;
        private Thread _operationThread;
        private Thread _receiveThread;
        private bool _running;
        private int _counter = 1;
        private int _aliveIntervalMs = 20;

        public Status status = new Status();
        public RunStateInfo runstate = new RunStateInfo();
        public VersionInfo versionInfo = new VersionInfo();
        public ProjectInfo projectInfo = new ProjectInfo();
        public ProgramList programList = new ProgramList();
        public bool IsConnected { get; private set; }

        public MotionMode jogMode = MotionMode.Joint;
        public float[] jogValues = new float[9];

        public bool STOP;


        public bool[] debugOutputs;
        public bool setDebutOutputs;

        string ip;

        public bool doreset;
        private int _velocityScale = -1;
        public int velocityScale = 100;


        public void Connect(string ipAddress, int port = 3920, int aliveInterval = 20)
        {
            ip = ipAddress;
            if (IsConnected)
                return;

            _running = true;
            IsConnected = true;
            _operationThread = new Thread(delegate () { MainLoop(ipAddress, port, aliveInterval); }) { IsBackground = true };
            _operationThread.Start();
        }

        public double maxTime;
        private void MainLoop(string ipAddress, int port, int aliveInterval)
        {
            Thread.Sleep(startupDelay);
            while (true)
            {
                _running = true;
                try
                {
                    Debug.Log("Rebel " + ip + " Connecting... ");

                    var pinger = new System.Net.NetworkInformation.Ping();
                    int waitCount = 0;
                    while (true)
                    {
                        try
                        {
                            var reply = pinger.Send(ip, 1000);
                            if (reply.Status == System.Net.NetworkInformation.IPStatus.Success)
                            {
                                waitCount++;
                            }
                            else
                            {
                                waitCount = 0;
                            }
                            Debug.Log("Ping Rebel " + ip + " " + waitCount + " - " + reply.Status);

                            if (waitCount >= 10)
                            {
                                break;
                            }
                        }
                        catch (Exception e)
                        {
                            Debug.Log(e);
                        }
                        Thread.Sleep(1000);

                    }

                    _client = new TcpClient();
                    _client.ReceiveTimeout = 1000;
                    _client.SendTimeout = 1000;

                    _client.Connect(ipAddress, port);


                    System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
                    sw.Start();
                    Debug.Log("Rebel " + ip + " Connected.");

                    _stream = _client.GetStream();
                    _aliveIntervalMs = aliveInterval;

                    _receiveThread = new Thread(ReceiveLoop) { IsBackground = true };
                    _receiveThread.Start();
                    Thread.Sleep(100);
                    //Reset();

                    SendCommand("Enable");

                    SendCommand("GetVersion");
                    SendInfoCommand("GetProjectInfo");
                    SendCommand("ListFiles Programs");
                    //SendCommand("Reset");
                    //Thread.Sleep(100);
                    //SendCommand("Enable");
                    //Thread.Sleep(100);
                    //SendCommand("ReferenceAllJoints");
                    //Thread.Sleep(5000);
                    //for (int i = 0; i < 6; i++) {
                    //    SendCommand("ReferenceSingleJoint " + i);
                    //    Thread.Sleep(1000);
                    //
                    //}


                    Debug.Log("Rebel took " + sw.ElapsedMilliseconds);
                    sw.Restart();

                    while (_running && _client.Connected)
                    {
                        SendJogMessage();
                        velocityScale = Mathf.Clamp(velocityScale, 1, 100);
                        if (_velocityScale != velocityScale)
                        {
                            _velocityScale = velocityScale;
                            SendCommand("Override " + velocityScale);
                        }
                        Thread.Sleep(_aliveIntervalMs);
                        sw.Start();
                        maxTime = Math.Max(maxTime, sw.ElapsedMilliseconds);
                        sw.Restart();


                    }
                    Debug.Log("Rebel " + ip + " disconnected. " + _running + " " + _client.Connected);
                }
                catch (Exception e)
                {
                    _running = false;
                    Debug.Log("Rebel " + ip + " disconnected. " + e.Message);
                    Debug.LogException(e);
                    //IsConnected = false;
                }
                finally
                {
                    Debug.Log("Rebel " + ip + " Disconnect finally.");

                    try
                    {
                        _receiveThread?.Abort();
                        _client?.Close();
                        _client?.Dispose();
                    }
                    catch (Exception e)
                    {
                        Debug.Log("Rebel " + ip + " Disconnect. " + e.Message);
                        Debug.LogException(e);
                    }
                }
                Thread.Sleep(1000);


            }
        }

        public void Reset()
        {
            SendCommand("SetActive true");
            Thread.Sleep(100);
            SendCommand("Reset");
            Thread.Sleep(5000);
            SendCommand("Enable");
        }

        private void ReceiveLoop()
        {
            StreamReader reader = new StreamReader(_stream, Encoding.ASCII);
            try
            {
                while (_running && _client.Connected)
                {
                    string line = reader.ReadLine();
                    if (!string.IsNullOrWhiteSpace(line))
                    {
                        HandleMessage(line.Trim());
                    }
                }
            }
            catch (Exception e)
            {
                // Disconnected
                Debug.LogException(e);
                _running = false;
                //IsConnected = false;
            }
        }


        public void Disconnect()
        {
            Debug.Log("Rebel " + ip + " Disconnect...");
            if (IsConnected)
            {
                IsConnected = false;
                _running = false;

                SendRawMessage("QUIT");
            }
            _operationThread?.Abort();
            _receiveThread?.Abort();
            //if (_operationThread != null && _operationThread.IsAlive)
            //    _operationThread.Join();
            //if (_receiveThread != null && _receiveThread.IsAlive)
            //    _receiveThread.Join();

            _stream?.Close();
            _client?.Close();
            //IsConnected = false;
        }

        public void SetMotionMode(MotionMode mode)
        {
            string cmd;
            switch (mode)
            {
                case MotionMode.Joint: cmd = "MotionTypeJoint"; break;
                case MotionMode.CartBase: cmd = "MotionTypeCartBase"; break;
                case MotionMode.CartTool: cmd = "MotionTypeCartTool"; break;
                case MotionMode.Platform: cmd = "MotionTypePlatform"; break;
                default: throw new ArgumentOutOfRangeException();
            }
            SendCommand(cmd);
        }


        private ManualResetEvent _motionFinishedEvent = new ManualResetEvent(false);
        private bool _motionError;
        private string _motionErrorMessage;
        private ManualResetEvent _motionAccEvent = new ManualResetEvent(false);
        public void MoveJointBlocking(float[] jointValues, float[] externalValues, bool relative, float velocityPercent)
        {
            if (jointValues.Length != 6 || externalValues.Length != 3)
                throw new ArgumentException("Expected 6 joint and 3 external values");

            string type = relative ? "RelativeJoint" : "Joint";
            string values = string.Join(" ", jointValues.Concat(externalValues).Select(v => v.ToString(CultureInfo.InvariantCulture)));
            string cmd = $"Move {type} {values} {velocityPercent.ToString(CultureInfo.InvariantCulture)}";
            ExecuteBlockingCommand(cmd);
        }

        public void MoveCartesianBlocking(float[] xyzabc, float[] externalValues, bool relative, bool useTool, float velocity)
        {
            if (xyzabc.Length != 6 || externalValues.Length != 3)
                throw new ArgumentException("Expected 6 cartesian and 3 external values");

            string type;
            if (relative)
                type = useTool ? "RelativeTool" : "RelativeBase";
            else
                type = "Cart";

            string values = string.Join(" ", xyzabc.Concat(externalValues).Select(v => v.ToString(CultureInfo.InvariantCulture)));
            string frame = useTool || relative ? "" : " #base"; // Frame only used for absolute Cartesian
            string cmd = $"Move {type} {values} {velocity.ToString(CultureInfo.InvariantCulture)}{frame}";
            ExecuteBlockingCommand(cmd);
        }

        public void PauseProgram()
        {
            SendCommand($"PauseProgram");
        }
        public void ContinueProgram()
        {
            SendCommand($"StartProgram");
        }

        public void ExecuteProgramBlocking(string programName, ReplayMode replayMode)
        {
            _motionFinishedEvent.Reset();
            _motionError = false;
            _motionErrorMessage = null;

            SendCommand($"LoadProgram {programName}");
            Thread.Sleep(100); // let the controller load it
            SendCommand("ProgramReplayMode " + (int)replayMode);
            SendCommand("StartProgram");

            if (!_motionAccEvent.WaitOne(1000))
            {
                throw new TimeoutException("Program Failed to get Accept");
            }

            while (!_motionFinishedEvent.WaitOne(1000)) { }

            if (_motionError)
                throw new InvalidOperationException("Program execution failed: " + _motionErrorMessage);
        }



        public void StopMotion()
        {
            SendCommand("Move Stop");
        }

        private void ExecuteBlockingCommand(string command)
        {
            _motionFinishedEvent.Reset();
            _motionError = false;
            _motionErrorMessage = null;

            SendCommand(command);

            if (!_motionAccEvent.WaitOne(1000))
            {
                throw new TimeoutException("Program Failed to get Accept");
            }

            while (!_motionFinishedEvent.WaitOne(100))
            {
                if (ProgramController.WaitPause(() => PauseProgram()))
                {
                    ContinueProgram();
                }
            }

            if (_motionError)
                throw new InvalidOperationException("Motion failed: " + _motionErrorMessage);
        }







        private void HandleMessage(string message)
        {
            try
            {
                // Debug.Log("Received: " + message);
                if (message.Contains(" STATUS "))
                    status.ParseStatusMessage(message);
                else if (message.Contains(" INFO "))
                {
                    if (message.Contains(" INFO Version "))
                    {
                        versionInfo.Parse(message);
                    }
                    else if (message.Contains(" INFO ProjectInfo "))
                    {
                        projectInfo.Parse(message);
                    }
                    else if (message.Contains("INFO FileList"))
                    {
                        programList.Parse(message);
                    }
                }
                else if (message.Contains(" RUNSTATE "))
                    runstate.Parse(message);
                else if (message.Contains(" EXECEND "))
                {
                    _motionFinishedEvent.Set();
                }
                else if (message.Contains(" EXECERROR "))
                {
                    _motionError = true;
                    _motionErrorMessage = message;
                    _motionFinishedEvent.Set();
                }
                else if (message.Contains(" EXECACK "))
                {
                    _motionAccEvent.Set();
                }
                else if (message.Contains(" CMD Active "))
                {
                    Debug.Log("Rebel active " + message);
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }
        System.Diagnostics.Stopwatch swreset = System.Diagnostics.Stopwatch.StartNew();
        private void SendJogMessage()
        {
            if (STOP)
            {
                STOP = false;
                StopMotion();
                Debug.Log("RebelStop2");
            }

            if (jogMode != status.mode)
            {
                SetMotionMode(jogMode);
            }


            // if (status.combinedError != "NoError") {
            //     if (swreset.ElapsedMilliseconds > 10000) {
            //         swreset.Restart();
            //         Debug.Log("Rebel reset " + ip);
            //         SendCommand("Reset");
            //         Thread.Sleep(100);
            //         SendCommand("Enable");
            //     }
            //     
            //    
            // }
            //if (doreset) {
            //        Debug.Log("Rebel reset " + ip);
            //    if (status.combinedError != "NoError") {
            //        Debug.Log("Rebel reset actual" + ip);
            //        SendCommand("Reset");
            //        Thread.Sleep(100);
            //        SendCommand("Enable");
            //    }
            //}
            doreset = false;

            if (setDebutOutputs)
            {
                setDebutOutputs = false;
                for (int i = 0; i < debugOutputs.Length; i++)
                {
                    SetOutput(i, debugOutputs[i]);
                }
            }

            string message = string.Format("CRISTART {0:D4} ALIVEJOG " + string.Join(' ', jogValues) + " CRIEND", _counter++);
            SendRawMessage(message);


        }

        public void SetOutput(int index, bool value)
        {
            SendCommand($"DOUT {index} {(value ? "true" : "false")}");
        }

        private void SendCommand(string commandName)
        {
            string message = string.Format("CRISTART {0:D4} CMD {1} CRIEND", _counter++, commandName);
            SendRawMessage(message);
        }
        private void SendInfoCommand(string commandName)
        {
            string message = string.Format("CRISTART {0:D4} INFO {1} CRIEND", _counter++, commandName);
            SendRawMessage(message);
        }

        private void SendRawMessage(string message)
        {
            lock (socketLock)
            {
                //Debug.Log("Rebel Message: " + message);

                if (!IsConnected || _stream == null)
                    return;

                byte[] data = Encoding.ASCII.GetBytes(message + "\n");
                try
                {
                    _stream.Write(data, 0, data.Length);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    _running = false;
                    //IsConnected = false;
                }
            }
        }

        public object socketLock = new object();
    }




    public enum MotionMode { Joint, CartBase, CartTool, Platform, FSM }
    public enum ESTOP { Unknown = 0, EstopOnly = 1, MainRelayOnly = 2, OK = 3 }
    public enum KINSTATE
    {
        NoError = 0,
        JointLimitMin = 13,
        JointLimitMax = 14,
        SingularityCenter = 21,
        SingularityReach = 23,
        SingularityWrist = 24,
        BoxLimit = 30,
        MotionNotAllowed = 99
    }
    public enum OPMODE
    {
        NotEnabled = -1,
        Auto = 0,
        Manual = 1,
        Locked = 2
    }
    [Flags]
    public enum ErrorFlags
    {
        None = 0,
        OverTemp = 1 << 0,
        LowSupply = 1 << 1,
        NotEnabled = 1 << 2,
        CommsWatchdog = 1 << 3,
        PositionLag = 1 << 4,
        EncoderError = 1 << 5,
        OverCurrent = 1 << 6,
        DriverError = 1 << 7
    }
    [Serializable]
    public class Status
    {
        public MotionMode mode;
        public float[] posJointSetpoint = new float[16];
        public float[] posJointCurrent = new float[16];
        public float[] posCartRobot = new float[6];
        public float[] posCartPlatform = new float[3];
        public float overrideVal;
        public bool[] din = new bool[64];
        public bool[] dout = new bool[64];
        public ESTOP estop;
        public int supply;
        public int currentAll;
        public int[] currentJoints = new int[16];
        public string combinedError;
        public byte[] jointErrorCodes = new byte[16];
        public ErrorFlags[] jointErrors = new ErrorFlags[16];
        public KINSTATE kinState;
        public OPMODE opMode;
        public float cartSpeed;
        public string gsig;
        public string frameRobotName;
        public float[] frameRobot = new float[6];

        public void ParseStatusMessage(string message)
        {
            var tokens = message.Replace("CRISTART", "").Replace("CRIEND", "").Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < tokens.Length; i++)
            {
                switch (tokens[i])
                {
                    case "MODE":
                        mode = (MotionMode)Enum.Parse(typeof(MotionMode), tokens[++i], true);
                        break;

                    case "POSJOINTSETPOINT":
                        for (int j = 0; j < 16; j++)
                            posJointSetpoint[j] = float.Parse(tokens[++i], CultureInfo.InvariantCulture);
                        break;

                    case "POSJOINTCURRENT":
                        for (int j = 0; j < 16; j++)
                            posJointCurrent[j] = float.Parse(tokens[++i], CultureInfo.InvariantCulture);
                        break;

                    case "POSCARTROBOT":
                        for (int j = 0; j < 6; j++)
                            posCartRobot[j] = float.Parse(tokens[++i], CultureInfo.InvariantCulture);
                        break;

                    case "POSCARTPLATFORM":
                        for (int j = 0; j < 3; j++)
                            posCartPlatform[j] = float.Parse(tokens[++i], CultureInfo.InvariantCulture);
                        break;

                    case "OVERRIDE":
                        overrideVal = float.Parse(tokens[++i], CultureInfo.InvariantCulture);
                        break;

                    case "DIN":
                        HexStringToBoolArray(tokens[++i], din);
                        break;

                    case "DOUT":
                        HexStringToBoolArray(tokens[++i], dout);
                        break;

                    case "ESTOP":
                        estop = (ESTOP)int.Parse(tokens[++i]);
                        break;

                    case "SUPPLY":
                        supply = int.Parse(tokens[++i]);
                        break;

                    case "CURRENTALL":
                        currentAll = int.Parse(tokens[++i]);
                        break;

                    case "CURRENTJOINTS":
                        for (int j = 0; j < 16; j++)
                            currentJoints[j] = int.Parse(tokens[++i]);
                        break;

                    case "ERROR":
                        combinedError = tokens[++i];

                        for (int j = 0; j < 16; j++)
                        {
                            if (byte.TryParse(tokens[++i], out byte result))
                            {
                                jointErrorCodes[j] = result;
                            }
                            else
                            {
                                jointErrorCodes[j] = 0;
                            }
                            jointErrors[j] = ((ErrorFlags)jointErrorCodes[j]);
                        }
                        break;

                    case "KINSTATE":
                        kinState = (KINSTATE)int.Parse(tokens[++i]);
                        break;

                    case "OPMODE":
                        opMode = (OPMODE)int.Parse(tokens[++i]);
                        break;

                    case "CARTSPEED":
                        cartSpeed = float.Parse(tokens[++i], CultureInfo.InvariantCulture);
                        break;

                    case "GSIG":
                        gsig = tokens[++i];
                        break;

                    case "FRAMEROBOT":
                        frameRobotName = tokens[++i];
                        for (int j = 0; j < 6; j++)
                            frameRobot[j] = float.Parse(tokens[++i], CultureInfo.InvariantCulture);
                        break;
                }
            }
        }

        static void HexStringToBoolArray(string hex, bool[] bits)
        {

            int index = bits.Length - 1;
            foreach (char c in hex)
            {
                int value = Convert.ToInt32(c.ToString(), 16); // Convert hex char to int
                for (int j = 3; j >= 0; j--) // Extract each bit (MSB to LSB)
                {
                    bits[index] = ((value & (1 << j)) != 0);
                    index--;
                }
            }
            for (int i = index; i >= 0; i--)
            {
                bits[i] = false;
            }
        }
    }

    public enum ExecutionMessageType
    {
        Acknowledge,
        Pause,
        End,
        Error
    }

    public enum ExecutionEndReason
    {
        None,
        Plan,
        User,
        PLC,
        Error
    }

    [Serializable]
    public class ProgramExecutionInfo
    {
        public ExecutionMessageType messageType;
        public int commandNumber;
        public int programNumber;
        public string programName;
        public ExecutionEndReason endReason = ExecutionEndReason.None; // Only for EXECEND
        public string errorDescription; // Only for EXECERROR or EXECEND when reason is "Error"

        public void Parse(string message)
        {
            var tokens = message.Replace("CRISTART", "").Replace("CRIEND", "").Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length < 5) return;

            string typeToken = tokens[1];

            switch (typeToken)
            {
                case "EXECACK":
                    messageType = ExecutionMessageType.Acknowledge;
                    break;
                case "EXECPAUSE":
                    messageType = ExecutionMessageType.Pause;
                    break;
                case "EXECEND":
                    messageType = ExecutionMessageType.End;
                    break;
                case "EXECERROR":
                    messageType = ExecutionMessageType.Error;
                    break;
                default:
                    return;
            }

            commandNumber = int.Parse(tokens[2]);
            programNumber = int.Parse(tokens[3]);
            programName = tokens[4];

            if (messageType == ExecutionMessageType.End && tokens.Length > 5)
            {
                string reasonStr = tokens[5].ToUpperInvariant();
                if (Enum.TryParse(typeof(ExecutionEndReason), reasonStr, true, out var reasonResult))
                    endReason = (ExecutionEndReason)reasonResult;
                else
                    endReason = ExecutionEndReason.None;

                if (tokens.Length > 6)
                    errorDescription = string.Join(" ", tokens, 6, tokens.Length - 6);
            }

            if (messageType == ExecutionMessageType.Error && tokens.Length > 5)
            {
                errorDescription = string.Join(" ", tokens, 5, tokens.Length - 5);
            }
        }
    }


    public enum RunStateType
    {
        Main,
        Logic
    }

    public enum ProgramRunState
    {
        Stopped = 0,
        Paused = 1,
        Running = 2
    }

    public enum ReplayMode
    {
        Single = 0,
        Repeat = 1,
        Step = 2,
        Fast = 3
    }


    [Serializable]
    public class RunStateInfo
    {
        public RunStateType type;
        public string mainProgram;
        public string currentProgram;
        public int commandCount;
        public int currentCommand;
        public ProgramRunState runState;
        public ReplayMode replayMode;

        public void Parse(string message)
        {
            var tokens = message.Replace("CRISTART", "").Replace("CRIEND", "").Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length < 9 || tokens[1] != "RUNSTATE")
                return;

            // Determine type
            string typeStr = tokens[2].ToUpperInvariant();
            if (typeStr == "MAIN")
            {
                type = RunStateType.Main;

            }
            else if (typeStr == "LOGIC")
            {
                type = RunStateType.Logic;

            }
            else if (typeStr == "MISSION")
            {

            }
            else
            {
                throw new ArgumentException("Invalid RUNSTATE type: " + typeStr);

            }

            mainProgram = tokens[3];
            currentProgram = tokens[4];
            commandCount = int.Parse(tokens[5]);
            currentCommand = int.Parse(tokens[6]);
            runState = (ProgramRunState)int.Parse(tokens[7]);
            replayMode = (ReplayMode)int.Parse(tokens[8]);
        }
    }


    [Serializable]
    public class ProjectInfo
    {
        public string robotName;
        public string configAuthor;

        public void Parse(string message)
        {


            // Strip CRISTART/CRIEND and split by quotes to extract strings
            string[] quoteParts = message.Split('"');
            if (quoteParts.Length < 3)
                throw new FormatException("Malformed GetProjectInfo response.");

            robotName = quoteParts[1];
            configAuthor = quoteParts[2];
        }

    }
    [Serializable]
    public class VersionInfo
    {
        public string softwareName;
        public int protocolVersion;

        public void Parse(string message)
        {
            if (string.IsNullOrWhiteSpace(message) || !message.Contains("INFO Version"))
                throw new ArgumentException("Invalid VersionInfo message.");

            // Example format: CRISTART 1234 INFO Version CPRog 16 CRIEND
            var tokens = message.Replace("CRISTART", "")
                                .Replace("CRIEND", "")
                                .Trim()
                                .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            if (tokens.Length < 5)
                throw new FormatException("Malformed VersionInfo response.");

            softwareName = tokens[3];
            if (!int.TryParse(tokens[4], out protocolVersion))
                throw new FormatException("Invalid protocol version number.");
        }
    }


    [Serializable]
    public class ProgramList
    {
        public List<string> ProgramNames = new List<string>();

        public void Parse(string message)
        {
            ProgramNames.Clear();
            var tokens = message.Replace("CRISTART", "").Replace("CRIEND", "").Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length >= 3 && tokens[1] == "INFO" && tokens[2] == "FileList" && tokens[3] == "Programs")
            {
                for (int i = 4; i < tokens.Length; i++)
                {
                    ProgramNames.Add(tokens[i].Trim('"').Replace("Programs/", ""));
                }
            }
        }
    }

}