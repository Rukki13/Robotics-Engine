using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Tru3DInverseKinematics : MonoBehaviour
{


    public List<Transform> jointThirdRobot;

    public Transform target;
    public Transform tcpRobot;
    public bool movebyTarget = false;
    public int axisnumber = 6;

    public Transform robotCS;

    public int iterations = 50;

    public static Tru3DInverseKinematics main;

    private void Awake()
    {
        main = this;
    }

    // Start is called before the first frame update
    void Start()
    {
        if (axisnumber != 6)
            return;
        //GetCurrentJointValue();
        SetJointValues(currentjointvalue);
        if (movebyTarget)
            StartCoroutine(RealTimeTest());
    }

    // Update is called once per frame
    void Update()
    {

        if (moveTonextPose)
        {
            StartCoroutine(MoveRobotToNextPoint(new Vector3(0.379f, 0.438f, 0.1293998f), new Vector3(-180, 90, 0), 0.1f));
            moveTonextPose = false;
        }
    }

    private int index_robot;
    public void Init(float[] t_startjoints, int t_index_robot)
    {
        index_robot = t_index_robot;
        ResetTarget(t_startjoints);

        if (movebyTarget)
            StartCoroutine(RealTimeTest());
    }

    public void ResetTarget(float[] t_startjoints)
    {
        Debug.Log("ResetTarget");
        currentjointvalue = new float[6] { t_startjoints[0], t_startjoints[1], t_startjoints[2], t_startjoints[3], t_startjoints[4], t_startjoints[5] };
        SetJointValues(currentjointvalue);
        target.position = tcpRobot.position;
        target.rotation = tcpRobot.rotation;
    }

    public bool moveTonextPose = false;

    public IEnumerator MoveRobotToNextPoint(Vector3 t_pose, Vector3 t_eulerAngles, float speed, System.Action callback = null)
    {
        Quaternion firstRotation = target.rotation;
        Vector3 fistpose = target.position;
        Quaternion targetRot = Quaternion.Euler(t_eulerAngles);

        float dt = 0.05f;

        float dstep = dt / (Vector3.Distance(fistpose, t_pose) / speed);
        if (Vector3.Distance(fistpose, t_pose) < 0.0001f)
        {
            Debug.Log("Here");
            //dstep = dt / 1;
        }
        Debug.Log("Here : dstep: " + dstep.ToString("F5"));

        float t = 0;
        while (true)
        {
            var t_p = Vector3.Lerp(fistpose, t_pose, t);
            var t_r = Quaternion.Lerp(firstRotation, targetRot, t);

            target.position = t_p;
            target.rotation = t_r;

            if (t >= 1)
                break;

            t += dstep;
            yield return new WaitForSeconds(dt);
        }

        callback?.Invoke();

    }

    public bool calculateJointLimit = false;
    public bool applyJointLimit = false;

    public bool atLimit { get; private set; } = false;

    private float[] minJointlimit = new float[6] { -179, -80, -80, -179, -95, -179 };
    private float[] maxJointlimit = new float[6] { 179, 140, 140, 179, 95, 179};

    public bool restrict = true;
    public IEnumerator RealTimeTest()
    {     
        float[] currentjointvalue_IKsolver = new float[6] { 0, 0, 0, 0, 0, 0 };
        currentjointvalue.CopyTo(currentjointvalue_IKsolver, 0);
        while (true)
        {
            //if (JointsControl.main.TCPMode)
            {
                bool foundGoodValue = false;
                float current_error = 0;
                for (int i = 0; i < iterations; i++)
                {
                    FindJointValueV3(currentjointvalue, target.position, target.rotation, (sum_error, t_jointvalues) =>
                    {
                        if (calculateJointLimit)
                        {
                            atLimit = false;
                            for (int i = 0; i < t_jointvalues.Length; i++)
                            {
                                if (MapAngle(t_jointvalues[i]) < minJointlimit[i])
                                {
                                    if(applyJointLimit)
                                        t_jointvalues[i] = minJointlimit[i];
                                    
                                    atLimit = true;
                                }

                                if (MapAngle(t_jointvalues[i]) > maxJointlimit[i])
                                {
                                    if(applyJointLimit)
                                        t_jointvalues[i] = maxJointlimit[i];
                                    
                                    atLimit = true;
                                }
                            }
                        }

                        t_jointvalues.CopyTo(currentjointvalue_IKsolver, 0);
                        SetJointValues(t_jointvalues);
                        t_jointvalues.CopyTo(currentjointvalue, 0);

                        current_error = sum_error;
                        if (sum_error < 0.0001f)
                        {
                            //Debug.Log("sum_error: " + sum_error.ToString("F5"));
                            t_jointvalues.CopyTo(currentjointvalue, 0);
                            foundGoodValue = true;
                        }
                    });
                    if (foundGoodValue)
                        break;
                }
                //Debug.Log("currentjointvalue: " + currentjointvalue[0].ToString("F2") + ";" + currentjointvalue[1].ToString("F2")
                //    + ";" + currentjointvalue[2].ToString("F2") + ";" + currentjointvalue[3].ToString("F2") + ";" + currentjointvalue[4].ToString("F2") + ";" +
                //    currentjointvalue[5].ToString("F2"));
                //Debug.Log("current_error: " + current_error.ToString("F7"));7
            }
            //else
            //{
            //    //JointsControl.main.jointvalues.CopyTo(currentjointvalue, 0);
            //    SetJointValues(currentjointvalue);
            //    //GetCurrentJointValue();
            //    //lastposition = target.position;
            //    //lastrotation = target.rotation;
            //}
            yield return new WaitForSeconds(0.01f);
        }

    }

    public float[] currentjointvalue = new float[6] { 0, 0f, 0f, 0, 0, 0 };
    //private float[] currentjointvalue = new float[6] { 0, 0, 0, 0, 0, 0 };

    private float dr = 0.1f;

    public void FindJointValue(float[] t_currentjointValue, Vector3 nextPose, Quaternion nextRot, System.Action<bool, float[]> callback = null)
    {

        double[] speedN = new double[6] { 0, 0, 0, 0, 0, 0 };

        float sumerror = 0;
        float[] t_result = new float[6];
        float[] t_stepJointValue = new float[6];
        t_currentjointValue.CopyTo(t_result, 0);

        bool foundSolution = false;
        int numItr = 0;

        double[] raw1 = new double[6] { 0, 0, 0, 0, 0, 0 };
        double[] raw2 = new double[6] { 0, 0, 0, 0, 0, 0 };
        double[] raw3 = new double[6] { 0, 0, 0, 0, 0, 0 };
        double[] raw4 = new double[6] { 0, 0, 0, 0, 0, 0 };
        double[] raw5 = new double[6] { 0, 0, 0, 0, 0, 0 };
        double[] raw6 = new double[6] { 0, 0, 0, 0, 0, 0 };

        var Jm = InverseMatrix.MatrixCreate(6, 6);


        Vector3 firstPos = Vector3.zero;
        Quaternion firstRot = Quaternion.identity;
        Vector3 errorPos = Vector3.zero;
        Quaternion errorRot = Quaternion.identity;

        while (true)
        {

            for (int i = 0; i < 6; i++)
            {
                t_result[i] = t_currentjointValue[i] + (float)speedN[i] * dt;
            }

            SetJointValues(t_result);

            firstPos = tcpRobot.position;
            firstRot = tcpRobot.rotation;
            errorPos = tcpRobot.position - nextPose;
            errorRot = tcpRobot.rotation * Quaternion.Inverse(nextRot);

            float[] Fn = new float[6] { errorPos.x, errorPos.y, errorPos.z,
             errorRot.x, errorRot.y, errorRot.z};
            sumerror = 0;
            for (int j = 0; j < 6; j++)
            {
                sumerror += Mathf.Abs(Fn[j]);
            }
            string debug = "";
            if (numItr == 0)
            {
                for (int j = 0; j < 6; j++)
                {
                    debug += Mathf.Abs(Fn[j]).ToString("F5") + "  ";
                }
            }

            if (sumerror < 0.000001f || numItr > 30)
            {
                //Debug.Log("sumerror: " + sumerror.ToString("F8") + " number iteration : " + numItr);
                //Debug.Log("pos error : " + (Mathf.Abs(Fn[0]) + Mathf.Abs(Fn[1]) + Mathf.Abs(Fn[2])).ToString("F6") +
                //    " error rot : " + (Mathf.Abs(Fn[3]) + Mathf.Abs(Fn[4]) + Mathf.Abs(Fn[5])).ToString("F6"));

                //Debug.Log("t_result: " + t_result[5].ToString("F7"));

                if (sumerror < 0.00001f)
                {
                    foundSolution = true;
                }
                else if (sumerror < 0.001f)
                {
                    Debug.Log("accept value");
                    foundSolution = true;
                }
                else
                {
                    /*
                    string error = "";
                    for (int j = 0; j < 6; j++)
                    {
                        error += Mathf.Abs(Fn[j]).ToString("F5") + "  ";
                    }
                    Debug.Log("failed error: " + error);
                    */
                }
                break;
            }

            raw1 = CalculatedEdJ(speedN, t_result, 0, dr, firstPos, firstRot);
            raw2 = CalculatedEdJ(speedN, t_result, 1, dr, firstPos, firstRot);
            raw3 = CalculatedEdJ(speedN, t_result, 2, dr, firstPos, firstRot);
            raw4 = CalculatedEdJ(speedN, t_result, 3, dr, firstPos, firstRot);
            raw5 = CalculatedEdJ(speedN, t_result, 4, dr, firstPos, firstRot);
            raw6 = CalculatedEdJ(speedN, t_result, 5, dr, firstPos, firstRot);

            try
            {
                for (int i = 0; i < 6; i++)
                {
                    Jm[i][0] = raw1[i];
                    Jm[i][1] = raw2[i];
                    Jm[i][2] = raw3[i];
                    Jm[i][3] = raw4[i];
                    Jm[i][4] = raw5[i];
                    Jm[i][5] = raw6[i];
                }
                var invJM = InverseMatrix.MatrixInverse(Jm);
                var value = InverseMatrix.MatrixVectorProduct(invJM, new double[6] { Fn[0], Fn[1], Fn[2], Fn[3], Fn[4], Fn[5] });

                for (int i = 0; i < 6; i++)
                {
                    speedN[i] = speedN[i] - value[i];
                }
                //Debug.Log(string.Format("[t_speedN1 : {0}, {1}, {2}, {3}, {4}, {5}]\n", speedN[0], speedN[1], speedN[2], speedN[3], speedN[4], speedN[5]));
            }
            catch (System.Exception e)
            {
                Debug.Log("alternative soultion: " + e);
                JacobianMatirx t_j = new JacobianMatirx(raw1, raw2, raw3, raw4, raw5, raw6);
                JacobianMatirx t_j1 = new JacobianMatirx(raw1, raw2, raw3, raw4, raw5, raw6);
                for (int i = 0; i < 6; i++)
                {
                    for (int j = 0; j < 6; j++)
                    {
                        t_j.SetValue(i, j, t_j1.matirx(j, i));
                    }
                }
                float[] secondeq = new float[6];
                var t_j_p = t_j.Product(speedN);

                for (int i = 0; i < 6; i++)
                {
                    secondeq[i] = t_j_p[i] - Fn[i];
                }

                speedN = CaluclateInverseJacobian(t_j, secondeq);
            }
            numItr++;
        }

        callback?.Invoke(foundSolution, t_result);

    }


    private double[] CalculatedEdJ(double[] t_speed, float[] jointValues, int t_index, float t_dr, Vector3 t_pose, Quaternion t_rot)
    {
        jointValues[t_index] += t_dr * dt;
        SetJointValues(jointValues);
        Quaternion t_diff = tcpRobot.rotation * Quaternion.Inverse(t_rot);
        double[] result = new double[6] { (tcpRobot.position.x - t_pose.x)/t_dr,
            (tcpRobot.position.y - t_pose.y)/t_dr,
            (tcpRobot.position.z - t_pose.z)/t_dr,
            (t_diff.x)/t_dr,
            (t_diff.y)/t_dr,
            (t_diff.z)/t_dr};

        return result;
    }


    private double[] CaluclateInverseJacobian(JacobianMatirx jacobianMatirx, float[] t_X)
    {
        double[] result = new double[6] { 0, 0, 0, 0, 0, 0 };

        int[] f_m_i = new int[3] { 2, 3, 4 };
        int[] f_m_j = new int[3] { 0, 4, 5 };

        int[] s_m_i = new int[3] { 0, 1, 5 };
        int[] s_m_j = new int[3] { 1, 2, 3 };


        Matrix4x4 m = new Matrix4x4(
            new Vector4(jacobianMatirx.matirx(f_m_i[0], f_m_j[0]), jacobianMatirx.matirx(f_m_i[1], f_m_j[0]), jacobianMatirx.matirx(f_m_i[2], f_m_j[0]), 0),
            new Vector4(jacobianMatirx.matirx(f_m_i[0], f_m_j[1]), jacobianMatirx.matirx(f_m_i[1], f_m_j[1]), jacobianMatirx.matirx(f_m_i[2], f_m_j[1]), 0),
            new Vector4(jacobianMatirx.matirx(f_m_i[0], f_m_j[2]), jacobianMatirx.matirx(f_m_i[1], f_m_j[2]), jacobianMatirx.matirx(f_m_i[2], f_m_j[2]), 0),
            new Vector4(0, 0, 0, 1));

        Vector4 f_X = new Vector4(t_X[f_m_i[0]], t_X[f_m_i[1]], t_X[f_m_i[2]], 0);


        var a_X = m.inverse * f_X;

        var b_X = m * a_X;

        result[f_m_j[0]] = a_X[0];
        result[f_m_j[1]] = a_X[1];
        result[f_m_j[2]] = a_X[2];

        Matrix4x4 m1 = new Matrix4x4(
            new Vector4(jacobianMatirx.matirx(s_m_i[0], s_m_j[0]), jacobianMatirx.matirx(s_m_i[1], s_m_j[0]), jacobianMatirx.matirx(s_m_i[2], s_m_j[0]), 0),
            new Vector4(jacobianMatirx.matirx(s_m_i[0], s_m_j[1]), jacobianMatirx.matirx(s_m_i[1], s_m_j[1]), jacobianMatirx.matirx(s_m_i[2], s_m_j[1]), 0),
            new Vector4(jacobianMatirx.matirx(s_m_i[0], s_m_j[2]), jacobianMatirx.matirx(s_m_i[1], s_m_j[2]), jacobianMatirx.matirx(s_m_i[2], s_m_j[2]), 0),
            new Vector4(0, 0, 0, 1));

        Vector4 delta = new Vector4(
            a_X[0] * jacobianMatirx.matirx(s_m_i[0], f_m_j[0]) + a_X[1] * jacobianMatirx.matirx(s_m_i[0], f_m_j[1]) + a_X[2] * jacobianMatirx.matirx(s_m_i[0], f_m_j[2]),
            a_X[0] * jacobianMatirx.matirx(s_m_i[1], f_m_j[0]) + a_X[1] * jacobianMatirx.matirx(s_m_i[1], f_m_j[1]) + a_X[2] * jacobianMatirx.matirx(s_m_i[1], f_m_j[2]),
            a_X[0] * jacobianMatirx.matirx(s_m_i[2], f_m_j[0]) + a_X[1] * jacobianMatirx.matirx(s_m_i[2], f_m_j[1]) + a_X[2] * jacobianMatirx.matirx(s_m_i[2], f_m_j[2]),
            0);

        Vector4 f1_X = new Vector4(t_X[s_m_i[0]], t_X[s_m_i[1]], t_X[s_m_i[2]], 0) - delta;

        var a1_X = m1.inverse * f1_X;
        var b1_X = m1 * a1_X + delta;

        result[s_m_j[0]] = a1_X[0];
        result[s_m_j[1]] = a1_X[1];
        result[s_m_j[2]] = a1_X[2];

        var t_t = jacobianMatirx.Product(result);

        return result;
    }

    private bool isUR10 = false;
    private bool Rebel = true;


    private float dt = 0.5f;
    private double[] Fn = new double[6];
    Vector3 firstPos, errorPos;
    Quaternion firstRot, errorRot;
    float summation_error = 0;
    private float[] resultInverseMatrix = new float[6];

    double[][] Jaccobain_M;
    double[][] JaccobainT_M;
    double[][] eye_M;
    double[][] inv_Jaccobain_M;
    double[] RightSide;

    public void FindJointValueV3(float[] t_currentjointValue, Vector3 nextPose, Quaternion nextRot,
   System.Action<float, float[]> callback = null)
    {

        firstPos = tcpRobot.position;
        firstRot = tcpRobot.rotation;
        errorPos = tcpRobot.position - nextPose;
        errorRot = tcpRobot.rotation * Quaternion.Inverse(nextRot);

        Vector3 errorRotEuler = errorRot.eulerAngles;

        // Virtuall Speed
        //float virtSpeed = 1;

        //Fn = new double[6] { errorPos.x, errorPos.y, errorPos.z, errorRot.x, errorRot.y, errorRot.z};
        Fn = new double[6] { errorPos.x, errorPos.y, errorPos.z, MapAngle(errorRotEuler.x), MapAngle(errorRotEuler.y), MapAngle(errorRotEuler.z) };

        summation_error = 0;
        for (int i = 0; i < 6; i++)
        {
            summation_error += Mathf.Abs((float)Fn[i]);
        }
        if (summation_error > 0.00001f)
        {
            Jaccobain_M = JaccobainMatrix2();
            JaccobainT_M = Transpose(Jaccobain_M);
            eye_M = Identity(Jaccobain_M);

            //calc
            inv_Jaccobain_M = InverseMatrix.MatrixInverse(Sum(InverseMatrix.MatrixProduct(Jaccobain_M, JaccobainT_M), eye_M));
            RightSide = InverseMatrix.MatrixVectorProduct(InverseMatrix.MatrixProduct(JaccobainT_M, inv_Jaccobain_M), Fn);

            //inv_Jaccobain_M = InverseMatrix.MatrixInverse(Jaccobain_M);
            //RightSide = InverseMatrix.MatrixVectorProduct(inv_Jaccobain_M, Fn);

            for (int i = 0; i < 6; i++)
            {
                //if (i < 3)
                //    resultInverseMatrix[i] = t_currentjointValue[i] - (float)RightSide[i] * dt;
                //else
                resultInverseMatrix[i] = t_currentjointValue[i] - (float)RightSide[i] * dt;

            }
            callback?.Invoke(summation_error, resultInverseMatrix);
        }
        else
        {
            callback?.Invoke(summation_error, t_currentjointValue);
        }
    }


    public void SetJointValues(float[] jointValues)
    {

        jointThirdRobot[0].localEulerAngles = new Vector3(90, 0, -90 + jointValues[0]);
        jointThirdRobot[1].localEulerAngles = new Vector3(0, 90, 0 + jointValues[1]);
        jointThirdRobot[2].localEulerAngles = new Vector3(0, 0, -90 + jointValues[2]);
        jointThirdRobot[3].localEulerAngles = new Vector3(90, 0, -90 + jointValues[3]);
        jointThirdRobot[4].localEulerAngles = new Vector3(0, -90, jointValues[4]);
        jointThirdRobot[5].localEulerAngles = new Vector3(0, 90, 0 + jointValues[5]);
    }

    public void GetCurrentJointValue()
    {
        currentjointvalue[0] = jointThirdRobot[0].localEulerAngles.z + 90;
        currentjointvalue[1] = jointThirdRobot[1].localEulerAngles.z;
        currentjointvalue[2] = jointThirdRobot[2].localEulerAngles.z + 90;
        currentjointvalue[3] = jointThirdRobot[3].localEulerAngles.z + 90;
        currentjointvalue[4] = jointThirdRobot[4].localEulerAngles.z;
        currentjointvalue[5] = jointThirdRobot[5].localEulerAngles.z;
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

    public class JacobianMatirx
    {
        public ColumnJacobianMatirx[] J = new ColumnJacobianMatirx[6]
            {
                new ColumnJacobianMatirx(),
                new ColumnJacobianMatirx(),
                new ColumnJacobianMatirx(),
                new ColumnJacobianMatirx(),
                new ColumnJacobianMatirx(),
                new ColumnJacobianMatirx(),
            };

        public float matirx(int i, int j)
        {
            return J[i].column[j];
        }

        public void SetValue(int i, int j, float value)
        {
            J[i].column[j] = value;
        }

        public JacobianMatirx(double[] raw1, double[] raw2, double[] raw3, double[] raw4, double[] raw5, double[] raw6)
        {
            for (int i = 0; i < 6; i++)
            {
                J[0].column[i] = (float)raw1[i];
                J[1].column[i] = (float)raw2[i];
                J[2].column[i] = (float)raw3[i];
                J[3].column[i] = (float)raw4[i];
                J[4].column[i] = (float)raw5[i];
                J[5].column[i] = (float)raw6[i];
            }

        }


        public float[] Product(double[] t_a)
        {
            var result = new float[6] { 0, 0, 0, 0, 0, 0 };
            for (int j = 0; j < 6; j++)
            {
                for (int i = 0; i < 6; i++)
                {
                    result[j] += matirx(j, i) * (float)t_a[i];
                }
            }
            return result;
        }


        public override string ToString()
        {
            string s = "";

            for (int j = 0; j < 6; j++)
            {
                for (int i = 0; i < 6; i++)
                {
                    s += matirx(j, i) + ",";
                }
                s += "\n";
            }
            return s;
        }


    }

    private float[] z0;
    private float[] z1;
    private float[] z2;
    private float[] z3;
    private float[] z4;
    private float[] z5;

    private float[] p0;
    private float[] p1;
    private float[] p2;
    private float[] p3;
    private float[] p4;
    private float[] p5;

    private float[] JP1;
    private float[] JP2;
    private float[] JP3;
    private float[] JP4;
    private float[] JP5;
    private float[] JP6;

    public double[][] JaccobainMatrix2()
    {

        //double[] z0 = new double[3] { 0, 0, 1 };
        z0 = new float[3] { jointThirdRobot[0].localToWorldMatrix[0, 2], jointThirdRobot[0].localToWorldMatrix[1, 2], jointThirdRobot[0].localToWorldMatrix[2, 2] };
        z1 = new float[3] { jointThirdRobot[1].localToWorldMatrix[0, 2], jointThirdRobot[1].localToWorldMatrix[1, 2], jointThirdRobot[1].localToWorldMatrix[2, 2] };
        z2 = new float[3] { jointThirdRobot[2].localToWorldMatrix[0, 2], jointThirdRobot[2].localToWorldMatrix[1, 2], jointThirdRobot[2].localToWorldMatrix[2, 2] };
        z3 = new float[3] { jointThirdRobot[3].localToWorldMatrix[0, 2], jointThirdRobot[3].localToWorldMatrix[1, 2], jointThirdRobot[3].localToWorldMatrix[2, 2] };
        z4 = new float[3] { jointThirdRobot[4].localToWorldMatrix[0, 2], jointThirdRobot[4].localToWorldMatrix[1, 2], jointThirdRobot[4].localToWorldMatrix[2, 2] };
        z5 = new float[3] { jointThirdRobot[5].localToWorldMatrix[0, 2], jointThirdRobot[5].localToWorldMatrix[1, 2], jointThirdRobot[5].localToWorldMatrix[2, 2] };

        // pose each joint
        //double[] p0 = new double[3] { 0, 0, 0 };
        p0 = new float[3] { jointThirdRobot[0].localToWorldMatrix[0, 3], jointThirdRobot[0].localToWorldMatrix[1, 3], jointThirdRobot[0].localToWorldMatrix[2, 3] };
        p1 = new float[3] { jointThirdRobot[1].localToWorldMatrix[0, 3], jointThirdRobot[1].localToWorldMatrix[1, 3], jointThirdRobot[1].localToWorldMatrix[2, 3] };
        p2 = new float[3] { jointThirdRobot[2].localToWorldMatrix[0, 3], jointThirdRobot[2].localToWorldMatrix[1, 3], jointThirdRobot[2].localToWorldMatrix[2, 3] };
        p3 = new float[3] { jointThirdRobot[3].localToWorldMatrix[0, 3], jointThirdRobot[3].localToWorldMatrix[1, 3], jointThirdRobot[3].localToWorldMatrix[2, 3] };
        p4 = new float[3] { jointThirdRobot[4].localToWorldMatrix[0, 3], jointThirdRobot[4].localToWorldMatrix[1, 3], jointThirdRobot[4].localToWorldMatrix[2, 3] };
        p5 = new float[3] { jointThirdRobot[5].localToWorldMatrix[0, 3], jointThirdRobot[5].localToWorldMatrix[1, 3], jointThirdRobot[5].localToWorldMatrix[2, 3] };

        // tcp pose
        float[] P = new float[3] { p5[0], p5[1], p5[2] };

        JP1 = cross(z0, Minus(P, p0));
        JP2 = cross(z1, Minus(P, p1));
        JP3 = cross(z2, Minus(P, p2));
        JP4 = cross(z3, Minus(P, p3));
        JP5 = cross(z4, Minus(P, p4));
        JP6 = cross(z5, Minus(P, p5));

        var Jm = InverseMatrix.MatrixCreate(6, 6);
        Jm[0] = new double[6] { JP1[0], JP2[0], JP3[0], JP4[0], JP5[0], JP6[0] };
        Jm[1] = new double[6] { JP1[1], JP2[1], JP3[1], JP4[1], JP5[1], JP6[1] };
        Jm[2] = new double[6] { JP1[2], JP2[2], JP3[2], JP4[2], JP5[2], JP6[2] };
        Jm[3] = new double[6] { z0[0], z1[0], z2[0], z3[0], z4[0], z5[0] };
        Jm[4] = new double[6] { z0[1], z1[1], z2[1], z3[1], z4[1], z5[1] };
        Jm[5] = new double[6] { z0[2], z1[2], z2[2], z3[2], z4[2], z5[2] };

        return Jm;
    }


    private double[] cross(double[] a, double[] b)
    {
        double[] c = new double[3]
            {
                a[1] * b[2] - a[2] * b[1],
                a[2] * b[0] - a[0] * b[2],
                a[0] * b[1] - a[1] * b[0]
            };
        return c;
    }

    private float[] cross(float[] a, float[] b)
    {
        float[] c = new float[3]
            {
                a[1] * b[2] - a[2] * b[1],
                a[2] * b[0] - a[0] * b[2],
                a[0] * b[1] - a[1] * b[0]
            };
        return c;
    }

    private double[] Minus(double[] a, double[] b)
    {
        double[] c = new double[3]
            {
                a[0] - b[0],
                a[1] - b[1],
                a[2] - b[2]
            };
        return c;
    }

    private float[] Minus(float[] a, float[] b)
    {
        float[] c = new float[3]
            {
                a[0] - b[0],
                a[1] - b[1],
                a[2] - b[2]
            };
        return c;
    }

    public double[] ToQuaternion(double[] t_eulerangle, bool isRad)
    {
        double alpha = t_eulerangle[0];
        double beta = t_eulerangle[1];
        double gamma = t_eulerangle[2];
        double degtorad = 0.01745329252;
        if (!isRad)
        {
            alpha *= degtorad;
            beta *= degtorad;
            gamma *= degtorad;
        }

        double w = Math.Cos(alpha / 2) * Math.Cos(beta / 2) * Math.Cos(gamma / 2) + Math.Sin(alpha / 2) * Math.Sin(beta / 2) * Math.Sin(gamma / 2);
        double x = Math.Sin(alpha / 2) * Math.Cos(beta / 2) * Math.Cos(gamma / 2) - Math.Cos(alpha / 2) * Math.Sin(beta / 2) * Math.Sin(gamma / 2);
        double y = Math.Cos(alpha / 2) * Math.Sin(beta / 2) * Math.Cos(gamma / 2) + Math.Sin(alpha / 2) * Math.Cos(beta / 2) * Math.Sin(gamma / 2);
        double z = Math.Cos(alpha / 2) * Math.Cos(beta / 2) * Math.Sin(gamma / 2) - Math.Sin(alpha / 2) * Math.Sin(beta / 2) * Math.Cos(gamma / 2);
        double[] rot = new double[4] { x, y, z, w };
        return rot;
    }

    public double[][] ToTransformationMatrixSimple(double t_tranlationX, double t_tranlationY, double t_tranlationZ,
    double qx, double qy, double qz, double qw)
    {
        //double[] res = new double[16] { 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1 };

        var res = InverseMatrix.MatrixCreate(4, 4);

        res[0][0] = 1.0 - 2.0 * qy * qy - 2.0 * qz * qz;
        res[0][1] = 2.0 * qx * qy - 2.0 * qz * qw;
        res[0][2] = 2.0 * qx * qz + 2.0 * qy * qw;
        res[0][3] = t_tranlationX;


        res[1][0] = 2.0 * qx * qy + 2.0 * qz * qw;
        res[1][1] = 1.0 - 2.0 * qx * qx - 2.0 * qz * qz;
        res[1][2] = 2.0 * qy * qz - 2.0 * qx * qw;
        res[1][3] = t_tranlationY;

        res[2][0] = 2.0 * qx * qz - 2.0 * qy * qw;
        res[2][1] = 2.0 * qy * qz + 2.0 * qx * qw;
        res[2][2] = 1.0 - 2.0 * qx * qx - 2.0 * qy * qy;
        res[2][3] = t_tranlationZ;

        res[3][0] = 0;
        res[3][1] = 0;
        res[3][2] = 0;
        res[3][3] = 1;
        return res;
    }



    public double[] MatrixToQuaternion(double[][] t_RotationMatrix)
    {
        double[] t_q = new double[4] { 0, 0, 0, 1 };
        double tr = t_RotationMatrix[0][0] + t_RotationMatrix[1][1] + t_RotationMatrix[2][2];

        if (tr > 0)
        {
            double S = Math.Sqrt(tr + 1) * 2; // S=4*qw 
            t_q[3] = 0.25f * S;
            t_q[0] = (t_RotationMatrix[2][1] - t_RotationMatrix[1][2]) / S;
            t_q[1] = (t_RotationMatrix[0][2] - t_RotationMatrix[2][0]) / S;
            t_q[2] = (t_RotationMatrix[1][0] - t_RotationMatrix[0][1]) / S;
        }
        else if ((t_RotationMatrix[0][0] > t_RotationMatrix[1][1]) & (t_RotationMatrix[0][0] > t_RotationMatrix[2][2]))
        {
            double S = Math.Sqrt(1.0f + t_RotationMatrix[0][0] - t_RotationMatrix[1][1] - t_RotationMatrix[2][2]) * 2; // S=4*qx 
            t_q[3] = (t_RotationMatrix[2][1] - t_RotationMatrix[1][2]) / S;
            t_q[0] = 0.25f * S;
            t_q[1] = (t_RotationMatrix[0][1] + t_RotationMatrix[1][0]) / S;
            t_q[2] = (t_RotationMatrix[0][2] + t_RotationMatrix[2][0]) / S;
        }
        else if (t_RotationMatrix[1][1] > t_RotationMatrix[2][2])
        {
            double S = Math.Sqrt(1.0f + t_RotationMatrix[1][1] - t_RotationMatrix[0][0] - t_RotationMatrix[2][2]) * 2; // S=4*qy
            t_q[3] = (t_RotationMatrix[0][2] - t_RotationMatrix[2][0]) / S;
            t_q[0] = (t_RotationMatrix[0][1] + t_RotationMatrix[1][0]) / S;
            t_q[1] = 0.25f * S;
            t_q[2] = (t_RotationMatrix[1][2] + t_RotationMatrix[2][1]) / S;
        }
        else
        {
            double S = Math.Sqrt(1.0f + t_RotationMatrix[2][2] - t_RotationMatrix[0][0] - t_RotationMatrix[1][1]) * 2; // S=4*qz
            t_q[3] = (t_RotationMatrix[1][0] - t_RotationMatrix[0][1]) / S;
            t_q[0] = (t_RotationMatrix[0][2] + t_RotationMatrix[2][0]) / S;
            t_q[1] = (t_RotationMatrix[1][2] + t_RotationMatrix[2][1]) / S;
            t_q[2] = 0.25f * S;
        }
        return t_q;
    }
    public double[][] Transpose(double[][] matrix)
    {
        int w = matrix.GetLength(0);
        int h = matrix[0].GetLength(0);

        double[][] result = new double[h][];

        for (var wi = 0; wi < h; wi++)
        {
            result[wi] = new double[w];
        }

        for (int i = 0; i < w; i++)
        {
            for (int j = 0; j < h; j++)
            {
                result[j][i] = matrix[i][j];
            }
        }

        return result;
    }

    public double[][] Identity(double[][] matrix)
    {
        int w = matrix.GetLength(0);
        int h = matrix[0].GetLength(0);

        double[][] result = new double[h][];

        for (var wi = 0; wi < h; wi++)
        {
            result[wi] = new double[w];
        }

        for (int i = 0; i < w; i++)
        {
            for (int j = 0; j < h; j++)
            {
                if (i == j)
                {
                    result[j][i] = 0.001d;
                }
                else
                {
                    result[j][i] = 0;
                }
            }
        }

        return result;
    }

    public static double[][] Sum(double[][] matrix1, double[][] matrix2)
    {
        // cahing matrix lengths for better performance  
        var matrix1Rows = matrix1.GetLength(0);
        var matrix1Cols = matrix1[0].GetLength(0);

        // creating the final product matrix  
        double[][] sum = new double[matrix1Rows][];

        for (var wi = 0; wi < matrix1Rows; wi++)
        {
            sum[wi] = new double[matrix1Cols];
        }

        // looping through matrix 1 rows  
        for (int i = 0; i < matrix1Rows; i++)
        {
            // loop through matrix 1 columns to calculate the dot product  
            for (int j = 0; j < matrix1Cols; j++)
            {
                sum[i][j] =
                    matrix1[i][j] +
                    matrix2[i][j];
            }

        }

        return sum;
    }

    public class ColumnJacobianMatirx
    {
        public float[] column = new float[6] { 0, 0, 0, 0, 0, 0 };

    }


}
