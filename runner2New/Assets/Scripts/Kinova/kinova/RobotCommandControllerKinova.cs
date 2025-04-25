#define SPACENAVIGATORDRIVER
using System;
using System.Collections;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;



namespace TruRobotCommand {
    public class RobotCommandControllerKinova : RobotCommandController
    {
        public float[] CurrentTcp = new float[6];
        public float[] CurrentJoints  = new float[7];
        public float[] CurrentTcpForce = new float[3];
        public float[] CurrentTcpTorque  = new float[3];
        public float[] ZeroedTcpForce {
            get {
                _zeroedForce[0] = CurrentTcpForce[0] - _zeroForce[0];
                _zeroedForce[1] = CurrentTcpForce[1] - _zeroForce[1];
                _zeroedForce[2] = CurrentTcpForce[2] - _zeroForce[2];
                return _zeroedForce;
            }
        }
        public float[] ZeroedTcpTorque {
            get {
                _zeroedTorque[0] = CurrentTcpTorque[0] - _zeroTorque[0];
                _zeroedTorque[1] = CurrentTcpTorque[1] - _zeroTorque[1];
                _zeroedTorque[2] = CurrentTcpTorque[2] - _zeroTorque[2];
                return _zeroedTorque;
            }
        }

        //public ConfigGUI configGUI;
        public StartPythonProcess serverProcess;

        public bool useDefaultAccount = false;
        public bool testMode = false;

        public bool use6D;

        private RealKinova driver = null;

        private readonly string endMessage = "TRUDONE";

        public int kortexPort = 23765;

        private Thread robotThread = null;
        private bool continueWriting = false;

        //private bool robotConnected = false;
        private readonly short robotWait = 1;

        private RobotCommand currentMoveCommand;
        private RobotCommand currentOtherCommand;

        private int movementRepeat = 0;
        private readonly int maxRepeat = 1;
        private bool moving = false;

        private Vector3 posChange = new();
        private Vector3 rotChange = new();
        private readonly float[] posrotChange = new float[6];

        private float gripperState;



        public Vector3 MarkerPose = new();
        public Vector3 MarkerRote = new();


        public bool useMouseSrollGripper = false;

        public string Localip = "192.168.1.10";
        public string Robotip = "192.168.1.240";

        private bool safetyOption = false;
        private bool warningMaxForce = false;

        private float[] _zeroForce = new float[3];
        private float[] _zeroedForce = new float[3];
        private float[] _zeroTorque = new float[3];
        private float[] _zeroedTorque = new float[3];

        private void Awake()
        {
            if (TruRobotConfig.RobotCommandController == null)
            {
                TruRobotConfig.RobotCommandController = this;
            }
            else
            {
                Debug.LogError("More than one RobotCommandController");
            }
            Init();

            currentMoveCommand = RobotCommand.Emtpy();
            currentOtherCommand = RobotCommand.Emtpy();

            TruRobotConfig.LocalIP = Localip;
            TruRobotConfig.RobotIP = Robotip;


        }

        private void Start()
        {
            StartCoroutine(StartRobotControl());
            SetReferenceFrame("tool");
        }

        private bool MoveRobotBy6D = false;
        public static bool toggleRunnerControll;

        public bool lockRotation;
        public bool lockTranslation;
        public float speedMultiplier = 1;
        public bool _lockRotation { get { return lockRotation; } set {  lockRotation = value; } }
        public bool _lockTranslation { get { return lockTranslation; } set { lockTranslation = value; } }
        private void Update()
        {
            if(Input.GetKeyDown(KeyCode.Escape)) {
                toggleRunnerControll = !toggleRunnerControll;
            }
            if (use6D && !toggleRunnerControll)
            {
                

            }

            if (useMouseSrollGripper)
            {
                float wheelInput = Input.mouseScrollDelta[1];
                if (wheelInput != 0.0f)
                {
                    gripperState += wheelInput * 5;
                    if (gripperState > 100.0f)
                    {
                        gripperState = 100.0f;
                    }
                    else if (gripperState < 0.0f)
                    {
                        gripperState = 0.0f;
                    }

                    MoveGripper(gripperState);
                }
            }
        }

        public bool GetMoveRobotBy6D()
        {
            return MoveRobotBy6D;
        }

        private void OnApplicationQuit()
        {
            StopRobotCommandReadThread();
        }

