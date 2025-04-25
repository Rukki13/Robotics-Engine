using System.Collections;
using System.Collections.Generic;
using System.Threading;

using UnityEngine;

public class URRobotManager : MonoBehaviour
{
    public TruRobotCommandUR.URRobotState urRobotState;
    public Transform zividPoint;
    public Transform gripperPoint;
    public Transform glueNozle;

    public TruRobotCommandUR.RealUR ur;
    public TruRobotCommandUR.RobotCommandControllerUR robotCommandControllerUR;

    private float gotoSpeedLow = 0.08f;  // for low, I just take the values currently set for RobotCommandControllerUR
    public float gotoSpeedHigh = 0.75f;

    public bool robotConnected = false;

    public List<Transform> Robotjoints_new;


    public Transform robotCoordinateSystem;
    public Transform tcpPositionCoordinateSystem;

    public static URRobotManager main;

    private bool isRobotCollider;

    public string localiP { private set; get; }
    public string robotip{ private set; get; }

    public float PressureGlue { set; get; }


    private WaitForSeconds function_normalWaitTime = new WaitForSeconds(0.5f);
    private WaitForSeconds wait_check_force = new WaitForSeconds(0.01f);

    public bool moveToTestTransform;
    public bool useCamRef;
    public Transform testTransform;

    private void Awake()
    {
        main = this;

    }



    // Start is called before the first frame update
    void Start()
    {

        //[[ -0.99948  -0.00954  -0.03068 150.9074 ]
        // [  0.00453  -0.9872    0.15941 116.60484]
        // [ -0.03181   0.15919   0.98674 135.02908]
        // [  0.        0.        0.        1.     ]]
        //[[ -0.99942  -0.01016  -0.03262 151.76842]
        // [  0.00486  -0.98736   0.15843 120.1203 ]
        // [ -0.03382   0.15818   0.98683 135.01572]
        // [  0.        0.        0.        1.     ]]

        // [[ -0.99938  -0.01222  -0.0331  152.61569]
        //  [  0.00673  -0.98693   0.16101 115.50895]
        //  [ -0.03464   0.16069   0.9864  133.71701]
        //  [  0.        0.        0.        1.     ]]

       // [[ -0.99964  -0.00942  -0.02504 150.84038]
       //  [  0.00519  -0.98648   0.16382 115.81989]
       //  [ -0.02625   0.16363   0.98617 133.00304]
       //  [  0.        0.        0.        1.     ]]
       // Vector3 po = new Vector3(
       //    0.15084038f, 
       //    0.11581989f,
       //    0.13300304f); 
       //Vector3 C1 = new Vector3(
       //    -0.99964f, 
       //     0.00519f,
       //    -0.02625f); 
       //Vector3 C2 = new Vector3(
       //    -0.00942f, 
       //    -0.98648f,
       //     0.16363f); 
       //Vector3 C3 = new Vector3(
       //    -0.02504f, 
       //     0.16382f,
       //     0.98617f);

       Vector3 po = new Vector3(
           0.15261569f,
           0.11550895f,
           0.13371701f);
       Vector3 C1 = new Vector3(
           -0.99938f,
            0.00673f,
           -0.03464f);
       Vector3 C2 = new Vector3(
           -0.01222f,
           -0.98693f,
            0.16069f);
       Vector3 C3 = new Vector3(
           -0.0331f,
            0.16101f,
            0.9864f);

        //Vector3 po = new Vector3(0.1509074f, 0.11660484f, 0.13502908f); 
        //Vector3 C1 = new Vector3(-0.99948f, 0.00453f, -0.03181f); 
        //Vector3 C2 = new Vector3(-0.00954f, -0.9872f, 0.15919f); 
        //Vector3 C3 = new Vector3(-0.03068f, 0.15941f, 0.98674f); 

        // Vector3 po = new Vector3(
        //    0.15176842f, 
        //    0.1201203f,
        //    0.13501572f); 
        //Vector3 C1 = new Vector3(
        //    -0.99942f, 
        //     0.00486f, 
        //    -0.03382f); 
        //Vector3 C2 = new Vector3(
        //    -0.01016f, 
        //    -0.98736f,
        //     0.15818f); 
        //Vector3 C3 = new Vector3(
        //    -0.03262f, 
        //     0.15843f,
        //     0.98683f); 
        Quaternion rot_cam = TransformationManagerUR.main.RotationToQuaternion(C1, C2, C3); 
        Quaternion rotUnity_cam = new Quaternion(rot_cam.x, -rot_cam.y, -rot_cam.z, rot_cam.w); 
        Vector3 poseUnity_cam = new Vector3(-po.x, po.y, po.z);
        zividPoint.localRotation =  rotUnity_cam; 
        zividPoint.localPosition = poseUnity_cam;
        Debug.Log(zividPoint.transform.localToWorldMatrix);



        ur = TruRobotCommandUR.TruDriver.Main as TruRobotCommandUR.RealUR;
        robotCommandControllerUR = (TruRobotCommandUR.RobotCommandControllerUR)TruRobotCommandUR.TruRobotConfig.RobotCommandController;

    }


