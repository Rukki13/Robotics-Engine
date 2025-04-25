//using XmlRpcCore;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using System.Threading;


public class ControllerScript : MonoBehaviour
{

    [System.Serializable]
    public class StatusCommand {
        public float[] leftJointValues_Simulation = new float[6];
        public float[] rightJointValues_Simulation = new float[6];

        public float[] leftJointValues_Real = new float[16];
        public float[] rightJointValues_Real = new float[16];

        public StatusCommand() {
            leftJointValues_Simulation = new float[6];
            rightJointValues_Simulation = new float[6];

            leftJointValues_Real = new float[16];
            rightJointValues_Real = new float[16];
        }
    }

    private int[] ReferenceFrame = new int[2] { 1, 1 };

    public StatusCommand statusCommand { private set; get; } = new StatusCommand();

    public bool isReal = false;
    private float maxSpeedJoints = 20;
    private float MaxLinearspeed = 0.03f;
    private float MaxAngularspeed = 0.1f;

    private bool pauseInverseKinematic = false;

    public string[] ips = new string[2] { "192.168.12.91", "192.168.12.92" };

    public Tru3DInverseKinematics[] tru3DInverseKinematics;
    public CriControllerRebel[] criControllerRebel;

    public static ControllerScript main;

    public int timeRobotControl { private set; get; } = 20;

    public bool doDemoMarker = false;


    private void Awake()
    {
        main = this;
    }

    public bool DEBUG_PlayProgram;
    public string DEBUG_Programname;

    private void Start()
    {
        statusCommand = new StatusCommand();
        Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        ConnectToRebel();
    }

    public bool testClose;

    private void Update()
    {
        if (DEBUG_PlayProgram) {
            DEBUG_PlayProgram = false;
            StartCoroutine(criControllerRebel[0].RunProgramOnce(DEBUG_Programname));
        }
        if (publishvelocityrequested)
        {
            publishvelocityrequested = false;
            StartCoroutine(PublishVelocityFromCleint());
        }
        if (requestGripperStatus)
        {
            StartCoroutine(criControllerRebel[requestGripper_index].SwitchGripper(requestCloseGripper));
            requestGripperStatus = false;
        }

        if (doDemoMarker)
        {
            //StartCoroutine(DemoMarker());
            doDemoMarker = false;
        }

        
        if (criControllerRebel.Length == 2)
        {

            criControllerRebel[0].currentJointValue.CopyTo(statusCommand.leftJointValues_Real, 0);
            criControllerRebel[1].currentJointValue.CopyTo(statusCommand.rightJointValues_Real, 0);

            tru3DInverseKinematics[0].currentjointvalue.CopyTo(statusCommand.leftJointValues_Simulation, 0);
            tru3DInverseKinematics[1].currentjointvalue.CopyTo(statusCommand.rightJointValues_Simulation, 0);
        }


    }

    public void ConnectToRebel()
    {
        if (!isReal)
        {
            for (int i = 0; i < tru3DInverseKinematics.Length; i++)
            {
                tru3DInverseKinematics[i].Init(new float[6], i);
            }
        }
        else
        {
            for (int i = 0; i < tru3DInverseKinematics.Length; i++)
            {
                criControllerRebel[i].ConnectToRebel(ips[i]);
            }
            StartCoroutine(PublishJointValues());
        }
    }

    public void SetReferenceFrame(int ind, int t_index_robot)
    {
        ReferenceFrame[t_index_robot] = ind;
    }

    public void SetReferenceFrame(string frameName, int t_index_robot)
    {
        int ind = 0;
        if (frameName == "tool")
        {
            ind = 1;
        }
        else if (frameName == "base")
        {
            ind = 0;
        }
        SetReferenceFrame(ind, t_index_robot);
    }

    public IEnumerator IESetGripperPose(bool isopend)
    {
        SetGripperPose(isopend, 0);
        yield return new WaitForSeconds(1);
        SetGripperPose(isopend, 1);
    }


