using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using System.Collections;
using System;
using MathNet.Numerics.LinearAlgebra.Single;
using static SimArm;
using System.Threading;
using TMPro;
using UnityEngine.UIElements;
using TruOS.Shared;
using TruOS.Features.TransformationSpaces;

public class SimArm : Driver, IArmDriver
{

    [Configurable]
    public ArmDevice arm;

    [Configurable]
    public string ikSolverId;
    public SimJointController simJoints;

    [SerializeField] private TransformationSpace _transformationSpace;
    public TransformationSpace TransformationSpace => _transformationSpace;

    public IKSolver iKSolver = new IKSolver();

    public string[] programNames { get { return new string[0]; } }
    //public float[] angles { get { return iKSolver.angle; } }
    //public Transformation tcpTransformation { get { return new Transformation(iKSolver.pos, iKSolver.rot); } }

    public override void Initialize()
    {
        base.Initialize();
        if (Ownership == Ownership.Local)
        {

            simJoints = FindObjectsOfType<SimJointController>().FirstOrDefault(val => val.gameObject.name == ikSolverId);
            iKSolver.Start(simJoints.origin, simJoints.tcp, simJoints.joints);
        }
    }


    bool jog;
    bool linearJog;
    Vector3 joglinearVelocity;
    Vector3 jogangularVelocity;
    public float[] jogangularVelocities;


    public void JogJoints(float[] angularVelocities, float accelerationAngular)
    {
        jog = true;
        linearJog = false;
        jogangularVelocities = angularVelocities.Concat(new float[3]).ToArray();
    }


    public void JogJointsTarget(float[] targetAngles, float angularVelocity, float angularAcceleration)
    {
        jog = true;
        linearJog = false;
        jogangularVelocities = targetAngles.Select((val, index) => val - arm._jointAngles[index]).ToArray();
        for (int i = 0; i < 6; i++)
        {
            if (float.IsNaN(jogangularVelocities[i]))
            {
                Debug.Log("Asgd3");
            }
        }


    }


    public void JogCartesian(Vector3 linearVelocity, Vector3 angularVelocity, float accelerationLinear, float accelerationAngular)
    {
        jog = true;
        linearJog = true;
        joglinearVelocity = linearVelocity;
        jogangularVelocity = angularVelocity;
    }
    public void JogCartesianTarget(Vector3 targetPosition, Vector3 targetRotation, float linearVelocity, float angularVelocity, float accelerationLinear, float accelerationAngular)
    {
        jog = true;
        linearJog = true;
        joglinearVelocity = targetPosition - iKSolver.pos;
        //jogangularVelocity = (Quaternion.Inverse(Quaternion.Euler(iKSolver.rot)) * Quaternion.Euler(targetRotation)).eulerAngles;

        Quaternion q_1 = Quaternion.Euler(iKSolver.rot).normalized;
        Quaternion q_2 = Quaternion.Euler(targetRotation).normalized;

        var q_ω = q_2 * Quaternion.Inverse(q_1);

        q_ω.ToAngleAxis(out float angle, out Vector3 axis);

        jogangularVelocity = angle * axis * 0.1f; ;

        //iKSolver.rot = (Quaternion.Euler(targetRotation)).eulerAngles; ;
    }



    bool running;
    public void MoveCartesian(Vector3 position, Vector3 rotation, float linearVelocity, float angularVelocity, float accelerationLinear, float accelerationAngular)
    {
        try
        {
            running = true;
            var startPosition = iKSolver.pos;
            var startRotation = iKSolver.rot;
            var targetPosition = position;
            float distance = (startPosition - targetPosition).magnitude;
            System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
            sw.Start();
            iKSolver.failed = false;
            iKSolver.linearMove = true;
            while (running && sw.Elapsed.TotalSeconds < distance / linearVelocity)
            {
                iKSolver.pos = Vector3.Lerp(startPosition, targetPosition, (float)sw.Elapsed.TotalSeconds / (distance / linearVelocity));
                iKSolver.rot = Vector3.Lerp(startRotation, rotation, (float)sw.Elapsed.TotalSeconds / (distance / linearVelocity));
                Thread.Sleep(1);
                if (iKSolver.failed)
                {
                    throw new Exception("Failed Cartesian Move");
                }
            }
        }
        finally
        {
            running = false;
        }
    }

