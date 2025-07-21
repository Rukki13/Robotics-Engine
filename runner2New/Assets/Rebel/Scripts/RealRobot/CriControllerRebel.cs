using System.Collections;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Threading.Tasks;
using Renci.SshNet.Common;

public class CriControllerRebel : MonoBehaviour
{
    public SocketClientRebel socket;
    public float[] jointstatus = new float[] { 0, 0, 0, 0, 0, 0, 0, 0, 0 };
    public Toggle MotionTypeTCP;

    public float[] zerospeed = new float[] { 0, 0, 0, 0, 0, 0, 0, 0, 0 };

    Coroutine moveCoroutine;

    private float speed = 70f;

    bool stop = true;
    private int cnt = 1;

    int isTCPMotion = 0;

    public bool gripperclose;

    private bool requestResetError = false;
    private bool doingReset = false;

    private string IpRobot = "";

    public Transform coordinatesystemRebel;
    public Transform tcpinRebelCS;
    public LimitTCP limitTCP;

    void Start()
    {
        if (limitTCP)
            limitTCP.enabled = false;
        //ConnectToRebel();
    }

    private void Update()
    { 
        if (requestResetError && !doingReset)
        {
            doingReset = true;
            Reseterr();
            requestResetError = false;
        }

        if (messageRecived)
        {
            tcpinRebelCS.localPosition = new Vector3(-tcpValue[0], tcpValue[1], tcpValue[2]) / 1000;
            //var q = TransformationManager.main.ToQuaternion(new Vector3(tcpValue[3], tcpValue[4], tcpValue[5]), false);
            var angle = new Vector3(MapAngle360(tcpValue[3]), MapAngle360(tcpValue[4]), MapAngle360(tcpValue[5]));
            //Debug.Log("angle: " + angle);
            var q = TransformationManager.main.AxisAngleToQuaternion(angle * Mathf.Deg2Rad);
            //var q = Quaternion.Euler(tcpValue[5], tcpValue[3], -tcpValue[4]);
            //Debug.Log("q: " + q.ToString("F5"));
            var qunity = new Quaternion(q.x, -q.y, -q.z, q.w);
            tcpinRebelCS.localRotation = qunity;
            //tcpinRebelCS.localEulerAngles = new Vector3(tcpValue[4], tcpValue[5], -tcpValue[3]);
            //tcpinRebelCS.localRotation = Quaternion.Euler(tcpValue[3], tcpValue[4], tcpValue[5]);

            if(limitTCP)
                limitTCP.enabled = true;
        }

    }

    public void ConnectToRebel(string ip)
    {
        socket.ConnectToIP(ip);
        IpRobot = ip;
        StartCoroutine(InitRobot());
    }


    private IEnumerator InitRobot()
    {
        int count = 0;
        while (!socket.isconnected)
        {
            yield return new WaitForSeconds(0.1f);

            if (count > 100)
                break;
            count++;
        }
        yield return new WaitForSeconds(1);
        if (socket.isconnected)
        {
            Debug.Log("init robot");

            StartCoroutine(CheckReference());
            sendJointstatus();
            StartCoroutine(UpdateProgramNames());

            messageRecived = false;
            yield return new WaitForSeconds(3);
            while (true)
            {
                messageRecived = false;
                yield return new WaitForSeconds(3);
                if (!messageRecived)
                {
                    Debug.Log("Reconnect to robot");
                    //StartCoroutine(Reconnect());
                    break;
                }
            }
        }
       // else
        //    StartCoroutine(Reconnect());

    }


    

    void Send(string msg_type, string msg)
    {
        msg = string.Format("CRISTART {0} {1} {2} CRIEND\n", cnt, msg_type, msg);
        cnt += 1;
        if (cnt >= 10000)
            cnt = 1;
        //if(!msg.Contains("ALIVE"))
        //   Debug.Log(msg);
        socket.Send(msg);
    }
    private void send_command_non_blocking(string command, string command_content = "")
    {
        if (command_content != "")
            Send("CMD", command + " " + command_content);
        else
            Send("CMD", command); 
    }

