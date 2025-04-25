using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TruRobotCommandUR
{
    public enum RobotType { Real, Simulated };

    public abstract class TruDriver : MonoBehaviour
    {
        public static TruDriver Main  // The implementation is responsible for setting this
        {
            get { return mainBf; }
            protected set
            {
                if (mainBf != null)
                {
                    // If we want multiple robots per scene, this needs some further development, but currently the assumption is to only have one robot per scene
                    Debug.LogError(string.Format("There can only be one TruDriver per scene. TruDriver already present: {0}. Erroneous additional TruDriver: {1}", mainBf.GetType().Name, value.GetType().Name));
                }
                else
                {
                    mainBf = value;
                    Debug.Log("Set TruDriver to " + mainBf.GetType().Name);
                }
            }
        }
        private static TruDriver mainBf = null;
        public RobotState State { get; protected set; } = null;

        public RobotType RobotType { get; protected set; }
        public string RobotName { get; protected set; }

        protected bool continueMove = false;
        protected System.Threading.Thread moveThread;
        protected bool collisionReactionInProgress = false;

        public abstract void MoveOneDimension(int movementAxis);

        public abstract void TCPChange(float[] f, bool checkCollisionReaction = false);
        public abstract void GotoTCP(float[] f, bool checkCollisionReaction = false);
        public abstract void GotoSmooth(int count);
        public abstract void SetSmoothPosition(float[] f, int index);

        public abstract void GotoJoints(float[] f, bool checkCollisionReaction = false);

        public void TCPChange(Vector3 translation, Vector3 rotation, bool checkCollisionReaction = false)
        {
            TCPChange(new float[] { translation[0], translation[1], translation[2], rotation[0], rotation[1], rotation[2] });
        }
        public abstract void JointChange(float[] f, bool checkCollisionReaction = false);
        public abstract void StopRobotMovement(bool force = true);

        public abstract void CollisionReaction();
        public abstract void OpenGripper();
        public abstract void CloseGripper();
        public abstract void SetGripper(int openingPercentage); // from 0% open to 100% open
        public abstract void TurnOffLimits();
        public abstract void TurnOnLimits();

        public void FollowPath(List<RobotJointState> path)
        {
            StartCoroutine(FollowPathCR(path));
        }
        protected abstract IEnumerator FollowPathCR(List<RobotJointState> path);
        public abstract void LevelGripper();
        public void MoveToJointTarget(float[] jointTargetDeg, System.Action targetReached = null)
        {
            //StartCoroutine(MoveToTargetJointCR(jointTargetDeg, targetReached));
            //StartCoroutine(MoveToTargetJointCRTest(jointTargetDeg[0], jointTargetDeg[1], jointTargetDeg[2], jointTargetDeg[3], jointTargetDeg[4], jointTargetDeg[5], targetReached));
        }
        protected abstract IEnumerator MoveToTargetJointCR(float[] jointTargetDeg, System.Action targetReached = null);
        //protected abstract IEnumerator MoveToTargetJointCRTest(float j0, float j1, float j2, float j3, float j4, float j5, System.Action targetReached = null);

        /// <summary>
        /// Moves the tcp to a new position given by a vector added to the current tcp position. The optional adjustment factor is to correct a possible difference between the scale of the robot in Unity and the real robot.
        /// </summary>
        /// <param name="tcpVector"></param>
        /// <param name="targetReached"></param>
        /// <param name="robotAdjustmentFactor"></param>
        public void MoveTCPVector(float[] tcpVector, System.Action targetReached = null, float robotAdjustmentFactor = 1.0f)
        {
            StartCoroutine(FollowTCPVectorCR(tcpVector, targetReached, robotAdjustmentFactor));
        }
        protected abstract IEnumerator FollowTCPVectorCR(float[] tcpVector, System.Action targetReached = null, float robotAdjustmentFactor = 1.0f);

        // TODO: For Simulated Kinova this does not work because of threading (can't get the position of a Transform in a Thread that is not the main Thread)
        public void StartMovement(int movementAxis)
        {
            //Debug.Log("Start Movemove");
            if (!collisionReactionInProgress)
            {
                continueMove = true;
                moveThread = new System.Threading.Thread(MoveRobot);
                moveThread.Name = "moveThread";
                moveThread.Start(movementAxis);
            }
        }

        public void StopMovement()
        {
            Debug.Log("Stop movement");
            continueMove = false;
        }

        public void SimulatedCollisionReaction()
        {
            throw new System.NotImplementedException();
        }

        protected void MoveRobot(object movementAxis)
        {
            Debug.Log("Start movement " + movementAxis);
            int movAx = (int)movementAxis;
            while (continueMove)
            {
                MoveOneDimension(movAx);
            }
            //StopRobotMovement();
        }

        // Should be called by Start() of every implementation
        protected void Init()
        {
            State = RobotState.Main;
        }
    }
}