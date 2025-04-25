using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TruRobotCommandUR {
    public abstract class RobotCommandController : MonoBehaviour
    {
        //[Header("Speed factors")]
        public float linearFactor = 0.01f;
        public float rotateFactor = 0.1f;
        public float jointFactor = 0.1f;
        public float linearFactor6D = 0.01f;
        public float rotateFactor6D = 0.1f;

        public float maxSafetyForce = 20;

        protected void Init()
        {
            TruRobotConfig.LinearFactor = linearFactor;
            TruRobotConfig.RotateFactor = rotateFactor;
            TruRobotConfig.JointFactor = jointFactor;
            TruRobotConfig.LinearFactor6D = linearFactor6D;
            TruRobotConfig.RotateFactor6D = rotateFactor6D;
        }
    }
}
