using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Net.NetworkInformation;
using System;
using UnityEngine.SocialPlatforms;
using static StartTruOS;

//#define SPACE_NAVIGATOR // TODO

#if SPACE_NAVIGATOR
using SpaceNavigatorDriver;
#endif

namespace TruRobotCommandUR {
    public class RobotCommandControllerUR : RobotCommandController
    {
        public string localIP;
        public string robotIP;
        public bool controlRealRobot;

        //public ConfigGUI configGUI;
        //public MessageFromRobot robotMessage;

        [Header("Options")]
        public bool autoReconnect;
        public bool use6D;

        [Header("Force Limit (N)")]
        public float forceLimit = 12.0f;

        [Header("Collision Reaction")]
        public float collisionReactionTime = 1.0f;
        public float collisionReactionSpeed = 0.1f;

        [Header("Safety")]
        public bool useLimits = true;

        [Header("Speed")]
        public float gotoJointSpeed = 0.08f;
        public float gotoJointAcceleration = 0.5f;

        public float[] JointState { get; private set; } = new float[] { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f };
        public float[] TcpPos { get; private set; } = new float[] { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f };
        public float[] TcpForces { get; private set; } = new float[] { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f };
        public bool pickingProgramIsRunning = false;
        public bool commandIsRunning = false;


        private string iProbot;
        private string iPlocal;
        private string iPsensor;

        //private float linearFactor = 0.01f;
        //private float rotateFactor = 0.1f;
        //private float jointFactor = 0.1f;
        //private float linearFactor6D = 0.01f;
        //private float rotateFactor6D = 0.1f;

        //private float forceLimit = 12.0f;

        private float[] jointLimitsDeg = new float[12];
        private float[] TCPLimits = new float[12];

        private bool onRobotRG2 = false;
        private bool onRobotTfSensor = false;

        private bool isUR3 = false;
        private bool isESeries = false;
        private bool isSimulated = false;
        private bool isRemote = false;

        //private float collisionReactionTime = 1.0f;
        //private float collisionReactionSpeed = 0.1f;
        //public Text statusText;
        //public Text limitText;

        private bool testTaskShouldRun;

        private bool receivedMessage = false;

        public bool Connected
        {
            get
            {
                if (robotServerSocket == null)
                {
                    return false;
                }
                else
                {
                    if (robotServerSocket.Connected)
                    {
                        return true;
                    }
                    else
                    {
                        return false;
                    }
                }
            }
        }

        public string urProgram;
        //private readonly int robotPort = 45003;
        //private readonly int robotPort = 45115;

        private System.Random random = new System.Random();
        private int robotPort;
        // For some unfathomable reason, Unity has suddenly started to not close sockets properly. It did not do this before the Telekom Demo.
        // Instead, the sockets are stuck forever in CLOSE_WAIT/SCHLIESSEN_WARTEN. So I add a random integer (in Awake()) to get a new port each time and hope for the best. :(

        private readonly int robotPortForce = 45004;
        private Socket robotListener = null;
        private Socket forceListener = null;
        private Socket robotServerSocket = null;
        private Socket forceServerSocket = null;
        private Stream robotNetworkStream = null;
        private Stream forceNetworkStream = null;
        private StreamWriter robotSocketWrite = null;
        private StreamWriter forceSocketWrite = null;
        private StreamReader robotSocketRead = null;
        private StreamReader sensorSocketRead = null;
        //private bool continueWrite = false;
        private bool continueRobotRead = false;

        private Coroutine MoveRobotCR = null;
        private System.Threading.Thread socketRobotServerThread;
        private System.Threading.Thread socketForceServerThread;
        private System.Threading.Thread jointValueThread;
        private bool reconnectionAttemptRunning = false;
        private readonly int reconnectTimeout = 10;
        private int reconnectTime;

        private float[] messageValues = new float[6];

        //private readonly float messageTimeLimit = 0.0019f;
        //private readonly float messageTimeLimit = 0.0039f; // for UR3, e-Series
        //private readonly float messageTimeLimit = 0.0080f;
        private float messageTimeLimit = 1.0f;

        //private readonly string moveCommandParameters = "a=2.0, t=0.002"; // for UR3, e-Series
        //private readonly string moveCommandParameters = "a=2.0, t=0.008";
        private string moveCommandParameters = "";
        private readonly string openingVoltage = "1.5";
        private long robotCurrentTime;
        private long forceCurrentTime;

        private string messageRepeat = "";

        private Vector3 posChange = new Vector3();
        private Vector3 rotChange = new Vector3();

        private int readThreadCount = 0;