    public void MoveJoints(float[] angles, float angularVelocity, float angularAcceleration)
    {
        try
        {
            running = true;
            var startAngles = iKSolver.angle.ToArray();
            float maxAngle = angles.Select((val, index) => Mathf.Abs(val - iKSolver.angle[index])).Max();
            System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
            sw.Start();
            iKSolver.failed = false;
            iKSolver.linearMove = false;

            float expectedTime = maxAngle / angularVelocity;
            while (running && sw.Elapsed.TotalSeconds < expectedTime)
            {

                for (int i = 0; i < angles.Length; i++)
                {
                    iKSolver.angle[i] = Mathf.Lerp(startAngles[i], angles[i], (float)sw.Elapsed.TotalSeconds / expectedTime);
                }
                Thread.Sleep(1);
                if (iKSolver.failed)
                {
                    throw new Exception("Failed Joint Move");
                }
            }
        }
        finally
        {
            running = false;
        }

    }


    public void PlayProgram(string programName)
    {

    }

    public void Pause()
    {

    }

    public void Continue()
    {

    }
    // public static float WrapAngle(float angle) {
    //     angle = (angle + 180) % 360;
    //     if (angle < 0)
    //         angle += 360;
    //     return angle;
    // }

    public static float WrapAngle(float angle)
    {
        angle = angle % 360;  // Get the remainder after dividing by 360
        if (angle < 0)
        {
            angle += 360;  // If the angle is negative, add 360 to make it positive
        }
        return angle;
    }

    // Example usage with a Vector3 (Euler angles)
    public static Vector3 WrapEulerAngles(Vector3 eulerAngles)
    {
        eulerAngles.x = WrapAngle(eulerAngles.x);
        eulerAngles.y = WrapAngle(eulerAngles.y);
        eulerAngles.z = WrapAngle(eulerAngles.z);
        return eulerAngles;
    }

    void Update()
    {
        if (Ownership == Ownership.Local)
        {
            if (!running)
            {
                if (jog)
                {
                    if (linearJog)
                    {
                        iKSolver.linearMove = true;
                        iKSolver.pos += Time.deltaTime * joglinearVelocity;
                        iKSolver.rot += Time.deltaTime * jogangularVelocity;
                        //iKSolver.rot = WrapEulerAngles(iKSolver.rot);
                    }
                    else
                    {
                        iKSolver.linearMove = false;
                        for (int i = 0; i < iKSolver.angle.Length; i++)
                        {
                            iKSolver.angle[i] += Time.deltaTime * jogangularVelocities[i];
                        }
                    }
                }
            }
            for (int i = 0; i < 6; i++)
            {
                if (float.IsNaN(iKSolver.angle[i]))
                {
                    Debug.Log("Asgd3");
                }
            }

            iKSolver.Update();

            for (int i = 0; i < 6; i++)
            {
                iKSolver.angle[i] = Mathf.Clamp(iKSolver.angle[i], -360, 360);
            }
            for (int i = 0; i < 6; i++)
            {
                if (float.IsNaN(iKSolver.angle[i]))
                {
                    Debug.Log("Asgd3");
                }
            }
            if (Ownership == Ownership.Local)
            {
                for (int i = 0; i < 6; i++)
                {
                    arm._jointAngles[i] = iKSolver.angle[i];
                }
                arm._tcpTransformation = new Transformation(iKSolver.pos, iKSolver.rot);
            }
        }
    }

    public void Stop()
    {
        jog = false;
        running = false;
    }

    void IArmDriver.Reset()
    {
        throw new NotImplementedException();
    }



