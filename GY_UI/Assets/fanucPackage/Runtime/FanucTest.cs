using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using FanucRemoteLib;
using UnderAutomation.Fanuc;
using UnderAutomation.Fanuc.Telnet;
using UnderAutomation.Fanuc.Common;
using UnityEngine;
using System;
using UnityEngine.Profiling;


public class FanucTest : MonoBehaviour
{
    private FanucConnection fc = null;
    private FanucConnection.CartesianPosition orig;
    private int sequence = 1;

    public bool keepMoving = false;
    public Vector3 posChange, rotChange, SNrotation;

    private readonly object sequenceLock = new object();

    private bool output1 = false;
    private bool output2 = false;

    public string ip = "192.168.1.100";

    public string _programName { get { return programName; } set { programName = value; } }
    public string programName;
    public bool reset;
    public bool _run { get { return run; } set { run = value; } }
    public bool run;
    public bool pause;
    public bool resume;
    public bool abort;

    public bool abortALL;

    FanucRobot robot;

    public Vector3 TCPposition;
    public Vector3 TCProtation;
    public TpCoordinates tpCoordinates;

    public FanucJoint[] modelJoints;
    public double[] joints;

    public Transform tcp;

    public Vector3 spaceLinearInput;
    public Vector3 spaceAngularInput;

    [SerializeField] private float _linearThreshold6d;
    [SerializeField] private float _rotationThreshold6d;

    private DateTime _move6dStoppedTime;
    private TimeSpan _move6dActivityLimit = TimeSpan.FromSeconds(1);
    private bool _move6dInputStopped = false;
    public int currentLine;
    public bool succeed;
    public UnderAutomation.Fanuc.Common.TaskStatus status;
    private void Start()
    {
        TelnetConnectParameters telnet = new UnderAutomation.Fanuc.Common.TelnetConnectParameters();
        telnet.TelnetKclPassword = "Banana";
        FtpConnectParameters ftp = new UnderAutomation.Fanuc.Common.FtpConnectParameters();
        ftp.FtpUser = "";
        ftp.FtpPassword = "ADMIN";
        SnpxConnectParameters spnx = new UnderAutomation.Fanuc.Common.SnpxConnectParameters();
        spnx.Enable = true;
        robot = new FanucRobot();
        robot.Connect(new ConnectionParameters() { Address = ip, PingBeforeConnect = true, Telnet = telnet, Ftp = ftp, Snpx = spnx });
        robot.Telnet.TpCoordinatesReceived += Telnet_TpCoordinatesReceived;
        robot.Telnet.RawDataReceived += Telnet_RawDataReceived;
        robot.Telnet.CommandReceived += Telnet_CommandReceived;
        robot.Telnet.MessageReceived += Telnet_MessageReceived;
        StartCoroutine(RunTest());
        updateThread = new Thread(UpdateInfo);
        updateThread.Start();
    }
    Thread updateThread;
    void UpdateInfo() {
        while (true) {
            try {
                Debug.Log("robot.Snpx.Connected " + robot.Snpx.Connected);
                Profiler.BeginSample("Fanuc");
                joints = robot.Snpx.CurrentPosition.ReadWorldPosition().JointsPosition.Values;
                GetCurrentPoseResult pose = robot.Telnet.GetCurrentPose();
                Profiler.EndSample();

                tpCoordinates = robot.Telnet.TpCoordinates;
                TCPposition = new Vector3((float)pose.Position.X, (float)pose.Position.Y, (float)pose.Position.Z) * 0.001f;
                TCProtation = Quaternion.Euler(new Vector3((float)pose.Position.W, (float)pose.Position.P, (float)pose.Position.R)).eulerAngles;
                Thread.Sleep(10);
            }catch(Exception e) {
                Debug.LogException(e);
            }
        }
    }

    private void Update() {
       
        for (int i = 0; i < modelJoints.Length; i++) {
            modelJoints[i].angle = (float)joints[i];
        }
        

        if (reset) {

            reset = false;
            // Reset alarms
            robot.Telnet.Reset();

        }
        if (run)
        {
            run = false;
             robot.Telnet.Run(programName);
            //StartCoroutine(CallProgram(programName));
        }
        if (pause)
        {
            pause = false;
            robot.Telnet.Pause(programName);

        }
        if (resume)
        {
            resume = false;
            robot.Telnet.Continue(programName);
        }
        if (abort)
        {
            abort = false;
            robot.Telnet.Abort(programName, force: true);
        }
        if (abortALL)
        {
            abortALL = false;
            robot.Telnet.AbortAll(force: true);
        }
    }
    private void Telnet_MessageReceived(object sender, MessageReceivedEventArgs e) {
        Debug.Log(e.Message + " " + sender);
    }