        #region Robot Program
        private void CreateRobotProgram()
        {
            string onRobotGripperString = onRobotRG2 ? "True" : "False";
            string onRobotTfString = onRobotTfSensor ? "True" : "False";

            string jointLimitString = "";
            string jointLimitCountString = "";
            string tcpForceVecString = "";

            if (onRobotTfSensor)
            {
                tcpForceVecString = "[0.0, 0.0, 0.0, 0.0, 0.0, 0.0]";
            }
            else
            {
                tcpForceVecString = "p[0.0, 0.0, 0.0, 0.0, 0.0, 0.0]";
            }

            if (isUR3)
            {
                jointLimitString =
                (jointLimitsDeg[0] * Mathf.Deg2Rad).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
                (jointLimitsDeg[1] * Mathf.Deg2Rad).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
                (jointLimitsDeg[2] * Mathf.Deg2Rad).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
                (jointLimitsDeg[3] * Mathf.Deg2Rad).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
                (jointLimitsDeg[4] * Mathf.Deg2Rad).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
                (jointLimitsDeg[5] * Mathf.Deg2Rad).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
                (jointLimitsDeg[6] * Mathf.Deg2Rad).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
                (jointLimitsDeg[7] * Mathf.Deg2Rad).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
                (jointLimitsDeg[8] * Mathf.Deg2Rad).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
                (jointLimitsDeg[9] * Mathf.Deg2Rad).ToString("F5", System.Globalization.CultureInfo.InvariantCulture);

                jointLimitCountString = "10";
            }
            else
            {
                jointLimitString =
                (jointLimitsDeg[0] * Mathf.Deg2Rad).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
                (jointLimitsDeg[1] * Mathf.Deg2Rad).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
                (jointLimitsDeg[2] * Mathf.Deg2Rad).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
                (jointLimitsDeg[3] * Mathf.Deg2Rad).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
                (jointLimitsDeg[4] * Mathf.Deg2Rad).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
                (jointLimitsDeg[5] * Mathf.Deg2Rad).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
                (jointLimitsDeg[6] * Mathf.Deg2Rad).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
                (jointLimitsDeg[7] * Mathf.Deg2Rad).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
                (jointLimitsDeg[8] * Mathf.Deg2Rad).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
                (jointLimitsDeg[9] * Mathf.Deg2Rad).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
                (jointLimitsDeg[10] * Mathf.Deg2Rad).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
                (jointLimitsDeg[11] * Mathf.Deg2Rad).ToString("F5", System.Globalization.CultureInfo.InvariantCulture);

                jointLimitCountString = "12";
            }

            if (isESeries)
            {
                if (isSimulated)
                {
                    //messageTimeLimit = 0.0039f;
                    messageTimeLimit = 0.0019f;
                    moveCommandParameters = "a=0.2, t=0.002";
                }
                else
                {
                    messageTimeLimit = 0.0029f;
                    moveCommandParameters = "a=0.2, t=0.002";
                }
            }
            else
            {
                if (isSimulated)
                {
                    messageTimeLimit = 0.0080f;
                    moveCommandParameters = "a=0.2, t=0.008";
                }
                else
                {
                    messageTimeLimit = 0.0080f;
                    moveCommandParameters = "a=0.2, t=0.008";
                }
            }

            if (isRemote)
            {
                messageRepeat = "16";
                //messageRepeat = "80"; // for a bad connection?
            }
            else
            {
                messageRepeat = "8";
            }

            // Multiplication with 0.001 because on the teaching pendant, all values are given in mm, but the robot expects them as m.
            string TCPLimitString =
            (TCPLimits[0] * 0.001).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
            (TCPLimits[1] * 0.001).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
            (TCPLimits[2] * 0.001).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
            (TCPLimits[3] * 0.001).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
            (TCPLimits[4] * 0.001).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
            (TCPLimits[5] * 0.001).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
            (TCPLimits[6] * 1.0).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
            (TCPLimits[7] * 1.0).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
            (TCPLimits[8] * 1.0).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
            (TCPLimits[9] * 1.0).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
            (TCPLimits[10] * 1.0).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + "," +
            (TCPLimits[11] * 1.0).ToString("F5", System.Globalization.CultureInfo.InvariantCulture);

            string turnOffLimitsString = useLimits ? "False" : "True";

            string gotoJointSpeedString = gotoJointSpeed.ToString("F5", System.Globalization.CultureInfo.InvariantCulture);
            string gotoJointAccelString = gotoJointAcceleration.ToString("F5", System.Globalization.CultureInfo.InvariantCulture);

            // To get the UR to recognize this as a valid script, every line needs to be indented by the same number of
            // whitespaces (at least one), except the first and the last line. Every line has to end with "\n". The 
            // first line has to be "def programname():\n" (the actual name does not matter) and the last line has to
            // be "end\n".
            //
            // Force reaction mode:
            // When there is a force acting on the TCP with a magnitude over a configurable value (maxForce), the robot
            // switches to "force reaction mode". This means that it stops processing incoming messages and instead
            // moves in the direction mostly opposite of the force for a moment. Then force reaction mode turns off again.
            // The specific direction it moves in is the robot axis in which the acting force has the biggest absolute
            // value. So if a force with a vector (-2.0, 5.0, -0.3) is applied, the robot moves in the direction 
            // (0, -1, 0). If the applied force has the vector (3.0, 5.1, -8.3), the robot moves in the direction 
            // (0, 0, 1).
            //
            // Notes about URScript used here:
            // - socket_read_ascii_float reads a number of floats given in the first argument. It returns a list in which
            //   the first number is the number of floats again, followed by the floats.
            // - speedl accelerates the TCP in the given direction, with the given accelaration. It returns after the 
            //   given time. In this case the given time is 2ms, which is the length of one frame on an e-Series UR. On
            //   a CB-series UR, the length of one frame is 8ms.
            // - threads in URScript have a slice of "physical time" in which they can move the robot. If a thread does
            //   not use all of its physical time, it's an error. This is what the sync() function is for - it uses up
            //   the remaining physical time of the thread. The sleep() function would also work.

            urProgram = "";
            urProgram += "def truPhysicsRemoteControl():\n";
            urProgram += "  textmsg(\"Unity controller: \",\"Started program\")\n";

            urProgram += string.Format("  onRobotGripper = {0}\n", onRobotGripperString); // Set to true if there is an OnRobot RG6 mounted to the robot, with a connection to the tool I/O.
            urProgram += string.Format("  onRobotTFsensor = {0}\n", onRobotTfString); // Set to true if there is an OnRobot T/F Sensor mounted to the robot.

            urProgram += string.Format("  maxRepeat = {0}\n", messageRepeat);
            urProgram += "  #maxRepeat = 8\n"; // How often a move command is repeated, when no new message has come in. Each repetition lasts 2ms (UR3, e-Series) or 8ms (UR5, CB-Series).
            urProgram += "  #maxRepeat = 16\n"; // This one worked well for controlling via WebRTC 
            urProgram += "  #maxRepeat = 20\n";

            urProgram += string.Format("  maxForce = {0}\n", forceLimit); // How many Newton are needed for force reaction mode to kick in. Don't set this too low, or the robot will move in the direction of gravity instead of opposite to the force on the tcp.
            urProgram += "  #forceReactionIterations = 20\n"; // How long the robot keeps moving in the opposite direction in force reaction mode. This value worked for UR3, e-Series
            urProgram += "  forceReactionIterations = 50\n"; // 
            urProgram += "  forceFactor = 0.1\n"; // Calibration value that sets how far the robot moves in force reaction mode

            urProgram += "  safetyFactor = 0.1\n"; // Calibration value that sets how far along the current tcp motion the robot looks to determine if it is apporaching a tcp limit
            urProgram += "  safetyFactorJnt = 0.2\n";  // Calibration value that sets how far along the current joint motion the robot looks to determine if it is apporaching a joint limit
            urProgram += string.Format("  global jointLimits = [{0}]\n", jointLimitString); // Joint limit. The robot stops before reaching these when moving the joints.
            urProgram += string.Format("  global tcpLimits = [{0}]\n", TCPLimitString); // Tcp limit. The robot stops before reaching these when moving the tcp.

            urProgram += "  currentTCPpos = p[0.0,0.0,0.0,0.0,0.0,0.0]\n";
            urProgram += "  currentJointpos = [0.0,0.0,0.0,0.0,0.0,0.0]\n";
            urProgram += string.Format("  turnOffLimits = {0}\n", turnOffLimitsString);

            urProgram += "  message = [7,0.0,0.0,0.0,0.0,0.0,0.0,0.0]\n";
            for (int i = 0; i < 100; i++) {
                urProgram += $"  smoothPose{i} = p[0.0,0.0,0.0,0.0,0.0,0.0]\n";
            }
           

            urProgram += "  numberwaypointforSmoothPath = 0\n";

            urProgram += "  global forceCorrectionMode = False\n";
            urProgram += "  global pickingProgramRunning = False\n";
            urProgram += "  global commandisRunning = False\n";
            urProgram += "  turnOffForceCorrection = True\n";
            urProgram += "  forceCorrectionVector = [0.0,0.0,0.0]\n";
            urProgram += "  currentForceReactionIteration = 0\n";
            urProgram += "  tcpForce = 0.0\n";
            urProgram += string.Format("  tcpForceVec = {0}\n", tcpForceVecString);
            urProgram += "  currentSensorForce = [0.0,0.0,0.0,0.0,0.0,0.0]\n";
            urProgram += "  lastOverMax = 0.0\n";
            urProgram += string.Format("  global gotoJointSpeed = {0}\n", gotoJointSpeedString);
            urProgram += string.Format("  global gotoJointAccel = {0}\n", gotoJointAccelString);

            urProgram += "  last_vec = [0.0,0.0,0.0,0.0,0.0,0.0]\n";
            urProgram += "  last_vec_is_rot = False\n";
            urProgram += "  last_vec_is_trn = False\n";
            urProgram += "  currentRepeat = 0\n";
            urProgram += "  global gripperMoving = False\n";

            urProgram += "  global freedriveMode = False\n";

            urProgram += "  def checkJointLimits(jointState):\n";
            urProgram += "    if (turnOffLimits):\n";
            urProgram += "      return True\n";
            urProgram += "    end\n";
            urProgram += "    result = True\n";
            urProgram += "    i = 0\n";
            urProgram += "    j = 0\n";
            urProgram += string.Format("    while (i < {0}):\n", jointLimitCountString);
            urProgram += "      if ((jointState[j] < jointLimits[i]) or (jointState[j] > jointLimits[i+1])):\n";
            urProgram += "        result = False\n";
            urProgram += "      end\n";
            urProgram += "      i = i + 2\n";
            urProgram += "      j = j + 1\n";
            urProgram += "    end\n";
            urProgram += "    return result\n";
            urProgram += "  end\n";

            urProgram += "  def checkTCPimits(TCPPose):\n";
            urProgram += "    if (turnOffLimits):\n";
            urProgram += "      return True\n";
            urProgram += "    end\n";
            urProgram += "    result = True\n";
            urProgram += "    i = 0\n";
            urProgram += "    j = 0\n";
            urProgram += "    while (i < 12):\n";
            urProgram += "      if ((TCPPose[j] < tcpLimits[i]) or (TCPPose[j] > tcpLimits[i+1])):\n";
            urProgram += "        #textmsg(\"Unity controller: \",TCPPose)\n";
            urProgram += "        #textmsg(\"Unity controller: \",tcpLimits)\n";
            urProgram += "        #textmsg(\"Unity controller: \",\"-------------------\")\n";
            urProgram += "        result = False\n";
            urProgram += "      end\n";
            urProgram += "      i = i + 2\n";
            urProgram += "      j = j + 1\n";
            urProgram += "    end\n";
            urProgram += "    return result\n";
            urProgram += "  end\n";

            urProgram += "  def listNormMax(theList):\n";
            urProgram += "    result = 0\n";
            urProgram += "    currentMax = theList[0]\n";
            urProgram += "    listLength = length(theList)\n";
            urProgram += "    i = 1\n";
            urProgram += "    while (i < listLength):\n";
            urProgram += "      normValue = norm(theList[i])\n";
            urProgram += "      if (normValue > currentMax):\n";
            urProgram += "        currentMax = normValue\n";
            urProgram += "        result = i\n";
            urProgram += "      end\n";
            urProgram += "      i = i + 1\n";
            urProgram += "    end\n";
            urProgram += "    return result\n";
            urProgram += "  end\n";

            // Open sockets
            urProgram += string.Format("  sock_opened = socket_open(\"{0}\", {1}, socket_name=\"socket_0\")\n", iPlocal, robotPort);
            urProgram += "  i=0\n";
            urProgram += "  while (not sock_opened) and (i < 10):\n";
            urProgram += string.Format("    sock_opened = socket_open(\"{0}\", {1}, socket_name=\"socket_0\")\n", iPlocal, robotPort);
            urProgram += "    i = i + 1\n";
            urProgram += "  end\n";
            urProgram += "  if (not sock_opened):\n";
            urProgram += "    popup(\"Could not open movement socket\")\n";
            urProgram += "    textmsg(\"Unity controller: \",\"Could not open movement socket\")\n";
            urProgram += "    halt\n";
            urProgram += "  end\n";
            urProgram += "  textmsg(\"Unity controller: \",\"Opened movement socket\")\n";

            urProgram += "  if(onRobotTFsensor):\n";
            urProgram += string.Format("    sock_opened = socket_open(\"{0}\", {1}, socket_name=\"socket_1\")\n", iPlocal, robotPortForce);
            urProgram += "    i=0\n";
            urProgram += "    while (not sock_opened) and (i < 10):\n";
            urProgram += string.Format("      sock_opened = socket_open(\"{0}\", {1}, socket_name=\"socket_1\")\n", iPlocal, robotPortForce);
            urProgram += "      i = i + 1\n";
            urProgram += "    end\n";
            urProgram += "    if (not sock_opened):\n";
            urProgram += "      popup(\"Could not open force socket\")\n";
            urProgram += "      textmsg(\"Unity controller: \",\"Could not open force socket\")\n";
            urProgram += "      halt\n";
            urProgram += "    end\n";
            urProgram += "    textmsg(\"Unity controller: \",\"Opened force socket\")\n";
            urProgram += "  end\n";

            // Initialize the gripper
            urProgram += "  if (onRobotGripper):\n";
            urProgram += "      textmsg(\"Unity controller: \",\"Initializing Gripper\")\n";
            urProgram += "      set_tool_analog_input_domain(0, 1)\n";
            urProgram += "      set_tool_voltage(24)\n";
            urProgram += "  end\n";

            // Thread to send current joint states and position and tcp forces
            urProgram += "  thread sendPositionThread():\n";
            urProgram += "    textmsg(\"Unity controller: \",\"Started send joint state thread\")\n";
            urProgram += "    while (True):\n";
            urProgram += "      global currentTCPpos = get_actual_tcp_pose()\n";
            urProgram += "      sendMessage = [0.0, currentJointpos[0], currentJointpos[1], currentJointpos[2], currentJointpos[3], currentJointpos[4], currentJointpos[5]]\n";
            urProgram += "      socket_send_line(sendMessage,\"socket_0\")\n";
            urProgram += "      sync()\n";
            urProgram += "      global currentJointpos = get_actual_joint_positions()\n";
            urProgram += "      sendMessage = [10.0, currentTCPpos[0], currentTCPpos[1], currentTCPpos[2], currentTCPpos[3], currentTCPpos[4], currentTCPpos[5]]\n";
            urProgram += "      socket_send_line(sendMessage,\"socket_0\")\n";
            urProgram += "      sync()\n";
            urProgram += "      global currentTcpForce = get_tcp_force()\n";
            urProgram += "      sendMessage = [20.0, currentTcpForce[0], currentTcpForce[1], currentTcpForce[2], currentTcpForce[3], currentTcpForce[4], currentTcpForce[5]]\n";
            urProgram += "      socket_send_line(sendMessage,\"socket_0\")\n";
            urProgram += "      t_valuecommandisRunning = -10\n";
            urProgram += "      if (commandisRunning):\n";
            urProgram += "         t_valuecommandisRunning = 10\n";
            urProgram += "      end\n";
            urProgram += "      if (pickingProgramRunning):\n";
            urProgram += "        sendMessage = [30.0, 10.0, t_valuecommandisRunning, 0.0, 0.0, 0.0, 0.0]\n";
            urProgram += "        socket_send_line(sendMessage,\"socket_0\")\n";
            urProgram += "      else:\n";
            urProgram += "        sendMessage = [30.0, -10.0, t_valuecommandisRunning, 0.0, 0.0, 0.0, 0.0]\n";
            urProgram += "        socket_send_line(sendMessage,\"socket_0\")\n";
            urProgram += "      end\n";
            urProgram += "      sync()\n";
            urProgram += "    end\n";
            urProgram += "    return False\n";
            urProgram += "  end\n";
            urProgram += "  posThread = run sendPositionThread()\n";

            // Thread to listen to incoming force messages
            urProgram += "  thread getForceThread():\n";
            urProgram += "    textmsg(\"Unity controller: \",\"Started get force thread\")\n";
            urProgram += "    while (True):\n";
            urProgram += "      readMessage = socket_read_ascii_float(7,socket_name=\"socket_1\", timeout=1.0)\n";
            urProgram += "      global currentSensorForce = [readMessage[1],readMessage[2],readMessage[3],readMessage[4],readMessage[5],readMessage[6]]\n";
            urProgram += "      sync()\n";
            urProgram += "    end\n";
            urProgram += "    return False\n";
            urProgram += "  end\n";
            urProgram += "  forThread = posThread\n";
            urProgram += "  if (onRobotTFsensor):\n";
            urProgram += "    forThread = run getForceThread()\n";
            urProgram += "  end\n";

            // Thread to open gripper
            urProgram += "  thread openGripperThread():\n";
            urProgram += "    if (not gripperMoving):\n";
            urProgram += "      gripperMoving = True\n";
            urProgram += "      if (onRobotGripper):\n";
            urProgram += "        textmsg(\"Unity controller: \",\"Started Open Gripper thread\")\n";
            urProgram += "        set_tool_analog_input_domain(0, 1)\n";
            urProgram += "        set_tool_voltage(24)\n";
            urProgram += "        digitalIn = get_tool_digital_in(1)\n";
            urProgram += "        while(digitalIn != True):\n";
            urProgram += "          digitalIn = get_tool_digital_in(1)\n";
            urProgram += "          textmsg(\"Unity controller (open): \",digitalIn)\n";
            urProgram += "          sync()\n";
            urProgram += "        end\n";
            urProgram += "        set_tool_digital_out(1, True)\n";
            urProgram += "        set_tool_digital_out(0, False)\n";
            urProgram += "        toolAnalogVoltage = get_tool_analog_in(0)\n";
            urProgram += "        safety = 0\n";
            urProgram += string.Format("        while((toolAnalogVoltage < {0}) and (safety < 5000)):\n", openingVoltage);
            urProgram += "          textmsg(\"Unity controller: \",toolAnalogVoltage)\n";
            urProgram += "          toolAnalogVoltage = get_tool_analog_in(0)\n";
            urProgram += "          safety = safety + 1\n";
            urProgram += "          sync()\n";
            urProgram += "        end\n";
            urProgram += "        set_tool_voltage(0)\n";
            urProgram += "        sleep(0.5)\n";
            urProgram += "        set_tool_voltage(24)\n";
            urProgram += "      else:\n";
            urProgram += "        set_digital_out(1,False)\n";
            urProgram += "        set_digital_out(2,True)\n";
            urProgram += "      end\n";
            urProgram += "    gripperMoving = False\n";
            urProgram += "    else:\n";
            urProgram += "      textmsg(\"Unity controller: \",\"Gripper already moving, command ignored\")\n";
            urProgram += "    end\n";
            urProgram += "    return False\n";
            urProgram += "  end\n";

            // Thread to close gripper
            urProgram += "  thread closeGripperThread():\n";
            urProgram += "    if (not gripperMoving):\n";
            urProgram += "      gripperMoving = True\n";
            urProgram += "      if (onRobotGripper):\n";
            urProgram += "        textmsg(\"Unity controller: \",\"Started Close Gripper thread\")\n";
            urProgram += "        set_tool_analog_input_domain(0, 1)\n";
            urProgram += "        set_tool_voltage(24)\n";
            urProgram += "        digitalIn = get_tool_digital_in(1)\n";
            urProgram += "        while(digitalIn != True):\n";
            urProgram += "          digitalIn = get_tool_digital_in(1)\n";
            urProgram += "          textmsg(\"Unity controller (close): \",digitalIn)\n";
            urProgram += "          sync()\n";
            urProgram += "        end\n";
            urProgram += "        set_tool_digital_out(1, True)\n";
            urProgram += "        set_tool_digital_out(0, True)\n";
            urProgram += "        #toolAnalogVoltage = get_tool_analog_in(0)\n";
            urProgram += "        #while(toolAnalogVoltage > 2.0):\n";
            urProgram += "          #toolAnalogVoltage = get_tool_analog_in(0)\n";
            urProgram += "          #sync()\n";
            urProgram += "        #end\n";
            urProgram += "        #set_tool_voltage(0)\n";
            urProgram += "        #sleep(0.5)\n";
            urProgram += "        #set_tool_voltage(24)\n";
            urProgram += "      else:\n";
            urProgram += "        set_digital_out(2,False)\n";
            urProgram += "        set_digital_out(1,True)\n";
            urProgram += "      end\n";
            urProgram += "    gripperMoving = False\n";
            urProgram += "    else:\n";
            urProgram += "      textmsg(\"Unity controller: \",\"Gripper already moving, command ignored\")\n";
            urProgram += "    end\n";
            urProgram += "    return False\n";
            urProgram += "  end\n";

            // Thread to listen to incomming commands
            urProgram += "  thread getMovementThread():\n";
            urProgram += "    textmsg(\"Unity controller: \",\"Started get movement thread\")\n";
            urProgram += "    while (True):\n";

            // In force correction mode, we react to a force on the tcp and move into the direction opposite the force, by faking a move command message with that effect
            urProgram += "      if (forceCorrectionMode):\n";
            urProgram += "        global message = [7,forceCorrectionVector[0],forceCorrectionVector[1],forceCorrectionVector[2],0.0,0.0,0.0,0.0]\n";
            //urProgram += "        readMessage = socket_read_ascii_float(7,socket_name=\"socket_0\", timeout=0.01)\n";
            urProgram += "        readMessage = socket_read_ascii_float(7,socket_name=\"socket_0\", timeout=0.02)\n";
            //"        readMessage = socket_read_ascii_float(7,socket_name=\"socket_0\", timeout=0.01)\n";
            // Otherwise, we just read a message from the socket and process it normally
            urProgram += "      else:\n";
            //urProgram += "        readMessage = socket_read_ascii_float(7,socket_name=\"socket_0\", timeout=0.01)\n";
            urProgram += "        readMessage = socket_read_ascii_float(7,socket_name=\"socket_0\", timeout=0.2)\n";
            //"        readMessage = socket_read_ascii_float(7,socket_name=\"socket_0\", timeout=0)\n";
            //"        textmsg(\"Unity controller: \",readMessage)\n";

            // Open gripper
            urProgram += "        if ((readMessage[7]-0.1 < 20.0) and (readMessage[7]+0.1 > 20.0)):\n";
            urProgram += "          textmsg(\"Unity controller: \",\"Opening gripper\")\n";
            urProgram += "          openGripperThrd = run openGripperThread()\n";

            // Close gripper
            urProgram += "        elif ((readMessage[7]-0.1 < 30.0) and (readMessage[7]+0.1 > 30.0)):\n";
            urProgram += "          textmsg(\"Unity controller: \",\"Closing gripper\")\n";
            urProgram += "          closeGripperThrd = run closeGripperThread()\n";

            // Turn off joint and TCP limits
            urProgram += "        elif ((readMessage[7]-0.1 < 40.0) and (readMessage[7]+0.1 > 40.0)):\n";
            urProgram += "          textmsg(\"Unity controller: \",\"Turning off limits, be careful.\")\n";
            urProgram += "          turnOffLimits = True\n";

            // Turn on joint and TCP limits
            urProgram += "        elif ((readMessage[7]-0.1 < 50.0) and (readMessage[7]+0.1 > 50.0)):\n";
            urProgram += "          textmsg(\"Unity controller: \",\"Turning on limits.\")\n";
            urProgram += "          turnOffLimits = False\n";

            // Turn on freedrive mode 
            urProgram += "        elif ((readMessage[7]-0.1 < 120.0) and (readMessage[7]+0.1 > 120.0)):\n";
            urProgram += "          textmsg(\"Unity controller: \",\"Turning on freedrive mode.\")\n";
            urProgram += "          global freedriveMode = True\n";
            urProgram += "          freedrive_mode()\n";

            // Turn off freedrive mode
            urProgram += "        elif ((readMessage[7]-0.1 < 130.0) and (readMessage[7]+0.1 > 130.0)):\n";
            urProgram += "          textmsg(\"Unity controller: \",\"Turning off freedrive mode.\")\n";
            urProgram += "          global freedriveMode = False\n";
            urProgram += "          end_freedrive_mode()\n";

            // Set speed for goto joint position
            urProgram += "        elif ((readMessage[7]-0.1 < 90.0) and (readMessage[7]+0.1 > 90.0)):\n";
            urProgram += "          global gotoJointSpeed = readMessage[6]\n";
            urProgram += "          textmsg(\"Unity controller: Set speed for go-to-joints to \", gotoJointSpeed)\n";

            // Set acceleration for goto joint position
            urProgram += "        elif ((readMessage[7]-0.1 < 95.0) and (readMessage[7]+0.1 > 95.0)):\n";
            urProgram += "          global gotoJointAccel = readMessage[6]\n";
            urProgram += "          textmsg(\"Unity controller: Set acceleration for go-to-joints to \", gotoJointAccel)\n";

            // Set PayLoad
            urProgram += "        elif ((readMessage[7]-0.1 < 105.0) and (readMessage[7]+0.1 > 105.0)):\n";
            urProgram += "          set_payload(readMessage[1], [readMessage[2], readMessage[3], readMessage[4]])\n";
            urProgram += "          textmsg(\"Unity controller: Set PayLoad \", readMessage[1])\n";

            // Stop Movement
            urProgram += "        elif ((readMessage[7]-0.1 < 115.0) and (readMessage[7]+0.1 > 115.0)):\n";
            urProgram += "          stopj(2.5)\n";
            urProgram += "          sync()\n";
            urProgram += "          textmsg(\"Unity controller: \",\"Stop Robot\")\n";

            // Switch digital IOs
            // Most of this is generated following the predefined values of the UrDigitalOut class
            // A message for digital outs is structured like this:
            // [7.0, msgIndex, value, XYZ, XYZ, XYZ, XYZ, 2000.0]
            // msgIndex determines which digital out to set, according to the value in UrDigitalOut.msgIndex
            // value determines the value to which the DO should be set. If value < 0 the DO is off/false, otherwise its on/true
            urProgram += "        elif ((readMessage[7]-0.1 < 2000.0) and (readMessage[7]+0.1 > 2000.0)):\n";
            //urProgram += $"          textmsg(\"Unity controller: Hello!\")\n";
            foreach (UrDigitalOut urDo in UrDigitalOut.available)
            {
                urProgram += $"          if ((readMessage[1]-0.1 < {urDo.msgIndex}) and (readMessage[1]+0.1 > {urDo.msgIndex})):\n";
                urProgram += $"            digital_io_out_value = False\n";
                urProgram += $"            if (readMessage[2] >= 0.0):\n";
                urProgram += $"              digital_io_out_value = True\n";
                urProgram += $"            end\n";
                switch (urDo.type)
                {
                    case DigitalIoType.Standard:
                        urProgram += $"            set_standard_digital_out({urDo.index},digital_io_out_value)\n";
                        break;
                    case DigitalIoType.Tool:
                        urProgram += $"            set_tool_digital_out({urDo.index},digital_io_out_value)\n";
                        break;
                    case DigitalIoType.Configurable:
                        urProgram += $"            set_configurable_digital_out({urDo.index},digital_io_out_value)\n";
                        break;
                }
                urProgram += $"            textmsg(\"Unity controller: Setting digital out {urDo.name} to \",digital_io_out_value)\n";
                urProgram += $"          end\n";
            }

            // Joint or TCP movement.
            urProgram += "        else:\n";
            urProgram += "          global message = readMessage\n";
            urProgram += "        end\n";
            urProgram += "      end\n";

            urProgram += "      sync()\n";
            urProgram += "    end\n";
            urProgram += "    return False\n";
            urProgram += "  end\n";
            urProgram += "  movThread = run getMovementThread()\n";

            // Thread to react to current forces
            urProgram += "  thread forcesThread():\n";
            urProgram += "    textmsg(\"Unity controller: \",\"Started forces thread\")\n";
            urProgram += "    sleep(0.5)\n";
            urProgram += "    startForce = force()\n";
            urProgram += "    if (onRobotTFsensor):\n";
            urProgram += "      startForce = norm(currentSensorForce)\n";
            urProgram += "    else:\n";
            urProgram += "      startForce = force()\n";
            urProgram += "    end\n";
            urProgram += "    while (True):\n";
            urProgram += "      if (not forceCorrectionMode and not turnOffForceCorrection):\n";
            urProgram += "        if (onRobotTFsensor):\n";
            urProgram += "          global tcpForce = norm(currentSensorForce) - startForce\n";
            urProgram += "        else:\n";
            urProgram += "          global tcpForce = force() - startForce\n";
            urProgram += "        end\n";
            urProgram += "        if (tcpForce > maxForce):\n";
            urProgram += "          global lastOverMax = tcpForce\n";
            urProgram += "          if (onRobotTFsensor):\n";
            urProgram += "            global tcpForceVec = currentSensorForce\n";
            urProgram += "          else:\n";
            urProgram += "            global tcpForceVec = get_tcp_force()\n";
            urProgram += "          end\n";

            urProgram += "          if (not freedriveMode):\n";
            urProgram += "            forceCorrectionMode = True\n";
            urProgram += "          end\n";

            urProgram += "          correctionVec = [tcpForceVec[0],tcpForceVec[1],tcpForceVec[2]]\n";
            urProgram += "          maxDirection = listNormMax(correctionVec)\n";
            urProgram += "          #forceCorrectionVector = [forceFactor * correctionVec[0]/norm(correctionVec), forceFactor * correctionVec[1]/norm(correctionVec), forceFactor * correctionVec[2]/norm(correctionVec)]\n";
            urProgram += "          forceCorrectionVector = [0.0,0.0,0.0]\n";
            urProgram += "          #forceCorrectionVector[maxDirection] = forceFactor * correctionVec[maxDirection]/norm(correctionVec)\n";
            urProgram += "          forceCorrectionVector[maxDirection] = forceFactor\n";
            urProgram += "          currentForceReactionIteration = 0\n";
            urProgram += "        end\n";
            urProgram += "      else:\n";
            urProgram += "        textmsg(\"Unity controller: \",\"Force mode on.\")\n";
            urProgram += "      end\n";
            urProgram += "      if (turnOffForceCorrection):\n";
            urProgram += "            forceCorrectionMode = False\n";
            urProgram += "            sleep(0.5)\n";
            urProgram += "            turnOffForceCorrection = True\n";
            urProgram += "      end\n";
            urProgram += "      sync()\n";
            urProgram += "    end\n";
            urProgram += "    return False\n";
            urProgram += "  end\n";
            urProgram += "  if (onRobotTFsensor):\n";
            urProgram += "    forceThread = run forcesThread()\n";
            urProgram += "  end\n";

            // Main movement loop
            urProgram += "  while (not (message[1] < -1000000.0)): \n";
            urProgram += "    if (message[0] == 7):\n";
            urProgram += "      move_vec = [message[1],message[2],message[3],message[4],message[5],message[6]]\n";

            // TCP movement
            urProgram += "      if ((message[7]-0.1 < 0.0) and (message[7]+0.1 > 0.0)):\n";
            urProgram += "        newPos = p[currentTCPpos[0]+(message[1]*safetyFactor),currentTCPpos[1]+(message[2]*safetyFactor),currentTCPpos[2]+(message[3]*safetyFactor),currentTCPpos[3]+(message[4]*safetyFactor),currentTCPpos[4]+(message[5]*safetyFactor),currentTCPpos[5]+(message[6]*safetyFactor)]\n";

            urProgram += "        if (checkTCPimits(newPos)):\n";
            urProgram += "          pose_wrt_base = pose_trans(get_actual_tcp_pose(), p[message[1],message[2],message[3],message[4],message[5],message[6]])\n";
            urProgram += "          # mov_vec_tool = [pose_wrt_base[0]-currentTCPpos[0],pose_wrt_base[1]-currentTCPpos[1],pose_wrt_base[2]-currentTCPpos[2],pose_wrt_base[3]-currentTCPpos[3],pose_wrt_base[4]-currentTCPpos[4],pose_wrt_base[5]-currentTCPpos[5]]\n";
            urProgram += "          mov_vec_tool = [pose_wrt_base[0]-currentTCPpos[0],pose_wrt_base[1]-currentTCPpos[1],pose_wrt_base[2]-currentTCPpos[2],message[4],message[5],message[6]]\n";
            urProgram += string.Format("          # speedl(move_vec, {0})\n", moveCommandParameters);
            urProgram += string.Format("          speedl(mov_vec_tool, {0})\n", moveCommandParameters);
            urProgram += "          last_vec_is_trn = True\n";
            urProgram += "        else:\n";
            urProgram += "          stopj(2.5)\n";
            urProgram += "          sync()\n";
            urProgram += "        end\n";

            urProgram += "        if (forceCorrectionMode):\n";
            urProgram += "          if (currentForceReactionIteration == forceReactionIterations):\n";
            urProgram += "            turnOffForceCorrection = True\n";
            urProgram += "          else:\n";
            urProgram += "            currentForceReactionIteration = currentForceReactionIteration + 1\n";
            urProgram += "          end\n";
            urProgram += "        end\n";

            // Joint movement
            urProgram += "      elif ((message[7]-0.1 < 10.0) and (message[7]+0.1 > 10.0)):\n";
            urProgram += "        newJnt = [currentJointpos[0]+(message[1]*safetyFactorJnt),currentJointpos[1]+(message[2]*safetyFactorJnt),currentJointpos[2]+(message[3]*safetyFactorJnt),currentJointpos[3]+(message[4]*safetyFactorJnt),currentJointpos[4]+(message[5]*safetyFactorJnt),currentJointpos[5]+(message[6]*safetyFactorJnt)]\n";

            urProgram += "        if (checkJointLimits(newJnt)):\n";
            urProgram += string.Format("          speedj(move_vec, {0})\n", moveCommandParameters);
            urProgram += "          last_vec_is_rot = True\n";
            urProgram += "        else:\n";
            urProgram += "          stopj(2.5)\n";
            urProgram += "          sync()\n";
            urProgram += "        end\n";

            // Move to TCP position
            urProgram += "      elif ((message[7]-0.1 < 60.0) and (message[7]+0.1 > 60.0)):\n";
            urProgram += "        commandisRunning = True\n";
            urProgram += "        goal_pos = p[message[1],message[2],message[3],message[4],message[5],message[6]]\n";
            urProgram += "        textmsg(\"Unity controller, moving to position: \",goal_pos)\n";
            urProgram += "        movel(goal_pos, a=gotoJointAccel, v=gotoJointSpeed)\n";
            urProgram += "        sync()\n";
            urProgram += "        commandisRunning = False\n";

            // Move to Joint position
            urProgram += "      elif ((message[7]-0.1 < 65.0) and (message[7]+0.1 > 65.0)):\n";
            urProgram += "        commandisRunning = True\n";
            urProgram += "        goal_joint = [message[1],message[2],message[3],message[4],message[5],message[6]]\n";
            urProgram += "        textmsg(\"Unity controller, moving to joint state: \",goal_joint)\n";
            urProgram += "        movej(goal_joint, a=gotoJointAccel, v=gotoJointSpeed)\n";
            urProgram += "        sync()\n";
            urProgram += "        commandisRunning = False\n";

            urProgram += "      elif ((message[7]-0.1 < 1099.0) and (message[7]+0.1 > 1000.0)):\n";
            urProgram += "        numberwaypointforSmoothPath = message[7] - 1000\n";
            urProgram += "        textmsg(\"Unity controller, set positions with Blend: \",message[7])\n";
            
            string cond = "if";
            for (int i = 0; i < 100; i++) {
                string sub = i.ToString("D2");
                urProgram += $"        {cond}((message[7]-0.1 < 10{sub}.0) and (message[7]+0.1 > 10{sub}.0)):\n";
                urProgram += $"            smoothPose{i} = p[message[1],message[2],message[3],message[4],message[5],message[6]]\n";
                cond = "elif";
            }
            urProgram += "        end\n";

            urProgram += "      elif ((message[7]-0.1 < 1100.0) and (message[7]+0.1 > 1100.0)):\n";
            urProgram += "        commandisRunning = True\n";
            urProgram += "        numberwaypointforSmoothPath = message[1]\n";
            urProgram += "        textmsg(\"Unity controller, moving to positions with Blend: \",numberwaypointforSmoothPath)\n";
            urProgram += "        blend = 0.05\n";

            for (int i = 0; i < 100; i++) {
                urProgram += $"        if (numberwaypointforSmoothPath + 0.1) > {i}:\n";
                urProgram += $"           if (numberwaypointforSmoothPath - 0.1) < {i}:\n";
                urProgram += $"              movel(smoothPose{i}, a=0.5, v=gotoJointSpeed, r=blend)\n";
                urProgram += $"           else:\n";
                urProgram += $"              movel(smoothPose{i}, a=0.5, v=gotoJointSpeed, r=blend)\n";
                urProgram += $"           end\n";
                urProgram += $"        end\n";
            }



            urProgram += "        sync()\n";

            urProgram += "        commandisRunning = False\n";

            // Force mode for automatic tile alignment
            urProgram += "      elif ((message[7]-0.1 < 500.0) and (message[7]+0.1 > 500.0)):\n";
            urProgram += "        commandisRunning = True\n"; 
            urProgram += "        zero_ftsensor()\n";
            urProgram += "        sleep_time = 0.2\n";
            urProgram += "        tolerance = 0.0001\n";

            urProgram += "        t_forcevalue = [0,15,0,0,0,0]\n";
            urProgram += "        t_directionvalue = [0,1,0,0,0,1]\n";
            urProgram += "        t_maximumvalues = [0.5,0.5,0.5,0.7853,0.7853,0.7853]\n";
            urProgram += "        xmode = False\n";
            urProgram += "        if ((message[6]-0.1 < 20.0) and (message[6]+0.1 > 20.0)):\n";
            urProgram += "          t_forcevalue = [20,0,0,0,0,0]\n";
            urProgram += "          t_directionvalue = [1,1,1,1,1,1]\n";
            urProgram += "          t_maximumvalues = [0.5,0.0,0.0,0.0,0.0,0.7853]\n";
            urProgram += "          xmode = True\n";
            urProgram += "        end\n";
            urProgram += "        firstPose = get_actual_tcp_pose()\n";
            urProgram += "        current_angle = get_actual_tcp_pose()\n";
            urProgram += "        old_angle = current_angle[4]\n";
            urProgram += "        force_mode(get_actual_tcp_pose(), t_directionvalue, t_forcevalue, 2, t_maximumvalues)\n";
            urProgram += "        sleep(3.0)\n";
            urProgram += "        end_force_mode()\n";
            urProgram += "        if (xmode):\n";

            urProgram += "          t_forcevalueW = [20,0,0,0,0,5]\n";
            urProgram += "          t_directionvalueW = [1,1,1,1,1,1]\n";
            urProgram += "          t_maximumvaluesW = [0.5,0.0,0.0,0.0,0.0,0.5]\n";
            urProgram += "          force_mode(get_actual_tcp_pose(), t_directionvalueW, t_forcevalueW, 2, t_maximumvaluesW)\n";
            urProgram += "          sleep(0.5)\n";
            urProgram += "          end_force_mode()\n";

            urProgram += "          t_forcevalueW = [20,0,0,0,0,-5]\n";
            urProgram += "          force_mode(get_actual_tcp_pose(), t_directionvalueW, t_forcevalueW, 2, t_maximumvaluesW)\n";
            urProgram += "          sleep(0.5)\n";
            urProgram += "          end_force_mode()\n";

            urProgram += "          t_forcevalueW = [20,0,0,0,0,5]\n";
            urProgram += "          force_mode(get_actual_tcp_pose(), t_directionvalueW, t_forcevalueW, 2, t_maximumvaluesW)\n";
            urProgram += "          sleep(0.5)\n";
            urProgram += "          end_force_mode()\n";

            urProgram += "          t_forcevalueW = [20,0,0,0,0,-5]\n";
            urProgram += "          force_mode(get_actual_tcp_pose(), t_directionvalueW, t_forcevalueW, 2, t_maximumvaluesW)\n";
            urProgram += "          sleep(0.5)\n";
            urProgram += "          end_force_mode()\n";

            urProgram += "        end\n";
            urProgram += "        current_angle = get_actual_tcp_pose()\n";
            urProgram += "        safety_count = 0\n";
            urProgram += "        while (norm(current_angle[4] - old_angle) > tolerance) and safety_count < 80:\n";
            urProgram += "          old_angle = current_angle[4]\n";
            urProgram += "          force_mode(get_actual_tcp_pose(), t_directionvalue, t_forcevalue, 2, t_maximumvalues)\n";
            urProgram += "          sleep(sleep_time)\n";
            urProgram += "          end_force_mode()\n";
            urProgram += "          current_angle = get_actual_tcp_pose()\n";
            urProgram += "          safety_count = safety_count + 1\n";
            urProgram += "        end\n";
            // Move away 50mm after aligning
            //urProgram += "        finish_move = get_actual_tcp_pose()\n";
            //urProgram += "        finish_move[1] = finish_move[1] + 0.05\n";
            //urProgram += "        movel(firstPose)\n";
            urProgram += "        commandisRunning = False\n";


            urProgram += "      elif ((message[7]-0.1 < 510.0) and (message[7]+0.1 > 510.0)):\n";
            urProgram += "        commandisRunning = True\n";
            urProgram += "        zero_ftsensor()\n";
            urProgram += "        sleep_time = 0.2\n";
            urProgram += "        tolerance = 0.0001\n";

            urProgram += "        t_forcevalue = [0,15,0,0,0,0]\n";
            urProgram += "        t_forcevalue2 = [0,15,0,0,0,0]\n";
            urProgram += "        t_directionvalue = [0,1,0,0,0,1]\n";
            urProgram += "        xmode = False\n";
            urProgram += "        if ((message[6]-0.1 < 20.0) and (message[6]+0.1 > 20.0)):\n";
            urProgram += "          t_forcevalue = [15,0,0,0,0,0]\n";
            urProgram += "          t_forcevalue2 = [15,0,0,0,0,1]\n";
            urProgram += "          t_directionvalue = [1,0,0,0,0,1]\n";
            urProgram += "        end\n";
            urProgram += "        firstPose = get_actual_tcp_pose()\n";
            urProgram += "        current_angle = get_actual_tcp_pose()\n";
            urProgram += "        old_angle = current_angle[4]\n";
            urProgram += "        t_oldTcpForce = get_tcp_force()\n";
            urProgram += "        force_mode(get_actual_tcp_pose(), t_directionvalue, t_forcevalue, 2, [0.5,0.5,0.5,0.7853,0.7853,0.7853])\n";
            urProgram += "        sleep(3.0)\n";
            urProgram += "        t_currentTcpForce = get_tcp_force()\n";
            urProgram += "        end_force_mode()\n";
            urProgram += "        current_angle = get_actual_tcp_pose()\n";
            urProgram += "        safety_count = 0\n";

            urProgram += "        t_forcevalue2 = [15,0,0,0,0,5]\n";
            urProgram += "        if (t_currentTcpForce[5] - t_oldTcpForce[5] < 0.0):\n";
            urProgram += "          t_forcevalue2 = [15,0,0,0,0,-5]\n";
            urProgram += "        end\n";

            urProgram += "        while (norm(current_angle[4] - old_angle) > tolerance) and safety_count < 5000:\n";
            urProgram += "          old_angle = current_angle[4]\n";
            urProgram += "          force_mode(get_actual_tcp_pose(), t_directionvalue, t_forcevalue2, 2, [0.5,0.5,0.5,0.7853,0.7853,0.7853])\n";
            urProgram += "          sleep(sleep_time)\n";
            urProgram += "          end_force_mode()\n";
            urProgram += "          current_angle = get_actual_tcp_pose()\n";
            urProgram += "          safety_count = safety_count + 1\n";
            urProgram += "        end\n";
            // Move away 50mm after aligning
            //urProgram += "        finish_move = get_actual_tcp_pose()\n";
            //urProgram += "        finish_move[1] = finish_move[1] + 0.05\n";
            //urProgram += "        movel(firstPose)\n";
            urProgram += "        commandisRunning = False\n";

            // to pick up tiles
            urProgram += "      elif ((message[7]-0.1 < 600.0) and (message[7]+0.1 > 600.0)):\n";
            urProgram += "        commandisRunning = True\n";
            urProgram += "        zero_ftsensor()\n";
            urProgram += "        sleep_time = 0.2\n";
            urProgram += "        tolerance = 0.0001\n";

            urProgram += "        t_forcevalue = [0,0,5,0,0,0]\n";
            urProgram += "        t_directionvalue = [0,0,1,0,0,0]\n";
            urProgram += "        t_maximumvalues = [0.5,0.5,0.5,0.7853,0.7853,0.7853]\n";
            urProgram += "        firstPose = get_actual_tcp_pose()\n";
            urProgram += "        force_mode(get_actual_tcp_pose(), t_directionvalue, t_forcevalue, 2, t_maximumvalues)\n";
            urProgram += "        safety_count = 0\n";
            urProgram += "        sleep(10.0)\n";
            urProgram += "        end_force_mode()\n";
            urProgram += "        currentPose = get_actual_tcp_pose()\n";
            urProgram += "        while (norm(firstPose[2] - currentPose[2]) > tolerance) and safety_count < 5000:\n";
            urProgram += "          firstPose = get_actual_tcp_pose()\n";
            urProgram += "          force_mode(get_actual_tcp_pose(), t_directionvalue, t_forcevalue, 2, t_maximumvalues)\n";
            urProgram += "          sleep(sleep_time)\n";
            urProgram += "          end_force_mode()\n";
            urProgram += "          currentPose = get_actual_tcp_pose()\n";
            urProgram += "          safety_count = safety_count + 1\n";
            urProgram += "        end\n";

            urProgram += "        commandisRunning = False\n";



            // Run Pickup Pump Stuff
            urProgram += "      elif ((message[7]-0.1 < 210.0) and (message[7]+0.1 > 210.0)):\n";
            urProgram += "        textmsg(\"Unity controller: \",\"Run Pickup program\")\n";
            urProgram += "        pickingProgramRunning = True\n";
            urProgram += "        firstPose_p=p[-.125239554880, -.421554764744, .973426160143, -2.173591128768, -2.249984458970, -.032474893786]\n";
            urProgram += "        firstPose_q=[-1.4530776182757776, -1.2684715551188965, -1.2645282745361328, -2.2032963238158167, -4.706316296254293, -4.62808591524233]\n";
            urProgram += "        pre_p=p[-.349406098565, -.419496529774, .973457201126, -2.173628222462, -2.250058030239, -.032402897629]\n";
            urProgram += "        pre_q=[-1.9385372001901018, -1.4338520330241673, -1.1451187133789134, -2.158242841760127, -4.718037430440037, -5.113472286854891]\n";
            urProgram += "        Waypoint_3_p=p[-.348989289328, -.548983980210, .801523533283, -2.159791893085, -2.234715906477, -.000225745049]\n";
            urProgram += "        Waypoint_3_q=[-1.859473785074759, -1.4899280828288566, -1.4254064559936523, -1.8134838543333913, -4.744472328816559, -5.03431731859316]\n";
            urProgram += "        Waypoint_2_p=p[-.351950497355, -.546268759639, .754577124892, -2.159742389343, -2.234794982185, -.000134895306]\n";
            urProgram += "        Waypoint_2_q=[-1.86523337160634, -1.4745753568461906, -1.5229067802429217, -1.7310959301390492, -4.744639698659066, -5.040293995534079]\n";
            urProgram += "        Waypoint_4_p=p[-.351983922123, -.547161107775, .728532204199, 2.160845548879, 2.244311518113, -.093932287643]\n";
            urProgram += "        Waypoint_4_q=[-1.8694221618111264, -1.4558637899211444, -1.6026525497436461, -1.58962978939201, -4.719867531453304, -5.0489423910724005]\n";
            urProgram += "        Waypoint_6_p=p[-.352045300739, -.547202208704, .704530480450, 2.113727253990, 2.192799473146, -.195022149314]\n";
            urProgram += "        Waypoint_6_q=[-1.8746581495671093, -1.4394801420024415, -1.6796617507934553, -1.439495639210083, -4.691688362752098, -5.051409546528952]\n";
            urProgram += "        Waypoint_1_p=p[-.353026133953, -.545412720424, .688678918222, 2.100553433923, 2.178573915334, -.221598236975]\n";
            urProgram += "        Waypoint_1_q=[-1.8784978739214968, -1.4343407911113282, -1.717634677886962, -1.3825882238200675, -4.68354732195009, -5.054115120564596]\n";
            urProgram += "        Waypoint_7_p=p[-.352071993410, -.505372667221, .607541548316, 1.828505140838, 1.846160619522, -.704224056582]\n";
            urProgram += "        Waypoint_7_q=[-1.9271925600521387, -1.378599004154541, -2.0453686714172354, -0.6199639600566407, -4.528360668812886, -5.015692059193747]\n";
            urProgram += "        Waypoint_5_p=p[-.329940961992, -.370253633091, .729224217102, 2.268415855489, 2.150486462321, -.191672594086]\n";
            urProgram += "        Waypoint_5_q=[-1.9271925600521387, -1.1761034292033745, -1.8168692588806064, -1.6056658230223846, -4.759615723286752, -5.01783591905703]\n";
            urProgram += "        get_p=p[-.347595922690, -.512616597650, .666355783099, 2.063628430262, 2.037527063516, -.315043461715]\n";
            urProgram += "        get_q=[-1.9004890224966255, -1.372314767246582, -1.8377099037170401, -1.20887883127246, -4.610946003590714, -5.0147698561297815]\n";
            urProgram += "        Waypoint_9_p=p[-.347575064902, -.530391102304, .648279838560, 2.034016596871, 2.008648830817, -.362598862689]\n";
            urProgram += "        Waypoint_9_q=[-1.893507705488648, -1.3970945638469239, -1.862813472747801, -1.1100476545146485, -4.597811524068011, -5.003307167683737]\n";
            urProgram += "        Waypoint_10_p=p[-.351877278479, -.533105389511, .660355745244, 2.078681078511, 2.101494036032, -.259505234357]\n";
            urProgram += "        Waypoint_10_q=[-1.8915878433114544, -1.4123533529094239, -1.8000798225402823, -1.2662528318217774, -4.636401955281392, -5.035515133534567]\n";
            urProgram += "        Waypoint_11_p=p[-.354124462732, -.532900642759, .704788582210, -2.181879387237, -2.238636579967, -.044565086905]\n";
            urProgram += "        Waypoint_11_q=[-1.8804177360986907, -1.4545043271831046, -1.6247200965881365, -1.6661802730955886, -4.715620819722289, -5.047360722218651]\n";
            urProgram += "        Waypoint_12_p=p[-.355474279696, -.535234465537, .719514072485, -2.139135136255, -2.202752431642, -.139722443725]\n";
            urProgram += "        Waypoint_12_q=[-1.8777997422206991, -1.477191762333252, -1.5632700920104972, -1.7843495808043421, -4.734687630330227, -5.046989742909566]\n";
            urProgram += "        out_p=p[-.356028508172, -.515715646615, .708372252297, 2.169473720516, 2.252814042272, -.000242175009]\n";
            urProgram += "        out_q=[-1.8947294359650442, -1.4253977102092268, -1.6514649391174387, -1.6300837002195934, -4.702143971119958, -5.073753658925202]\n";
            urProgram += "        Waypoint_8_p=p[-.354598300702, -.515773200685, .778640771563, 2.169375802760, 2.252912513065, -.000049133766]\n";
            urProgram += "        Waypoint_8_q=[-1.8924605079374517, -1.43845446527515, -1.5163607597351012, -1.7522131405272567, -4.7020238081561425, -5.071336094533109]\n";
            urProgram += "        movej(get_inverse_kin(firstPose_p, qnear=firstPose_q), a=gotoJointAccel, v=gotoJointSpeed)\n";
            urProgram += "        movej(get_inverse_kin(pre_p, qnear=pre_q), a=gotoJointAccel, v=gotoJointSpeed)\n";
            urProgram += "        movej(get_inverse_kin(get_p, qnear=get_q), a=gotoJointAccel, v=gotoJointSpeed)\n";
            urProgram += "        movej(get_inverse_kin(Waypoint_9_p, qnear=Waypoint_9_q), a=gotoJointAccel, v=gotoJointSpeed)\n";
            urProgram += "        movej(get_inverse_kin(Waypoint_10_p, qnear=Waypoint_10_q), a=gotoJointAccel, v=gotoJointSpeed)\n";
            urProgram += "        movej(get_inverse_kin(Waypoint_11_p, qnear=Waypoint_11_q), a=gotoJointAccel, v=gotoJointSpeed)\n";
            urProgram += "        movej(get_inverse_kin(Waypoint_12_p, qnear=Waypoint_12_q), a=gotoJointAccel, v=gotoJointSpeed)\n";
            urProgram += "        movej(get_inverse_kin(out_p, qnear=out_q), a=gotoJointAccel, v=gotoJointSpeed)\n";
            urProgram += "        movej(get_inverse_kin(Waypoint_8_p, qnear=Waypoint_8_q), a=gotoJointAccel, v=gotoJointSpeed)\n";
            urProgram += "        movej(get_inverse_kin(pre_p, qnear=pre_q), a=gotoJointAccel, v=gotoJointSpeed)\n";
            urProgram += "        movej(get_inverse_kin(firstPose_p, qnear=firstPose_q), a=gotoJointAccel, v=gotoJointSpeed)\n";
            urProgram += "        pickingProgramRunning = False\n";
            urProgram += "        sync()\n";


            // Run Placing Pump Stuff
            urProgram += "      elif ((message[7]-0.1 < 220.0) and (message[7]+0.1 > 220.0)):\n";
            urProgram += "        textmsg(\"Unity controller: \",\"Run Pickup program\")\n";
            urProgram += "        pickingProgramRunning = True\n";
            urProgram += "        firstPose_p=p[-.125239554880, -.421554764744, .973426160143, -2.173591128768, -2.249984458970, -.032474893786]\n";
            urProgram += "        firstPose_q=[-1.4530776182757776, -1.2684715551188965, -1.2645282745361328, -2.2032963238158167, -4.706316296254293, -4.62808591524233]\n";
            urProgram += "        pre_p=p[-.349406098565, -.419496529774, .973457201126, -2.173628222462, -2.250058030239, -.032402897629]\n";
            urProgram += "        pre_q=[-1.9385372001901018, -1.4338520330241673, -1.1451187133789134, -2.158242841760127, -4.718037430440037, -5.113472286854891]\n";
            urProgram += "        Waypoint_3_p=p[-.348989289328, -.548983980210, .801523533283, -2.159791893085, -2.234715906477, -.000225745049]\n";
            urProgram += "        Waypoint_3_q=[-1.859473785074759, -1.4899280828288566, -1.4254064559936523, -1.8134838543333913, -4.744472328816559, -5.03431731859316]\n";
            urProgram += "        Waypoint_2_p=p[-.351950497355, -.546268759639, .754577124892, -2.159742389343, -2.234794982185, -.000134895306]\n";
            urProgram += "        Waypoint_2_q=[-1.86523337160634, -1.4745753568461906, -1.5229067802429217, -1.7310959301390492, -4.744639698659066, -5.040293995534079]\n";
            urProgram += "        Waypoint_4_p=p[-.351983922123, -.547161107775, .728532204199, 2.160845548879, 2.244311518113, -.093932287643]\n";
            urProgram += "        Waypoint_4_q=[-1.8694221618111264, -1.4558637899211444, -1.6026525497436461, -1.58962978939201, -4.719867531453304, -5.0489423910724005]\n";
            urProgram += "        Waypoint_6_p=p[-.352045300739, -.547202208704, .704530480450, 2.113727253990, 2.192799473146, -.195022149314]\n";
            urProgram += "        Waypoint_6_q=[-1.8746581495671093, -1.4394801420024415, -1.6796617507934553, -1.439495639210083, -4.691688362752098, -5.051409546528952]\n";
            urProgram += "        Waypoint_1_p=p[-.353026133953, -.545412720424, .688678918222, 2.100553433923, 2.178573915334, -.221598236975]\n";
            urProgram += "        Waypoint_1_q=[-1.8784978739214968, -1.4343407911113282, -1.717634677886962, -1.3825882238200675, -4.68354732195009, -5.054115120564596]\n";
            urProgram += "        Waypoint_7_p=p[-.352071993410, -.505372667221, .607541548316, 1.828505140838, 1.846160619522, -.704224056582]\n";
            urProgram += "        Waypoint_7_q=[-1.9271925600521387, -1.378599004154541, -2.0453686714172354, -0.6199639600566407, -4.528360668812886, -5.015692059193747]\n";
            urProgram += "        Waypoint_5_p=p[-.329940961992, -.370253633091, .729224217102, 2.268415855489, 2.150486462321, -.191672594086]\n";
            urProgram += "        Waypoint_5_q=[-1.9271925600521387, -1.1761034292033745, -1.8168692588806064, -1.6056658230223846, -4.759615723286752, -5.01783591905703]\n";
            urProgram += "        get_p=p[-.347595922690, -.512616597650, .666355783099, 2.063628430262, 2.037527063516, -.315043461715]\n";
            urProgram += "        get_q=[-1.9004890224966255, -1.372314767246582, -1.8377099037170401, -1.20887883127246, -4.610946003590714, -5.0147698561297815]\n";
            urProgram += "        Waypoint_9_p=p[-.347575064902, -.530391102304, .648279838560, 2.034016596871, 2.008648830817, -.362598862689]\n";
            urProgram += "        Waypoint_9_q=[-1.893507705488648, -1.3970945638469239, -1.862813472747801, -1.1100476545146485, -4.597811524068011, -5.003307167683737]\n";
            urProgram += "        Waypoint_10_p=p[-.351877278479, -.533105389511, .660355745244, 2.078681078511, 2.101494036032, -.259505234357]\n";
            urProgram += "        Waypoint_10_q=[-1.8915878433114544, -1.4123533529094239, -1.8000798225402823, -1.2662528318217774, -4.636401955281392, -5.035515133534567]\n";
            urProgram += "        Waypoint_11_p=p[-.354124462732, -.532900642759, .704788582210, -2.181879387237, -2.238636579967, -.044565086905]\n";
            urProgram += "        Waypoint_11_q=[-1.8804177360986907, -1.4545043271831046, -1.6247200965881365, -1.6661802730955886, -4.715620819722289, -5.047360722218651]\n";
            urProgram += "        Waypoint_12_p=p[-.355474279696, -.535234465537, .719514072485, -2.139135136255, -2.202752431642, -.139722443725]\n";
            urProgram += "        Waypoint_12_q=[-1.8777997422206991, -1.477191762333252, -1.5632700920104972, -1.7843495808043421, -4.734687630330227, -5.046989742909566]\n";
            urProgram += "        out_p=p[-.356028508172, -.515715646615, .708372252297, 2.169473720516, 2.252814042272, -.000242175009]\n";
            urProgram += "        out_q=[-1.8947294359650442, -1.4253977102092268, -1.6514649391174387, -1.6300837002195934, -4.702143971119958, -5.073753658925202]\n";
            urProgram += "        Waypoint_8_p=p[-.354598300702, -.515773200685, .778640771563, 2.169375802760, 2.252912513065, -.000049133766]\n";
            urProgram += "        Waypoint_8_q=[-1.8924605079374517, -1.43845446527515, -1.5163607597351012, -1.7522131405272567, -4.7020238081561425, -5.071336094533109]\n";
            urProgram += "        movej(get_inverse_kin(firstPose_p, qnear=firstPose_q), a=gotoJointAccel, v=gotoJointSpeed)\n";
            urProgram += "        movej(get_inverse_kin(pre_p, qnear=pre_q), a=gotoJointAccel, v=gotoJointSpeed)\n";
            urProgram += "        movej(get_inverse_kin(Waypoint_3_p, qnear=Waypoint_3_q), a=gotoJointAccel, v=gotoJointSpeed)\n";
            urProgram += "        movej(get_inverse_kin(Waypoint_2_p, qnear=Waypoint_2_q), a=gotoJointAccel, v=gotoJointSpeed)\n";
            urProgram += "        movej(get_inverse_kin(Waypoint_4_p, qnear=Waypoint_4_q), a=gotoJointAccel, v=gotoJointSpeed)\n";
            urProgram += "        movej(get_inverse_kin(Waypoint_6_p, qnear=Waypoint_6_q), a=gotoJointAccel, v=gotoJointSpeed)\n";
            urProgram += "        movej(get_inverse_kin(Waypoint_1_p, qnear=Waypoint_1_q), a=gotoJointAccel, v=gotoJointSpeed)\n";
            urProgram += "        movej(get_inverse_kin(Waypoint_7_p, qnear=Waypoint_7_q), a=gotoJointAccel, v=gotoJointSpeed)\n";
            urProgram += "        movej(get_inverse_kin(Waypoint_5_p, qnear=Waypoint_5_q), a=gotoJointAccel, v=gotoJointSpeed)\n";
            urProgram += "        movej(get_inverse_kin(pre_p, qnear=pre_q), a=gotoJointAccel, v=gotoJointSpeed)\n";
            urProgram += "        movej(get_inverse_kin(firstPose_p, qnear=firstPose_q), a=gotoJointAccel, v=gotoJointSpeed)\n";
            urProgram += "        pickingProgramRunning = False\n";
            urProgram += "        sync()\n";

            // No movement
            urProgram += "      else:\n";
            urProgram += "        # textmsg(\"Unity controller: Stop 1\")\n";
            urProgram += "        if (not freedriveMode):\n";
            urProgram += "          stopj(2.5)\n";
            urProgram += "        end\n";
            urProgram += "        sync()\n";
            urProgram += "      end\n";

            urProgram += "      if ((message[7]-0.1 < 60.0) and (message[7]+0.1 > 60.0)):\n";
            urProgram += "        currentRepeat = maxRepeat\n";
            urProgram += "      else:\n";
            urProgram += "        global last_vec = move_vec\n";
            urProgram += "        currentRepeat = 0\n";
            urProgram += "      end\n";

            urProgram += "    else:\n";

            // If there has not been a new movement message, repeat the last one a couple of times, so that the robot does not stop between messages
            urProgram += "      if (currentRepeat < maxRepeat):\n";
            urProgram += "        # textmsg(\"Unity controller: Repeat move\")\n";

            // Joint movement
            urProgram += "        if (last_vec_is_rot):\n";
            urProgram += "          newJnt = [currentJointpos[0]+(last_vec[0]*safetyFactorJnt),currentJointpos[1]+(last_vec[1]*safetyFactorJnt),currentJointpos[2]+(last_vec[2]*safetyFactorJnt),currentJointpos[3]+(last_vec[3]*safetyFactorJnt),currentJointpos[4]+(last_vec[4]*safetyFactorJnt),currentJointpos[5]+(last_vec[5]*safetyFactorJnt)]\n";

            urProgram += "          if (checkJointLimits(newJnt)):\n";
            urProgram += string.Format("            speedj(last_vec, {0})\n", moveCommandParameters);
            urProgram += "          else:\n";
            urProgram += "            stopj(2.5)\n";
            urProgram += "            sync()\n";
            urProgram += "          end\n";

            // TCP movement
            urProgram += "        elif (last_vec_is_trn):\n";
            urProgram += "          newPos = p[currentTCPpos[0]+(last_vec[0]*safetyFactor),currentTCPpos[1]+(last_vec[1]*safetyFactor),currentTCPpos[2]+(last_vec[2]*safetyFactor),currentTCPpos[3]+(last_vec[3]*safetyFactor),currentTCPpos[4]+(last_vec[4]*safetyFactor),currentTCPpos[5]+(last_vec[5]*safetyFactor)]\n";

            urProgram += "          if (checkTCPimits(newPos)):\n";
            urProgram += "            pose_wrt_base = pose_trans(get_actual_tcp_pose(), p[last_vec[0],last_vec[1],last_vec[2],last_vec[3],last_vec[4],last_vec[5]])\n";
            urProgram += "            # mov_vec_tool = [pose_wrt_base[0]-currentTCPpos[0],pose_wrt_base[1]-currentTCPpos[1],pose_wrt_base[2]-currentTCPpos[2],pose_wrt_base[3]-currentTCPpos[3],pose_wrt_base[4]-currentTCPpos[4],pose_wrt_base[5]-currentTCPpos[5]]\n";
            urProgram += "            mov_vec_tool = [pose_wrt_base[0]-currentTCPpos[0],pose_wrt_base[1]-currentTCPpos[1],pose_wrt_base[2]-currentTCPpos[2],last_vec[3],last_vec[4],last_vec[5]]\n";
            urProgram += string.Format("            # speedl(last_vec, {0})\n", moveCommandParameters);
            urProgram += string.Format("            speedl(mov_vec_tool, {0})\n", moveCommandParameters);
            urProgram += "          else:\n";
            urProgram += "            stopj(2.5)\n";
            urProgram += "            sync()\n";
            urProgram += "          end\n";

            // No movement
            urProgram += "        else:\n";
            urProgram += "          if (not freedriveMode):\n";
            urProgram += "           stopj(2.5)\n";
            urProgram += "          end\n";
            urProgram += "          sync()\n";
            urProgram += "        end\n";

            urProgram += "        currentRepeat = currentRepeat + 1\n";

            urProgram += "      else:\n";
            urProgram += "        last_vec = [0.0,0.0,0.0,0.0,0.0,0.0]\n";
            urProgram += "        last_vec_is_rot = False\n";
            urProgram += "        last_vec_is_trn = False\n";
            urProgram += "        # textmsg(\"Unity controller: Stop 2\")\n";
            urProgram += "        if (not freedriveMode):\n";
            urProgram += "          stopj(2.5)\n";
            urProgram += "        end\n";
            urProgram += "        sync()\n";
            urProgram += "      end\n";

            urProgram += "    end\n";
            urProgram += "  end\n";

            urProgram += "  kill posThread\n";
            urProgram += "  kill movThread\n";
            urProgram += "  if (onRobotTFsensor):\n";
            urProgram += "    kill forThread\n";
            urProgram += "    kill forceThread\n";
            urProgram += "  end\n";
            urProgram += "  socket_close(socket_name=\"socket_0\")\n";
            urProgram += "  textmsg(\"Unity controller: \",\"Ended program\")\n";
            urProgram += "end\n";

        }
        #endregion