        public void SetDriver(RealKinova truDriver)
        {
            if (driver == null)
            {
                driver = truDriver;
            }
            else
            {
                Debug.LogError("Driver already set in controller!");
            }
        }

        public void Set6D(bool sixDee)
        {
#if SPACENAVIGATORDRIVER
            use6D = sixDee;

            // Make sure that only one type of navigation runs at the same time
            if (use6D)
            {
                //ToggleGUIController.main.SetAVA6DToggle(false);
            }
#endif
        }

        public void SetSafetyOption(bool inOn)
        {
            safetyOption = inOn;
            if (!inOn)
            {
                Init();
                warningMaxForce = false;
            }
        }

        public void SetNullSpace(bool nullSpace)
        {
            SetAdmittance(AdmittanceType.Null, nullSpace);
        }

        private IEnumerator StartRobotControl()
        {
            yield return new WaitForSeconds(2);

            // Check port availabilty
            int safety = 0;
            int safetyMax = 50;
            //while (IPManager.PortInUse(kortexPort) && safety < safetyMax)
            //{
            //    Debug.Log(string.Format("Port {0} already in use. Trying a different port.", kortexPort));
            //    kortexPort++;
            //
            //    safety++;
            //}
            //if (IPManager.PortInUse(kortexPort))
            //{
            //    Debug.LogError("No free port found to connect to robot server script.");
            //    yield break;
            //}

            //kortexPort = 23765;
            Debug.Log("Port for connection to KortexControl script: " + kortexPort);

            serverProcess.additionalArguments.Add(string.Format("--ip {0}", TruRobotConfig.RobotIP));
            if (useDefaultAccount)
            {
                serverProcess.additionalArguments.Add(string.Format("--username {0}", "admin"));
                serverProcess.additionalArguments.Add(string.Format("--password {0}", "admin"));
            }
            else
            {
                serverProcess.additionalArguments.Add(string.Format("--username {0}", "TruPhysics"));
                serverProcess.additionalArguments.Add(string.Format("--password {0}", "IDQajsz3Vo387Gfabgcrxe7PvIKkUF"));
            }
            //serverProcess.additionalArguments.Add(string.Format("--local_ip {0}", TruRobotConfig.LocalIP));
            serverProcess.additionalArguments.Add(string.Format("--local_ip 0.0.0.0", TruRobotConfig.LocalIP));
            serverProcess.additionalArguments.Add(string.Format("--local_port {0}", kortexPort));

            bool running = false;
            serverProcess.StartProcess(() => { running = true; });
            yield return new WaitUntil(() => { return running; });

            StartRobotCommandWriteThread();

            //OpenGripper();
        }

        public void SendTcpCommand(float[] tcpChange)
        {
            //Debug.Log(string.Format("SendTcpCommand: {0} {1} {2} {3} {4} {5}", tcpChange[0], tcpChange[1], tcpChange[2], tcpChange[3], tcpChange[4], tcpChange[5]));
            currentMoveCommand = new RobotCommand(CommandType.tcpMove, new float[] { tcpChange[0], tcpChange[1], tcpChange[2], tcpChange[3], tcpChange[4], tcpChange[5], 0.0f });
            movementRepeat = 0;
            moving = true;

            //Debug.Log("Set tcp command: " + (int)currentMoveCommand.commandType);
        }
        public void SendJointCommand(float[] JointSpeed)
        {
            Debug.Log("Joint Move Kinova");
            //Debug.Log(string.Format("SendJointCommand: {0} {1} {2} {3} {4} {5} {6}", JointSpeed[0], JointSpeed[1], JointSpeed[2], JointSpeed[3], JointSpeed[4], JointSpeed[5], JointSpeed[6]));
            currentMoveCommand = new RobotCommand(CommandType.jointMove, new float[] { JointSpeed[0], JointSpeed[1], JointSpeed[2], JointSpeed[3], JointSpeed[4], JointSpeed[5], JointSpeed[6] });
            movementRepeat = 0;
            moving = true;

            //Debug.Log("Set tcp command: " + (int)currentMoveCommand.commandType);
        }
        public void SendMarkerCommand()
        {
            currentOtherCommand = new RobotCommand(CommandType.markerdetection, new float[] { 0, 0, 0, 0, 0, 0, 0 });

            //Debug.Log("Set tcp command: " + (int)currentMoveCommand.commandType);
        }