    private void Telnet_CommandReceived(object sender, KclCommandReceived e) {
        Debug.Log(e + " " + sender);
    }

    private void Telnet_RawDataReceived(object sender, RawDataReceivedEventArgs e) {
        Debug.Log(e + " " + sender);
    }

    private void Telnet_TpCoordinatesReceived(object sender, TpCoordinatesReceivedEventArgs e) {
        Debug.Log(e.Coord + " " + sender);
    }
    
    
    public void SetManualMove(Vector3 lin, Vector3 rot) {
        spaceLinearInput = lin;
        spaceAngularInput = rot;
        
    }

    public void PlayProgram(string programName) {
        Debug.Log("Play Program");
        this.programName = programName;
        robot.Telnet.Run(programName);
    }
    public void StopProgram() {
        Debug.Log("Stop Program");
        robot.Telnet.AbortAll();
    }


    private void OnApplicationQuit()
    {
        updateThread?.Abort();
        keepMoving = false;
        if (fc != null)
        {
            Dictionary<string, object> abort = fc.SendCommand("FRC_Abort");
            PrintDict(abort, "Abort");

            fc.Disconnect();
        }
        robot.Disconnect();

        Debug.Log("Bye!");
    }

    private void CheckFor6dInput()
    {
        // 6D input started?
        if (spaceLinearInput.magnitude > _linearThreshold6d || spaceAngularInput.magnitude > _rotationThreshold6d)
        {
            _move6dInputStopped = false;
            if (!keepMoving)
            {
                keepMoving = true;
                StartCoroutine(StartMove6d());
            }
        }
        // 6D input stopped?
        else if (!_move6dInputStopped && TCPposition.magnitude < _linearThreshold6d && TCProtation.magnitude < _rotationThreshold6d)
        {
            _move6dInputStopped = true;
            _move6dStoppedTime = DateTime.Now;
        }

        // 6D input stopped for long enough?
        if (_move6dInputStopped && (DateTime.Now - _move6dStoppedTime) > _move6dActivityLimit)
        {
            keepMoving = false;
            _move6dInputStopped = false;
        }
    }

    public void ToggleManualMove()
    {
        if (!keepMoving)
        {
            StartCoroutine(StartMove6d());
        }
        else
        {
            keepMoving = false;
        }
    }

    public void StartManualMove()
    {
        if (!keepMoving)
        {
            StartCoroutine(StartMove6d());
        }
    }

    public void StopManualMove()
    {
        keepMoving = false;
    }

   

    public IEnumerator ToggleOutput1()
    {
        string programName;

        output1 = !output1;

        if (output1)
        {
            programName = "RO1ON";
        }
        else
        {
            programName = "RO1OFF";
        }

        yield return CallProgram(programName);
    }

    public IEnumerator ToggleOutput2()
    {
        string programName;

        output2 = !output2;

        if (output2)
        {
            programName = "RO2ON";
        }
        else
        {
            programName = "RO2OFF";
        }

        yield return CallProgram(programName);
    }

    public IEnumerator ResetError()
    {
        Task task = ResetErrorTask();
        yield return new WaitUntil(() => { return task.IsCompleted; });
    }

    private Task ResetErrorTask()
    {
        return Task.Run(() =>
        {
            Dictionary<string, object> reset = fc.SendCommand("FRC_Reset");
            PrintDict(reset, "Reset");
        });
    }

    private IEnumerator StartMove6d()
    {
        keepMoving = true;

        StartCoroutine(Move6d());

        while (keepMoving)
        {
            Vector3 linearVector = tcp.TransformDirection(spaceLinearInput);
            //Vector3 angularVector = tcp.TransformDirection(spaceAngularInput);

            //new Vector3(spaceInput.y, -spaceInput.x, -spaceInput.z)
            posChange.x = -linearVector.x;
            posChange.y = -linearVector.z;
            posChange.z = linearVector.y;


            rotChange.x = spaceAngularInput.x * Mathf.Deg2Rad;
            rotChange.y = spaceAngularInput.z * Mathf.Deg2Rad;
            rotChange.z = spaceAngularInput.y * Mathf.Deg2Rad;

            yield return new WaitForEndOfFrame();
        }

        //StartCoroutine(Move(new Vector3(0, 0, -10)));
        //yield return new WaitForSecondsRealtime(1);
        yield return MoveStop();
    }