    public void set_movement(float[] value)
    {
        Array.Copy(value, jointstatus, value.Length);
    }



    public void ChangeProgramSettings()
    {
        isTCPMotion = MotionTypeTCP.isOn ? 1 : 0;

        StartCoroutine(SendRelativeMovementFiles(speed, isTCPMotion));
    }

    IEnumerator MoveTCP(int direction)
    {
        string ProgramName = "";
        switch (direction)
        {
            case 0: //forward
                ProgramName = MotionTypeTCP.isOn ? "MoveRelative0.xml" : "MoveRelative4.xml";
                break;
            case 1: //backward
                ProgramName = MotionTypeTCP.isOn ? "MoveRelative1.xml" : "MoveRelative5.xml";
                break;
            case 2: //left
                ProgramName = MotionTypeTCP.isOn ? "MoveRelative2.xml" : "MoveRelative2.xml";
                break;
            case 3: //right
                ProgramName = MotionTypeTCP.isOn ? "MoveRelative3.xml" : "MoveRelative3.xml";
                break;
            case 4: //up
                ProgramName = MotionTypeTCP.isOn ? "MoveRelative5.xml" : "MoveRelative0.xml";
                break;
            case 5: //down
                ProgramName = MotionTypeTCP.isOn ? "MoveRelative4.xml" : "MoveRelative1.xml";
                break;
        }
        send_command_non_blocking("StopProgram");
        yield return new WaitForSeconds(0.01f);
        if (CurrentprogramName != ProgramName)
        {
            send_command_non_blocking("LoadProgram", ProgramName);
            yield return new WaitForSeconds(0.05f);
            send_command_non_blocking("ProgramReplayMode", "1");
            yield return new WaitForSeconds(0.05f);
        }
        if (!stop)
        {
            send_command_non_blocking("StartProgram");
        }
    }



    public void StartMove(int direction)
    {
        if (stop)
        {
            stop = false;

            moveCoroutine = StartCoroutine(MoveTCP(direction));
        }
    }

    public void StopMove()
    {
        Debug.Log("stop");
        stop = true;
        set_movement(zerospeed);
        if (moveCoroutine != null)
            StopCoroutine(moveCoroutine);
        Debug.Log("StopCoroutine");
        send_command_non_blocking("StopProgram");
        Debug.Log("stop program");
    }


    public void SwitchGripperStatus()
    {
        StartCoroutine(SwitchGripper(!gripperclose));
    }

    public IEnumerator SwitchGripper(bool close)
    {
        print($"Closing: {close}");
        if (close)   // must be lower
        {
            send_command_non_blocking("DOUT", "31 true");
            yield return new WaitForSeconds(0.1f);
            send_command_non_blocking("DOUT", "30 true");
        }
        else
        {
            send_command_non_blocking("DOUT", "30 false");
            yield return new WaitForSeconds(0.1f);
            send_command_non_blocking("DOUT", "31 false");
        }
        gripperclose = !close;
    }

    #region Gripper Testing
    public void TestClose()
    {
        StartCoroutine(TestCloseCo());
    }

    public IEnumerator TestCloseCo()
    {
        send_command_non_blocking("DOUT", "31 true");
        yield return new WaitForSeconds(0.1f);
        send_command_non_blocking("DOUT", "30 true");
    }

    public void TestOpen()
    {
        StartCoroutine(TestOpenCo());
    }

    public IEnumerator TestOpenCo()
    {
        send_command_non_blocking("DOUT", "30 false");
        yield return new WaitForSeconds(0.1f);
        send_command_non_blocking("DOUT", "31 false");
    }
    #endregion

    public IEnumerator ResetGripper()
    {
        send_command_non_blocking("DOUT", "20 true");
        yield return new WaitForSeconds(0.05f);
        send_command_non_blocking("DOUT", "21 true");
    }