        public void SendHomeCommand(float waitTime)
        {
            if (moving)
            {
                StopRobotMovement();
            }

            currentOtherCommand = new RobotCommand(CommandType.home, new float[] { waitTime, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f });

            StartCoroutine(StopAfterSeconds(waitTime));
            Debug.Log("Set Home Command with wait time: " + waitTime);
        }

        private IEnumerator StopAfterSeconds(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            StopRobotMovement();
        }

        public void StopRobotMovement(bool force = true)
        {
            moving = false;
            if (force)
            {
                currentOtherCommand = new RobotCommand(CommandType.stop, new float[] { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f });
                currentMoveCommand = RobotCommand.Emtpy();
            }
            else
            {
                currentMoveCommand = new RobotCommand(CommandType.tcpMove, new float[] { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f });
                currentMoveCommand = RobotCommand.Emtpy();
            }
            // Debug.Log(string.Format("Set Stop Command (force: {0})",force));
        }

        public void OpenGripper()
        {
            //moving = false;
            //gripperState = 0.0f;
            ////currentOtherCommand = new RobotCommand(CommandType.gripper, new float[] { gripperState, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f });
            //MoveGripper(gripperState);
            ////Debug.Log("Set Open Gripper Command");

            MoveGripperSpeed(true);
            //StartCoroutine(SetZeroSpeed());
        }

        private IEnumerator SetZeroSpeed()
        {
            yield return new WaitForSeconds(8);
            currentOtherCommand = new RobotCommand(CommandType.speedgripper, new float[] { 10.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f });
        }

        public void OpenGripperSpeed()
        {
            moving = false;
            gripperState = 0.0f;
            //currentOtherCommand = new RobotCommand(CommandType.gripper, new float[] { gripperState, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f });
            MoveGripper(gripperState);
            //Debug.Log("Set Open Gripper Command");


        }

        public void CloseGripper()
        {
            //moving = false;
            //gripperState = 100.0f;
            ////currentOtherCommand = new RobotCommand(CommandType.gripper, new float[] { 50.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f });
            ////currentOtherCommand = new RobotCommand(CommandType.gripper, new float[] { gripperState, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f });
            //MoveGripper(gripperState);
            ////Debug.Log("Set Close Gripper Command");

            MoveGripperSpeed(false);
            //StartCoroutine(SetZeroSpeed());
        }

        public void SetGripper(int openingPercentage)
        {
            moving = false;
            gripperState = 100 - openingPercentage;
            //currentOtherCommand = new RobotCommand(CommandType.gripper, new float[] { 50.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f });
            //currentOtherCommand = new RobotCommand(CommandType.gripper, new float[] { gripperState, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f });
            MoveGripper(gripperState);
            //Debug.Log("Set Close Gripper Command");
        }

        private void MoveGripper(float gripperGoal)
        {
            currentOtherCommand = new RobotCommand(CommandType.gripper, new float[] { gripperGoal, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f });
            //Debug.Log("Set Gripper to " + gripperGoal);
        }

        private void MoveGripperSpeed(bool opening)
        {
            currentOtherCommand = new RobotCommand(CommandType.speedgripper, new float[] { opening ? 10.0f : -10.0f, 0.05f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f });
            //Debug.Log("Set Gripper to " + gripperGoal);
        }

        public void TCPLookDown()
        {
            float[] newTcp = new float[6] { CurrentTcp[0], CurrentTcp[1], CurrentTcp[2], -90, 180, 90 };

            SetTCP(newTcp);
        }

        public void TCPLookForward()
        {
            float[] newTcp = new float[6] { CurrentTcp[0], CurrentTcp[1], CurrentTcp[2], 180, 180, 90 };

            SetTCP(newTcp);
        }

        public void LevelGripper()
        {
            moving = false;
            currentOtherCommand = new RobotCommand(CommandType.level, new float[] { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f });
            //Debug.Log("Set Level Gripper Command");
        }
       
        public void LevelGripper_Forward() { LevelGripper(new Vector3(90,0,90));  }
        public void LevelGripper_Backward() { LevelGripper(new Vector3(-90, 180, 90));  }
        public void LevelGripper_Up() { LevelGripper(new Vector3(0,0,90));  }
        public void LevelGripper_Down() { LevelGripper(new Vector3(180,0,90));  }
        public void LevelGripper_Right() { LevelGripper(new Vector3(90,0,0));  }
        public void LevelGripper_Left() { LevelGripper(new Vector3(90,0,180)); }

