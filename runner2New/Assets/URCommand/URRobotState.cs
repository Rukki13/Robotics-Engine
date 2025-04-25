using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using System.Net.Sockets;

namespace TruRobotCommandUR {
    public class URRobotState : RobotState
    {
        public static URRobotState main = null;

        //public ConfigGUI configGUI;
        private bool printOutput = false;

        public static bool tcpInfoReady = false;
        public static bool jointInfoReady = false;

        public override float[] Tcp
        {
            get
            {
                return tcp;
            }
            protected set
            {
                // copy the values because arrays are reference types
                tcp[0] = value[0];
                tcp[1] = value[1];
                tcp[2] = value[2];
                tcp[3] = value[3];
                tcp[4] = value[4];
                tcp[5] = value[5];
                Debug.Log(string.Format("tcp: {0} {1} {2} {3} {4} {5}", tcp[0], tcp[1], tcp[2], tcp[3], tcp[4], tcp[5]));
            }
        }

        public double[] Tcp_d = new double[6];

        public override float[] JointsRad
        {
            get
            {
                return jr;
            }
            protected set
            {
                // copy the values because arrays are reference types
                jr[0] = value[0];
                jr[1] = value[1];
                jr[2] = value[2];
                jr[3] = value[3];
                jr[4] = value[4];
                jr[5] = value[5];
                Debug.Log(string.Format("joints: {0} {1} {2} {3} {4} {5}", jr[0], jr[1], jr[2], jr[3], jr[4], jr[5]));
            }
        }

        public override float[] JointsDeg
        {
            get
            {
                jrDeg[0] = jr[0] * Mathf.Rad2Deg;
                jrDeg[1] = jr[1] * Mathf.Rad2Deg;
                jrDeg[2] = jr[2] * Mathf.Rad2Deg;
                jrDeg[3] = jr[3] * Mathf.Rad2Deg;
                jrDeg[4] = jr[4] * Mathf.Rad2Deg;
                jrDeg[5] = jr[5] * Mathf.Rad2Deg;

                return jrDeg;
            }
            protected set // probably not needed, just in case
            {
                // copy the values because arrays are reference types
                jr[0] = value[0] * Mathf.Deg2Rad;
                jr[1] = value[1] * Mathf.Deg2Rad;
                jr[2] = value[2] * Mathf.Deg2Rad;
                jr[3] = value[3] * Mathf.Deg2Rad;
                jr[4] = value[4] * Mathf.Deg2Rad;
                jr[5] = value[5] * Mathf.Deg2Rad;
                Joints_d = jr;
                //Debug.Log(string.Format("joints: {0} {1} {2} {3} {4} {5}", jr[0], jr[1], jr[2], jr[3], jr[4], jr[5]));
            }
        }
        public float[] Joints_d = new float[6];

        private readonly float[] jr = new float[6];
        private readonly float[] jrDeg = new float[6];
        private readonly float[] tcp = new float[6];

        public static URState CurrentState { get; private set; } = new URState();

        private readonly int interfacePort = 30012;
        private string ipRobot = "192.168.12.250";

        private byte[] twoBytes = new byte[2];
        private byte[] fourBytes = new byte[4];
        private byte[] eightBytes = new byte[8];

        public bool robotConnected { private set; get; } = false;

        private readonly short robotWait = 1;

        public class URState
        {
            public robot_mode_data robotMode { get; private set; } = new robot_mode_data();
            public joint_data joints { get; private set; } = new joint_data();
            public cartesian_info cartesian { get; private set; } = new cartesian_info();
            public tool_data tool { get; private set; } = new tool_data();
            public masterboard_data masterboard { get; private set; } = new masterboard_data();
            public force_mode_data forceMode { get; private set; } = new force_mode_data();

            public override string ToString()
            {
                return string.Format("robot mode data: {0}\n" +
                    "joint data: {1}\n" +
                    "cartesian info: {2}\n" +
                    "tool data: {3}\n" +
                    "masterboard data: {4}\n" +
                    "force mode data: {5}\n",
                    robotMode, joints, cartesian,
                    tool, masterboard, forceMode);
            }

            public class robot_mode_data
            {
                public ulong timestamp = 0;
                public bool physicalRobotConnected = false;
                public bool realRobotEnabled = false;
                public bool robotPowerOn = false;
                public bool emergencyStopped = false;
                public bool protectiveStopped = false;
                public bool programRunning = false;
                public bool programPaused = false;
                public sbyte robotMode = -1;
                public byte controlMode = 0;
                public double targetSpeedFraction = 0.0;
                public double speedScaling = 0.0;
                public double targetSpeedFractionLimit = 0.0;