    public void ConnectToURRobot(string t_robotip, string t_localiP)
    {
        robotip = t_robotip;
        localiP = t_localiP;

        ConnectToRobot(robotip, localiP);
    }


    public bool testTcp = false;
    public bool testTcp2 = false;
    
    // Update is called once per frame
    void Update()
    {


        if (Mathf.Abs(urRobotState.JointsDeg[0]) < 100000 &&
            Mathf.Abs(urRobotState.JointsDeg[1]) < 100000 &&
            Mathf.Abs(urRobotState.JointsDeg[2]) < 100000 &&
            Mathf.Abs(urRobotState.JointsDeg[3]) < 100000 &&
            Mathf.Abs(urRobotState.JointsDeg[4]) < 100000 &&
            Mathf.Abs(urRobotState.JointsDeg[5]) < 100000)
        {
            Robotjoints_new[0].localEulerAngles = new Vector3(0, 0, -(float)urRobotState.JointsDeg[0]);
            Robotjoints_new[1].localEulerAngles = new Vector3(90, 0, -(float)urRobotState.JointsDeg[1]);
            Robotjoints_new[2].localEulerAngles = new Vector3(0, 0, -(float)urRobotState.JointsDeg[2]);
            Robotjoints_new[3].localEulerAngles = new Vector3(0, 0, -(float)urRobotState.JointsDeg[3]);
            Robotjoints_new[4].localEulerAngles = new Vector3(90, 0, -(float)urRobotState.JointsDeg[4]);
            Robotjoints_new[5].localEulerAngles = new Vector3(-90, 0, -(float)urRobotState.JointsDeg[5]);

        }




        Quaternion rot = URRotationToQuaternion(urRobotState.Tcp[3], urRobotState.Tcp[4], urRobotState.Tcp[5]);
        Quaternion rotUnity = new Quaternion(rot.x, -rot.y, -rot.z, rot.w);
        tcpPositionCoordinateSystem.localPosition = new Vector3(-urRobotState.Tcp[0], urRobotState.Tcp[1], urRobotState.Tcp[2]);
        tcpPositionCoordinateSystem.localRotation = rotUnity;
        //Debug.Log(urRobotState.robotConnected +" --- "+ robotCommandControllerUR.Connected);

        if (urRobotState.robotConnected && robotCommandControllerUR.Connected)
        {
            robotConnected = true;
        }
        else
        {

            robotConnected = false;
        }

       // if (testTcp)
       // {
       //     testTcp = false;
       //     StartCoroutine(ChangeLidPumpStatus(true));
       // }
       //
       // if (testTcp2)
       // {
       //
       //     testTcp2 = false;
       //     StartCoroutine(ChangeLidPumpStatus(false));
       //
       // }

        if (moveToTestTransform) {
            SetLowSpeed();

            Matrix4x4 m = Matrix4x4.TRS(testTransform.position, testTransform.rotation, Vector3.one) *
                          (Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, 0, 180), Vector3.one) * 
                          Matrix4x4.TRS(zividPoint.localPosition, zividPoint.localRotation, Vector3.one).inverse);