        public void LevelGripper(Vector3 angles) {
            moving = false;
            currentOtherCommand = new RobotCommand(CommandType.level, new float[] { 0.0f, 0.0f, 0.0f, angles.x, angles.y, angles.z, 0.0f});
            //Debug.Log("Set Level Gripper Command");
        }


        public void SetReferenceFrame(string frameName)
        {
            moving = false;
            if (frameName == "tool")
            {
                currentOtherCommand = new RobotCommand(CommandType.frame, new float[] { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f });
            }
            else if (frameName == "base")
            {
                currentOtherCommand = new RobotCommand(CommandType.frame, new float[] { 10.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f });
            }
            else if (frameName == "mixed")
            {
                currentOtherCommand = new RobotCommand(CommandType.frame, new float[] { 20.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f });
            }

            //Debug.Log(string.Format("Set Reference Frame Command. New frame: {0}", frameName));
        }

        public void SetAdmittance(AdmittanceType type, bool state)
        {
            moving = false;

            float message;
            if (state)
            {
                message = 10.0f;
            }
            else
            {
                message = -10.0f;
            }

            switch (type)
            {
                // Admittance message:
                //  0.0 = Null
                // 10.0 = Joint
                // 20.0 = Cartesian
                // (Joint and Cartesian not further implemented yet)
                case AdmittanceType.Null:
                    currentOtherCommand = new RobotCommand(CommandType.admittance, new float[] { 0.0f, message, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f });
                    break;
                case AdmittanceType.Joint:
                    Debug.Log("AdmittanceType Joint not implemented yet");
                    break;
                case AdmittanceType.Cartesian:
                    Debug.Log("AdmittanceType Cartesian not implemented yet");
                    break;
            }

            Debug.Log(string.Format("Set Admittance Command. {0} = {1}", type.ToString(), state));
        }

        public void SetTCP(float[] tcpState)
        {
            // CheckCollision i dont know it is working or not (By Saeid)
            //if (RobotCollisionManager.main)
            //{
            //    if (RobotCollisionManager.main.CheckCollision())
            //        return;
            //}
            // Check max force
            //if (warningMaxForce)
            //    return;


            moving = false;
            currentOtherCommand = new RobotCommand(CommandType.coords, new float[] { tcpState[0], tcpState[1], tcpState[2], tcpState[3], tcpState[4], tcpState[5], 0.0f });
            Debug.Log(string.Format("Set TCP Command. New TCP: {0} {1} {2} {3} {4} {5}", tcpState[0], tcpState[1], tcpState[2], tcpState[3], tcpState[4], tcpState[5]));
        }

        public void SetJoints(float[] jointState)
        {
            // CheckCollision i dont know it is working or not (By Saeid)
            //if (RobotCollisionManager.main)
            //{
            //    if (RobotCollisionManager.main.CheckCollision())
            //        return;
            //}
            // Check max force
            //if (warningMaxForce)
            //    return;

            moving = false;
            currentOtherCommand = new RobotCommand(CommandType.joints, new float[] { jointState[0], jointState[1], jointState[2], jointState[3], jointState[4], jointState[5], jointState[6] });
            Debug.Log(string.Format("Set Joints Command. New Joints: {0} {1} {2} {3} {4} {5} {6}", jointState[0], jointState[1], jointState[2], jointState[3], jointState[4], jointState[5], jointState[6]));
        }



        public void ZeroForce() {
            _zeroForce[0] = CurrentTcpForce[0];
            _zeroForce[1] = CurrentTcpForce[1];
            _zeroForce[2] = CurrentTcpForce[2];
        }
        public void UnzeroForce() {
            _zeroForce[0] = 0;
            _zeroForce[1] = 0;
            _zeroForce[2] = 0;
        }
        public void ZeroTorque() {
            _zeroTorque[0] = CurrentTcpTorque[0];
            _zeroTorque[1] = CurrentTcpTorque[1];
            _zeroTorque[2] = CurrentTcpTorque[2];
        }
        public void UnzeroTorque() {
            _zeroTorque[0] = 0;
            _zeroTorque[1] = 0;
            _zeroTorque[2] = 0;
        }


