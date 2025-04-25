using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TruRobotCommand
{
    public class RealKinova : TruDriver
    {
        private RobotCommandControllerKinova controller;

        public float[] CurrentTcp { get; private set; } = new float[6];
        public float[] CurrentJoints { get; private set; } = new float[7];

        public float[] CurrentTcpForce { get; private set; } = new float[6];
        public float[] CurrentTcpTorque { get; private set; } = new float[7];

        //private readonly float maxDifferenceJoint = 0.001f;
        //private readonly float maxDifferenceTcp = 0.01f;
        //private readonly float changeFactor = 1.0f;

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
            RobotName = "KINOVA Gen3";
        }

        private void Start()
        {
            if (TruRobotConfig.RobotCommandController is RobotCommandControllerKinova)
            {
                controller = (RobotCommandControllerKinova)TruRobotConfig.RobotCommandController;
                controller.SetDriver(this);
            }
            else
            {
                Debug.LogError("Wrong RobotCommandController type");
                return;
            }
            //linearFactor = TruRobotConfig.LinearFactor;
            //rotateFactor = TruRobotConfig.RotateFactor;
            //jointFactor = TruRobotConfig.JointFactor;

            Init();
        }

        private void Update()
        {
            CurrentTcp = controller.CurrentTcp; // TODO: This can be improved :(
            CurrentJoints = controller.CurrentJoints;
            CurrentTcpForce = controller.CurrentTcpForce; // TODO: This can be improved :(
            CurrentTcpTorque = controller.CurrentTcpTorque;

            if (Input.GetKeyDown(KeyCode.Space)) {
                StopRobotMovement();
            }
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

        public override void MoveOneDimension(int movementAxis)
        {
            int changeIndex = 0;
            float changeValue = 0.0f;

            switch (movementAxis)
            {
                case 0: // Up
                    changeIndex = 0;
                    changeValue = TruRobotConfig.LinearFactor;
                    break;
                case 1: // Down
                    changeIndex = 0;
                    changeValue = -TruRobotConfig.LinearFactor;
                    break;
                case 2: // Left
                    changeIndex = 1;
                    changeValue = TruRobotConfig.LinearFactor;
                    break;
                case 3: // Right
                    changeIndex = 1;
                    changeValue = -TruRobotConfig.LinearFactor;
                    break;
                case 4: // Forward
                    changeIndex = 2;
                    changeValue = TruRobotConfig.LinearFactor;
                    break;
                case 5: // Backward
                    changeIndex = 2;
                    changeValue = -TruRobotConfig.LinearFactor;
                    break;
                case 6: // Left (Roll)
                    changeIndex = 4;
                    changeValue = TruRobotConfig.RotateFactor;
                    break;
                case 7: // Right (Roll)
                    changeIndex = 4;
                    changeValue = -TruRobotConfig.RotateFactor;
                    break;
                case 8: // Forward (Pitch)
                    changeIndex = 3;
                    changeValue = TruRobotConfig.RotateFactor;
                    break;
                case 9: // Backward (Pitch)
                    changeIndex = 3;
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
                case 12: // Actuator 1 +
                    changeIndex = 0;
                    changeValue = TruRobotConfig.JointFactor;
                    break;
                case 13: // Actuator 1 -
                    changeIndex = 0;
                    changeValue = -TruRobotConfig.JointFactor;
                    break;
                case 14: // Actuator 2 +
                    changeIndex = 1;
                    changeValue = TruRobotConfig.JointFactor;
                    break;
                case 15: // Actuator 2 -
                    changeIndex = 1;
                    changeValue = -TruRobotConfig.JointFactor;
                    break;
                case 16: // Actuator 3 +
                    changeIndex = 2;
                    changeValue = TruRobotConfig.JointFactor;
                    break;
                case 17: // Actuator 3 -
                    changeIndex = 2;
                    changeValue = -TruRobotConfig.JointFactor;
                    break;
                case 18: // Actuator 4 +
                    changeIndex = 3;
                    changeValue = TruRobotConfig.JointFactor;
                    break;
                case 19: // Actuator 4 -
                    changeIndex = 3;
                    changeValue = -TruRobotConfig.JointFactor;
                    break;
                case 20: // Actuator 5 +
                    changeIndex = 4;
                    changeValue = TruRobotConfig.JointFactor;
                    break;
                case 21: // Actuator 5 -
                    changeIndex = 4;
                    changeValue = -TruRobotConfig.JointFactor;
                    break;
                case 22: // Actuator 6 +
                    changeIndex = 5;
                    changeValue = TruRobotConfig.JointFactor;
                    break;
                case 23: // Actuator 6 -
                    changeIndex = 5;
                    changeValue = -TruRobotConfig.JointFactor;
                    break;
                case 24: // Actuator 7 +
                    changeIndex = 6;
                    changeValue = TruRobotConfig.JointFactor;
                    break;
                case 25: // Actuator 7 -
                    changeIndex = 6;
                    changeValue = -TruRobotConfig.JointFactor;
                    break;
                default:
                    Debug.LogError("Unknown movement axis");
                    return;
            }

            // Are we moving the TCP or a joint?
            if (movementAxis < 12)
            {
                float[] newPose = { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f };
                newPose[changeIndex] = changeValue;
                TCPChange(newPose);
            }
            else
            {
                float[] newPose = { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f };
                newPose[changeIndex] = changeValue;
                JointChange(newPose);
            }
        }

        public void MoveMultiDimension(float[] newPose, bool TCP)
        {
            if (TCP)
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
            //Debug.Log(string.Format("TCP Change: {0} {1} {2} {3} {4} {5}", f[0], f[1], f[2], f[3], f[4], f[5]));
            controller.SendTcpCommand(f);
        }

        public override void GotoTCP(float[] f, bool checkCollisionReaction = false)
        {
            controller.SetTCP(f);
        }

        public override void JointChange(float[] f, bool checkCollisionReaction = false)
        {
            Debug.LogError("Not implemented for Kinova yet");
            controller.SendJointCommand(f);
        }
        public override void GotoJoint(float[] f, bool checkCollisionReaction = false)
        {
            controller.SetJoints(f);
        }

        public override void StopRobotMovement(bool force = true)
        {
            controller.StopRobotMovement(force);
        }

        public override void CollisionReaction()
        {
            Debug.LogError("Not implemented for Kinova yet");
        }

        protected override IEnumerator FollowPathCR(List<RobotJointState> path)
        {
            Debug.LogError("Not implemented for Kinova yet");
            yield return new WaitForEndOfFrame();
        }

        public override void LevelGripper()
        {
            controller.LevelGripper();
        }

        protected override IEnumerator MoveToTargetJointCR(float[] jointTargetDeg, Action targetReached = null)
        {
            Debug.LogError("Not implemented for Kinova yet");
            yield return new WaitForEndOfFrame();
        }

        protected override IEnumerator FollowTCPVectorCR(float[] tcpVector, Action targetReached = null, float robotAdjustmentFactor = 1)
        {
            Debug.LogError("Not implemented for Kinova yet");
            yield return new WaitForEndOfFrame();
        }

        public override void OpenGripper()
        {
            controller.OpenGripper();
        }

        public override void CloseGripper()
        {
            controller.CloseGripper();
        }

        public override void SetGripper(int openingPercentage)
        {
            int op;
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
                op = openingPercentage;
            }

            controller.SetGripper(op);
        }

        public override void TurnOffLimits()
        {
            Debug.LogError("Not implemented for Kinova yet");
        }

        public override void TurnOnLimits()
        {
            Debug.LogError("Not implemented for Kinova yet");
        }
    }
}