                public override string ToString()
                {
                    return string.Format("ToString() not implemented for " + GetType().Name);
                }
            }

            public class joint_data
            {
                public double base_q_actual = 0.0;
                public double base_q_target = 0.0;
                public double base_qd_actual = 0.0;
                public float base_I_actual = 0.0f;
                public float base_V_actual = 0.0f;
                public float base_T_motor = 0.0f;
                public float base_T_micro = 0.0f;
                public byte base_Joint_Mode = 235;

                public double shoulder_q_actual = 0.0;
                public double shoulder_q_target = 0.0;
                public double shoulder_qd_actual = 0.0;
                public float shoulder_I_actual = 0.0f;
                public float shoulder_V_actual = 0.0f;
                public float shoulder_T_motor = 0.0f;
                public float shoulder_T_micro = 0.0f;
                public byte shoulder_Joint_Mode = 235;

                public double elbow_q_actual = 0.0;
                public double elbow_q_target = 0.0;
                public double elbow_qd_actual = 0.0;
                public float elbow_I_actual = 0.0f;
                public float elbow_V_actual = 0.0f;
                public float elbow_T_motor = 0.0f;
                public float elbow_T_micro = 0.0f;
                public byte elbow_Joint_Mode = 235;

                public double wrist1_q_actual = 0.0;
                public double wrist1_q_target = 0.0;
                public double wrist1_qd_actual = 0.0;
                public float wrist1_I_actual = 0.0f;
                public float wrist1_V_actual = 0.0f;
                public float wrist1_T_motor = 0.0f;
                public float wrist1_T_micro = 0.0f;
                public byte wrist1_Joint_Mode = 235;

                public double wrist2_q_actual = 0.0;
                public double wrist2_q_target = 0.0;
                public double wrist2_qd_actual = 0.0;
                public float wrist2_I_actual = 0.0f;
                public float wrist2_V_actual = 0.0f;
                public float wrist2_T_motor = 0.0f;
                public float wrist2_T_micro = 0.0f;
                public byte wrist2_Joint_Mode = 235;

                public double wrist3_q_actual = 0.0;
                public double wrist3_q_target = 0.0;
                public double wrist3_qd_actual = 0.0;
                public float wrist3_I_actual = 0.0f;
                public float wrist3_V_actual = 0.0f;
                public float wrist3_T_motor = 0.0f;
                public float wrist3_T_micro = 0.0f;
                public byte wrist3_Joint_Mode = 235;

                public override string ToString()
                {
                    return string.Format("ToString() not implemented for " + GetType().Name);
                }
            }

            public class cartesian_info
            {
                public double x = 0.0;
                public double y = 0.0;
                public double z = 0.0;
                public double rX = 0.0;
                public double rY = 0.0;
                public double rZ = 0.0;
                public double TCPOffsetX = 0.0;
                public double TCPOffsetY = 0.0;
                public double TCPOffsetZ = 0.0;
                public double TCPOffsetRX = 0.0;
                public double TCPOffsetRY = 0.0;
                public double TCPOffsetRZ = 0.0;

                public override string ToString()
                {
                    return string.Format("{0} / {1}/ {2} --- ToString() not implemented for {3}", x, y, z, GetType().Name);
                }
            }

            public class tool_data
            {
                public byte AnalogInputRange0 = 0;
                public byte AnalogInputRange1 = 0;
                public double AnalogInput0 = 0.0;
                public double AnalogInput1 = 0.0;
                public float ToolVoltage48V = 0.0f;
                public byte ToolOutputVoltage = 0;
                public float ToolCurrent = 0.0f;
                public float ToolTemperature = 0.0f;
                public byte ToolMode = 0;

                public override string ToString()
                {
                    return string.Format("ToString() not implemented for " + GetType().Name);
                }
            }