            if (useCamRef) {
                StartCoroutine(moveToPoint(m.GetPosition(),
                                           m.rotation
                                          ));
            } else {
                StartCoroutine(moveToPoint(testTransform.position,
                                           testTransform.rotation
                                          ));
            }
        }
    }


    public void ConnectToRobot(string t_robotip, string t_localip)
    {
        urRobotState.ConnectToRobot(t_robotip);
        // start robot
        TruRobotCommandUR.TruRobotConfig.LocalIP = t_localip;
        TruRobotCommandUR.TruRobotConfig.RobotIP = t_robotip;

        robotCommandControllerUR.StartRobotControl(t_robotip, t_localip);
        URDashboardConnector.main.robotIP = t_robotip;
        URDashboardConnector.main.GetProgramList();
    }

    private void OnApplicationQuit()
    {
        DisconnectRobot();
    }

    public void DisconnectRobot()
    {
        if (urRobotState.robotConnected)
            urRobotState.DisconnetRobot();
        if (robotCommandControllerUR.Connected)
        {
            robotCommandControllerUR.CloseSocket();
        }
    }

   // public IEnumerator TestTilePlacing(Transform tilepickuppoint, Transform t_mpoint, Transform t_m2point, Transform goalPose, bool lastLine, bool reverseTile = false,
   //     float offset_pose_pickupPoint_X = 0, float offset_pose_pickupPoint_Y = 0)
   // {
   //     SetHighSpeed();
   //     yield return function_normalWaitTime;
   //     yield return StartCoroutine(moveToPoint(tilepickuppoint.position + robotCoordinateSystem.right * offset_pose_pickupPoint_X
   //         + robotCoordinateSystem.up * offset_pose_pickupPoint_Y, tilepickuppoint.rotation));
   //     yield return function_normalWaitTime;
   //
   //     //bool checktileSize = false;
   //     //{
   //     //    yield return TestCenterTile.main.
   //     //}
   //
   //
   //     //move down until it touches one tile
   //     robotCommandControllerUR.SetDigitalIo(TruRobotCommandUR.UrDigitalOut.Tool_0(), false);
   //     yield return function_normalWaitTime;
   //     ur.StartMovement(0); 
   //     TruRobotCommandUR.TruRobotConfig.LinearFactor = TestCenterTile.main.offsets.pickUpTilesParameters.normalSpeedMovingDown;
   //     yield return function_normalWaitTime;
   //     while (true)
   //     {
   //         if (LightBarrierController.main.value[4] < TestCenterTile.main.offsets.pickUpTilesParameters.minValueScharpSensor 
   //             || LightBarrierController.main.value[5] < TestCenterTile.main.offsets.pickUpTilesParameters.minValueScharpSensor)
   //         {
   //             break;
   //         }
   //         yield return wait_check_force;
   //     }
   //     yield return MoveURWithCheckingForce(TestCenterTile.main.offsets.pickUpTilesParameters.slowSpeedMovingDown, 0, TestCenterTile.main.offsets.pickUpTilesParameters.maxForceRobot, false);
   //
   //     //gripper
   //     yield return ChangeVacuumPressureStatus(false);
   //
   //     //move up a little
   //     yield return MoveManuallyRobot(TestCenterTile.main.offsets.pickUpTilesParameters.normalSpeedMovingUp, 1, TestCenterTile.main.offsets.pickUpTilesParameters.timeoutMovingUp);
   //
   //     yield return function_normalWaitTime;
   //     if (!lastLine)
   //     {
   //         yield return StartCoroutine(moveToPoint(t_mpoint.position, t_mpoint.rotation));
   //         if (reverseTile)
   //         {
   //             Quaternion reverse = t_m2point.rotation * Quaternion.Euler(new Vector3(0, 0, -90));
   //             yield return StartCoroutine(moveToPoint(t_mpoint.position, reverse));
   //             reverse *= Quaternion.Euler(new Vector3(0, 0, -90));
   //             yield return StartCoroutine(moveToPoint(t_mpoint.position, reverse));
   //             yield return StartCoroutine(moveToPoint(t_m2point.position, reverse));
   //         }
   //         else
   //             yield return StartCoroutine(moveToPoint(t_m2point.position, t_m2point.rotation));
   //     }
   //     else
   //     {
   //         yield return MoveSafeForLastLine(t_mpoint, t_m2point, false);
   //     }
   //
   //     var prepos = goalPose.position + TestCenterTile.main.offsets.placingTilesParameters.zposeTile * Vector3.up;
   //     Quaternion q;
   //     //above placing point
   //     if (reverseTile)
   //     {
   //         q = goalPose.rotation * Quaternion.Euler(new Vector3(0, 0, 180f))* Quaternion.Euler(new Vector3(0, -0.65f, 0));
   //     }
   //     else
   //     {
   //         q = goalPose.rotation * Quaternion.Euler(new Vector3(0, 0.65f, 0));
   //     }
   //
   //     yield return StartCoroutine(moveToPoint(prepos, q));
   //     yield return function_normalWaitTime;
   //
   //     //place
   //     yield return MoveURWithCheckingForce(TestCenterTile.main.offsets.placingTilesParameters.normalSpeedMovingDown, 0, TestCenterTile.main.offsets.placingTilesParameters.maxForceRobot);
   //
   //     //gripper change
   //     yield return ChangeVacuumPressureStatus(true);
   //
   //     // move up a little bit
   //     yield return MoveManuallyRobot(TestCenterTile.main.offsets.placingTilesParameters.normalSpeedMovingUp, 1, TestCenterTile.main.offsets.placingTilesParameters.timeoutMovingUp);
   //
   //     yield return function_normalWaitTime;
   //
   // }
   //
   // public IEnumerator MoveToPreCorrectionPose(Transform currentPoint, int index = 0, int index_step = 0, bool reverse = false)
   // {
   //     var prepos = currentPoint.position + TestCenterTile.main.offsets.correctionParameters.zposeTile * Vector3.up;
   //     //above placing point
   //     var q = currentPoint.rotation * Quaternion.Euler(new Vector3(0, 0.55f, 0)); // Quaternion.Euler(new Vector3(0, 1.29f, 0));
   //     
   //     if (index == 7 || reverse )
   //         q = currentPoint.rotation * Quaternion.Euler(new Vector3(0, -0.55f, 0)); // Quaternion.Euler(new Vector3(0, 1.29f, 0));
   //
   //     if (index_step == 1 && index == 1)
   //     {
   //         q = currentPoint.rotation * Quaternion.Euler(new Vector3(0, -1f, 0));
   //     }
   //
   //     SetHighSpeed();
   //     yield return function_normalWaitTime;
   //
   //     Debug.Log("Hello");
   //
   //     yield return StartCoroutine(moveToPoint(prepos + 0.3f * Vector3.up, q));
   //
   //     Debug.Log("Hello");
   //
   //     yield return StartCoroutine(moveToPoint(prepos, q));
   //
   //     robotCommandControllerUR.SetDigitalIo(TruRobotCommandUR.UrDigitalOut.Tool_0(), false);
   //     yield return function_normalWaitTime;
   //     ur.StartMovement(0);
   //     TruRobotCommandUR.TruRobotConfig.LinearFactor = TestCenterTile.main.offsets.correctionParameters.normalSpeedMovingDown;
   //     while (true)
   //     {
   //         if (LightBarrierController.main.value[4] < TestCenterTile.main.offsets.pickUpTilesParameters.minValueScharpSensor
   //             || LightBarrierController.main.value[5] < TestCenterTile.main.offsets.pickUpTilesParameters.minValueScharpSensor)
   //         {
   //             break;
   //         }
   //         yield return wait_check_force;
   //     }
   //
   //     yield return MoveURWithCheckingForce(TestCenterTile.main.offsets.correctionParameters.slowSpeedMovingDown, 0, TestCenterTile.main.offsets.correctionParameters.maxForceRobot, false);
   //
   //
   //     yield return ChangeVacuumPressureStatus(false);
   // }

 //   public IEnumerator TestCorrectionTile(Transform tilepose, float angle, float t_x_movement, float t_y_movement, bool lastLine)
 //   {
 //       //var prepos = currentPoint.position + TestCenterTile.main.offsets.correctionParameters.zposeTile * Vector3.up;
 //       ////above placing point
 //       //var q = currentPoint.rotation * Quaternion.Euler(new Vector3(0, 0.55f, 0)); // Quaternion.Euler(new Vector3(0, 1.29f, 0));
 //
 //       //SetHighSpeed();
 //       //yield return function_normalWaitTime;
 //
 //       //yield return StartCoroutine(moveToPoint(prepos, q));
 //
 //       //robotCommandControllerUR.SetDigitalIo(TruRobotCommandUR.UrDigitalOut.Tool_0(), false);
 //       //yield return function_normalWaitTime;
 //       //ur.StartMovement(0);
 //       //TruRobotCommandUR.TruRobotConfig.LinearFactor = TestCenterTile.main.offsets.correctionParameters.normalSpeedMovingDown;
 //       //while (true)
 //       //{
 //       //    if (LightBarrierController.main.value[4] < TestCenterTile.main.offsets.pickUpTilesParameters.minValueScharpSensor
 //       //        || LightBarrierController.main.value[5] < TestCenterTile.main.offsets.pickUpTilesParameters.minValueScharpSensor)
 //       //    {
 //       //        break;
 //       //    }
 //       //    yield return wait_check_force;
 //       //}
 //
 //       //yield return MoveURWithCheckingForce(TestCenterTile.main.offsets.correctionParameters.slowSpeedMovingDown, 0, TestCenterTile.main.offsets.correctionParameters.maxForceRobot, false);
 //
 //
 //       //yield return ChangeVacuumPressureStatus(false);
 //
 //       //// move up a little bit to test
 //       yield return MoveManuallyRobot(TestCenterTile.main.offsets.correctionParameters.normalSpeedMovingUp_correction, 1, TestCenterTile.main.offsets.correctionParameters.timeoutMovingUp_correction);
 //
 //       yield return function_normalWaitTime;
 //       SetLowSpeed(0.01f);
 //       yield return function_normalWaitTime;
 //       float[] t_jointvalues = new float[6]
 //       {
 //           urRobotState.JointsRad[0],
 //           urRobotState.JointsRad[1],
 //           urRobotState.JointsRad[2],
 //           urRobotState.JointsRad[3],
 //           urRobotState.JointsRad[4],
 //           urRobotState.JointsRad[5] - angle
 //       }; 
 //       ur.MoveToTargetJoints(t_jointvalues);
 //
 //
 //       yield return new WaitForSeconds(1f);
 //       yield return new WaitUntil(() => !robotCommandControllerUR.commandIsRunning);
 //       yield return moveToPoint(tcpPositionCoordinateSystem.position + tilepose.up * t_y_movement - tilepose.right * t_x_movement
 //           , tcpPositionCoordinateSystem.rotation);
 //
 //       ////place
 //       yield return MoveURWithCheckingForce(TestCenterTile.main.offsets.correctionParameters.slowSpeedMovingDown, 0, TestCenterTile.main.offsets.correctionParameters.maxForceRobot);
 //
 //       //gripper change
 //       yield return ChangeVacuumPressureStatus(true);
 //
 //       // move up a little bit
 //       yield return MoveManuallyRobot(TestCenterTile.main.offsets.correctionParameters.normalSpeedMovingUp, 1, TestCenterTile.main.offsets.correctionParameters.timeoutMovingUp); 
 //
 //       yield return function_normalWaitTime;
 //       //move up
 //       SetHighSpeed();
 //   }

    public IEnumerator MoveManuallyRobot(float t_speed, int index_axis, float timeout)
    {
        TruRobotCommandUR.TruRobotConfig.LinearFactor = t_speed;
        ur.StartMovement(index_axis);
        yield return new WaitForSeconds(timeout);
        ur.StopMovement();
    }

    public bool vaccumStatus = true;