        /*private*/
        public void StartRobotControl(string t_robotIP, string t_localIP)
        {
            Debug.Log(" TruRobotConfig.LocalIP: " + TruRobotConfig.LocalIP);
            iPlocal = t_localIP;// TruRobotConfig.LocalIP;
            iProbot = t_robotIP;// TruRobotConfig.RobotIP;
            iPsensor = TruRobotConfig.SensorIP;

            robotPort = 41000 + random.Next(5, 5000);

            jointLimitsDeg = TruRobotConfig.JointLimits;
            for (int i = 0; i < TruRobotConfig.TCPLimitsT.Length; i++)
            {
                TCPLimits[i] = TruRobotConfig.TCPLimitsT[i];
            }
            for (int i = 0; i < TruRobotConfig.TCPLimitsR.Length; i++)
            {
                TCPLimits[i + TruRobotConfig.TCPLimitsR.Length] = TruRobotConfig.TCPLimitsR[i];
            }

            onRobotRG2 = TruRobotConfig.OnRobotRG2;
            onRobotTfSensor = TruRobotConfig.OnRobotTfSensor;
            isUR3 = TruRobotConfig.IsUR3;
            isESeries = TruRobotConfig.IsESeries;
            isSimulated = TruRobotConfig.IsSimulated;
            isRemote = TruRobotConfig.IsRemote;

            CreateRobotProgram();

            //StartSensorSocketClient();

            robotCurrentTime = System.DateTime.Now.Ticks;
            forceCurrentTime = System.DateTime.Now.Ticks;

            //StatusGUI.main.SetConnectionStatus(false);
            //StatusGUI.main.SetLimitStatus(true);

            Debug.Log("UR Program:\n" + urProgram);
            string progPath = System.IO.Path.Combine(Application.persistentDataPath, "lastUrProgram.urscript");
            System.IO.File.WriteAllText(progPath, urProgram);
            Debug.Log("Written program to " + progPath);
            //RunRobotProgram(urProgram);

            StartRobotSocketServer();
            StartForceSocketServer();
            StartCoroutine(CheckConnectionStatus());
        }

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
            robotPort = 41000 + random.Next(5, 5000);
            Init();