    private bool requestGripperStatus = false;
    private bool requestCloseGripper = false;
    private int requestGripper_index = 0;

    public void SetGripperPose(bool isopend, int index_hand)
    {
        requestCloseGripper = isopend;
        requestGripper_index = index_hand;
        requestGripperStatus = true;
    }

    
    public void GoToNecxPoint(Vector3 endPose, Vector3 endRote)
    {
        StartCoroutine(MoveRobotToEndPose(endPose, endRote));
    }

    public IEnumerator MoveRobotToEndPose(Vector3 endPose, Vector3 endRote, int index = 0)
    {
        Quaternion firstRotation = tru3DInverseKinematics[index].target.rotation;
        Vector3 fistpose = tru3DInverseKinematics[index].target.position;
        Quaternion targetRot = Quaternion.Euler(endRote);

        float dt = 0.04f;
        float speed = 0.04f * maxSpeedJoints / 5;
        float dstep = dt / (Vector3.Distance(fistpose, endPose) / speed);
        if (Vector3.Distance(fistpose, endPose) < 0.0001f)
        {
            Debug.Log("Here");
            //dstep = dt / 1;
        }

        float t = 0;
        while (true)
        {
            var t_p = Vector3.Lerp(fistpose, endPose, t);
            var t_r = Quaternion.Lerp(firstRotation, targetRot, t);

            tru3DInverseKinematics[index].target.position = t_p;
            tru3DInverseKinematics[index].target.rotation = t_r;

            if (t >= 1)
                break;

            t += dstep;
            yield return new WaitForSeconds(dt);
        }
    }

    private Vector3 savePointPose;
    private Vector3 savePointRote;

    public void TestSavePoint()
    {
        //savePointPose = tru3DInverseKinematics[0].tcpPointInCoordinateSystemRobot.position;
        //savePointRote = tru3DInverseKinematics[0].tcpPointInCoordinateSystemRobot.eulerAngles;
    }

    public void TestLoadPoint()
    {
        GoToNecxPoint(savePointPose, savePointRote);
    }



    #region realRobot
    bool[] stopRobot = new bool[2] { false, false };
    int[] countStopping = new int[2] { 0, 0 };
    private float[] deltaangles = new float[6] { 0, 0, 0, 0, 0, 0 };
    private float[] nextjointAngle = new float[6] { 0, 0, 0, 0, 0, 0 };
    public IEnumerator PublishJointValues()
    {

        bool t_connected = false;
        while (true)
        {
            t_connected = false;
            foreach (var a in criControllerRebel)
            {
                if (a.socket.isconnected)
                {
                    t_connected = true;
                    break;
                }
            }
            if (t_connected)
            {
                break;
            }
            yield return new WaitForSeconds(1);
        }
        yield return new WaitForSeconds(4);
        for (int i = 0; i < tru3DInverseKinematics.Length; i++)
        {
            tru3DInverseKinematics[i].Init(criControllerRebel[i].currentJointValue, i);
        }
        yield return new WaitForSeconds(4);

        bool firstconnection = true;
        while (true)
        {
            if (!pauseInverseKinematic)
            {
                for (int i = 0; i < tru3DInverseKinematics.Length; i++)
                {
                    VelocityPublish(i, firstconnection);
                }
            
                firstconnection = false;
            }
            //tru3DInverseKinematics[0].ResetTarget(criControllerRebel[0].currentJointValue);
            yield return new WaitForSeconds(0.05f);
        }
    }

    public void ChangeStatusInverseKinematics(bool ispause)
    {
        //if (!ispause)
        {
            for (int i =0; i < tru3DInverseKinematics.Length; i++)
                tru3DInverseKinematics[i].ResetTarget(criControllerRebel[i].currentJointValue);
        }
        pauseInverseKinematic = ispause;
    }

    public void StopRobot(int robot_index)
    {
        stopRobot[index_robot] = true;
        countStopping[index_robot] = 0;
    }

