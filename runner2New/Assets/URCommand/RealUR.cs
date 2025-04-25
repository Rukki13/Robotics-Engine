using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TruRobotCommandUR {
    public enum URType { UR10 = 10, UR5 = 5, UR3 = 3 };
    public class RealUR : TruDriver
    {
        public URType urModel = URType.UR5;

        private RobotCommandControllerUR controller;

        private readonly float maxDifferenceJoint = 0.001f;
        private readonly float maxDifferenceTcp = 0.01f;
        private readonly float changeFactor = 1.0f;

        //private float linearFactor;
        //private float rotateFactor;
        //private float jointFactor;

        private void Awake()
        {
            if (Main == null)
            {
                Main = this;
            }

            RobotType = RobotType.Real;
            RobotName = "Universal Robot " + (int)urModel;
        }

        private void Start()
        {
            if (TruRobotConfig.RobotCommandController is RobotCommandControllerUR)
            {
                controller = (RobotCommandControllerUR)TruRobotConfig.RobotCommandController;
            }
            else
            {
                Debug.LogError("Wrong RobotCommandController type");
            }
            //linearFactor = TruRobotConfig.LinearFactor;
            //rotateFactor = TruRobotConfig.RotateFactor;
            //jointFactor = TruRobotConfig.JointFactor;

            //controller.StartRobotControl();
        }

        private void OnApplicationQuit()
        {
            MakeSureThreadIsDead(moveThread);
        }

        private void MakeSureThreadIsDead(System.Threading.Thread thread)
        {
            if (thread != null)
            {
                Debug.Log("Aborting thread " + thread.Name);
                thread.Abort();
            }
        }

        public float[] GetJointState()
        { 
            //Debug.Log(string.Format("CONJTS! {0} {1} {2} {3} {4} {5}", controller.JointState[0], controller.JointState[1], controller.JointState[2], controller.JointState[3], controller.JointState[4], controller.JointState[5]));
            return controller.JointState;
        }

        public float[] GetTcpPos()
        {
            return controller.TcpPos;
        }

        public override void MoveOneDimension(int movementAxis)
        {
            int changeIndex = 0;
            float changeValue = 0.0f;

            switch (movementAxis)
            {
                case 0: // Up
                    changeIndex = 2;
                    changeValue = TruRobotConfig.LinearFactor;
                    break;
                case 1: // Down
                    changeIndex = 2;
                    changeValue = -TruRobotConfig.LinearFactor;
                    break;
                case 2: // Left
                    changeIndex = 1;
                    changeValue = -TruRobotConfig.LinearFactor;
                    break;
                case 3: // Right
                    changeIndex = 1;
                    changeValue = TruRobotConfig.LinearFactor;
                    break;
                case 4: // Forward
                    changeIndex = 0;
                    changeValue = TruRobotConfig.LinearFactor;
                    break;
                case 5: // Backward
                    changeIndex = 0;
                    changeValue = -TruRobotConfig.LinearFactor;
                    break;
                case 6: // Left (Roll)
                    changeIndex = 3;
                    changeValue = TruRobotConfig.RotateFactor;
                    break;
                case 7: // Right (Roll)
                    changeIndex = 3;
                    changeValue = -TruRobotConfig.RotateFactor;
                    break;
                case 8: // Forward (Pitch)
                    changeIndex = 4;
                    changeValue = TruRobotConfig.RotateFactor;
                    break;
                case 9: // Backward (Pitch)
                    changeIndex = 4;
                    changeValue = -TruRobotConfig.RotateFactor;
                    break;
                case 10: // Left Yaw
                    changeIndex = 5;
                    changeValue = TruRobotConfig.RotateFactor;
                    break;
                case 11: // Right Yaw
                    changeIndex = 5;
                    changeValue = -TruRobotConfig.RotateFactor;
                    break;
                case 12: // Base +
                    changeIndex = 0;
                    changeValue = TruRobotConfig.JointFactor;
                    break;
                case 13: // Base -
                    changeIndex = 0;
                    changeValue = -TruRobotConfig.JointFactor;
                    break;
                case 14: // Shoulder +
                    changeIndex = 1;
                    changeValue = TruRobotConfig.JointFactor;
                    break;
                case 15: // Shoulder -
                    changeIndex = 1;
                    changeValue = -TruRobotConfig.JointFactor;
                    break;
                case 16: // Elbow +
                    changeIndex = 2;
                    changeValue = TruRobotConfig.JointFactor;
                    break;
                case 17: // Elbow -
                    changeIndex = 2;
                    changeValue = -TruRobotConfig.JointFactor;
                    break;
                case 18: // Wrist 1 +
                    changeIndex = 3;
                    changeValue = TruRobotConfig.JointFactor;
                    break;
                case 19: // Wrist 1 -
                    changeIndex = 3;
                    changeValue = -TruRobotConfig.JointFactor;
                    break;
                case 20: // Wrist 2 +
                    changeIndex = 4;
                    changeValue = TruRobotConfig.JointFactor;
                    break;
                case 21: // Wrist 2 -
                    changeIndex = 4;
                    changeValue = -TruRobotConfig.JointFactor;
                    break;
                case 22: // Wrist 3 +
                    changeIndex = 5;
                    changeValue = TruRobotConfig.JointFactor;
                    break;
                case 23: // Wrist 3 -
                    changeIndex = 5;
                    changeValue = -TruRobotConfig.JointFactor;
                    break;
                default:
                    Debug.LogError("Unknown movement axis");
                    return;
            }

            float[] newPose = { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f };
            newPose[changeIndex] = changeValue;
            // Are we moving the TCP or a joint?
            if (movementAxis < 12)
            {
                TCPChange(newPose);
            }
            else
            {
                JointChange(newPose);
            }
        }

        public override void TCPChange(float[] f, bool checkCollisionReaction = false)
        {
            if (checkCollisionReaction)
            {
                if (!collisionReactionInProgress)
                {
                    controller.SendCommandMessageToRobot(f[0], f[1], f[2], f[3], f[4], f[5], 0.0f);
                }
            }
            else
            {
                controller.SendCommandMessageToRobot(f[0], f[1], f[2], f[3], f[4], f[5], 0.0f);
            }
        }

        public override void GotoTCP(float[] f, bool checkCollisionReaction = false)
        {
            controller.SetTCP(f);
            //throw new System.NotImplementedException();
        }

       
        public override void SetSmoothPosition(float[] f, int index) {
            controller.SetSmoothPosition(f, index);
        }
        public override void GotoSmooth(int count) {
            controller.GoToSmooth(count);
        }
        public override void GotoJoints(float[] f, bool checkCollisionReaction = false)
        {
            controller.SetJoints(f);
            //throw new System.NotImplementedException();
        }

        public override void JointChange(float[] f, bool checkCollisionReaction = false)
        {
            if (checkCollisionReaction)
            {
                if (!collisionReactionInProgress)
                {
                    controller.SendCommandMessageToRobot(f[0], f[1], f[2], f[3], f[4], f[5], 10.0f);
                }
            }
            else
            {
                controller.SendCommandMessageToRobot(f[0], f[1], f[2], f[3], f[4], f[5], 10.0f);
            }
        }

        public override void StopRobotMovement(bool force = true)
        {
            throw new System.NotImplementedException();
        }

        public override void CollisionReaction()
        {
            StopMovement();
            StartCoroutine(SimulatedCollisionReactionCR());
        }

        private IEnumerator SimulatedCollisionReactionCR()
        {
            if (!collisionReactionInProgress)
            {
                collisionReactionInProgress = true;

                long collisionReactionCurrentTime;
                collisionReactionCurrentTime = System.DateTime.Now.Ticks;
                float timeDiff = (System.DateTime.Now.Ticks - collisionReactionCurrentTime) / 10000000.0f; // 1 second is ten million ticks. One tick is 100 nanoseconds.
                while (timeDiff < TruRobotConfig.CollisionReactionTime)
                {
                    TCPChange(new float[] { 0.0f, 0.0f, TruRobotConfig.CollisionReactionSpeed, 0.0f, 0.0f, 0.0f });
                    yield return new WaitForEndOfFrame();
                    timeDiff = (System.DateTime.Now.Ticks - collisionReactionCurrentTime) / 10000000.0f;
                }

                collisionReactionInProgress = false;
            }
        }

        protected override IEnumerator FollowPathCR(List<RobotJointState> path)
        {
            foreach (RobotJointState rjs in path)
            {
                yield return MoveToTargetJointCR(rjs.jointStates);
            }
        }

        // The gripper is level and pointing down if the sum of the shoulder, elbow and wrist1 joints is -270° (or 90°, but that often places the TCP in the floor) and if wrist2 is at either 90° or -270°.
        // So we turn wrist1 so that shoulder + elbow + wrist1 = -270° and we turn wrist2 to either 90° or -270°, whichever is closer.
        public override void LevelGripper()
        {
            float[] jointStateTarget = new float[6];
            //float[] jointStateTarget = new float[RobotJointController.main.JointStates.Length];
            //RobotJointController.main.JointStates.CopyTo(jointStateTarget, 0);

            Debug.Log(string.Format("Current joint state: {0}, {1}, {2}, {3}, {4}, {5}", jointStateTarget[0].ToString("F2"), jointStateTarget[1].ToString("F2"), jointStateTarget[2].ToString("F2"), jointStateTarget[3].ToString("F2"), jointStateTarget[4].ToString("F2"), jointStateTarget[5].ToString("F2")));

            float jointSum = jointStateTarget[1] + jointStateTarget[2] + jointStateTarget[3];
            float difference = -270 - jointSum;

            jointStateTarget[3] = (jointStateTarget[3] + difference);

            float diff90 = 90 - jointStateTarget[4];
            float diff270 = -270 - jointStateTarget[4];

            if (Mathf.Abs(diff90) > Mathf.Abs(diff270))
            {
                jointStateTarget[4] = -270;
            }
            else
            {
                jointStateTarget[4] = 90;
            }

            Debug.Log(string.Format(" Target joint state: {0}, {1}, {2}, {3}, {4}, {5}", jointStateTarget[0].ToString("F2"), jointStateTarget[1].ToString("F2"), jointStateTarget[2].ToString("F2"), jointStateTarget[3].ToString("F2"), jointStateTarget[4].ToString("F2"), jointStateTarget[5].ToString("F2")));
            StartCoroutine(MoveToTargetJointCR(jointStateTarget));
        }

        public /*override*/ void MoveToTargetJoints(float[] jointTargetRad)
        {
            controller.SendCommandMessageToRobot(jointTargetRad[0], jointTargetRad[1], jointTargetRad[2], jointTargetRad[3], jointTargetRad[4], jointTargetRad[5], 65.0f);
        }

        protected override IEnumerator MoveToTargetJointCR(float[] jointTargetDeg, System.Action targetReached = null)
        {
            Debug.Log(string.Format("Moving to target joint state: {0}, {1}, {2}, {3}, {4}, {5}", jointTargetDeg[0].ToString("F2"), jointTargetDeg[1].ToString("F2"), jointTargetDeg[2].ToString("F2"), jointTargetDeg[3].ToString("F2"), jointTargetDeg[4].ToString("F2"), jointTargetDeg[5].ToString("F2")));

            yield return new WaitForEndOfFrame();

            int safety = 0;
            while ((!URRobotState.jointInfoReady) && (safety < 1000))
            {
                yield return new WaitForEndOfFrame();
                safety++;
            }
            if (!URRobotState.jointInfoReady)
            {
                Debug.LogError("Robot is not sending joint state. Throwing generic exception.");
                throw new System.Exception();
            }

            float[] jointTargetRad = new float[6];
            for (int i = 0; i < 6; i++)
            {
                jointTargetRad[i] = jointTargetDeg[i] * Mathf.Deg2Rad;
            }

            float[] differenceFromTarget = new float[6];

            float difference = 0;
            for (int i = 0; i < 6; i++)
            {
                differenceFromTarget[i] = jointTargetRad[i] - (URRobotState.Main.JointsRad[i]/* * Mathf.Deg2Rad*/);
                difference += Mathf.Abs(differenceFromTarget[i]);
            }

            float[] jointChange = new float[6];

            safety = 0;
            while ((difference > maxDifferenceJoint) && (safety < 1000))
            {
                float adjustedChangeFactor = changeFactor;
                if ((difference <= maxDifferenceJoint * 1000) && (difference > maxDifferenceJoint * 100))
                {
                    adjustedChangeFactor = changeFactor * 3;
                }
                else if ((difference <= maxDifferenceJoint * 100) && (difference > maxDifferenceJoint * 10))
                {
                    adjustedChangeFactor = changeFactor * 5;
                }
                else if ((difference <= maxDifferenceJoint * 10) && (difference > maxDifferenceJoint * 1))
                {
                    adjustedChangeFactor = changeFactor * 7;
                }

                jointChange[0] = differenceFromTarget[0] * adjustedChangeFactor;
                jointChange[1] = differenceFromTarget[1] * adjustedChangeFactor;
                jointChange[2] = differenceFromTarget[2] * adjustedChangeFactor;
                jointChange[3] = differenceFromTarget[3] * adjustedChangeFactor;
                jointChange[4] = differenceFromTarget[4] * adjustedChangeFactor;
                jointChange[5] = differenceFromTarget[5] * adjustedChangeFactor;

                JointChange(jointChange);

                yield return new WaitForEndOfFrame();

                difference = 0;
                string dbg = "";
                for (int i = 0; i < 6; i++)
                {
                    differenceFromTarget[i] = jointTargetRad[i] - (URRobotState.Main.JointsRad[i]/* * Mathf.Deg2Rad*/);
                    difference += Mathf.Abs(differenceFromTarget[i]);
                    dbg += URRobotState.Main.JointsRad[i].ToString("F2") + " ";
                }

                safety++;
            }

            targetReached?.Invoke();
        }

        ///// <summary>
        ///// Moves the tcp to a new position given by a vector added to the current tcp position. The optional adjustment factor is to correct a possible difference between the scale of the robot in Unity and the real robot.
        ///// </summary>
        ///// <param name="tcpVector"></param>
        ///// <param name="targetReached"></param>
        ///// <param name="robotAdjustmentFactor"></param>
        //public void RobotCommandMoveTCPVector(float[] tcpVector, System.Action targetReached = null, float robotAdjustmentFactor = 1.0f)
        //{
        //    StartCoroutine(FollowTCPVectorCR(tcpVector, targetReached, robotAdjustmentFactor));
        //}

        protected override IEnumerator FollowTCPVectorCR(float[] tcpVector, System.Action targetReached = null, float robotAdjustmentFactor = 1.0f)
        {
            yield return new WaitForEndOfFrame();

            int safety = 0;
            while ((!URRobotState.tcpInfoReady) && (safety < 1000))
            {
                yield return new WaitForEndOfFrame();
                safety++;
            }
            if (!URRobotState.tcpInfoReady)
            {
                Debug.LogError("Robot is not sending tcp state. Throwing generic exception.");
                throw new System.Exception();
            }

            float[] tcpGoal = new float[6];
            for (int i = 0; i < 6; i++)
            {
                float value = tcpVector[i];
                tcpGoal[i] = URRobotState.Main.Tcp[i] + (value * robotAdjustmentFactor);
            }

            Debug.Log(string.Format("Going from tcp vector ({0} {1} {2} {3} {4} {5}) to tcp vector ({6} {7} {8} {9} {10} {11})",
                (URRobotState.Main.Tcp[0] * Mathf.Rad2Deg).ToString("F2"),
                (URRobotState.Main.Tcp[1] * Mathf.Rad2Deg).ToString("F2"),
                (URRobotState.Main.Tcp[2] * Mathf.Rad2Deg).ToString("F2"),
                (URRobotState.Main.Tcp[3] * Mathf.Rad2Deg).ToString("F2"),
                (URRobotState.Main.Tcp[4] * Mathf.Rad2Deg).ToString("F2"),
                (URRobotState.Main.Tcp[5] * Mathf.Rad2Deg).ToString("F2"),
                (tcpGoal[0] * Mathf.Rad2Deg).ToString("F2"),
                (tcpGoal[1] * Mathf.Rad2Deg).ToString("F2"),
                (tcpGoal[2] * Mathf.Rad2Deg).ToString("F2"),
                (tcpGoal[3] * Mathf.Rad2Deg).ToString("F2"),
                (tcpGoal[4] * Mathf.Rad2Deg).ToString("F2"),
                (tcpGoal[5] * Mathf.Rad2Deg).ToString("F2")));

            float[] differenceFromTarget = new float[6];

            float difference = 0;
            for (int i = 0; i < 6; i++)
            {
                differenceFromTarget[i] = tcpGoal[i] - URRobotState.Main.Tcp[i];
                difference += Mathf.Abs(differenceFromTarget[i]);
            }

            float[] tcpChange = new float[6];

            safety = 0;
            while ((difference > maxDifferenceTcp) && (safety < 1000))
            {
                float adjustedChangeFactor = changeFactor;
                if ((difference <= maxDifferenceTcp * 10) && (difference > maxDifferenceTcp * 5))
                {
                    adjustedChangeFactor = changeFactor * 2;
                }
                else if ((difference <= maxDifferenceTcp * 5) && (difference > maxDifferenceTcp * 3))
                {
                    adjustedChangeFactor = changeFactor * 3;
                }
                else if ((difference <= maxDifferenceTcp * 3) && (difference > maxDifferenceTcp * 1))
                {
                    adjustedChangeFactor = changeFactor * 4;
                }

                tcpChange[0] = differenceFromTarget[0] * adjustedChangeFactor;
                tcpChange[1] = differenceFromTarget[1] * adjustedChangeFactor;
                tcpChange[2] = differenceFromTarget[2] * adjustedChangeFactor;
                tcpChange[3] = 0.0f;// differenceFromTarget[3] * adjustedChangeFactor;
                tcpChange[4] = 0.0f;// differenceFromTarget[4] * adjustedChangeFactor;
                tcpChange[5] = 0.0f;// differenceFromTarget[5] * adjustedChangeFactor;

                TCPChange(tcpChange);

                yield return new WaitForEndOfFrame();

                difference = 0;
                for (int i = 0; i < 6; i++)
                {
                    differenceFromTarget[i] = tcpGoal[i] - URRobotState.Main.Tcp[i];
                    difference += Mathf.Abs(differenceFromTarget[i]);
                    Debug.Log(string.Format("differenceFromTarget: {0} {1} {2} {3} {4} {5}", differenceFromTarget[0] * Mathf.Rad2Deg, differenceFromTarget[1] * Mathf.Rad2Deg, differenceFromTarget[2] * Mathf.Rad2Deg, differenceFromTarget[3] * Mathf.Rad2Deg, differenceFromTarget[4] * Mathf.Rad2Deg, differenceFromTarget[5] * Mathf.Rad2Deg));
                }

                safety++;
            }

            targetReached?.Invoke();
        }

        public override void OpenGripper()
        {
            Debug.Log("Opening Gripper");
            //if (OnRobotComputeBoxGripperCommand.main != null)
            //{
           //     OnRobotComputeBoxGripperCommand.main.SetGripperWidth(80);
            //}
           // else
           // {
           //     controller.SendCommandMessageToRobot(0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 20.0f);
           // }
#if HAVE_ALGORYX
        GripperManager.main.GripperComand(true);
#endif
        }

        public override void CloseGripper()
        {
            Debug.Log("Closing Gripper");
            //if (OnRobotComputeBoxGripperCommand.main != null)
            //{
            //    OnRobotComputeBoxGripperCommand.main.SetGripperWidth(25);
           // }
           // else
           // {
           //     controller.SendCommandMessageToRobot(0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 30.0f);
           // }
#if HAVE_ALGORYX
        GripperManager.main.GripperComand(false);
#endif
        }

        public override void SetGripper(int openingPercentage)
        {
            uint op;
            if (openingPercentage < 0)
            {
                op = 0;
            }
            else if (openingPercentage > 100)
            {
                op = 100;
            }
            else
            {
                op = (uint)openingPercentage;
            }

            Debug.Log("Setting Gripper to " + openingPercentage);
            //if (OnRobotComputeBoxGripperCommand.main != null)
            //{
            //    OnRobotComputeBoxGripperCommand.main.SetGripperWidth(op);
            //}
            //else
            //{
            //    throw new System.NotImplementedException("Cannot set gripper to specific opening percentages without OnRobot gripper.");
            //}
        }

        public override void TurnOffLimits()
        {
            //StatusGUI.main.SetLimitStatus(false);
            controller.SendCommandMessageToRobot(0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 40.0f);
        }

        public override void TurnOnLimits()
        {
            //StatusGUI.main.SetLimitStatus(true);
            controller.SendCommandMessageToRobot(0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 50.0f);
        }

        public /*override*/ void TurnOnFreedriveMode()
        {
            controller.SendCommandMessageToRobot(0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 70.0f);
        }

        public /*override*/ void TurnOffFreedriveMode()
        {
            controller.SendCommandMessageToRobot(0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 80.0f);
        }

        public /*override*/ void SetSpeedForGotoJoints(float speed)
        {
            controller.SendCommandMessageToRobot(0.0f, 0.0f, 0.0f, 0.0f, 0.0f, speed, 90.0f);
        }


        public /*override*/ void SetAccelerationForGotoJoints(float acceleration)
        {
            controller.SendCommandMessageToRobot(0.0f, 0.0f, 0.0f, 0.0f, 0.0f, acceleration, 95.0f);
        }

        // Careful with this this!
        public /*override*/ void ApplySomeForce(bool isYdirection)
        {
            controller.SendCommandMessageToRobot(0.0f, 0.0f, 0.0f, 0.0f, 0.0f, isYdirection? 10.0f : 20.0f, isYdirection? 500.0f : 500.0f);
        }

        public /*override*/ void PickUpTile()
        {
            controller.SendCommandMessageToRobot(0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 600.0f);
        }
    }

    [System.Serializable]
    public class MovementPath
    {
        public string name = "";
        public List<Transform> operations = new List<Transform>();
        public bool isOn;
        public LineRenderer lineRend;
        public List<RobotJointState> jointStates = new List<RobotJointState>();
    }

    [System.Serializable]
    public class RobotJointState
    {
        public float[] jointStates = new float[6];

        public void SetJointStates(float[] js)
        {
            if (js.Length != 6)
            {
                return;
            }

            for (int i = 0; i < 6; i++)
            {
                jointStates[i] = js[i];
            }
        }
    }
}