            TruRobotConfig.ForceLimit = forceLimit;

            TruRobotConfig.CollisionReactionTime = collisionReactionTime;
            TruRobotConfig.CollisionReactionSpeed = collisionReactionSpeed;
        }

        private void Start()
        {
            if (string.IsNullOrWhiteSpace(localIP)) {
                foreach (NetworkInterface netInterface in
    NetworkInterface.GetAllNetworkInterfaces()) {
                    Debug.Log("Name: " + netInterface.Name);
                    Debug.Log("Description: " + netInterface.Description);

                    IPInterfaceProperties ipProps = netInterface.GetIPProperties();

                    foreach (UnicastIPAddressInformation addr in ipProps.UnicastAddresses) {
                        var ip = addr.Address.MapToIPv4().ToString();
                        if (ip.Split(".").Length > 2 && ip.Split(".")[2] == "12") {
                            localIP = ip;
                            Debug.Log("Local IP is " + localIP);
                        }
                    }

                }
            }
            
            TruRobotConfig.RobotIP = robotIP;
            TruRobotConfig.LocalIP = localIP;
            TruRobotConfig.SensorIP = "";
            TruRobotConfig.JointLimits = new float[] { -360.0f, 360.0f, -360.0f, 360.0f, -360.0f, 360.0f, -360.0f, 360.0f, -360.0f, 360.0f, -360.0f, 360.0f };
            TruRobotConfig.TCPLimitsT = new int[] { -5000, 5000, -5000, 5000, -5000, 5000 };
            TruRobotConfig.TCPLimitsR = new float[] { -360.0f, 360.0f, -360.0f, 360.0f, -360.0f, 360.0f };  // Not sure if deg or rad, but should work like this in both cases
            TruRobotConfig.OnRobotRG2 = false;
            TruRobotConfig.OnRobotTfSensor = false;
            TruRobotConfig.IsUR3 = false;
            TruRobotConfig.IsESeries = true;
            TruRobotConfig.IsSimulated = !controlRealRobot;
            TruRobotConfig.IsRemote = false;
            URRobotManager.main.ConnectToURRobot(TruRobotConfig.RobotIP, TruRobotConfig.LocalIP = localIP);

            //StartCoroutine(StartRobotAfterOneFrame());
        }