        private void CheckSafty()
        {
            // it checks tcp force 
            Vector3 forceVector = new(CurrentTcpForce[0], CurrentTcpForce[1], CurrentTcpForce[2]);
            if (forceVector.magnitude > maxSafetyForce)
            {
                if (!warningMaxForce)
                {
                    StopRobotMovement();
                    TruRobotConfig.LinearFactor = 0.1f * linearFactor;
                    TruRobotConfig.RotateFactor = 0.1f * rotateFactor;
                    TruRobotConfig.LinearFactor6D = 0.1f * linearFactor6D;
                    TruRobotConfig.RotateFactor6D = 0.1f * rotateFactor6D;
                    warningMaxForce = true;
                }
            }
            else
            {
                Init();
                warningMaxForce = false;
            }

        }

        private void StartRobotCommandWriteThread()
        {
            Debug.Log("Starting thread for robot command connection");
            // currentOtherCommand = RobotCommand.Emtpy();
            currentMoveCommand = RobotCommand.Emtpy();
            continueWriting = true;

            robotThread = new Thread(new ThreadStart(RobotCommandClientThread));
            robotThread.Name = "RobotStateClientThread";
            robotThread.Start();
        }

        private void StopRobotCommandReadThread()
        {
            Debug.Log("Stopping thread for robot command connection");
            continueWriting = false;
            //SocketSensorClientThread.Abort();
        }

        private void RobotCommandClientThread()
        {
            IPEndPoint endPoint = new(IPAddress.Parse(TruRobotConfig.LocalIP), kortexPort);
            Debug.Log($"Robot Command Client Thread started, connecting to {endPoint}");

            //TcpClient client = new TcpClient(TruRobotConfig.RobotIP, kortexPort);
            TcpClient client = new();
            client.Connect(endPoint);

            byte[] response = new byte[1024];
            SetReferenceFrame("tool");
            while (continueWriting)
            {
                try
                {
                    Thread.Sleep(robotWait);

                    // Non-move commands take precedence
                    if (currentOtherCommand != RobotCommand.Emtpy())
                    {
                        if (!testMode)
                        {
                            Debug.Log("Sending: " + currentOtherCommand.ToString());
                            client.Client.Send(currentOtherCommand.ToBytes());
                        }
                        else
                        {
                            Debug.Log("(Test Mode) Sending: " + currentOtherCommand.ToString());
                        }
                        currentOtherCommand = RobotCommand.Emtpy();
                    }
                    else
                    {
                        if (!testMode)
                        {
                            //if (currentMoveCommand != RobotCommand.Emtpy())
                            //{
                            //    Debug.Log("(Test Mode) Moving: " + currentMoveCommand.ToString());
                            //}
                            // Debug.Log(currentMoveCommand.ToString());

                            client.Client.Send(currentMoveCommand.ToBytes());
                        }
                        else
                        {
                            if (currentMoveCommand != RobotCommand.Emtpy())
                            {
                                Debug.Log("(Test Mode) Moving: " + currentMoveCommand.ToString());
                            }
                        }

                        if (moving)
                        {
                            if (movementRepeat >= maxRepeat)
                            {
                                StopRobotMovement(false);
                            }
                            else
                            {
                                movementRepeat++;
                            }
                        }
                    }

                    if (!testMode)
                    {
                        client.Client.Receive(response);
                        RobotResponseMessage rrm = new(response);

                        if (rrm.messageType == 0)
                        {
                            CurrentJoints = rrm.actuators;
                            CurrentTcp = rrm.tcp;
                            CurrentTcpForce = rrm.force;
                            CurrentTcpTorque = rrm.torque;

                            // Check Max Force for safty
                            if (safetyOption)
                                CheckSafty();

                            //Debug.Log(string.Format("Joints: {0}, {1}, {2}, {3}, {4}, {5}, {6}; TCP: {7}, {8}, {9}, {10}, {11}, {12}",
                            //    CurrentJoints[0].ToString(System.Globalization.CultureInfo.InvariantCulture), 
                            //    CurrentJoints[1].ToString(System.Globalization.CultureInfo.InvariantCulture), 
                            //    CurrentJoints[2].ToString(System.Globalization.CultureInfo.InvariantCulture), 
                            //    CurrentJoints[3].ToString(System.Globalization.CultureInfo.InvariantCulture), 
                            //    CurrentJoints[4].ToString(System.Globalization.CultureInfo.InvariantCulture), 
                            //    CurrentJoints[5].ToString(System.Globalization.CultureInfo.InvariantCulture), 
                            //    CurrentJoints[6].ToString(System.Globalization.CultureInfo.InvariantCulture),
                            //    CurrentTcp[0].ToString(System.Globalization.CultureInfo.InvariantCulture), 
                            //    CurrentTcp[1].ToString(System.Globalization.CultureInfo.InvariantCulture), 
                            //    CurrentTcp[2].ToString(System.Globalization.CultureInfo.InvariantCulture), 
                            //    CurrentTcp[3].ToString(System.Globalization.CultureInfo.InvariantCulture), 
                            //    CurrentTcp[4].ToString(System.Globalization.CultureInfo.InvariantCulture), 
                            //    CurrentTcp[5].ToString(System.Globalization.CultureInfo.InvariantCulture)
                            //    ));
                        }
                        else
                        {
                            MarkerPose = rrm.tranlationVector;
                            MarkerRote = rrm.rotationVector;
                        }
                    }

                    //robotConnected = true;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Problem talking to Python server: {ex}");
                    Thread.Sleep(TimeSpan.FromSeconds(1.0));
                }
            }

            if (!testMode)
            {
                client.Client.Send(System.Text.Encoding.Default.GetBytes(endMessage));
                client.Client.Receive(response);
                client.Close();
            }

            //robotConnected = false;

            Debug.Log("Robot Command Client Thread stopped");
        }
    }