    private IEnumerator RunTest()
    {
        yield return new WaitForEndOfFrame();
        Task testTask = ConnectToRobot();

        yield return new WaitUntil(() => { return testTask.IsCompleted; });
    }

    static void PrintDict(Dictionary<string, object> dict, string name)
    {
        if (dict != null)
        {
            Debug.Log($"{name}: {string.Join(" ", dict)}");
        }
        else
        {
            Debug.Log($"{name}: dict empty");
        }
    }

    private IEnumerator MovePos(FanucConnection.CartesianPosition pos)
    {
        Task task = MovePosTask(pos);
        yield return new WaitUntil(() => { return task.IsCompleted; });
    }

    private Task MovePosTask(FanucConnection.CartesianPosition pos)
    {
        return Task.Run(() =>
        {
            lock (sequenceLock)
            {
                try {
                    Dictionary<string, object> movelast = fc.SendInstruction("FRC_LinearMotion",
                    new Dictionary<string, object>() {
                    { "SequenceID", sequence  } ,
                    { "Configuration", pos.configuration  } ,
                    { "Position", pos.position  } ,
                    { "SpeedType", "mSec" } ,
                    { "Speed", 500  } ,
                    { "TermType", "FINE"  } ,
                    { "TermValue", 0  } ,
                    }, true);
                    PrintDict(movelast, $"Move {sequence}");
                } catch (Exception e) {
                    Debug.LogException(e);
                    } finally {
                    sequence++;
                }
            }

            Thread.Sleep(1000);
        });
    }

    private IEnumerator Move6d()
    {
        keepMoving = true;
        Task task = Move6dTask();
        yield return new WaitUntil(() => { return task.IsCompleted; });
    }

    private Task Move6dTask()
    {
        return Task.Run(() =>
        {
            Dictionary<string, object> tcp = fc.SendCommand("FRC_ReadCartesianPosition", new Dictionary<string, object>() { { "Group", 1 } });

            if (tcp != null)
            {
                FanucConnection.CartesianPosition cp = new(tcp);
                Debug.Log($"\n{cp}\n");

                while (posChange.magnitude < 0.1 && rotChange.magnitude < 0.1)
                {
                    //cp.position.x = linear.x;
                    //cp.position.y = linear.y;
                    //cp.position.z = linear.z;
                    cp.position.x = posChange.x;
                    cp.position.y = posChange.y;
                    cp.position.z = posChange.z;
                    cp.position.w = rotChange.x;
                    cp.position.p = rotChange.y;
                    cp.position.r = rotChange.z;
                    cp.position.ext1 = 0;
                    cp.position.ext2 = 0;
                    cp.position.ext3 = 0;
                }

                lock (sequenceLock)
                {
                    try {
                        fc.SendInstruction("FRC_LinearRelative",
                            new Dictionary<string, object>() {
                            { "SequenceID", sequence  } ,
                            { "Configuration", cp.configuration  } ,
                            { "Position", cp.position  } ,
                            { "SpeedType", "mmSec" } ,
                            { "Speed", 1000  } ,
                            { "TermType", "CNT"  } ,
                            { "Term" +
                            "Value", 100  } ,
                            }, false);
                    } catch (Exception e) {
                        Debug.LogException(e);
                    } finally {
                        sequence++;
                    }
                }

                //while(!fc.HasAnswer())
                //{
                //    Thread.Sleep(21);
                //}
                //fc.GetAnswer();

                while (keepMoving)
                {
                    if (posChange.magnitude < 0.1 && rotChange.magnitude < 0.1)
                    {
                        Thread.Sleep(10);
                        continue;
                    }

                    lock (sequenceLock)
                    {
                        try {
                            cp.position.x = posChange.x;
                            cp.position.y = posChange.y;
                            cp.position.z = posChange.z;
                            cp.position.w = rotChange.x;
                            cp.position.p = rotChange.y;
                            cp.position.r = rotChange.z;

                            Dictionary<string, object> move = fc.SendInstruction("FRC_LinearRelative",
                            new Dictionary<string, object>() {
                            { "SequenceID", sequence  } ,
                            { "Configuration", cp.configuration  } ,
                            { "Position", cp.position  } ,
                            { "SpeedType", "mmSec" } ,
                            { "Speed", 1000  } ,
                            { "TermType", "CNT"  } ,
                            { "TermValue", 100  } ,
                            }, true);

                            PrintDict(move, $"Move {sequence}");
                        } catch (Exception e) {
                            Debug.LogException(e);
                    } finally {
                            sequence++;
                        }
                    }

                    Thread.Sleep(21);
                }
            }
        });
    }
    private IEnumerator MoveStop()
    {
        keepMoving = false;
        Task task = MoveStopTask();
        yield return new WaitUntil(() => { return task.IsCompleted; });
    }