        private IEnumerator StartRobotAfterOneFrame()
        {
            yield return new WaitForEndOfFrame();
            //StartRobotControl();

            testTaskShouldRun = true;
            System.Threading.Tasks.Task.Run(() =>
            {
                while (testTaskShouldRun)
                {
                    SendCommandMessageToRobot(0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f);  // For testing. This only causes no problems if we do not want to move the robot.
                }
            });
        }

        private void Update()
        {
            //float[] tcpmsg = {
            //    (float)URRobotState.CurrentState.cartesian.x,
            //    (float)URRobotState.CurrentState.cartesian.y,
            //    (float)URRobotState.CurrentState.cartesian.z,
            //    (float)URRobotState.CurrentState.cartesian.rX,
            //    (float)URRobotState.CurrentState.cartesian.rY,
            //    (float)URRobotState.CurrentState.cartesian.rZ };

            //WebRTCMessage.TCPState msg = new WebRTCMessage.TCPState();
            //msg.TCPstate = tcpmsg;
            //OneToManySenderTruPhysics.main.SendJsonToClients(msg);

#if SPACE_NAVIGATOR // TODO
            if (use6D)
            {
                posChange.x = -SpaceNavigator.Translation.z * TruRobotConfig.LinearFactor6D;
                posChange.y = SpaceNavigator.Translation.x * TruRobotConfig.LinearFactor6D;
                posChange.z = SpaceNavigator.Translation.y * TruRobotConfig.LinearFactor6D;

                // eulerAngles gives angles in (0°,360°). If we want to move in two different directions, we have to map that to (-180°,180°).
                Vector3 SNrotation = SpaceNavigator.Rotation.eulerAngles;
                SNrotation.x = (SNrotation.x > 180) ? SNrotation.x - 360 : SNrotation.x;
                SNrotation.y = (SNrotation.y > 180) ? SNrotation.y - 360 : SNrotation.y;
                SNrotation.z = (SNrotation.z > 180) ? SNrotation.z - 360 : SNrotation.z;

                rotChange.x = -SNrotation.z * Mathf.Deg2Rad * TruRobotConfig.RotateFactor6D; 
                rotChange.y = SNrotation.x * Mathf.Deg2Rad * TruRobotConfig.RotateFactor6D;
                rotChange.z = SNrotation.y * Mathf.Deg2Rad * TruRobotConfig.RotateFactor6D;

                SendCommandMessageToRobot(string.Format("({0},{1},{2},{3},{4},{5},0.0)",
                posChange[0].ToString("F6", System.Globalization.CultureInfo.InvariantCulture),
                posChange[1].ToString("F6", System.Globalization.CultureInfo.InvariantCulture),
                posChange[2].ToString("F6", System.Globalization.CultureInfo.InvariantCulture),
                rotChange[0].ToString("F6", System.Globalization.CultureInfo.InvariantCulture),
                rotChange[1].ToString("F6", System.Globalization.CultureInfo.InvariantCulture),
                rotChange[2].ToString("F6", System.Globalization.CultureInfo.InvariantCulture)));
            }
#endif
        }