//    public IEnumerator ChangeVacuumPressureStatus(bool isplacing)
//    {
//        vaccumStatus = isplacing;
//        if (isplacing)
//        {
//            yield return function_normalWaitTime;
//            robotCommandControllerUR.SetDigitalIo(TruRobotCommandUR.UrDigitalOut.Tool_1(), false);
//            yield return function_normalWaitTime;
//            robotCommandControllerUR.SetDigitalIo(TruRobotCommandUR.UrDigitalOut.Tool_0(), true);
//        }
//        else
//        {
//            yield return function_normalWaitTime;
//            robotCommandControllerUR.SetDigitalIo(TruRobotCommandUR.UrDigitalOut.Tool_1(), true);
//            yield return function_normalWaitTime;
//            robotCommandControllerUR.SetDigitalIo(TruRobotCommandUR.UrDigitalOut.Tool_0(), false);
//            yield return function_normalWaitTime;
//            robotCommandControllerUR.SetDigitalIo(TruRobotCommandUR.UrDigitalOut.Tool_1(), true);
//            yield return new WaitForSeconds(1.5f);
//        }
//
//        TileScript.tile_active = !isplacing;
//    }

    public IEnumerator MoveURWithCheckingForce(float t_speed, int index_axis, float t_maxForce, bool isStartMovement = true)
    {
        if (isStartMovement)
            ur.StartMovement(index_axis);
        TruRobotCommandUR.TruRobotConfig.LinearFactor = t_speed;
        float startforce = robotCommandControllerUR.TcpForces[2];
        while (robotCommandControllerUR.TcpForces[2] - startforce < t_maxForce)
        {
            yield return new WaitForEndOfFrame();
        }
        ur.StopMovement();
    }
    
    

    public bool URstopped()
    {
        float tolerance = 0.001f;
        var state = TruRobotCommandUR.URRobotState.CurrentState;
        /*
        Debug.Log(string.Format("force States: {0}, {1}, {2}, {3}, {4}, {5},", (float)state.joints.base_qd_actual,
                        (float)state.joints.shoulder_qd_actual,
                        (float)state.joints.elbow_qd_actual,
                        (float)state.joints.wrist1_qd_actual,
                        (float)state.joints.wrist2_qd_actual,
                        (float)state.joints.wrist3_qd_actual));
        */

        if (state.joints.base_qd_actual > tolerance || state.joints.shoulder_qd_actual > tolerance || state.joints.elbow_qd_actual > tolerance 
            || state.joints.wrist1_qd_actual > tolerance || state.joints.wrist2_qd_actual > tolerance || state.joints.wrist3_qd_actual > tolerance)
            return false;
        return true;
    }

    public IEnumerator SetTCPJoint(float angle)
    {
        float[] joints = urRobotState.JointsRad;
        joints[5] = angle / 180f * Mathf.PI;
        ur.GotoJoints(joints);
        var wait = new WaitForSeconds(0.1f);
        yield return new WaitForSeconds(0.5f);
        yield return new WaitUntil(() => !robotCommandControllerUR.commandIsRunning);
    }

    public IEnumerator MoveToJoints(float[] joints) {
        ur.GotoJoints(joints);
        var wait = new WaitForSeconds(0.1f);
        yield return new WaitForSeconds(0.5f);
        yield return new WaitUntil(() => !robotCommandControllerUR.commandIsRunning);
    }

    public IEnumerator moveToPoint(Vector3 pos, Quaternion rotation)
    {
        Vector3 unityPos = robotCoordinateSystem.InverseTransformPoint(pos);
        Vector3 robotPos = new Vector3(-unityPos.x, unityPos.y, unityPos.z);

        Quaternion rotUnity = Quaternion.Inverse(robotCoordinateSystem.rotation) * rotation;
        Quaternion rot = new Quaternion(rotUnity.x, -rotUnity.y, -rotUnity.z, rotUnity.w);
        Vector3 rotRobot = QuaternionToURRotation(rot);


        //if (TestCenterTile.main.HasCollision(pos))
        //{
        //    Debug.LogError("Has Collision With MiR");
        //}
        //else
        {
            ur.GotoTCP(new float[6] { robotPos.x, robotPos.y, robotPos.z, rotRobot.x, rotRobot.y, rotRobot.z });
            var wait = new WaitForSeconds(0.1f);
            yield return new WaitForSeconds(0.7f);
            robotCommandControllerUR.commandIsRunning = true;
            yield return new WaitUntil(() => !robotCommandControllerUR.commandIsRunning);
        }

    }

    public IEnumerator moveSmooth(List<UrPathPoint> pathPoints) {


        for (int j = 0; j < 5; j++) {
            for (int i = 0; i < pathPoints.Count; i++) {
                Vector3 pos = pathPoints[i].pos;
                Quaternion rotation = pathPoints[i].rot;

                Vector3 unityPos = robotCoordinateSystem.InverseTransformPoint(pos);
                Vector3 robotPos = new Vector3(-unityPos.x, unityPos.y, unityPos.z);

                Quaternion rotUnity = Quaternion.Inverse(robotCoordinateSystem.rotation) * rotation;
                Quaternion rot = new Quaternion(rotUnity.x, -rotUnity.y, -rotUnity.z, rotUnity.w);
                Vector3 rotRobot = QuaternionToURRotation(rot);


                //if (TestCenterTile.main.HasCollision(pos))
                //{
                //    Debug.LogError("Has Collision With MiR");
                //}
                //else
                {
                    ur.SetSmoothPosition(new float[6] { robotPos.x, robotPos.y, robotPos.z, rotRobot.x, rotRobot.y, rotRobot.z }, i);
                }
            }

        }
        //else
        ur.GotoSmooth(pathPoints.Count);
        var wait = new WaitForSeconds(0.1f);
        yield return new WaitForSeconds(0.7f);
        robotCommandControllerUR.commandIsRunning = true;
        yield return new WaitUntil(() => !robotCommandControllerUR.commandIsRunning);


    }

    public IEnumerator moveToPointInCSRobot(Vector3 pos, Quaternion rotation)
    {
        Vector3 robotPos = new Vector3(-pos.x, pos.y, pos.z);

        Quaternion rot = new Quaternion(rotation.x, -rotation.y, -rotation.z, rotation.w);
        Vector3 rotRobot = QuaternionToURRotation(rot);


        ur.GotoTCP(new float[6] { robotPos.x, robotPos.y, robotPos.z, rotRobot.x, rotRobot.y, rotRobot.z });
        var wait = new WaitForSeconds(0.1f);
        yield return new WaitForSeconds(0.5f);
        yield return new WaitUntil(() => !robotCommandControllerUR.commandIsRunning);
    }