    private Task MoveStopTask()
    {
        return Task.Run(() =>
        {
            Dictionary<string, object> tcp = fc.SendCommand("FRC_ReadCartesianPosition", new Dictionary<string, object>() { { "Group", 1 } });

            if (tcp != null)
            {
                FanucConnection.CartesianPosition cp = new(tcp);
                Debug.Log($"\n{cp}\n");

                cp.position.x = 0;
                cp.position.y = 0;
                cp.position.z = 0;
                cp.position.w = 0;
                cp.position.p = 0;
                cp.position.r = 0;
                cp.position.ext1 = 0;
                cp.position.ext2 = 0;
                cp.position.ext3 = 0;

                lock (sequenceLock)
                {
                    Dictionary<string, object> abort = fc.SendCommand("FRC_Abort");
                    PrintDict(abort, "Abort");

                    Dictionary<string, object> initialize = fc.SendCommand("FRC_Initialize", new Dictionary<string, object>() { { "GroupMask", 1 } });
                    PrintDict(initialize, "Initialize");

                    sequence = 1;
                }
            }
        });
    }

    private Task ConnectToRobot()
    {
        return Task.Run(() =>
        {
            Debug.Log("Hello!");

            fc = new(IPAddress.Parse(ip));

            if (fc.Connect())
            {
                Dictionary<string, object> status = fc.SendCommand("FRC_GetStatus");
                PrintDict(status, "Status");

                Dictionary<string, object> over = fc.SendCommand("FRC_SetOverRide", new Dictionary<string, object>() { { "Value", 100 } });
                PrintDict(over, "Override");

                Dictionary<string, object> initialize = fc.SendCommand("FRC_Initialize", new Dictionary<string, object>() { { "GroupMask", 1 } });
                PrintDict(initialize, "Initialize");

                //Dictionary<string, object> joints = fc.SendCommand("FRC_ReadJointAngles", new Dictionary<string, object>() { { "Group", 1 } });
                //PrintDict(joints, "Joints");

                Dictionary<string, object> tcp = fc.SendCommand("FRC_ReadCartesianPosition", new Dictionary<string, object>() { { "Group", 1 } });
                //PrintDict(tcp, "TCP");

                if (tcp != null)
                {
                    orig = new(tcp);
                    sequence = 1;
                }
            }
        });
    }
    public void Cancel() {
        FanucConnection.cancel = true;
    }
    public IEnumerator CallProgram(string programName)
    {
        robot.Telnet.Reset();
        robot.Telnet.Run(programName);
        status = UnderAutomation.Fanuc.Common.TaskStatus.Unknown;
        while(status != UnderAutomation.Fanuc.Common.TaskStatus.Aborted) {
            yield return null;
            var taskInformation = robot.Telnet.GetTaskInformation(programName);
            currentLine = taskInformation.CurrentLine;
            succeed = taskInformation.Succeed;
            status = taskInformation.TaskStatus;

            if(status == UnderAutomation.Fanuc.Common.TaskStatus.Paused) {
                Debug.LogError("Continue Fanuc");
                robot.Telnet.Pause(programName);
                robot.Telnet.Continue(programName);
            }
        }


        //Task task = CallProgramTask(programName);
        //Debug.Log(programName + " running");
        //
        //yield return new WaitUntil(() => { return task.IsCompleted; });
        //Debug.Log(programName + " completed");
    }
   
    private Task CallProgramTask(string programName)
    {
        return Task.Run(() =>
        {
            if (!keepMoving)
            {
                lock (sequenceLock)
                {

                    try {
                        Dictionary<string, object> tcp = fc.SendInstruction("FRC_Call",
                        new Dictionary<string, object>() { { "SequenceID", sequence }, { "ProgramName", programName } });
                    } catch (Exception e) {
                        Debug.LogException(e);
                    } finally {
                        sequence++;

                    }
                    
                }
            }
        });
    }
}