            public class masterboard_data
            {
                public int DigitalInputBits = 0;
                public int DigitalOutputBits = 0;
                public byte AnalogInputRange0 = 0;
                public byte AnalogInputRange1 = 0;
                public double AnalogInput0 = 0.0;
                public double AnalogInput1 = 0.0;
                public sbyte AnalogOutputDomain0 = 0;
                public sbyte AnalogOutputDomain1 = 0;
                public double AnalogOutput0 = 0.0;
                public double AnalogOutput1 = 0.0;
                public float MasterboardTemperature = 0.0f;
                public float RobotVoltage48V = 0.0f;
                public float RobotCurrent = 0.0f;
                public float MasterIOCurrent = 0.0f;
                public byte Safetymode = 0;
                public byte InReducedMode = 0;
                public sbyte Euromap67Installed = 0;
                public uint internalValue = 0;
                public byte OperationalModeSelectorInput = 0;
                public byte ThreePositionEnablingDeviceInput = 0;

                public override string ToString()
                {
                    return string.Format("ToString() not implemented for " + GetType().Name);
                }
            }

            public class force_mode_data
            {
                public double x = 0.0;
                public double y = 0.0;
                public double z = 0.0;
                public double rX = 0.0;
                public double rY = 0.0;
                public double rZ = 0.0;
                public double robotDexterity = 0.0;

                public override string ToString()
                {
                    return string.Format("ToString() not implemented for " + GetType().Name);
                }
            }
        }

        private System.Threading.Thread robotThread = null;
        private bool continueReading = false;

        private void Awake()
        {
            if (Main == null)
            {
                Main = this;
            }

            NumberOfJoints = 6;
        }


        public void ConnectToRobot(string t_ip)
        {
            ipRobot = t_ip;
            StartRobotControl();


        }

        public void DisconnetRobot()
        {
            StopRobotStateReadThread();
        }

        private void Start()
        {
            //ConnectToRobot("192.168.144.104");
            //StartRobotControl();
        }

        private void Update()
        {
        }

        private void OnApplicationQuit()
        {
            StopRobotStateReadThread();
        }

        protected override void UpdateJointsReal()
        {
            //JointsRad = (Driver as RealUR)?.GetJointState();
        }

        protected override void UpdateJointsSimulated()
        {
            throw new System.NotImplementedException(GetType().Name + " not implemented for simulated robot");
        }

        protected override void UpdateTcpReal()
        {
            Tcp[0] = (float)CurrentState.cartesian.x;
            Tcp[1] = (float)CurrentState.cartesian.y;
            Tcp[2] = (float)CurrentState.cartesian.z;
            Tcp[3] = (float)CurrentState.cartesian.rX;
            Tcp[4] = (float)CurrentState.cartesian.rY;
            Tcp[5] = (float)CurrentState.cartesian.rZ;
            //Tcp = (Driver as RealUR)?.GetTcpPos();
        }

        protected override void UpdateTcpSimulated()
        {
            throw new System.NotImplementedException(GetType().Name + " not implemented for simulated robot");
        }

        private void StartRobotControl()
        {
            StartRobotStateReadThread();

            //System.Threading.Thread.Sleep(2000);
            //Debug.Log("qwe1");
            //Debug.Log(CurrentState.cartesian.x);
            //Debug.Log("qwe2");
        }

        private void StartRobotStateReadThread()
        {
            Debug.Log("Starting thread for robot state connection");
            continueReading = true;
            robotThread = new System.Threading.Thread(new System.Threading.ThreadStart(RobotStateClientThread));
            robotThread.Name = "RobotStateClientThread";
            robotThread.Start();
        }

        private void StopRobotStateReadThread()
        {
            Debug.Log("Stopping thread for robot state connection");
            continueReading = false;
            //SocketSensorClientThread.Abort();
        }