        private void OnApplicationQuit()
        {
            CloseSocket();
        }

        public void CloseSocket()
        {
            testTaskShouldRun = false;
            StopSocketServer(true);

            MakeSureThreadIsDead(socketRobotServerThread);
            MakeSureThreadIsDead(socketForceServerThread);
            MakeSureThreadIsDead(jointValueThread);
        }

        private void MakeSureThreadIsDead(System.Threading.Thread thread)
        {
            if (thread != null)
            {
                Debug.Log("Aborting thread " + thread.Name);
                thread.Abort();
            }
        }

        private IEnumerator CheckConnectionStatus()
        {
            yield return new WaitForSeconds(5f);
            while (true)
            {

                receivedMessage = false;
                yield return new WaitForSeconds(2f);
                if (reconnectionAttemptRunning)
                {
                    reconnectTime++;
                    if (reconnectTime > reconnectTimeout)
                    {
                        reconnectionAttemptRunning = false;
                    }
                }

                if (!Connected || !receivedMessage)
                {

                    if (!reconnectionAttemptRunning && autoReconnect)
                    {
                        Debug.Log("Trying to reconnect");
                        reconnectionAttemptRunning = true;

                        StopSocketServer(true);
                        yield return new WaitForSeconds(10f);
                        StartRobotControl(URRobotManager.main.robotip, URRobotManager.main.localiP);
                        yield return new WaitForSeconds(10f);
                        //if (robotNetworkStream != null)
                        //{
                        //    robotNetworkStream.Close();
                        //}
                        //if (robotServerSocket != null)
                        //{
                        //    robotServerSocket.Close();
                        //}
                        //robotServerSocket = null;
                        //StopRobotSocketWriteThread();
                        //StopForceSocketWriteThread();
                        //StopRobotSocketReadThread();
                        //
                        //RunRobotProgram(urProgram);
                        //StartRobotSocketServer();
                        //StartForceSocketServer();

                        reconnectTime = 0;
                    }
                }
                else
                {
                    //StatusGUI.main.SetConnectionStatus(true);
                    reconnectionAttemptRunning = false;
                }
            }
        }