    private float[] oldMaxSpeed = { 0, 0 };
    public void VelocityPublish(int t_index_robot, bool isFirstConnection = false)
    {

        deltaangles[0] = MapAngle(tru3DInverseKinematics[t_index_robot].currentjointvalue[0]) - criControllerRebel[t_index_robot].currentJointValue[0];
        deltaangles[1] = MapAngle(tru3DInverseKinematics[t_index_robot].currentjointvalue[1]) - criControllerRebel[t_index_robot].currentJointValue[1];
        deltaangles[2] = MapAngle(tru3DInverseKinematics[t_index_robot].currentjointvalue[2]) - criControllerRebel[t_index_robot].currentJointValue[2];
        deltaangles[3] = MapAngle(tru3DInverseKinematics[t_index_robot].currentjointvalue[3]) - criControllerRebel[t_index_robot].currentJointValue[3];
        deltaangles[4] = MapAngle(tru3DInverseKinematics[t_index_robot].currentjointvalue[4]) - criControllerRebel[t_index_robot].currentJointValue[4];
        deltaangles[5] = MapAngle(tru3DInverseKinematics[t_index_robot].currentjointvalue[5]) - criControllerRebel[t_index_robot].currentJointValue[5];



        float currentmaxDelta = -1;
        for (int i = 0; i < deltaangles.Length; i++)
        {
            if (Mathf.Abs(deltaangles[i]) < 0.1f)
            {
                deltaangles[i] = 0;
            }
            if (Mathf.Abs(deltaangles[i]) > currentmaxDelta)
            {
                currentmaxDelta = Mathf.Abs(deltaangles[i]);
            }
        }

        float t_maxSpeed = 80;

        if (currentmaxDelta > 0.002f && !stopRobot[index_robot])
        {
            float maxDt = (float)timeRobotControl / 1000 + 0.1f;
            float factor = 1;
            
            if (currentmaxDelta / maxDt > t_maxSpeed)
            {
                factor = t_maxSpeed / (currentmaxDelta / maxDt);
            }

            factor = oldMaxSpeed[index_robot] + (factor - oldMaxSpeed[index_robot]) * 0.2f;

            criControllerRebel[t_index_robot].jointstatus[0] = deltaangles[0] / maxDt * factor;
            criControllerRebel[t_index_robot].jointstatus[1] = deltaangles[1] / maxDt * factor ;
            criControllerRebel[t_index_robot].jointstatus[2] = deltaangles[2] / maxDt * factor ;
            criControllerRebel[t_index_robot].jointstatus[3] = deltaangles[3] / maxDt * factor ;
            criControllerRebel[t_index_robot].jointstatus[4] = deltaangles[4] / maxDt * factor ;
            criControllerRebel[t_index_robot].jointstatus[5] = deltaangles[5] / maxDt * factor;

            oldMaxSpeed[index_robot] = factor;
        }
        else
        {
            oldMaxSpeed[index_robot] = 0;
            criControllerRebel[t_index_robot].jointstatus[0] = 0;
            criControllerRebel[t_index_robot].jointstatus[1] = 0;
            criControllerRebel[t_index_robot].jointstatus[2] = 0;
            criControllerRebel[t_index_robot].jointstatus[3] = 0;
            criControllerRebel[t_index_robot].jointstatus[4] = 0;
            criControllerRebel[t_index_robot].jointstatus[5] = 0;
        }


        if (stopRobot[index_robot])
        {
            tru3DInverseKinematics[t_index_robot].ResetTarget(criControllerRebel[t_index_robot].currentJointValue);
            countStopping[index_robot]++;
            if (countStopping[index_robot] >= 10)
            {
                stopRobot[index_robot] = false;
            }
        }
    }