//   public IEnumerator moveToPoint(Vector3 pos, Quaternion rotation, bool check_for_closing_lid, float threshold)
//   {
//       Vector3 unityPos = robotCoordinateSystem.InverseTransformPoint(pos);
//       Vector3 robotPos = new Vector3(-unityPos.x, unityPos.y, unityPos.z);
//
//       Quaternion rotUnity = Quaternion.Inverse(robotCoordinateSystem.rotation) * rotation;
//       Quaternion rot = new Quaternion(rotUnity.x, -rotUnity.y, -rotUnity.z, rotUnity.w);
//       Vector3 rotRobot = QuaternionToURRotation(rot);
//
//
//       ur.GotoTCP(new float[6] { robotPos.x, robotPos.y, robotPos.z, rotRobot.x, rotRobot.y, rotRobot.z });
//       var wait = new WaitForSeconds(0.1f);
//       yield return new WaitForSeconds(0.5f);
//       
//       while (true)
//       {
//           if (!robotCommandControllerUR.commandIsRunning)
//               break;
//
//           if (!robotCommandControllerUR.Connected)
//           {
//               while (true)
//               {
//                   if (robotCommandControllerUR.Connected)
//                   {
//                       yield return new WaitForSeconds(2);
//                       ur.GotoTCP(new float[6] { robotPos.x, robotPos.y, robotPos.z, rotRobot.x, rotRobot.y, rotRobot.z });
//                       yield return new WaitForSeconds(0.5f);
//                       break;
//                   }
//                   yield return new WaitForSeconds(1f);
//               }
//           }
//
//           if (check_for_closing_lid)
//           {
//               if (Vector3.Distance(pos, tcpPositionCoordinateSystem.position) < threshold)
//               {
//                   // close lid
//                   yield return ChangeLidPumpStatus(false);
//               }
//           }
//
//           yield return new WaitForSeconds(0.1f);
//       }
//   }