    class RobotResponseMessage
    {
        private static readonly byte[] fourBytes = new byte[4];

        public float[] actuators = new float[] { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f };
        public float[] tcp = new float[] { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f };

        public float[] force = new float[] { 0.0f, 0.0f, 0.0f };
        public float[] torque = new float[] { 0.0f, 0.0f, 0.0f };


        public int messageType = 0;
        public Vector3 tranlationVector = Vector3.zero;
        public Vector3 rotationVector = Vector3.zero;

        public override string ToString()
        {
            return string.Format("Joints: {0}, {1}, {2}, {3}, {4}, {5}, {6}; TCP: {7}, {8}, {9}, {10}, {11}, {12}" +
                "Force: {13}, {14}, {15}; Torque: {16}, {17}, {18}",
            actuators[0], actuators[1], actuators[2], actuators[3], actuators[4], actuators[5], actuators[6],
            tcp[0], tcp[1], tcp[2], tcp[3], tcp[4], tcp[5], force[0], force[1], force[2], torque[0], torque[1], torque[2]);
        }

        private float ReadFloat(byte[] msg, ref int idx) {
            Array.Reverse(msg, idx, sizeof(float));
            float res = BitConverter.ToSingle(msg, idx);
            idx += sizeof(float);
            return res;
        }

        public RobotResponseMessage(byte[] rrMsg)
        {
            int ind = 0;

            Array.Reverse(rrMsg, ind, sizeof(int));
            messageType = BitConverter.ToInt32(rrMsg, 0);
            ind += sizeof(int);

            if (messageType == 0) {
                actuators[0] = ReadFloat(rrMsg, ref ind);
                actuators[1] = ReadFloat(rrMsg, ref ind);
                actuators[2] = ReadFloat(rrMsg, ref ind);
                actuators[3] = ReadFloat(rrMsg, ref ind);
                actuators[4] = ReadFloat(rrMsg, ref ind);
                actuators[5] = ReadFloat(rrMsg, ref ind);
                actuators[6] = ReadFloat(rrMsg, ref ind);

                tcp[0] = ReadFloat(rrMsg, ref ind);
                tcp[1] = ReadFloat(rrMsg, ref ind);
                tcp[2] = ReadFloat(rrMsg, ref ind);
                tcp[3] = ReadFloat(rrMsg, ref ind);
                tcp[4] = ReadFloat(rrMsg, ref ind);
                tcp[5] = ReadFloat(rrMsg, ref ind);

                // force 
                force[0] = ReadFloat(rrMsg, ref ind);
                force[1] = ReadFloat(rrMsg, ref ind);
                force[2] = ReadFloat(rrMsg, ref ind);

                // torque
                torque[0] = ReadFloat(rrMsg, ref ind);
                torque[1] = ReadFloat(rrMsg, ref ind);
                torque[2] = ReadFloat(rrMsg, ref ind);
            } else {
                tranlationVector.x = ReadFloat(rrMsg, ref ind);
                tranlationVector.y = ReadFloat(rrMsg, ref ind);
                tranlationVector.z = ReadFloat(rrMsg, ref ind);
                rotationVector.x = ReadFloat(rrMsg, ref ind);
                rotationVector.y = ReadFloat(rrMsg, ref ind);
                rotationVector.z = ReadFloat(rrMsg, ref ind);
            }
        }
    }