    private float MapAngle(float t_angle)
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
        if (t_a > 180)
        {
            t_a = t_a - 360;
        }
        if (t_a < -180)
        {
            t_a = t_a + 360;
        }
        return t_a;
    }

    #endregion


    #region CommandClients
    private bool manualMovementClient = false;
    private List<int> indexMovement = new List<int> { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13 };
    private List<float> speed_movement = new List<float>(new float[14]);
    private int index_robot = 0;

    private bool publishvelocityrequested = false;
    private bool getmessagefromcleint = false;
    private bool continuePublishing = false;

    private int countmessagefromcleint;
    public void RequestedPublishVelocity(List<int> t_index_movement, List<float> t_speed_movement, int t_index_robot)
    {
        speed_movement = new List<float>(new float[14]);
        index_robot = t_index_robot;
        for (int i = 0; i < t_index_movement.Count; i++)
        {
            speed_movement[t_index_movement[i]] = t_speed_movement[i];
        }

        if (!manualMovementClient)
        {
            publishvelocityrequested = true;
            manualMovementClient = true;
        }

        getmessagefromcleint = true;
    }

    int frequency = 60;
    private IEnumerator PublishVelocityFromCleint()
    {
        manualMovementClient = true;
        countmessagefromcleint = 0;
        while (true)
        {
            if (indexMovement.Count == 0)
            {
                break;
            }
            bool iszeroSpeed = MoveRobot(indexMovement, speed_movement, index_robot);
            if (iszeroSpeed)
            {
                break;
            }
            countmessagefromcleint++;
            if (countmessagefromcleint > frequency * 0.3f)
            {
                if (!getmessagefromcleint)
                {
                    MoveRobot(new List<int>(), new List<float>(), index_robot);
                    break;
                }
                getmessagefromcleint = false;
                countmessagefromcleint = 0;
            }
            yield return new WaitForSecondsRealtime(1.0f / frequency);
        }

        manualMovementClient = false;

        MoveRobot(new List<int>(), new List<float>(), index_robot);
        yield return new WaitForSecondsRealtime(1.0f / frequency);
        MoveRobot(new List<int>(), new List<float>(), index_robot);
        yield return new WaitForSecondsRealtime(1.0f / frequency);
        MoveRobot(new List<int>(), new List<float>(), index_robot);

    }


    public Transform helperTargetTransform;
    public Transform helperTargetTransform1;
    public bool move = false;
    public bool preparingtheprogram;

    //float[] savejointvalues = new float[6] { 48.3f, 67.07f, 64.74f, 11.95f, -29.25f, -55.28f };
    //public void GoTotestPose()
    //{
    //    criControllerRebel[0].MoveRobotByProgramJoint(savejointvalues, 5f, 50f);
    //}



    public float[] findNextJointValues(float[] originalJointValue)
    {

        tru3DInverseKinematics[0].ResetTarget(originalJointValue);

        helperTargetTransform.rotation = tru3DInverseKinematics[0].target.rotation;
        helperTargetTransform.position = tru3DInverseKinematics[0].target.position;

        helperTargetTransform1.localPosition = helperTargetTransform.localPosition;
        helperTargetTransform1.localRotation = helperTargetTransform.localRotation;

        tru3DInverseKinematics[0].target.position = helperTargetTransform1.position;
        tru3DInverseKinematics[0].target.rotation = helperTargetTransform1.rotation;

        float[] currentJointValues = new float[6]
        {
            MapAngle(tru3DInverseKinematics[0].currentjointvalue[0]),
            MapAngle(tru3DInverseKinematics[0].currentjointvalue[1]),
            MapAngle(tru3DInverseKinematics[0].currentjointvalue[2]),
            MapAngle(tru3DInverseKinematics[0].currentjointvalue[3]),
            MapAngle(tru3DInverseKinematics[0].currentjointvalue[4]),
            MapAngle(tru3DInverseKinematics[0].currentjointvalue[5]),
        };
        return currentJointValues;
    }

    private bool MoveRobot(List<int> t_index_movement, List<float> t_speed_movement, int t_index_robot)
    {
        bool zeroSpeed = true;
        if (t_index_movement.Count > 0)
        {
            float[] newPose = { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f };
            float[] newJoint = { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f };

            bool jointmovement = false;

            for (int i = 0; i < t_index_movement.Count; i++)
            {
                if (Mathf.Abs(t_speed_movement[i]) > 0.03f)
                {
                    if (t_index_movement[i] < 6)
                    {
                        if (t_index_movement[i] < 3)
                            newPose[t_index_movement[i]] = t_speed_movement[i] * MaxLinearspeed / frequency;
                        else
                            newPose[t_index_movement[i]] = t_speed_movement[i] * MaxAngularspeed / frequency;

                        jointmovement = false;
                    }
                    else
                    {
                        //newJoint[t_index_movement[i] - 6] = tru3DInverseKinematics.currentjointvalue[t_index_movement[i] - 6] + maxSpeed / frequency * t_speed_movement[i];
                        newJoint[t_index_movement[i] - 6] = maxSpeedJoints * t_speed_movement[i];
                        //Debug.Log("t_speed_movement: " + t_speed_movement[i].ToString("F5") + "i: " + i);
                        jointmovement = true;
                    }
                    zeroSpeed = false;
                }
            }

            if (jointmovement)
            {
                ChangeStatusInverseKinematics(true);
                criControllerRebel[t_index_robot].jointstatus[0] = newJoint[0];
                criControllerRebel[t_index_robot].jointstatus[1] = newJoint[1];
                criControllerRebel[t_index_robot].jointstatus[2] = newJoint[2];
                criControllerRebel[t_index_robot].jointstatus[3] = newJoint[3];
                criControllerRebel[t_index_robot].jointstatus[4] = newJoint[4];
                criControllerRebel[t_index_robot].jointstatus[5] = newJoint[5];

            }
            else
            {
                if (pauseInverseKinematic)
                    ChangeStatusInverseKinematics(false);
                Vector3 t_linear = Vector3.zero;
                Vector3 t_angular = Vector3.zero;

                if (ReferenceFrame[t_index_robot] == 1)
                {
                    t_linear = tru3DInverseKinematics[t_index_robot].target.right * newPose[0]
                        + tru3DInverseKinematics[t_index_robot].target.up * newPose[1]
                        + tru3DInverseKinematics[t_index_robot].target.forward * newPose[2];
                    t_angular = new Vector3
                        (newPose[3],
                        newPose[4],
                        newPose[5]) * Mathf.Rad2Deg;
                }
                else
                {
                    t_linear = tru3DInverseKinematics[t_index_robot].robotCS.right * newPose[0]
                        + tru3DInverseKinematics[t_index_robot].robotCS.forward * newPose[1]
                        + tru3DInverseKinematics[t_index_robot].robotCS.up * newPose[2];
                    t_angular =
                        (tru3DInverseKinematics[t_index_robot].robotCS.right * newPose[3]
                        + tru3DInverseKinematics[t_index_robot].robotCS.forward * newPose[4]
                        + tru3DInverseKinematics[t_index_robot].robotCS.up * newPose[5]) * Mathf.Rad2Deg;

                }
                
                
                tru3DInverseKinematics[t_index_robot].target.position += t_linear;
                tru3DInverseKinematics[t_index_robot].target.eulerAngles += t_angular;

                Debug.Log("t_linear: " + t_linear.ToString("F6") + "newPose[2]: " + t_angular.ToString("F6"));

            }
        }
        else
        {
            StopRobot(t_index_robot);
            ChangeStatusInverseKinematics(true); 

            criControllerRebel[t_index_robot].jointstatus[0] = 0;
            criControllerRebel[t_index_robot].jointstatus[1] = 0;
            criControllerRebel[t_index_robot].jointstatus[2] = 0;
            criControllerRebel[t_index_robot].jointstatus[3] = 0;
            criControllerRebel[t_index_robot].jointstatus[4] = 0;
            criControllerRebel[t_index_robot].jointstatus[5] = 0;

        }
        return zeroSpeed;
    }

    #endregion

}