    //public void JointMoveManual(JointAngles jointAngles) {
    //    ikSolver.linearMove = false;
    //    for (int i = 0; i < 6; i++) {
    //        ikSolver.angle[i] = jointAngles[i];
    //    }
    //}
    //
    //public void LinearMoveManual(Transformation target) {
    //    ikSolver.linearMove = true;
    //    ikSolver.pos = target.position;
    //    ikSolver.rot = target.rotation;
    //}
    //public IEnumerator JointMove(JointAngles targetJointAngles) {
    //    ikSolver.linearMove = false;
    //    for (int i = 0; i < 6; i++) {
    //        ikSolver.angle[i] = targetJointAngles[i];
    //    }
    //    yield return null;
    //}
    //
    //public IEnumerator LinearMove(Transformation targetTransformation) {
    //    ikSolver.linearMove = true;
    //    ikSolver.pos = targetTransformation.position;
    //    ikSolver.rot = targetTransformation.rotation;
    //    yield return null;
    //}
    [Serializable]
    public class IKSolver
    {
        public float[] angle = new float[6];
        public float[] prevAngle = new float[6];
        public Vector3[] dim = new Vector3[6];             // local dimensions of each joint
        public Vector3[] point = new Vector3[7];           // world position of joint end
        public Vector3[] axis = new Vector3[6];            // local direction of each axis
        public Quaternion[] rotation = new Quaternion[6];  // local rotation(quaternion) of joint relative to its parent
        public Quaternion[] wRotation = new Quaternion[6]; // world rotation(quaternion) of joint
        public Vector3 pos;                                // reference(target) position
        public Vector3 rot;                                // reference(target) pose
        public float lambda = 0.1f;
        public float[] minAngle = new float[6];            // limits of joint rotatation
        public float[] maxAngle = new float[6];



        public List<SimJointController.SimJoint> joints = new List<SimJointController.SimJoint>();
        public Transform origin;
        public Transform tcp;

        public int jointCount = 6;


        // Start is called before the first frame update
        public void Start(Transform origin, Transform tcp, List<SimJointController.SimJoint> joints)
        {
            this.joints = joints;
            this.origin = origin;
            this.tcp = tcp;
            for (int i = 0; i < jointCount - 1; i++)
            {
                dim[i] = joints[i + 1].transform.localPosition;
            }
            dim[5] = tcp.localPosition;
            for (int i = 0; i < jointCount; i++)
            {
                axis[i] = joints[i].axis;
            }

            angle[0] = 0f;
            angle[1] = 0f;
            angle[2] = 0;    // bend elbow
            angle[3] = 0f;
            angle[4] = 0f;
            angle[5] = 0f;

            // limits of joint rotation
            for (int i = 0; i < jointCount; i++) // You can set different values for each joint.
            {
                minAngle[i] = joints[i].minRotation;
                maxAngle[i] = joints[i].maxRotation;
            }
        }

        public bool linearMove;


        public bool failed = false;
        // Update is called once per frame
        public void Update()
        {


            if (linearMove)
            {
                bool success = CalcIK();
                if (success)
                {
                    for (int i = 0; i < jointCount; i++)
                    {
                        rotation[i] = Quaternion.AngleAxis(angle[i], axis[i]);
                        joints[i].transform.localRotation = rotation[i];
                        prevAngle[i] = angle[i];
                    }
                }
                else
                {
                    failed = true;
                }

            }
            else
            {
                pos = origin.InverseTransformPoint(tcp.position);
                rot = (Quaternion.Inverse(origin.rotation) * tcp.rotation).eulerAngles;
                for (int i = 0; i < jointCount; i++)
                {
                    rotation[i] = Quaternion.AngleAxis(Mathf.Clamp(angle[i], minAngle[i], maxAngle[i]), axis[i]);
                    joints[i].transform.localRotation = rotation[i];
                    prevAngle[i] = angle[i];
                }
            }


        }