    public void sendJointstatus()
    {
        //yield return new WaitForSeconds(1f);

        Task.Run(() =>
        {
            send_command_non_blocking("Enable");
            System.Threading.Thread.Sleep(500);
            string com;
            while (socket.isconnected)
            {
                com = String.Join(" ", jointstatus);

                Send("ALIVEJOG", com);
                System.Threading.Thread.Sleep(ControllerScript.main.timeRobotControl);
            }
        });


    }

    public void MoveRobotByProgramJoint(float[] joints, float speed, float acceleration)
    {
        var jointvalue = Array.ConvertAll(joints, ele => ele.ToString());
        moveCoroutine = StartCoroutine(SendJointMovementFiles(jointvalue, speed, acceleration));
    }

    public void Reseterr()
    {
        StartCoroutine(ResetError());
    }

    public IEnumerator ResetError()
    {
        send_command_non_blocking("Reset");
        yield return new WaitForSeconds(0.5f);
        send_command_non_blocking("Enable");
        yield return new WaitForSeconds(5f);
        doingReset = false;
    }

    IEnumerator SendRelativeMovementFiles(float speed, int isTCP = 0)
    {
        TextAsset textAsset = Resources.Load<TextAsset>("Robotmovement/MoveRelative");
        var lines = textAsset.text.Split('\n');
        string motype = isTCP == 0 ? "cartbase" : "carttool";
        string parameters = lines[3].Replace("##vel", speed.ToString()).Replace("##Motype", motype);
        for (int i = 0; i < 6; i++)
        {
            switch (i)
            {
                case 0:
                    lines[3] = parameters.Replace("##x", "0").Replace("##y", "0").Replace("##z", "1000");
                    break;
                case 1:
                    lines[3] = parameters.Replace("##x", "0").Replace("##y", "0").Replace("##z", "-1000");
                    break;
                case 2:
                    lines[3] = parameters.Replace("##x", "0").Replace("##y", "1000").Replace("##z", "0");
                    break;
                case 3:
                    lines[3] = parameters.Replace("##x", "0").Replace("##y", "-1000").Replace("##z", "0");
                    break;
                case 4:
                    lines[3] = parameters.Replace("##x", "1000").Replace("##y", "0").Replace("##z", "0");
                    break;
                case 5:
                    lines[3] = parameters.Replace("##x", "-1000").Replace("##y", "0").Replace("##z", "0");
                    break;
            }
            yield return new WaitForSeconds(0.01f);
            send_command_non_blocking("UploadFileInit", "Programs/MoveRelative" + i + ".xml " + lines.Length);

            foreach (var line in lines)
            {
                yield return new WaitForSeconds(0.01f);
                string a = line.Replace("\n", "");
                a = a.Replace("\r", "");
                send_command_non_blocking("UploadFileLine", a);
            }
            yield return new WaitForSeconds(0.01f);
            send_command_non_blocking("UploadFileFinish");
        }
        Debug.Log("Write Program finished");
    }

    public IEnumerator SendLinearMovementFiles(string[] pos, float speed, float acceleration)
    {
        TextAsset textAsset = Resources.Load<TextAsset>("Robotmovement/MoveLinear");
        var lines = textAsset.text.Split('\n');
        lines[3] = lines[3].Replace("##vel", speed.ToString()).Replace("##vel", acceleration.ToString())
                .Replace("##x", pos[0]).Replace("##y", pos[1]).Replace("##z", pos[2])
                .Replace("##a", pos[3]).Replace("##b", pos[4]).Replace("##c", pos[5]);

        send_command_non_blocking("UploadFileInit", "Programs/MoveLinear.xml " + lines.Length);

        foreach (var line in lines)
        {
            yield return new WaitForSeconds(0.01f);
            string a = line.Replace("\n", "");
            Debug.Log(line);
            a = a.Replace("\r", "");
            send_command_non_blocking("UploadFileLine", a);
        }
        yield return new WaitForSeconds(0.01f);
        send_command_non_blocking("UploadFileFinish");
        Debug.Log("Write Program finished");

        yield return new WaitForSeconds(1f);
        send_command_non_blocking("LoadProgram", "MoveLinear.xml");
        yield return new WaitForSeconds(0.1f);
        send_command_non_blocking("ProgramReplayMode", "0");
        yield return new WaitForSeconds(0.1f);
        send_command_non_blocking("StartProgram");
    }