    public enum CommandType
    {
        stop = -1,
        empty = 0,
        tcpMove = 1,
        jointMove = 2,
        home = 10,
        gripper = 20,
        speedgripper = 21,
        level = 30,
        frame = 40,
        coords = 50,
        joints = 60,
        admittance = 70,
        markerdetection = 110
    }

    public enum AdmittanceType
    {
        Null, Joint, Cartesian
    }

    public class RobotCommand
    {
        public readonly CommandType commandType;
        public readonly float[] commandData;

        public static RobotCommand Emtpy()
        {
            return new RobotCommand(CommandType.empty, new float[] { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f });
        }

        public RobotCommand(CommandType type)
        {
            commandType = type;
            commandData = new float[] { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f };
        }

        public RobotCommand(CommandType cType, float[] cData)
        {
            commandType = cType;
            commandData = cData;
        }

        public override string ToString()
        {
            return string.Format("Command Type: {0} ({1}) Command Data: {2} {3} {4} {5} {6} {7} {8}", commandType.ToString(), (int)commandType,
            commandData[0], commandData[1], commandData[2], commandData[3], commandData[4], commandData[5], commandData[6]);
        }

        public byte[] ToBytes()
        {
            byte[] dataBytes = BitConverter.GetBytes((int)commandType);
            byte[] xBytes = BitConverter.GetBytes(commandData[0]);
            byte[] yBytes = BitConverter.GetBytes(commandData[1]);
            byte[] zBytes = BitConverter.GetBytes(commandData[2]);
            byte[] xRBytes = BitConverter.GetBytes(commandData[3]);
            byte[] yRBytes = BitConverter.GetBytes(commandData[4]);
            byte[] zRBytes = BitConverter.GetBytes(commandData[5]);
            byte[] addBytes = BitConverter.GetBytes(commandData[6]);

            byte[] result = new byte[dataBytes.Length +
                                        xBytes.Length +
                                        yBytes.Length +
                                        zBytes.Length +
                                        xRBytes.Length +
                                        yRBytes.Length +
                                        zRBytes.Length +
                                        addBytes.Length];

            int copyIndex = 0;
            CopyToResult(result, dataBytes, ref copyIndex);
            CopyToResult(result, xBytes, ref copyIndex);
            CopyToResult(result, yBytes, ref copyIndex);
            CopyToResult(result, zBytes, ref copyIndex);
            CopyToResult(result, xRBytes, ref copyIndex);
            CopyToResult(result, yRBytes, ref copyIndex);
            CopyToResult(result, zRBytes, ref copyIndex);
            CopyToResult(result, addBytes, ref copyIndex);

            return result;
        }

        private void CopyToResult(byte[] resultA, byte[] copyA, ref int resultIndex)
        {
            Array.Copy(copyA, 0, resultA, resultIndex, copyA.Length);
            resultIndex += copyA.Length;
        }

        public static bool operator ==(RobotCommand cmd1, RobotCommand cmd2)
        {
            if (cmd1.commandType == cmd2.commandType)
            {
                if (cmd1.commandType == CommandType.empty)
                {
                    return true;
                }

                if (cmd1.commandData.Length == cmd2.commandData.Length)
                {
                    for (int i = 0; i < cmd1.commandData.Length; i++)
                    {
                        if (!Mathf.Approximately(cmd1.commandData[i], cmd2.commandData[i]))
                        {
                            return false;
                        }
                    }

                    return true;
                }
            }

            return false;
        }

        public static bool operator !=(RobotCommand cmd1, RobotCommand cmd2)
        {
            return !(cmd1 == cmd2);
        }

        public override bool Equals(object obj)
        {
            if (obj is RobotCommand)
            {
                return this == (obj as RobotCommand);
            }

            return false;
        }

        public override int GetHashCode()
        {
            return base.GetHashCode(); // TODO: Maybe implement GetHashCode?
        }
    }
}