        bool CalcIK()
        {
            int count = 0;
            bool outOfLimit = false;
            for (int i = 0; i < 100; i++)   // iteration
            {
                count = i;
                // find position/pose of hand
                ForwardKinematics();

                // calculate position/pose error from reference
                var err = CalcErr();    // 6x1 matrix(vector)
                float err_norm = (float)err.L2Norm();
                if (err_norm < 1E-3)
                {
                    for (int ii = 0; ii < jointCount; ii++)
                    {
                        if (angle[ii] < minAngle[ii] || angle[ii] > maxAngle[ii])
                        {
                            outOfLimit = true;
                            break;
                        }
                    }
                    break;
                }

                // create jacobian
                var J = CalcJacobian(); // 6x6 matrix

                // correct angle of joionts
                var dAngle = lambda * J.PseudoInverse() * err; // 6x1 matrix
                for (int ii = 0; ii < jointCount; ii++)
                {
                    angle[ii] += dAngle[ii, 0] * Mathf.Rad2Deg;
                }
            }
            bool success = !(count == 99 || outOfLimit);
            if (!success)
            {
                for (int i = 0; i < jointCount; i++)
                {
                    angle[i] = prevAngle[i];
                }
            }
            return success;
        }

        void ForwardKinematics()
        {
            point[0] = new Vector3(0f, 0f, 0f);
            wRotation[0] = Quaternion.AngleAxis(angle[0], axis[0]);
            for (int i = 1; i < jointCount; i++)
            {
                point[i] = wRotation[i - 1] * dim[i - 1] + point[i - 1];
                rotation[i] = Quaternion.AngleAxis(angle[i], axis[i]);
                wRotation[i] = wRotation[i - 1] * rotation[i];
            }
            point[jointCount] = wRotation[jointCount - 1] * dim[jointCount - 1] + point[jointCount - 1];
        }

        DenseMatrix CalcErr()
        {
            // position error
            Vector3 perr = pos - point[6];
            // pose error
            Quaternion rerr = Quaternion.Euler(rot) * Quaternion.Inverse(wRotation[5]);
            // make error vector
            Vector3 rerrVal = new Vector3(rerr.eulerAngles.x, rerr.eulerAngles.y, rerr.eulerAngles.z);
            if (rerrVal.x > 180f) rerrVal.x -= 360f;
            //if (rerrVal.x < 180f) rerrVal.x += 360f;
            if (rerrVal.y > 180f) rerrVal.y -= 360f;
            //if (rerrVal.y < 180f) rerrVal.y += 360f;
            if (rerrVal.z > 180f) rerrVal.z -= 360f;
            //if (rerrVal.z < 180f) rerrVal.z += 360f;
            var err = DenseMatrix.OfArray(new float[,]
            {
                { perr.x },
                { perr.y },
                { perr.z },
                { rerrVal.x * Mathf.Deg2Rad},
                { rerrVal.y * Mathf.Deg2Rad},
                { rerrVal.z * Mathf.Deg2Rad}
            });
            return err;
        }

        DenseMatrix CalcJacobian()
        {
            Vector3 w0 = wRotation[0] * axis[0];
            Vector3 w1 = wRotation[1] * axis[1];
            Vector3 w2 = wRotation[2] * axis[2];
            Vector3 w3 = wRotation[3] * axis[3];
            Vector3 w4 = wRotation[4] * axis[4];
            Vector3 w5 = wRotation[5] * axis[5];
            Vector3 p0 = Vector3.Cross(w0, point[6] - point[0]);
            Vector3 p1 = Vector3.Cross(w1, point[6] - point[1]);
            Vector3 p2 = Vector3.Cross(w2, point[6] - point[2]);
            Vector3 p3 = Vector3.Cross(w3, point[6] - point[3]);
            Vector3 p4 = Vector3.Cross(w4, point[6] - point[4]);
            Vector3 p5 = Vector3.Cross(w5, point[6] - point[5]);

            var J = DenseMatrix.OfArray(new float[,]
            {
                { p0.x, p1.x, p2.x, p3.x, p4.x, p5.x },
                { p0.y, p1.y, p2.y, p3.y, p4.y, p5.y },
                { p0.z, p1.z, p2.z, p3.z, p4.z, p5.z },
                { w0.x, w1.x, w2.x, w3.x, w4.x, w5.x  },
                { w0.y, w1.y, w2.y, w3.y, w4.y, w5.y  },
                { w0.z, w1.z, w2.z, w3.z, w4.z, w5.z  }
            });
            return J;
        }
    }
}