    public IEnumerator SendJointMovementFiles(string[] joints, float speed, float acceleration)
    {
        TextAsset textAsset = Resources.Load<TextAsset>("Robotmovement/MoveJoint");
        var lines = textAsset.text.Split('\n');
        lines[3] = lines[3].Replace("##vel", speed.ToString()).Replace("##acc", acceleration.ToString())
                .Replace("##a1", joints[0]).Replace("##a2", joints[1]).Replace("##a3", joints[2])
                .Replace("##a4", joints[3]).Replace("##a5", joints[4]).Replace("##a6", joints[5]);
                //.Replace("##e1", joints[6]).Replace("##e2", joints[7]).Replace("##e3", joints[8]);

        send_command_non_blocking("UploadFileInit", "Programs/MoveJoint.xml " + lines.Length);

        foreach (var line in lines)
        {
            yield return new WaitForSeconds(0.01f);
            string a = line.Replace("\n", "");
            a = a.Replace("\r", "");
            send_command_non_blocking("UploadFileLine", a);
        }
        yield return new WaitForSeconds(0.01f);
        send_command_non_blocking("UploadFileFinish");
        Debug.Log("Write Program finished");

        yield return new WaitForSeconds(0.1f);
        send_command_non_blocking("LoadProgram", "MoveJoint.xml");
        yield return new WaitForSeconds(0.1f);
        send_command_non_blocking("ProgramReplayMode", "0");
        yield return new WaitForSeconds(0.1f);
        send_command_non_blocking("StartProgram");
    }

    private IEnumerator CheckReference()
    {
        yield return new WaitForSeconds(2);
        ChangeSpeed();
        send_command_non_blocking("GetReferencingInfo");


        checkReferenceJoints = false;
        var ct = Time.time;

        while (true)
        {
            if (Time.time - ct > 60)
            {
                break;
            }

            if (checkReferenceJoints)
            {
                break;
            }
            yield return new WaitForSeconds(2);
        }

        if (checkReferenceJoints)
        {
            //ChangeProgramSettings();
            yield return new WaitForSeconds(1);
            if (isReferenceAllJoints)
            {
                Debug.Log("everythings is ok");
                stop = true;
            }
            else
            {
                send_command_non_blocking("ReferenceAllJoints");
                stop = false;
                yield return new WaitForSeconds(30);
                int time = 0;
                while (time < 10 && !isReferenceAllJoints)
                {
                    send_command_non_blocking("GetReferencingInfo");

                    yield return new WaitForSeconds(3);
                    time++;
                }
                if (time < 10)
                {
                    //yield return new WaitForSeconds(5);
                    send_command_non_blocking("Reset");

                    send_command_non_blocking("Enable");
                    Debug.Log("reference finished");
                    yield return new WaitForSeconds(2);

                    stop = true;

                    //StartReconnect();
                }
            }
        }
        else
        {
            Debug.Log("is connection established??");
        }
    }

    private IEnumerator UpdateProgramNames()
    {
        yield return new WaitForSeconds(0.5f);
        send_command_non_blocking("GetProgramName", "0");

        yield return new WaitForSeconds(0.5f);

        if (programNames.Count > 0)
        {
            for (int i = 1; i < programNames.Count; i++)
            {
                send_command_non_blocking("GetProgramName", i.ToString());
                yield return new WaitForSeconds(0.02f);
            }
        }
    }

