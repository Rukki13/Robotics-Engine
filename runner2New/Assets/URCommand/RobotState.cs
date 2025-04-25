using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TruRobotCommandUR {
    public abstract class RobotState : MonoBehaviour
    {
        public static RobotState Main
        {
            get { return mainBf; }
            protected set
            {
                if (mainBf != null)
                {
                    // If we want multiple robots per scene, this needs some further development, but currently the assumption is to only have one robot per scene
                    Debug.LogError(string.Format("There can only be one RobotState per scene. RobotState already present: {0}. Erroneous additional RobotState: {1}", mainBf.GetType().Name, value.GetType().Name));
                }
                else
                {
                    mainBf = value;
                    Debug.Log("Set RobotState to " + mainBf.GetType().Name);
                }
            }
        }
        private static RobotState mainBf = null;
        //public TruDriver Driver { get; protected set; } = null;

        public int NumberOfJoints { get; protected set; }

        public abstract float[] Tcp { get; protected set; }
        public abstract float[] JointsRad { get; protected set; }
        public abstract float[] JointsDeg { get; protected set; }

        protected abstract void UpdateTcpReal();
        protected abstract void UpdateTcpSimulated();
        protected abstract void UpdateJointsReal();
        protected abstract void UpdateJointsSimulated();

        private System.Action updateTcpAction;
        private System.Action updateJointsAction;

        private void Update()
        {
            updateTcpAction();
            updateJointsAction();
        }

        // Should be called by Start() of every implementation
        protected void Init()
        {
            //    updateJointsAction += UpdateJointsReal;
            //Driver = TruDriver.Main;
            //
            //if (Driver.RobotType == RobotType.Real)
            //{
            //    updateTcpAction += UpdateTcpReal;
            //    updateJointsAction += UpdateJointsReal;
            //}
            //else if (Driver.RobotType == RobotType.Simulated)
            //{
            //    updateTcpAction += UpdateTcpSimulated;
            //    updateJointsAction += UpdateJointsSimulated;
            //}
        }
    }
}