        public void RunRobotProgram(string command)
        {
            try
            {

                TcpClient client = new System.Net.Sockets.TcpClient(iProbot, 30002);
                NetworkStream s = client.GetStream();

                StreamWriter sw = new StreamWriter(s);
                sw.AutoFlush = true;

                sw.WriteLine(command);

                s.Close();
                client.Close();
            }
            catch (System.Exception e)
            {
                Debug.Log("RunRobotProgram error: " + e);
            }

        }

        private void StartRobotSocketServer()
        {
            StartRobotSocketWriteThread();
        }

        private void StartForceSocketServer()
        {
            if (onRobotTfSensor)
            {
                StartForceSocketWriteThread();
            }
        }

        private void SocketRobotServerThread()
        {
            Debug.Log("Socket Robot Server Thread started");

            IPAddress ipAddress = IPAddress.Parse(iPlocal);

            // Establish the local endpoint for the socket.  
            IPEndPoint localEndPoint = new IPEndPoint(ipAddress, robotPort);
            Debug.Log(string.Format("Robot: IPEndPoint: {0}", localEndPoint.ToString()));
            try
            {
                // Create a TCP/IP socket.  
                //Socket listener = new Socket(ipAddress.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                robotListener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                robotListener.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, 1);

                // Bind the socket to the local endpoint and
                // listen for incoming connections. 
                robotListener.Bind(localEndPoint);
                robotListener.Listen(1);

                Debug.Log("Robot: Waiting for connections.");
                // Program is suspended while waiting for an incoming connection.
                Socket handler = robotListener.Accept();

                Debug.Log(string.Format("Robot: Connected: {0}", handler.RemoteEndPoint));

                robotNetworkStream = new NetworkStream(handler);
                robotSocketWrite = new StreamWriter(robotNetworkStream)
                {
                    AutoFlush = true // enable automatic flushing
                };
                robotSocketRead = new StreamReader(robotNetworkStream);

                robotServerSocket = handler;
            }
            catch (System.Threading.ThreadAbortException e)
            {
                Debug.Log("Robot: Socket connection aborted. " + e.Message);
                robotServerSocket = null;
            }
            catch (System.Exception e)
            {
                Debug.LogError("Robot: Exception from socket connection: " + e.Message);
                robotServerSocket = null;
            }

            if (robotServerSocket != null)
            {
                StartSocketReadThread();
                Debug.Log("Socket Robot Server running");
            }


        }

        private void SocketForceServerThread()
        {
            Debug.Log("Socket Force Server Thread started");

            IPAddress ipAddress = IPAddress.Parse(iPlocal);

            // Establish the local endpoint for the socket.  
            IPEndPoint localEndPoint = new IPEndPoint(ipAddress, robotPortForce);
            Debug.Log(string.Format("Force: IPEndPoint: {0}", localEndPoint.ToString()));
            try
            {
                // Create a TCP/IP socket.  
                //Socket listener = new Socket(ipAddress.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                forceListener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                forceListener.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, 1);

                // Bind the socket to the local endpoint and
                // listen for incoming connections. 
                forceListener.Bind(localEndPoint);
                forceListener.Listen(1);

                Debug.Log("Force: Waiting for connections.");
                // Program is suspended while waiting for an incoming connection.
                Socket handler = forceListener.Accept();

                Debug.Log(string.Format("Force: Connected: {0}", handler.RemoteEndPoint));

                forceNetworkStream = new NetworkStream(handler);
                forceSocketWrite = new StreamWriter(forceNetworkStream)
                {
                    AutoFlush = true // enable automatic flushing
                };

                forceServerSocket = handler;
            }
            catch (System.Threading.ThreadAbortException e)
            {
                Debug.Log("Force: Socket connection: " + e.Message);
                forceServerSocket = null;
            }
            catch (System.Exception e)
            {
                Debug.LogError("Force: Exception from socket connection: " + e.Message);
                forceServerSocket = null;
            }

            Debug.Log("Socket Force Server running");
        }

        public void SetTCP(float[] f)
        {
            Debug.Log(string.Format("Set TCP position: ({0},{1},{2},{3},{4},{5})",
             f[0].ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
             f[1].ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
             f[2].ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
             f[3].ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
             f[4].ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
             f[5].ToString("F5", System.Globalization.CultureInfo.InvariantCulture)));
            SendCommandMessageToRobot(f[0], f[1], f[2], f[3], f[4], f[5], 60.0f);
        }

        public void SetJoints(float[] f) {
            Debug.Log(string.Format("Set Joints: ({0},{1},{2},{3},{4},{5})",
             f[0].ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
             f[1].ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
             f[2].ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
             f[3].ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
             f[4].ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
             f[5].ToString("F5", System.Globalization.CultureInfo.InvariantCulture)));
            SendCommandMessageToRobot(f[0], f[1], f[2], f[3], f[4], f[5], 65.0f);
        }


        public void SetSmoothPosition(float[] f, int index) {
            SendCommandMessageToRobot(f[0], f[1], f[2], f[3], f[4], f[5], 1000.0f + index);
        }
        public void GoToSmooth(int count) {
            SendCommandMessageToRobot((float)count, 0,0,0,0,0, 1100.0f);
        }

        public void SetTCPBlend(float[] f, int index)
        {
            Debug.Log(string.Format("Set TCP Blend position: ({0},{1},{2},{3},{4},{5}), index: {6}",
             f[0].ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
             f[1].ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
             f[2].ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
             f[3].ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
             f[4].ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
             f[5].ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
             index));
            SendCommandMessageToRobot(f[0], f[1], f[2], f[3], f[4], f[5], 70.0f + index);
        }

        public void RunSetTCPBlend()
        {
            Debug.Log("RunSetTCPBlend");
            SendCommandMessageToRobot(0,0,0,0,0,0, 85.0f);
        }

        public void SetDigitalIo(UrDigitalOut urDo, bool value)
        {
            SendCommandMessageToRobot(urDo.msgIndex, (value ? 10.0f : -10.0f), 0.0f, 0.0f, 0.0f, 0.0f, 2000.0f, false);
            Debug.Log("urDo.msgIndex:" + urDo.msgIndex);
        }

        public void SetPayLoad(float mass, Vector3 t_centerGravity)
        {
            SendCommandMessageToRobot(mass, t_centerGravity.x, t_centerGravity.y, t_centerGravity.z, 0.0f, 0.0f, 105.0f, false);
        }

        public void StopRobot()
        {
            SendCommandMessageToRobot(0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 115.0f, false);
        }

        public void RunPickupDispences(bool ispickup)
        {
            if (ispickup)
                SendCommandMessageToRobot(0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 210.0f, false);
            else
                SendCommandMessageToRobot(0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 220.0f, false);
        }

        /// <summary>
        /// Sends a command to the robot. A command consists of six numbers and a seventh number (fCmd), that determines the meaning of the command.
        ///
        /// <para>fCmd = 0.0 : TCP movement.    The six numbers are a pose-change vector (position/rotation) for the TCP. The robot will move the TCP in the direction of this vector.</para>
        /// <para>fCmd = 10.0: Joint movement.  The six numbers are a joint-change vector. The robot will move each joint in the direction given by the vector.</para>
        /// <para>fCmd = 20.0: Open gripper.    The robot will open the gripper. The six numbers are ignored.</para>
        /// <para>fCmd = 30.0: Close gripper.   The robot will close the gripper. The six numbers are ignored.</para>
        /// <para>fCmd = 40.0: Turn off limits. The robot will not stop at the tcp or joint limits. This means it might cause a protective stop. The six numbers are ignored.</para>
        /// <para>fCmd = 50.0: Turn on limits.  The robot will stop at the tcp and joint limits. The six numbers are ignored.</para>
        /// <para>fCmd = 60.0: Set TCP.         The robot will move to the TCP given by the six numbers.</para>
        /// </summary>
        /// <param name="f1"></param>
        /// <param name="f2"></param>
        /// <param name="f3"></param>
        /// <param name="f4"></param>
        /// <param name="f5"></param>
        /// <param name="f6"></param>
        /// <param name="fCmd"></param>
        public void SendCommandMessageToRobot(float f1, float f2, float f3, float f4, float f5, float f6, float fCmd, bool dbgOut=false)
        {
            SendCommandMessageToRobot(string.Format("({0},{1},{2},{3},{4},{5},{6})",
            f1.ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
            f2.ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
            f3.ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
            f4.ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
            f5.ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
            f6.ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
            fCmd.ToString("F5", System.Globalization.CultureInfo.InvariantCulture)), dbgOut);
        }

        // Sends a command to the robot.
        // A command is a string containing 7 floats, comma separated and in parentheses.
        // Example:
        // "(1.2,3.4,5.6,0.0,0.0,0.0,0.0)"
        private void SendCommandMessageToRobot(string poseVector, bool dbgOut = false)
        {
            if (robotServerSocket != null)
            {   
                // Don't send messages to the robot as fast as possible, or it won't be able to process them all
                //float timeDiff = (System.DateTime.Now.Ticks - robotCurrentTime) / 10000000.0f; // 1 second is ten million ticks. One tick is 100 nanoseconds.

                //if (timeDiff >= messageTimeLimit)
                //{
                //    robotCurrentTime = System.DateTime.Now.Ticks;
                //    robotSocketWrite.WriteLine(poseVector);
                //}
                float timeDiff = (System.DateTime.Now.Ticks - robotCurrentTime) / 10000000.0f; // 1 second is ten million ticks. One tick is 100 nanoseconds.

                while (timeDiff < messageTimeLimit)
                {
                    timeDiff = (System.DateTime.Now.Ticks - robotCurrentTime) / 10000000.0f;
                    System.Threading.Thread.Sleep(10);
                }
                robotCurrentTime = System.DateTime.Now.Ticks;
                robotSocketWrite.WriteLine(poseVector);

                if (dbgOut)
                {
                    Debug.Log("to Rob: " + poseVector);
                }
            }
        }