    public IEnumerator RunProgramOnce(string ProgramName)
    {
        //SaveManager.main.Stop();
        StopMove();
        send_command_non_blocking("LoadProgram", ProgramName);
        yield return new WaitForSeconds(0.05f);
        send_command_non_blocking("ProgramReplayMode", "0");
        yield return new WaitForSeconds(0.1f);
        Debug.Log(ProgramName);
        if (stop)
        {
            Debug.Log("StartProgram");
            send_command_non_blocking("StartProgram");
        }
    }

    public IEnumerator DeleteProgramFromRobot(string ProgramName)
    {
        send_command_non_blocking("DeleteProgramFromFile", ProgramName);
        yield return new WaitForSeconds(0.5f);
        StartCoroutine(UpdateProgramNames());
    }

    public void ChangeSpeed()
    {
        //speed = Mathf.RoundToInt(Speedscroller.value * 100f);
    }


    public void StartReconnect()
    {
        StopAllCoroutines();
        socket.Disconnect();
        StartCoroutine(Reconnect());
    }

    public IEnumerator Reconnect()
    {
        yield return new WaitForSeconds(2);
        //int time = 0;
        //while (!socket.isconnected)
        {
            try
            {
                Debug.Log("connect again");
                ConnectToRebel(IpRobot); 
               
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                throw;
            }
            //yield return new WaitForSeconds(6);
            //time++;
        }
    }

    private string MsgStart = "CRISTART";
    private string MsgEnd = "CRIEND";
    private string nextJointValueText = "POSJOINTSETPOINT";
    private string currentJointValueText = "POSJOINTCURRENT";
    private string tcpValueText = "POSCARTROBOT";
    private string baseValueText = "POSCARTPLATTFORM";
    private string jointValueMessageText = "STATUS MODE";
    private string programStatusText = "RUNSTATE";
    private string DOUTText = "DOUT";
    private string ESTOPText = "ESTOP";
    private string ERRORText = "ERROR";
    private string referenceInfoText = "INFO ReferencingInfo";
    private string programInfoText = "INFO ProgramName";


    private float[] nextJointValue = new float[16];
    public float[] currentJointValue = new float[16];
    public float[] tcpValue = new float[6];
    private float[] baseValue = new float[3];
    private string DOUT;

    private string CurrentprogramName;
    private int numberStepProgram;
    private int currentStepProgram;
    public int runstatesProgram;
    private int replaymodeProgram;

    private float[] referenceInfoJoints = new float[12];
    private bool checkReferenceJoints = false;
    private bool isReferenceAllJoints = false;

    private int numberProgram;
    public List<string> programNames = new List<string>();

    private bool messageRecived = true;

