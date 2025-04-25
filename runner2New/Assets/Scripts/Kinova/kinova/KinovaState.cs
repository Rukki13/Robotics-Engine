using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//using BioIK;

namespace TruRobotCommand
{
    public class KinovaState : RobotState
    {
        //public BioJoint[] robotJoints;

        public List<Transform> robotjoints;
        public Transform tcpPoint;
        public bool RobotOK { get; private set; } = false;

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
            }
        }

        public override float[] JointsRad
        {
            get
            {
                jointStatesRad[0] = jointStates[0] * Mathf.Deg2Rad;
                jointStatesRad[1] = jointStates[1] * Mathf.Deg2Rad;
                jointStatesRad[2] = jointStates[2] * Mathf.Deg2Rad;
                jointStatesRad[3] = jointStates[3] * Mathf.Deg2Rad;
                jointStatesRad[4] = jointStates[4] * Mathf.Deg2Rad;
                jointStatesRad[5] = jointStates[5] * Mathf.Deg2Rad;
                jointStatesRad[6] = jointStates[6] * Mathf.Deg2Rad;

                return jointStatesRad;
            }
            protected set
            {
                jointStates[0] = value[0] * Mathf.Rad2Deg;
                jointStates[1] = value[1] * Mathf.Rad2Deg;
                jointStates[2] = value[2] * Mathf.Rad2Deg;
                jointStates[3] = value[3] * Mathf.Rad2Deg;
                jointStates[4] = value[4] * Mathf.Rad2Deg;
                jointStates[5] = value[5] * Mathf.Rad2Deg;
                jointStates[6] = value[6] * Mathf.Rad2Deg;
            }
        }

        public override float[] JointsDeg
        {
            get
            {
                return jointStates;
            }
            protected set
            {
                // copy the values because arrays are reference types
                jointStates[0] = value[0];
                jointStates[1] = value[1];
                jointStates[2] = value[2];
                jointStates[3] = value[3];
                jointStates[4] = value[4];
                jointStates[5] = value[5];
                jointStates[6] = value[6];
            }
        }
        // backing fields
        private float[] jointStates; // in deg
        private float[] jointStatesRad;
        private float[] tcp = new float[6];

        //private BioJoint.Motion[] bioJointMotions;

        private void Awake()
        {
            if (Main == null)
            {
                Main = this;
            }

            NumberOfJoints = 7;

            jointStates = new float[NumberOfJoints];
            jointStatesRad = new float[NumberOfJoints];
            for (int i = 0; i < jointStates.Length; i++)
            {
                jointStates[i] = 0.0f;
            }
        }

        private void Start()
        {
            Init();
            RobotOK = CheckConfig();
            if (RobotOK)
            {
                Debug.Log("Robot OK");
            }
        }

        protected override void UpdateJointsReal()
        {
            JointsDeg = (Driver as RealKinova).CurrentJoints;

            //robotjoints[0].localEulerAngles = new Vector3(0, JointsDeg[0], 180);
            //robotjoints[1].localEulerAngles = new Vector3(JointsDeg[1], 0, -90);
            //robotjoints[2].localEulerAngles = new Vector3(JointsDeg[2], 0, 90);
            //robotjoints[3].localEulerAngles = new Vector3(JointsDeg[3], 0,-90);
            //robotjoints[4].localEulerAngles = new Vector3(JointsDeg[4], 0, 90);
            //robotjoints[5].localEulerAngles = new Vector3(JointsDeg[5], 0, -90);
            //robotjoints[6].localEulerAngles = new Vector3(JointsDeg[6] + 180, 0, 90);


            robotjoints[0].localEulerAngles = new Vector3(-90, 0, JointsDeg[0]);
            robotjoints[1].localEulerAngles = new Vector3(0, -90, -JointsDeg[1]);
            robotjoints[2].localEulerAngles = new Vector3(0, 90, JointsDeg[2]);
            robotjoints[3].localEulerAngles = new Vector3(0, -90, -JointsDeg[3]);
            robotjoints[4].localEulerAngles = new Vector3(0, 90, JointsDeg[4]);
            robotjoints[5].localEulerAngles = new Vector3(0, -90, -JointsDeg[5]);
            robotjoints[6].localEulerAngles = new Vector3(0, 90, JointsDeg[6]);
        }

        protected override void UpdateJointsSimulated()
        {
            if (RobotOK)
            {
                //robotjoints[0].localEulerAngles = new Vector3(0, 0, 0);
                //robotjoints[1].localEulerAngles = new Vector3(0, 0, 0);
                //robotjoints[2].localEulerAngles = new Vector3(0, 0, 0);
                //robotjoints[3].localEulerAngles = new Vector3(0, 0, 0);
                //robotjoints[4].localEulerAngles = new Vector3(0, 0, 0);
                //robotjoints[5].localEulerAngles = new Vector3(0, 0, 0);
                //robotjoints[6].localEulerAngles = new Vector3(0, 0, 0);



                //for (int i = 0; i < bioJointMotions.Length; i++)
                //{
                //    jointStates[i] = (float)bioJointMotions[i].CurrentValue;
                //}
            }
        }

        protected override void UpdateTcpReal()
        {
            Tcp = (Driver as RealKinova).CurrentTcp;
            tcpPoint.localPosition = new Vector3(-Tcp[0], Tcp[1], Tcp[2]);

            Quaternion q = TransformationManager.main.ToQuaternion(new Vector3(Tcp[3], Tcp[4], Tcp[5]), false);
            tcpPoint.localRotation = new Quaternion(q.x, -q.y, -q.z, q.w);
        }

        protected override void UpdateTcpSimulated()
        {
            Vector3 pos = Vector3.zero ;//(Driver as SimulatedKinova).ikTarget.position;
            Vector3 rot = Vector3.zero;//Driver as SimulatedKinova).ikTarget.rotation.eulerAngles;

            tcp[0] = pos.x;
            tcp[1] = pos.y;
            tcp[2] = pos.z;
            tcp[3] = rot.x;
            tcp[4] = rot.y;
            tcp[5] = rot.z;
        }

        private bool CheckConfig()
        {
            //if (robotJoints.Length == 0)
            //{
            //    Debug.Log("No robot joints defined for WebRTC.");
            //    return false;
            //}
            //
            //if (robotJoints.Length != NumberOfJoints)
            //{
            //    Debug.LogError(string.Format("Wrong number of joints ({0}) for the Kinova Gen3 robot ({1})", robotJoints.Length, NumberOfJoints));
            //    return false;
            //}
            //
            //bioJointMotions = new BioJoint.Motion[NumberOfJoints];
            //for (int i = 0; i < robotJoints.Length; i++)
            //{
            //    BioJoint currentJoint = robotJoints[i];
            //
            //    if (
            //        (currentJoint.X.Enabled && currentJoint.Y.Enabled) ||
            //        (currentJoint.X.Enabled && currentJoint.Z.Enabled) ||
            //        (currentJoint.Z.Enabled && currentJoint.Y.Enabled)
            //       )
            //    {
            //        Debug.LogError(string.Format("Joint {0} has more than one degree of freedom.", currentJoint.name));
            //        return false;
            //    }
            //    else
            //    {
            //        BioJoint.Motion enabledDimension = null;
            //        if (currentJoint.X.Enabled)
            //        {
            //            enabledDimension = currentJoint.X;
            //        }
            //        else if (currentJoint.Y.Enabled)
            //        {
            //            enabledDimension = currentJoint.Y;
            //        }
            //        else if (currentJoint.Z.Enabled)
            //        {
            //            enabledDimension = currentJoint.Z;
            //        }
            //
            //        if (enabledDimension != null)
            //        {
            //            bioJointMotions[i] = enabledDimension;
            //        }
            //        else
            //        {
            //            Debug.LogError(string.Format("Joint {0} has no degree of freedom (no axis enabled).", currentJoint.name));
            //            return false;
            //        }
            //    }
            //}

            return true;
        }
    }
}