        private void RobotStateClientThread()
        {
            Debug.Log("Robot State Client Thread started");
            
            TcpClient client = new TcpClient(ipRobot, interfacePort);

            byte[] urResponse = new byte[706]; // Not sure if the package always has this length, but it should always be enough for the purpose of this class

            while (continueReading)
            {
                //System.Threading.Thread.Sleep(robotWait);
                client.Client.Receive(urResponse);
                CurrentState = DecodeRobotResponse(urResponse);
                if (Mathf.Abs((float)CurrentState.cartesian.x) < 100 &&
                    Mathf.Abs((float)CurrentState.cartesian.y) < 100 &&
                    Mathf.Abs((float)CurrentState.cartesian.z) < 100 &&
                    Mathf.Abs((float)CurrentState.cartesian.rX) < 100 &&
                    Mathf.Abs((float)CurrentState.cartesian.rY) < 100 &&
                    Mathf.Abs((float)CurrentState.cartesian.rZ) < 100)
                {
                    Tcp[0] = (float)CurrentState.cartesian.x;
                    Tcp[1] = (float)CurrentState.cartesian.y;
                    Tcp[2] = (float)CurrentState.cartesian.z;
                    Tcp[3] = (float)CurrentState.cartesian.rX;
                    Tcp[4] = (float)CurrentState.cartesian.rY;
                    Tcp[5] = (float)CurrentState.cartesian.rZ;

                    Tcp_d[0] = CurrentState.cartesian.x;
                    Tcp_d[1] = CurrentState.cartesian.y;
                    Tcp_d[2] = CurrentState.cartesian.z;
                    Tcp_d[3] = CurrentState.cartesian.rX;
                    Tcp_d[4] = CurrentState.cartesian.rY;
                    Tcp_d[5] = CurrentState.cartesian.rZ;

                    if (printOutput)
                    {
                        Debug.Log(string.Format("joint States: {0}, {1}, {2}, {3}, {4}, {5},", (float)CurrentState.forceMode.x,
                        (float)CurrentState.forceMode.y,
                        (float)CurrentState.forceMode.z,
                        (float)CurrentState.forceMode.rX,
                        (float)CurrentState.forceMode.rY,
                        (float)CurrentState.forceMode.rZ));
                        /*
                        Debug.Log(string.Format("joint States: {0}, {1}, {2}, {3}, {4}, {5},", (float)CurrentState.joints.base_q_actual,
                        (float)CurrentState.joints.shoulder_q_actual,
                        (float)CurrentState.joints.elbow_q_actual,
                        (float)CurrentState.joints.wrist1_q_actual,
                        (float)CurrentState.joints.wrist2_q_actual,
                        (float)CurrentState.joints.wrist3_q_actual));

                        
                        Debug.Log(string.Format("TCP: {0}, {1}, {2}, {3}, {4}, {5},", (float)CurrentState.cartesian.x,
                            (float)CurrentState.cartesian.y,
                            (float)CurrentState.cartesian.z,
                            (float)CurrentState.cartesian.rX,
                            (float)CurrentState.cartesian.rY,
                            (float)CurrentState.cartesian.rZ));

                        Debug.Log(string.Format("TCP Offset: {0}, {1}, {2}, {3}, {4}, {5},", (float)CurrentState.cartesian.TCPOffsetX,
                            (float)CurrentState.cartesian.TCPOffsetY,
                            (float)CurrentState.cartesian.TCPOffsetZ,
                            (float)CurrentState.cartesian.TCPOffsetRX,
                            (float)CurrentState.cartesian.TCPOffsetRY,
                            (float)CurrentState.cartesian.TCPOffsetRZ));*/
                    }

                    JointsRad[0] = (float)CurrentState.joints.base_q_actual;
                    JointsRad[1] = (float)CurrentState.joints.shoulder_q_actual;
                    JointsRad[2] = (float)CurrentState.joints.elbow_q_actual;
                    JointsRad[3] = (float)CurrentState.joints.wrist1_q_actual;
                    JointsRad[4] = (float)CurrentState.joints.wrist2_q_actual;
                    JointsRad[5] = (float)CurrentState.joints.wrist3_q_actual;

                    //System.Threading.Thread.Sleep(500);
                } 
                robotConnected = true;
            }

            robotConnected = false;
            client.Close();

            Debug.Log("Robot State Client Thread stopped");
        }