//    public IEnumerator ChangeLidPumpStatus(bool is_on)
//    {
//        /*if (is_on)
//        {
//            LightBarrierController.main.OpenLid();
//            yield return new WaitForSeconds(0.5f);
//        }*/
//
//        //robotCommandControllerUR.SetDigitalIo(TruRobotCommandUR.UrDigitalOut.Standard_2(), !is_on);
//        //robotCommandControllerUR.SetDigitalIo(TruRobotCommandUR.UrDigitalOut.Standard_3(), is_on);
//        //robotCommandControllerUR.SetDigitalIo(TruRobotCommandUR.UrDigitalOut.Standard_0(), is_on);
//
//        yield return UrController.main.ChangeValveStatus(is_on);
//
//        SocketClient.main.SetPumpStatus(is_on);
//
//        //float startThresholdPressure = 0.5f;
//
//        //while (PressureGlue < startThresholdPressure)
//        //{
//        //    yield return new WaitForSeconds(1.1f);
//        //}
//        yield return new WaitForSeconds(0.5f);
//
//
//        //if (!is_on)
//        //    LightBarrierController.main.CloseLid();
//
//        //robotCommandControllerUR.SetDigitalIo(TruRobotCommandUR.UrDigitalOut.Standard_1(), is_on);
//        //yield return new WaitForSeconds(0.5f);
//        //if (is_on)
//        //    yield return new WaitForSeconds(1);
//
//    }

    public void SetLowSpeed(float t_speed = 0.08f)
    {
        ur.SetSpeedForGotoJoints(t_speed);
    }

    public void SetHighSpeed()
    {
        ur.SetSpeedForGotoJoints(gotoSpeedHigh);
    }

    public void SetPayLoadTCP(bool hastube)
    {
        if (hastube)
        {
            robotCommandControllerUR.SetPayLoad(7.0f, new Vector3(-0.035f, 0.004f, 0.076f));

        }
        else
        {
            robotCommandControllerUR.SetPayLoad(3.5f, new Vector3(0, 0.01f, 0.092f));
        }

    }

    public void StopRobot()
    {
        robotCommandControllerUR.StopRobot();
    }

    private void RunURProgram(string t_programName, string t_robotIP)
    {
        URDashboardConnector.main.ConnectToUR(t_robotIP);
        URDashboardConnector.main.LoadProgramInUR(t_programName);
        URDashboardConnector.main.PlayLoadedProgram();
        URDashboardConnector.main.DisconnectFromUR();
    }


    public void RunProgramPickupDispences(bool ispicking)
    {
        SetLowSpeed();
        robotCommandControllerUR.RunPickupDispences(ispicking);

    }


    public bool GetRobotProgramIsDone()
    {
        return !robotCommandControllerUR.pickingProgramIsRunning;
    }


  //  public IEnumerator FindWallXSharpSensor()
  //  {
  //      TruRobotCommandUR.TruRobotConfig.LinearFactor = TestCenterTile.main.offsets.firstTileValues.speedRobotToDetectWall;
  //
  //      if (LightBarrierController.main.value[2] > TestCenterTile.main.offsets.firstTileValues.maxValueScharpSensor)
  //          ur.StartMovement(4);
  //      else if (LightBarrierController.main.value[2] < TestCenterTile.main.offsets.firstTileValues.minValueScharpSensor)
  //          ur.StartMovement(5);
  //
  //      while (true)
  //      {
  //          if ((LightBarrierController.main.value[2] < TestCenterTile.main.offsets.firstTileValues.maxValueScharpSensor && 
  //              LightBarrierController.main.value[2] > TestCenterTile.main.offsets.firstTileValues.minValueScharpSensor)
  //              || (LightBarrierController.main.value[3] < TestCenterTile.main.offsets.firstTileValues.maxValueScharpSensor && 
  //                  LightBarrierController.main.value[3] > TestCenterTile.main.offsets.firstTileValues.minValueScharpSensor))
  //              break;
  //          yield return new WaitForSeconds(0.1f);
  //      }
  //      ur.StopMovement();
  //      LightBarrierController.main.ResetFilter();
  //      yield return new WaitForSeconds(2f);
  //  }
  //
  //
  //  public IEnumerator AlignmentWallNewVersion(bool findXWall = true, System.Action<float> _angle_TCP = null)
  //  {
  //      // move tcp to reach to wall
  //      TruRobotCommandUR.TruRobotConfig.LinearFactor = TestCenterTile.main.offsets.firstTileValues.speedRobotToDetectWall;
  //      if (LightBarrierController.main.value[0] > TestCenterTile.main.offsets.firstTileValues.maxValueScharpSensor)
  //          ur.StartMovement(3);
  //      else if (LightBarrierController.main.value[0] < TestCenterTile.main.offsets.firstTileValues.minValueScharpSensor)
  //          ur.StartMovement(2);
  //
  //      while (true)
  //      {
  //          if ((LightBarrierController.main.value[0] < TestCenterTile.main.offsets.firstTileValues.maxValueScharpSensor &&
  //              LightBarrierController.main.value[0] > TestCenterTile.main.offsets.firstTileValues.minValueScharpSensor)
  //              || (LightBarrierController.main.value[1] < TestCenterTile.main.offsets.firstTileValues.maxValueScharpSensor &&
  //                  LightBarrierController.main.value[1] > TestCenterTile.main.offsets.firstTileValues.minValueScharpSensor))
  //              break;
  //          yield return new WaitForSeconds(0.1f);
  //      }
  //      ur.StopMovement();
  //      yield return function_normalWaitTime;
  //      float final_tcp = 0;
  //      float st = Time.realtimeSinceStartup;
  //      float[] sensorvalues = new float[2] { 0, 0 };
  //      int countvalues = 0;
  //      List<float> t_diffangles = new List<float>();
  //      float t_diffAngle = 0;
  //      float t_c_angle = 0;
  //      float variant = 0;
  //
  //      TruRobotCommandUR.TruRobotConfig.LinearFactor = TestCenterTile.main.offsets.firstTileValues.speedRobotRecordingPoints;
  //      ur.StartMovement(4);
  //      // needs time to avoid vibration of robot
  //      yield return new WaitForSeconds(4f);
  //      LightBarrierController.main.ResetFilter();
  //      yield return new WaitForSeconds(1f);
  //      while (true)
  //      {
  //          if (Time.realtimeSinceStartup - st > TestCenterTile.main.offsets.firstTileValues.timeoutRecordingPoints)
  //              break;
  //          sensorvalues[0] += LightBarrierController.main.value[0];
  //          sensorvalues[1] += LightBarrierController.main.value[1];
  //          t_c_angle = Mathf.Atan2((LightBarrierController.main.value[0] - LightBarrierController.main.value[1]) / 100, TestCenterTile.main.offsets.distanceFrontScharpSensors);
  //          t_diffAngle += t_c_angle;
  //          t_diffangles.Add(t_c_angle);
  //          countvalues++;
  //          yield return new WaitForSeconds(0.03f);
  //      }
  //      ur.StopMovement();
  //
  //      float averageValues = (sensorvalues[1] - sensorvalues[0]) / countvalues;
  //      t_diffAngle = t_diffAngle / countvalues;  
  //      foreach (var f in t_diffangles)
  //      {
  //          variant += (f - t_diffAngle) * (f - t_diffAngle);
  //      }
  //      variant = variant / countvalues;
  //      float sd = Mathf.Sqrt(variant);
  //
  //      // ToDo: we can check if the standard deviation (sd) is good or not, i think it should be around 0.4 degree
  //      // if not the robot back to first position with different hight and record again
  //      Debug.Log("AlignmentWall average difference between the sensor values: " + averageValues.ToString("F4") + " number point:" + countvalues
  //          + "variant: " + variant.ToString("F6") + " ; standard deviation: " + sd.ToString("F5")
  //          + " standard deviation deg: " + (sd * Mathf.Rad2Deg).ToString("F4")
  //          + " offset angle wall and tcp: " + (t_diffAngle * Mathf.Rad2Deg).ToString("F4"));
  //
  //      float t_angleTCP = Vector3.SignedAngle(tcpPositionCoordinateSystem.up, -robotCoordinateSystem.up, robotCoordinateSystem.forward);
  //      final_tcp = t_angleTCP + t_diffAngle * Mathf.Rad2Deg - TestCenterTile.main.offsets.angleOffsetTcpTile;
  //
  //      if (findXWall)
  //      {
  //          yield return FindWallXSharpSensor();
  //      }
  //      ur.StopMovement();
  //      _angle_TCP?.Invoke(final_tcp);
  //  }

    public IEnumerator MoveSafeForLastLine(Transform m0Point_Back, Transform m1Point_Back, bool backtopickpose)
    {
        if (tcpPositionCoordinateSystem.localPosition.x < 0)
        {
            SetHighSpeed();
            yield return function_normalWaitTime;
            yield return moveToPoint(m1Point_Back.position, m1Point_Back.rotation);
            if (backtopickpose)
            {
                SetLowSpeed(0.1f);
                yield return function_normalWaitTime;
                yield return moveToPoint(m0Point_Back.position, m0Point_Back.rotation);
                SetHighSpeed();
                yield return function_normalWaitTime;
            }
        }
        else
        {
            SetHighSpeed();
            yield return function_normalWaitTime;
            yield return moveToPoint(m0Point_Back.position, m0Point_Back.rotation);
            if (!backtopickpose)
            {
                SetLowSpeed(0.1f);
                yield return function_normalWaitTime;
                yield return moveToPoint(m1Point_Back.position, m1Point_Back.rotation);
                SetHighSpeed();
                yield return function_normalWaitTime;
            }
        }
    }


    public static Quaternion URRotationToQuaternion(float rx, float ry, float rz)
    {
        var axis = new Vector3(rx, ry, rz);
        var angle = axis.magnitude;
        var axisNormal = axis.normalized;
        Quaternion q = Quaternion.identity;
        q.x = axisNormal.x * Mathf.Sin(angle / 2);
        q.y = axisNormal.y * Mathf.Sin(angle / 2);
        q.z = axisNormal.z * Mathf.Sin(angle / 2);
        q.w = Mathf.Cos(angle / 2);

        return q;

    }

    public static Vector3 QuaternionToURRotation(Quaternion q)
    {
        Vector3 axisNormal = new Vector3();
        float angle = Mathf.Acos(q.w) * 2;
        axisNormal.x = q.x / Mathf.Sin(angle / 2);
        axisNormal.y = q.y / Mathf.Sin(angle / 2);
        axisNormal.z = q.z / Mathf.Sin(angle / 2);

        Vector3 axis = axisNormal * angle;
        return axis;

    }
}
