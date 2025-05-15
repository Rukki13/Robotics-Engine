using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using MathNet.Numerics.LinearAlgebra.Single;
using System;

    public class SimJointController : MonoBehaviour {

        [Serializable]
        public class SimJoint {
            public Transform transform;
            public Vector3 axis;
            public float minRotation;
            public float maxRotation;
        }
        public List<SimJoint> joints = new List<SimJoint>();

    public Transform origin;
    public Transform tcp;
}