        /// <summary>
        /// Sends a vector of floats to the robot, that the robot then interprets as the current sensor values of a force/torque sensor. Currently only works when the TruRobotConfig.OnRobotTfSensor option is turned on.
        /// </summary>
        /// <param name="forceX"></param>
        /// <param name="forceY"></param>
        /// <param name="forceZ"></param>
        /// <param name="torqueX"></param>
        /// <param name="torqueY"></param>
        /// <param name="torqueZ"></param>
        public void SendForceMessageToRobot(float forceX, float forceY, float forceZ, float torqueX, float torqueY, float torqueZ)
        {
            SendForceMessageToRobot(string.Format("({0},{1},{2},{3},{4},{5}, 60.0)",
                         forceX.ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
                         forceY.ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
                         forceZ.ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
                         torqueX.ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
                         torqueY.ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
                         torqueZ.ToString("F5", System.Globalization.CultureInfo.InvariantCulture)));
        }

        private void SendForceMessageToRobot(string forceMessage)
        {
            if (forceServerSocket != null)
            {
                // Don't send messages to the robot as fast as possible, or it won't be able to process them all
                float timeDiff = (System.DateTime.Now.Ticks - forceCurrentTime) / 10000000.0f; // 1 second is ten million ticks. One tick is 100 nanoseconds.

                if (timeDiff >= messageTimeLimit)
                {
                    //Debug.Log(forceMessage);
                    forceCurrentTime = System.DateTime.Now.Ticks;
                    forceSocketWrite.WriteLine(forceMessage);
                }
            }
        }

        private void StopSocketServer(bool stopURProgram)
        {
            if (stopURProgram)
            {
                SendCommandMessageToRobot("(-1000001.0,0.0,0.0,0.0,0.0,0.0,0.0)");
            }

            if (robotNetworkStream != null)
            {
                robotNetworkStream.Close();
            }

            if (robotServerSocket != null)
            {
                if (robotServerSocket.Connected)
                {
                    robotServerSocket.Shutdown(SocketShutdown.Both);
                }
                robotServerSocket.Close();
                robotServerSocket = null;
            }

            StopRobotSocketWriteThread();
            StopForceSocketWriteThread();
            StopRobotSocketReadThread();

            //StatusGUI.main.SetConnectionStatus(false);

            Debug.Log("Disconnected.");
        }

        private void ReadFromSocketThread()
        {
            readThreadCount++;
            Debug.Log("Read Thread " + readThreadCount + " started.");
            while (continueRobotRead)
            {
                if (robotSocketRead != null)
                {
                    string[] robotMessageParts = null;
                    //try
                    {
                        //if (socketRead.Peek() > -1) For some reason Peek is -1 even if there is stuff on the socket? Was not like this yesterday!?!???!?????!?!?!?!? Is this the fault of .NET 4.x?
                        {
                            string message = "";
                            try
                            {
                                message = robotSocketRead.ReadLine();

                            }
                            catch (System.Exception e)
                            {
                                Debug.Log("ReadFromSocketThread error from robotSocketRead.ReadLine: " + e);
                            }

                            if (!string.IsNullOrEmpty(message))
                            {
                                try
                                {
                                    robotMessageParts = message.TrimStart('[').TrimEnd(']').Split(',');

                                    // Message types:
                                    //  0.0: joint states
                                    // 10.0: tcp position
                                    // 20.0: tcp forces
                                    if (robotMessageParts.Length == 7)
                                    {
                                        receivedMessage = true;
                                        float messageTypeNumber = float.Parse(robotMessageParts[0], System.Globalization.CultureInfo.InvariantCulture);

                                        for (int i = 1; i < robotMessageParts.Length; i++)
                                        {
                                            messageValues[i - 1] = float.Parse(robotMessageParts[i], System.Globalization.CultureInfo.InvariantCulture); // InvariantCulture sets the decimal separator to '.'. Otherwise it depends on the current keyboard language setting, apparently? Which means that the dot may be ignored when parsing (because the parse function expects a ','), and the virtual robot starts to do funny dances.
                                        }
                                        if (messageValues.Length == 6)
                                        {
                                            if ((messageTypeNumber - 0.1 < 0.0) && (messageTypeNumber + 0.1 > 0.0))
                                            {
                                                System.Array.Copy(messageValues, JointState, 6);
                                            }
                                            else if ((messageTypeNumber - 0.1 < 10.0) && (messageTypeNumber + 0.1 > 10.0))
                                            {
                                                System.Array.Copy(messageValues, TcpPos, 6);
                                            }
                                            else if ((messageTypeNumber - 0.1 < 20.0) && (messageTypeNumber + 0.1 > 20.0))
                                            {
                                                System.Array.Copy(messageValues, TcpForces, 6);
                                            }
                                            else if ((messageTypeNumber - 0.1 < 30.0) && (messageTypeNumber + 0.1 > 30.0))
                                            {
                                                pickingProgramIsRunning = messageValues[0] > 0.0;
                                                commandIsRunning = messageValues[1] > 0.0;
                                            }
                                        }
                                        else
                                        {
                                            Debug.Log("ReadFromSocketThread length message is not right format mesg: " + message);
                                        }
                                    }
                                    else
                                    {
                                        Debug.Log("ReadFromSocketThread length message is not right format mesg: " + message);
                                    }
                                    
                                }
                                catch (System.Exception e)
                                {
                                    Debug.Log("Error in message: message : " + message + " error: " + e);
                                }
                                
                                /*
                                if (robotMessageParts != null)
                                {
                                    string moreError = "robotMessageParts = ";
                                    foreach (string msgPart in robotMessageParts)
                                    {
                                        moreError += msgPart + " ";
                                    }
                                    Debug.Log(moreError);
                                }
                                */
                                robotSocketRead.DiscardBufferedData(); // We don't really care about old messages, we only want to process the newest ones
                            }
                        }
                    }
                    //catch (System.Threading.ThreadAbortException e)
                    //{
                    //    Debug.Log("Read Thread " + readThreadCount + ", Socket read: " + e.Message);
                    //    StopRobotSocketReadThread();
                    //}
                    //catch (System.ObjectDisposedException)
                    //{
                    //    StopRobotSocketReadThread();
                    //}
                    //catch (System.Exception e)
                    //{
                    //    string moreError = "";
                    //    if (robotMessageParts != null)
                    //    {
                    //        moreError = "robotMessageParts = ";
                    //        foreach (string msgPart in robotMessageParts)
                    //        {
                    //            moreError += msgPart + " ";
                    //        }
                    //    }
                    //    else
                    //    {
                    //        moreError = "robotMessageParts == null";
                    //    }
                    //    Debug.Log("Read Thread " + readThreadCount + ", Socket read exception, " + e.GetType() + ": " + e.Message + ". Even more errors: " + moreError);
                    //
                    //    if(!e.GetType().IsAssignableFrom(typeof(System.FormatException)))
                    //        StopRobotSocketReadThread();
                    //}
                }
            }
            Debug.Log("Read Thread " + readThreadCount + " stopped");
        }

        private void StartRobotSocketWriteThread()
        {
            Debug.Log("Starting thread for robot write connection");
            //continueWrite = true;
            socketRobotServerThread = new System.Threading.Thread(new System.Threading.ThreadStart(SocketRobotServerThread));
            socketRobotServerThread.Name = "socketRobotServerThread";
            socketRobotServerThread.Start();
        }

        private void StartForceSocketWriteThread()
        {
            Debug.Log("Starting thread for force write connection");
            //continueWrite = true;
            socketForceServerThread = new System.Threading.Thread(new System.Threading.ThreadStart(SocketForceServerThread));
            socketForceServerThread.Name = "socketForceServerThread";
            socketForceServerThread.Start();
        }

        private void StartSocketReadThread()
        {
            Debug.Log("Starting thread for robot read connection");
            continueRobotRead = true;
            jointValueThread = new System.Threading.Thread(new System.Threading.ThreadStart(ReadFromSocketThread));
            jointValueThread.Name = "jointValueThread";
            jointValueThread.Start();
        }

        private void StopRobotSocketWriteThread()
        {
            Debug.Log("Stopping thread for robot write connection");
            //continueWrite = false;
            if (socketRobotServerThread != null)
            {
                socketRobotServerThread.Abort(); // no choice but to abort, because when this thread needs to be terminated, it will very likely be in a blocking wait for the robot connection
            }
        }

        private void StopForceSocketWriteThread()
        {
            if (onRobotTfSensor)
            {
                Debug.Log("Stopping thread for force write connection");
                //continueWrite = false;
                if (socketForceServerThread != null)
                {
                    socketForceServerThread.Abort(); // no choice but to abort, because when this thread needs to be terminated, it will very likely be in a blocking wait for the robot connection
                }
            }
        }

        private void StopRobotSocketReadThread()
        {
            Debug.Log("Stopping thread for robot read connection");
            //URRobotState.jointInfoReady = false;
            //URRobotState.tcpInfoReady = false;
            continueRobotRead = false;
            //jointValueThread.Abort();
        }

        public void SetUse6D(bool state)
        {
            use6D = state;
        }

        public void SetLinearFactor(float linF)
        {
            TruRobotConfig.LinearFactor = linF;
            TruRobotConfig.LinearFactor6D = linF;
        }

        public void SetRotationFactor(float rotF)
        {
            TruRobotConfig.RotateFactor = rotF;
            TruRobotConfig.RotateFactor6D = rotF;
        }
    }

    public class UrDigitalOut
    {
        public readonly string name;
        public readonly byte index;
        public readonly float msgIndex;
        public readonly DigitalIoType type;

        private UrDigitalOut(string name, byte index, DigitalIoType type)
        {
            this.name = name;
            this.index = index;
            this.msgIndex = index * 10.0f; // This just needs to be some float that is different from all the other floats
            switch (type)
            {
                case DigitalIoType.Standard:
                    this.msgIndex = index * 10.0f; // This just needs to be some float that is different from all the other floats
                    break;
                case DigitalIoType.Tool:
                    this.msgIndex = index * 10.0f + 1000; // This just needs to be some float that is different from all the other floats
                    break;
                case DigitalIoType.Configurable:
                    this.msgIndex = index * 10.0f + 2000; // This just needs to be some float that is different from all the other floats
                    break;
            }
            this.type = type;
        }

        public static UrDigitalOut Standard_0() { return new UrDigitalOut("digital_out[0]", 0, DigitalIoType.Standard); }
        public static UrDigitalOut Standard_1() { return new UrDigitalOut("digital_out[1]", 1, DigitalIoType.Standard); }
        public static UrDigitalOut Standard_2() { return new UrDigitalOut("digital_out[2]", 2, DigitalIoType.Standard); }
        public static UrDigitalOut Standard_3() { return new UrDigitalOut("digital_out[3]", 3, DigitalIoType.Standard); }
        public static UrDigitalOut Standard_4() { return new UrDigitalOut("digital_out[4]", 4, DigitalIoType.Standard); }
        public static UrDigitalOut Standard_5() { return new UrDigitalOut("digital_out[5]", 5, DigitalIoType.Standard); }
        public static UrDigitalOut Standard_6() { return new UrDigitalOut("digital_out[6]", 6, DigitalIoType.Standard); }
        public static UrDigitalOut Standard_7() { return new UrDigitalOut("digital_out[7]", 7, DigitalIoType.Standard); }
        public static UrDigitalOut Tool_0() { return new UrDigitalOut("tool_out[0]", 0, DigitalIoType.Tool); }
        public static UrDigitalOut Tool_1() { return new UrDigitalOut("tool_out[1]", 1, DigitalIoType.Tool); }
        public static UrDigitalOut Configurable_0() { return new UrDigitalOut("config_out[0]", 0, DigitalIoType.Configurable); }
        public static UrDigitalOut Configurable_1() { return new UrDigitalOut("config_out[1]", 1, DigitalIoType.Configurable); }
        public static UrDigitalOut Configurable_2() { return new UrDigitalOut("config_out[2]", 2, DigitalIoType.Configurable); }
        public static UrDigitalOut Configurable_3() { return new UrDigitalOut("config_out[3]", 3, DigitalIoType.Configurable); }
        public static UrDigitalOut Configurable_4() { return new UrDigitalOut("config_out[4]", 4, DigitalIoType.Configurable); }
        public static UrDigitalOut Configurable_5() { return new UrDigitalOut("config_out[5]", 5, DigitalIoType.Configurable); }
        public static UrDigitalOut Configurable_6() { return new UrDigitalOut("config_out[6]", 6, DigitalIoType.Configurable); }
        public static UrDigitalOut Configurable_7() { return new UrDigitalOut("config_out[7]", 7, DigitalIoType.Configurable); }

        public static readonly List<UrDigitalOut> available = new List<UrDigitalOut>()
        {
            Standard_0(),
            Standard_1(),
            Standard_2(),
            Standard_3(),
            Standard_4(),
            Standard_5(),
            Standard_6(),
            Standard_7(),
            Tool_0(),
            Tool_1(),
            Configurable_0(),
            Configurable_1(),
            Configurable_2(),
            Configurable_3(),
            Configurable_4(),
            Configurable_5(),
            Configurable_6(),
            Configurable_7()
        };
    }

    public enum DigitalIoType { Standard, Tool, Configurable }
}