        private URState DecodeRobotResponse(byte[] encodedResponse, bool decodedOnlyTcpValues = false)
        {
            // Python struct format strings to decode the package. Note that this is not the entire package, there is more stuff after that.
            //
            // message_start = 'iB'  # overall package
            // robot_mode_data = 'iBQ???????BBdddB'
            // joint_data = 'iB' \
            //              'dddffffB' \
            //              'dddffffB' \
            //              'dddffffB' \
            //              'dddffffB' \
            //              'dddffffB' \
            //              'dddffffB'
            // cartesian_info = 'iBdddddddddddd'  # tcp info
            // tool_data = 'iBBBddfBffB'
            // masterboard_data = 'iBiiBBddbbddffffBBbIBB'  # without Euromap67
            // calibration_data = 'iBdddddd'  # 
            //
            // robot_state_format_string = message_start + \
            //         robot_mode_data + \
            //         joint_data + \
            //         cartesian_info + \
            //         calibration_data + \
            //         masterboard_data + \
            //         tool_data + \
            //         force_mode_data  // The order is important!

            URState result = new URState();

            // Both the entire package and each of the the sub-packages start with an integer that gives the package length and a byte that gives the package type (note the 'iB' in the Python code above).
            // I ignore both of these, but I still write them down, so that I can keep track of the index more easily.

            int ind = 0;
            if (!decodedOnlyTcpValues)
            {

                

                // values are little-endian (I hope)

                // --- Package Start ---

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                //result.packageLength = System.BitConverter.ToUInt32(fourBytes, 0);
                //result.messageType = encodedResponse[ind];
                ind++;


                // --- Robot Mode Data ---

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                //result.robotMode.packageLength = System.BitConverter.ToUInt32(fourBytes, 0);
                //result.robotMode.messageType = encodedResponse[ind];
                ind++;

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.robotMode.timestamp = System.BitConverter.ToUInt64(eightBytes, 0);

                result.robotMode.physicalRobotConnected = System.BitConverter.ToBoolean(encodedResponse, ind); ind++;
                result.robotMode.realRobotEnabled = System.BitConverter.ToBoolean(encodedResponse, ind); ind++;
                result.robotMode.robotPowerOn = System.BitConverter.ToBoolean(encodedResponse, ind); ind++;
                result.robotMode.emergencyStopped = System.BitConverter.ToBoolean(encodedResponse, ind); ind++;
                result.robotMode.protectiveStopped = System.BitConverter.ToBoolean(encodedResponse, ind); ind++;
                result.robotMode.programRunning = System.BitConverter.ToBoolean(encodedResponse, ind); ind++;
                result.robotMode.programPaused = System.BitConverter.ToBoolean(encodedResponse, ind); ind++;

                result.robotMode.robotMode = (sbyte)encodedResponse[ind]; ind++;
                result.robotMode.controlMode = encodedResponse[ind]; ind++;

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.robotMode.targetSpeedFraction = System.BitConverter.ToDouble(eightBytes, 0);

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.robotMode.speedScaling = System.BitConverter.ToDouble(eightBytes, 0);

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.robotMode.targetSpeedFractionLimit = System.BitConverter.ToDouble(eightBytes, 0);

                ind++; // robot mode data has an additional byte at the end that is not useful


                // --- Joint Data ---

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                //result.joints.packageLength = System.BitConverter.ToUInt32(fourBytes, 0);
                //result.joints.messageType = encodedResponse[ind];
                ind++;

                // -- base --
                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.joints.base_q_actual = System.BitConverter.ToDouble(eightBytes, 0);

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.joints.base_q_target = System.BitConverter.ToDouble(eightBytes, 0);

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.joints.base_qd_actual = System.BitConverter.ToDouble(eightBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.joints.base_I_actual = System.BitConverter.ToSingle(fourBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.joints.base_V_actual = System.BitConverter.ToSingle(fourBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.joints.base_T_motor = System.BitConverter.ToSingle(fourBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.joints.base_T_micro = System.BitConverter.ToSingle(fourBytes, 0);

                result.joints.base_Joint_Mode = encodedResponse[ind]; ind++;

                // -- shoulder --
                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.joints.shoulder_q_actual = System.BitConverter.ToDouble(eightBytes, 0);

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.joints.shoulder_q_target = System.BitConverter.ToDouble(eightBytes, 0);

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.joints.shoulder_qd_actual = System.BitConverter.ToDouble(eightBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.joints.shoulder_I_actual = System.BitConverter.ToSingle(fourBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.joints.shoulder_V_actual = System.BitConverter.ToSingle(fourBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.joints.shoulder_T_motor = System.BitConverter.ToSingle(fourBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.joints.shoulder_T_micro = System.BitConverter.ToSingle(fourBytes, 0);

                result.joints.shoulder_Joint_Mode = encodedResponse[ind]; ind++;

                // -- elbow --
                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.joints.elbow_q_actual = System.BitConverter.ToDouble(eightBytes, 0);

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.joints.elbow_q_target = System.BitConverter.ToDouble(eightBytes, 0);

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.joints.elbow_qd_actual = System.BitConverter.ToDouble(eightBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.joints.elbow_I_actual = System.BitConverter.ToSingle(fourBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.joints.elbow_V_actual = System.BitConverter.ToSingle(fourBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.joints.elbow_T_motor = System.BitConverter.ToSingle(fourBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.joints.elbow_T_micro = System.BitConverter.ToSingle(fourBytes, 0);

                result.joints.elbow_Joint_Mode = encodedResponse[ind]; ind++;

                // -- wrist 1 --
                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.joints.wrist1_q_actual = System.BitConverter.ToDouble(eightBytes, 0);

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.joints.wrist1_q_target = System.BitConverter.ToDouble(eightBytes, 0);

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.joints.wrist1_qd_actual = System.BitConverter.ToDouble(eightBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.joints.wrist1_I_actual = System.BitConverter.ToSingle(fourBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.joints.wrist1_V_actual = System.BitConverter.ToSingle(fourBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.joints.wrist1_T_motor = System.BitConverter.ToSingle(fourBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.joints.wrist1_T_micro = System.BitConverter.ToSingle(fourBytes, 0);

                result.joints.wrist1_Joint_Mode = encodedResponse[ind]; ind++;

                // -- wrist 2 --
                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.joints.wrist2_q_actual = System.BitConverter.ToDouble(eightBytes, 0);

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.joints.wrist2_q_target = System.BitConverter.ToDouble(eightBytes, 0);

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.joints.wrist2_qd_actual = System.BitConverter.ToDouble(eightBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.joints.wrist2_I_actual = System.BitConverter.ToSingle(fourBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.joints.wrist2_V_actual = System.BitConverter.ToSingle(fourBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.joints.wrist2_T_motor = System.BitConverter.ToSingle(fourBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.joints.wrist2_T_micro = System.BitConverter.ToSingle(fourBytes, 0);

                result.joints.wrist2_Joint_Mode = encodedResponse[ind]; ind++;

                // -- wrist 3 --
                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.joints.wrist3_q_actual = System.BitConverter.ToDouble(eightBytes, 0);

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.joints.wrist3_q_target = System.BitConverter.ToDouble(eightBytes, 0);

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.joints.wrist3_qd_actual = System.BitConverter.ToDouble(eightBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.joints.wrist3_I_actual = System.BitConverter.ToSingle(fourBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.joints.wrist3_V_actual = System.BitConverter.ToSingle(fourBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.joints.wrist3_T_motor = System.BitConverter.ToSingle(fourBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.joints.wrist3_T_micro = System.BitConverter.ToSingle(fourBytes, 0);

                result.joints.wrist3_Joint_Mode = encodedResponse[ind]; ind++;


            }
            else
            {
                ind = 303;
            }
            // --- Cartesian Info ---

            fourBytes[3] = encodedResponse[ind]; ind++;
            fourBytes[2] = encodedResponse[ind]; ind++;
            fourBytes[1] = encodedResponse[ind]; ind++;
            fourBytes[0] = encodedResponse[ind]; ind++;
            //result.cartesian.packageLength = System.BitConverter.ToUInt32(fourBytes, 0);
            //result.cartesian.messageType = encodedResponse[ind];
            ind++;

            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.cartesian.x = System.BitConverter.ToDouble(eightBytes, 0);

            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.cartesian.y = System.BitConverter.ToDouble(eightBytes, 0);

            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.cartesian.z = System.BitConverter.ToDouble(eightBytes, 0);

            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.cartesian.rX = System.BitConverter.ToDouble(eightBytes, 0);

            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.cartesian.rY = System.BitConverter.ToDouble(eightBytes, 0);

            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.cartesian.rZ = System.BitConverter.ToDouble(eightBytes, 0);

            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.cartesian.TCPOffsetX = System.BitConverter.ToDouble(eightBytes, 0);

            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.cartesian.TCPOffsetY = System.BitConverter.ToDouble(eightBytes, 0);

            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.cartesian.TCPOffsetZ = System.BitConverter.ToDouble(eightBytes, 0);

            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.cartesian.TCPOffsetRX = System.BitConverter.ToDouble(eightBytes, 0);

            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.cartesian.TCPOffsetRY = System.BitConverter.ToDouble(eightBytes, 0);

            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.cartesian.TCPOffsetRZ = System.BitConverter.ToDouble(eightBytes, 0);


            if (!decodedOnlyTcpValues)
            {
                // --- Calibration Data ---
                // Only used internally by UR
                ind += 4 + 1 + +8 + 8 + 8 + 8 + 8 + 8 + 8;


                // --- Masterboard Data ---

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                //result.masterboard.packageLength = System.BitConverter.ToUInt32(fourBytes, 0);
                //result.masterboard.messageType = encodedResponse[ind];
                ind++;

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.masterboard.DigitalInputBits = System.BitConverter.ToInt32(fourBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.masterboard.DigitalOutputBits = System.BitConverter.ToInt32(fourBytes, 0);

                result.masterboard.AnalogInputRange0 = encodedResponse[ind]; ind++;
                result.masterboard.AnalogInputRange1 = encodedResponse[ind]; ind++;

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.masterboard.AnalogInput0 = System.BitConverter.ToDouble(eightBytes, 0);

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.masterboard.AnalogInput1 = System.BitConverter.ToDouble(eightBytes, 0);

                result.masterboard.AnalogOutputDomain0 = (sbyte)encodedResponse[ind]; ind++;
                result.masterboard.AnalogOutputDomain1 = (sbyte)encodedResponse[ind]; ind++;

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.masterboard.AnalogOutput0 = System.BitConverter.ToDouble(eightBytes, 0);

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.masterboard.AnalogOutput1 = System.BitConverter.ToDouble(eightBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.masterboard.MasterboardTemperature = System.BitConverter.ToSingle(fourBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.masterboard.RobotVoltage48V = System.BitConverter.ToSingle(fourBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.masterboard.RobotCurrent = System.BitConverter.ToSingle(fourBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.masterboard.MasterIOCurrent = System.BitConverter.ToSingle(fourBytes, 0);

                result.masterboard.Safetymode = encodedResponse[ind]; ind++;
                result.masterboard.InReducedMode = encodedResponse[ind]; ind++;
                result.masterboard.Euromap67Installed = (sbyte)encodedResponse[ind]; ind++;

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.masterboard.internalValue = System.BitConverter.ToUInt32(fourBytes, 0);

                result.masterboard.OperationalModeSelectorInput = encodedResponse[ind]; ind++;
                result.masterboard.ThreePositionEnablingDeviceInput = encodedResponse[ind]; ind++;

                // --- Tool Data ---

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                //result.tool.packageLength = System.BitConverter.ToUInt32(fourBytes, 0);
                //result.tool.messageType = encodedResponse[ind];
                ind++;

                result.tool.AnalogInputRange0 = encodedResponse[ind]; ind++;
                result.tool.AnalogInputRange1 = encodedResponse[ind]; ind++;

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.tool.AnalogInput0 = System.BitConverter.ToDouble(eightBytes, 0);

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.tool.AnalogInput1 = System.BitConverter.ToDouble(eightBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.tool.ToolVoltage48V = System.BitConverter.ToSingle(fourBytes, 0);

                result.tool.ToolOutputVoltage = encodedResponse[ind]; ind++;
                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.tool.ToolCurrent = System.BitConverter.ToSingle(fourBytes, 0);

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                result.tool.ToolTemperature = System.BitConverter.ToSingle(fourBytes, 0);

                result.tool.ToolMode = encodedResponse[ind]; ind++;

                // --- Force Mode Data ---

                fourBytes[3] = encodedResponse[ind]; ind++;
                fourBytes[2] = encodedResponse[ind]; ind++;
                fourBytes[1] = encodedResponse[ind]; ind++;
                fourBytes[0] = encodedResponse[ind]; ind++;
                //result.forceMode.packageLength = System.BitConverter.ToUInt32(fourBytes, 0);
                //result.forceMode.messageType = encodedResponse[ind];
                ind++;

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.forceMode.x = System.BitConverter.ToDouble(eightBytes, 0);

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.forceMode.y = System.BitConverter.ToDouble(eightBytes, 0);

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.forceMode.z = System.BitConverter.ToDouble(eightBytes, 0);

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.forceMode.rX = System.BitConverter.ToDouble(eightBytes, 0);

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.forceMode.rY = System.BitConverter.ToDouble(eightBytes, 0);

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.forceMode.rZ = System.BitConverter.ToDouble(eightBytes, 0);

                GetLEArrayEight(eightBytes, encodedResponse, ref ind);
                result.forceMode.robotDexterity = System.BitConverter.ToDouble(eightBytes, 0);
            }
            return result;
        }


        private URState NewDecodeRobotResponse(byte[] encodedResponse)
        {
            // Python struct format strings to decode the package. Note that this is not the entire package, there is more stuff after that.
            //
            // message_start = 'iB'  # overall package
            // robot_mode_data = 'iBQ???????BBdddB'
            // joint_data = 'iB' \
            //              'dddffffB' \
            //              'dddffffB' \
            //              'dddffffB' \
            //              'dddffffB' \
            //              'dddffffB' \
            //              'dddffffB'
            // cartesian_info = 'iBdddddddddddd'  # tcp info
            // tool_data = 'iBBBddfBffB'
            // masterboard_data = 'iBiiBBddbbddffffBBbIBB'  # without Euromap67
            // calibration_data = 'iBdddddd'  # 
            //
            // robot_state_format_string = message_start + \
            //         robot_mode_data + \
            //         joint_data + \
            //         cartesian_info + \
            //         calibration_data + \
            //         masterboard_data + \
            //         tool_data + \
            //         force_mode_data  // The order is important!

            URState result = new URState();

            // Both the entire package and each of the the sub-packages start with an integer that gives the package length and a byte that gives the package type (note the 'iB' in the Python code above).
            // I ignore both of these, but I still write them down, so that I can keep track of the index more easily.

            int ind = 0;

            ind = 57;

            // -- base --
            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.joints.base_q_actual = System.BitConverter.ToDouble(eightBytes, 0);

            ind += 33;
            // -- shoulder --
            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.joints.shoulder_q_actual = System.BitConverter.ToDouble(eightBytes, 0);

            ind += 33;
            // -- elbow --
            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.joints.elbow_q_actual = System.BitConverter.ToDouble(eightBytes, 0);


            ind += 33;
            // -- wrist 1 --
            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.joints.wrist1_q_actual = System.BitConverter.ToDouble(eightBytes, 0);


            ind += 33;
            // -- wrist 2 --
            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.joints.wrist2_q_actual = System.BitConverter.ToDouble(eightBytes, 0);

            ind += 33;
            // -- wrist 3 --
            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.joints.wrist3_q_actual = System.BitConverter.ToDouble(eightBytes, 0);


            ind = 303;

            // --- Cartesian Info ---

            fourBytes[3] = encodedResponse[ind]; ind++;
            fourBytes[2] = encodedResponse[ind]; ind++;
            fourBytes[1] = encodedResponse[ind]; ind++;
            fourBytes[0] = encodedResponse[ind]; ind++;
            //result.cartesian.packageLength = System.BitConverter.ToUInt32(fourBytes, 0);
            //result.cartesian.messageType = encodedResponse[ind];
            ind++;

            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.cartesian.x = System.BitConverter.ToDouble(eightBytes, 0);

            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.cartesian.y = System.BitConverter.ToDouble(eightBytes, 0);

            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.cartesian.z = System.BitConverter.ToDouble(eightBytes, 0);

            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.cartesian.rX = System.BitConverter.ToDouble(eightBytes, 0);

            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.cartesian.rY = System.BitConverter.ToDouble(eightBytes, 0);

            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.cartesian.rZ = System.BitConverter.ToDouble(eightBytes, 0);

            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.cartesian.TCPOffsetX = System.BitConverter.ToDouble(eightBytes, 0);

            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.cartesian.TCPOffsetY = System.BitConverter.ToDouble(eightBytes, 0);

            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.cartesian.TCPOffsetZ = System.BitConverter.ToDouble(eightBytes, 0);

            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.cartesian.TCPOffsetRX = System.BitConverter.ToDouble(eightBytes, 0);

            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.cartesian.TCPOffsetRY = System.BitConverter.ToDouble(eightBytes, 0);

            GetLEArrayEight(eightBytes, encodedResponse, ref ind);
            result.cartesian.TCPOffsetRZ = System.BitConverter.ToDouble(eightBytes, 0);

            return result;
        }

        private void GetLEArrayEight(byte[] leArray, byte[] byteArray, ref int index)
        {
            leArray[7] = byteArray[index]; index++;
            leArray[6] = byteArray[index]; index++;
            leArray[5] = byteArray[index]; index++;
            leArray[4] = byteArray[index]; index++;
            leArray[3] = byteArray[index]; index++;
            leArray[2] = byteArray[index]; index++;
            leArray[1] = byteArray[index]; index++;
            leArray[0] = byteArray[index]; index++;
        }

        // Using the other two functions would make the code shorter, but less readable, I think 
        //private void GetLEArrayFour(byte[] leArray, byte[] byteArray, ref int index)
        //{
        //    leArray[3] = byteArray[index]; index++;
        //    leArray[2] = byteArray[index]; index++;
        //    leArray[1] = byteArray[index]; index++;
        //    leArray[0] = byteArray[index]; index++;
        //}

        //private void GetLEArrayTwo(byte[] leArray, byte[] byteArray, ref int index)
        //{ 
        //    leArray[1] = byteArray[index]; index++;
        //    leArray[0] = byteArray[index]; index++;
        //}
    }
}