    public void ConvertMessage(string msg)
    {
        messageRecived = true;
        var a = msg.Split('\n');
        foreach (var b in a)
        {
            if (b.Length > 8)
            {
                if (b.StartsWith(MsgStart) && b.EndsWith(MsgEnd))
                {
                    var c = b.Split(' ');
                    // for joint values
                    if (b.Contains(jointValueMessageText))
                    {
                        int typeString = -1;
                        int startIndex = 0;
                        for (int i = 0; i < c.Length; i++)
                        {
                            switch (typeString)
                            {
                                case 0:
                                    {
                                        if (i - startIndex - 1 < 16)
                                        {
                                            nextJointValue[i - startIndex - 1] = float.Parse(c[i], System.Globalization.CultureInfo.InvariantCulture);
                                        }
                                        else
                                            typeString = -1;
                                        break;
                                    }
                                case 1:
                                    {
                                        if (i - startIndex - 1 < 16)
                                        {
                                            currentJointValue[i - startIndex - 1] = float.Parse(c[i], System.Globalization.CultureInfo.InvariantCulture);
                                        }
                                        else
                                            typeString = -1;
                                        break;
                                    }
                                case 2:
                                    {
                                        if (i - startIndex - 1 < 6)
                                        {
                                            tcpValue[i - startIndex - 1] = float.Parse(c[i], System.Globalization.CultureInfo.InvariantCulture);
                                        }
                                        else
                                            typeString = -1;
                                        break;
                                    }
                                case 3:
                                    {
                                        if (i - startIndex - 1 < 3)
                                        {
                                            baseValue[i - startIndex - 1] = float.Parse(c[i], System.Globalization.CultureInfo.InvariantCulture);
                                        }
                                        else
                                            typeString = -1;
                                        break;
                                    }

                                case 4:
                                    {
                                        if (i - startIndex - 1 < 1)
                                        {
                                            DOUT = Convert.ToString(long.Parse(c[i]), 2);
                                            //Debug.Log("c[i]: " + c[i] + " DOUT: " + DOUT); 

                                            gripperclose = gripperclose;

                                            //if (DOUT == "10000110000000000000000000000001")
                                            //    gripperclose = true;
                                            //else
                                            //    gripperclose = false;
                                        }
                                        else
                                            typeString = -1;
                                        break;
                                    }

                                case 5:
                                    {
                                        if (i - startIndex - 1 < 1)
                                        {
                                            if (c[i] != "NoError" && isReferenceAllJoints)
                                            {
                                                Debug.Log("Error: " + c[i] + " try to reset the error");
                                                //requestResetError = true;
                                            }
                                        }
                                        else
                                            typeString = -1;
                                        break;
                                    }
                            }
                            if (c[i] == nextJointValueText)
                            {
                                typeString = 0;
                                startIndex = i;
                            }
                            else if (c[i] == currentJointValueText)
                            {
                                typeString = 1;
                                startIndex = i;
                            }
                            else if (c[i] == tcpValueText)
                            {
                                typeString = 2;
                                startIndex = i;
                            }
                            else if (c[i] == baseValueText)
                            {
                                typeString = 3;
                                startIndex = i;
                            }

                            else if (c[i] == DOUTText)
                            {
                                typeString = 4;
                                startIndex = i;
                            }
                            else if (c[i] == ERRORText)
                            {
                                typeString = 5;
                                startIndex = i;
                            }
                        }
                    }
                    else if (b.Contains(programStatusText))
                    {
                        if (c.Length == 9)
                        {
                            CurrentprogramName = c[3];
                            int.TryParse(c[4], out numberStepProgram);
                            int.TryParse(c[5], out currentStepProgram);
                            int.TryParse(c[6], out runstatesProgram);
                            int.TryParse(c[7], out replaymodeProgram);
                        }
                    }
                    else if (b.Contains(referenceInfoText))
                    {
                        Debug.Log(b);
                        checkReferenceJoints = true;
                        isReferenceAllJoints = (c[4] == "1") ? true : false;
                        for (int k = 6; k < 17; k++)
                        {
                            referenceInfoJoints[k - 6] = float.Parse(c[k], System.Globalization.CultureInfo.InvariantCulture);
                        }
                    }
                    else if (b.Contains(programInfoText))
                    {
                        numberProgram = int.Parse(c[6]);
                        int index = int.Parse(c[5]);
                        if (programNames.Count != numberProgram)
                        {
                            programNames.Clear();
                            for (int m = 0; m < numberProgram; m++)
                            {
                                programNames.Add("");
                            }
                        }
                        programNames[index] = c[4];
                    }
                    else
                    {
                        //Debug.Log("msg: " + b);
                    }
                }
                else
                {
                    //Debug.Log("Message is not correct format msg: " + b);
                }
            }
            else
            {
                //Debug.Log("empty message?!! msg: " + msg);
            }
        }
    }


    private float MapAngle360(float t_angle)
    {
        float t_a = t_angle;
        if (t_a > 360)
        {
            t_a = t_a - 360;
        }
        if (t_a < -360)
        {
            t_a = t_a + 360;
        }
        if (t_a < 0)
        {
            t_a = t_a + 360;
        }
        return t_a;
    }


}
