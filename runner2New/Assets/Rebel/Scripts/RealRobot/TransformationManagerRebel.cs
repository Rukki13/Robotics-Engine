using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TransformationManagerRebel : MonoBehaviour
{

    public static TransformationManagerRebel main;

    private void Awake()
    {
        main = this;
    }

    // Start is called before the first frame update
    void Start()
    {
        //TransformationMatrix(new Vector3(-0.2113488f, -0.3574148f, 0.6062343f), new Vector3(2.463242f, 1.946985f, -0.05364008f));
        //TransformationMatrix(new Vector3(-0.2113488f, -0.3574148f, 0.6062343f), new Vector3(2.463242f, 1.946985f, -0.05364008f));
    }

    public Matrix4x4 ToTransformationMatrix(Vector3 t_tranlation, Vector3 t_eulerAngle)
    {
        Quaternion q = ToQuaternion(t_eulerAngle, true);
        Matrix4x4 t_rotationMatrix = QuaternionToMatrix(q);
        Matrix4x4 t_translationMatrix = TranslationToMatrix(t_tranlation);
        Matrix4x4 t_transformationMatrix = CombineTranslationRotationMatrix(t_translationMatrix, t_rotationMatrix);
        return t_transformationMatrix;
    }

    public Matrix4x4 ToTransformationMatrixSimple(Vector3 t_tranlation, Quaternion q)
    {
        //Quaternion q = ToQuaternion(t_eulerAngle, true);
        Matrix4x4 t_transformationMatrix = Matrix4x4.identity;
        t_transformationMatrix[0, 0] = 1.0f - 2.0f * q.y * q.y - 2.0f * q.z * q.z;
        t_transformationMatrix[0, 1] = 2.0f * q.x * q.y - 2.0f * q.z * q.w;
        t_transformationMatrix[0, 2] = 2.0f * q.x * q.z + 2.0f * q.y * q.w;

        t_transformationMatrix[1, 0] = 2.0f * q.x * q.y + 2.0f * q.z * q.w;
        t_transformationMatrix[1, 1] = 1.0f - 2.0f * q.x * q.x - 2.0f * q.z * q.z;
        t_transformationMatrix[1, 2] = 2.0f * q.y * q.z - 2.0f * q.x * q.w;

        t_transformationMatrix[2, 0] = 2.0f * q.x * q.z - 2.0f * q.y * q.w;
        t_transformationMatrix[2, 1] = 2.0f * q.y * q.z + 2.0f * q.x * q.w;
        t_transformationMatrix[2, 2] = 1.0f - 2.0f * q.x * q.x - 2.0f * q.y * q.y;

        t_transformationMatrix[0, 3] = t_tranlation.x;
        t_transformationMatrix[1, 3] = t_tranlation.y;
        t_transformationMatrix[2, 3] = t_tranlation.z;
        return t_transformationMatrix;
    }

    public double[] ToTransformationMatrixSimple(double t_tranlationX, double t_tranlationY, double t_tranlationZ,
        double qx, double qy, double qz, double qw)
    {
        double[] res = new double[16] { 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1 };

        res[0] = 1.0 - 2.0 * qy * qy - 2.0 * qz * qz;
        res[1] = 2.0 * qx * qy - 2.0 * qz * qw;
        res[2] = 2.0 * qx * qz + 2.0 * qy * qw;

        res[3] = t_tranlationX;

        res[4] = 2.0 * qx * qy + 2.0 * qz * qw;
        res[5] = 1.0 - 2.0 * qx * qx - 2.0 * qz * qz;
        res[6] = 2.0 * qy * qz - 2.0 * qx * qw;

        res[7] = t_tranlationY;

        res[8] = 2.0 * qx * qz - 2.0 * qy * qw;
        res[9] = 2.0 * qy * qz + 2.0 * qx * qw;
        res[10] = 1.0 - 2.0 * qx * qx - 2.0 * qy * qy;

        res[11] = t_tranlationZ;


        return res;
    }


    private void ShowMatrix(string t_name, Matrix4x4 t_matrix4X4)
    {
        Debug.Log(string.Format("Matrix {0}:\n[{1},{2},{3},{4}\n{5},{6},{7},{8}\n{9},{10},{11},{12}\n{13},{14},{15},{16}", t_name,
            t_matrix4X4[0, 0], t_matrix4X4[0, 1], t_matrix4X4[0, 2], t_matrix4X4[0, 3],
            t_matrix4X4[1, 0], t_matrix4X4[1, 1], t_matrix4X4[1, 2], t_matrix4X4[1, 3],
            t_matrix4X4[2, 0], t_matrix4X4[2, 1], t_matrix4X4[2, 2], t_matrix4X4[2, 3],
            t_matrix4X4[3, 0], t_matrix4X4[3, 1], t_matrix4X4[3, 2], t_matrix4X4[3, 3]));
    }

    private Matrix4x4 CombineTranslationRotationMatrix(Matrix4x4 t_translationMatrix, Matrix4x4 t_RotationMatrix)
    {
        Matrix4x4 t_transformationMatrix = t_RotationMatrix;
        t_transformationMatrix[0, 3] = t_translationMatrix[0, 3];
        t_transformationMatrix[1, 3] = t_translationMatrix[1, 3];
        t_transformationMatrix[2, 3] = t_translationMatrix[2, 3];

        return t_transformationMatrix;
    }

    private Matrix4x4 TranslationToMatrix(Vector3 t_tranlation)
    {
        Matrix4x4 t_TransformationMatrix = Matrix4x4.identity;
        t_TransformationMatrix[0, 3] = t_tranlation.x;
        t_TransformationMatrix[1, 3] = t_tranlation.y;
        t_TransformationMatrix[2, 3] = t_tranlation.z;

        return t_TransformationMatrix;
    }

    public Vector3 MatrixToTranslation(Matrix4x4 t_TransformationMatrix)
    {
        Vector3 t_tran = Vector3.zero;
        t_tran.x = t_TransformationMatrix[0, 3];
        t_tran.y = t_TransformationMatrix[1, 3];
        t_tran.z = t_TransformationMatrix[2, 3];
        return t_tran;
    }


    private Matrix4x4 QuaternionToMatrix(Quaternion q)
    {
        Matrix4x4 t_RotationMatrix = Matrix4x4.identity;

        t_RotationMatrix[0, 0] = 1.0f - 2.0f * q.y * q.y - 2.0f * q.z * q.z;
        t_RotationMatrix[0, 1] = 2.0f * q.x * q.y - 2.0f * q.z * q.w;
        t_RotationMatrix[0, 2] = 2.0f * q.x * q.z + 2.0f * q.y * q.w;

        t_RotationMatrix[1, 0] = 2.0f * q.x * q.y + 2.0f * q.z * q.w;
        t_RotationMatrix[1, 1] = 1.0f - 2.0f * q.x * q.x - 2.0f * q.z * q.z;
        t_RotationMatrix[1, 2] = 2.0f * q.y * q.z - 2.0f * q.x * q.w;

        t_RotationMatrix[2, 0] = 2.0f * q.x * q.z - 2.0f * q.y * q.w;
        t_RotationMatrix[2, 1] = 2.0f * q.y * q.z + 2.0f * q.x * q.w;
        t_RotationMatrix[2, 2] = 1.0f - 2.0f * q.x * q.x - 2.0f * q.y * q.y;

        return t_RotationMatrix;
    }

    public Quaternion MatrixToQuaternion(Matrix4x4 t_RotationMatrix)
    {
        Quaternion t_q = Quaternion.identity;
        float tr = t_RotationMatrix[0,0] + t_RotationMatrix[1,1] + t_RotationMatrix[2,2];

        if (tr > 0)
        {
            float S = Mathf.Sqrt(tr + 1) * 2; // S=4*qw 
            t_q.w = 0.25f * S;
            t_q.x = (t_RotationMatrix[2,1] - t_RotationMatrix[1,2]) / S;
            t_q.y = (t_RotationMatrix[0,2] - t_RotationMatrix[2,0]) / S;
            t_q.z = (t_RotationMatrix[1,0] - t_RotationMatrix[0,1]) / S;
        }
        else if ((t_RotationMatrix[0,0] > t_RotationMatrix[1,1]) & (t_RotationMatrix[0,0] > t_RotationMatrix[2,2]))
        {
            float S = Mathf.Sqrt(1.0f + t_RotationMatrix[0,0] - t_RotationMatrix[1,1] - t_RotationMatrix[2,2]) * 2; // S=4*qx 
            t_q.w = (t_RotationMatrix[2,1] - t_RotationMatrix[1,2]) / S;
            t_q.x = 0.25f * S;
            t_q.y = (t_RotationMatrix[0,1] + t_RotationMatrix[1,0]) / S;
            t_q.z = (t_RotationMatrix[0,2] + t_RotationMatrix[2,0]) / S;
        }
        else if (t_RotationMatrix[1,1] > t_RotationMatrix[2,2])
        {
            float S = Mathf.Sqrt(1.0f + t_RotationMatrix[1,1] - t_RotationMatrix[0,0] - t_RotationMatrix[2,2]) * 2; // S=4*qy
            t_q.w = (t_RotationMatrix[0,2] - t_RotationMatrix[2,0]) / S;
            t_q.x = (t_RotationMatrix[0,1] + t_RotationMatrix[1,0]) / S;
            t_q.y = 0.25f * S;
            t_q.z = (t_RotationMatrix[1,2] + t_RotationMatrix[2,1]) / S;
        }
        else
        {
            float S = Mathf.Sqrt(1.0f + t_RotationMatrix[2,2] - t_RotationMatrix[0,0] - t_RotationMatrix[1,1]) * 2; // S=4*qz
            t_q.w = (t_RotationMatrix[1,0] - t_RotationMatrix[0,1]) / S;
            t_q.x = (t_RotationMatrix[0,2] + t_RotationMatrix[2,0]) / S;
            t_q.y = (t_RotationMatrix[1,2] + t_RotationMatrix[2,1]) / S;
            t_q.z = 0.25f * S;
        }
        return t_q;
    }


    public Quaternion RotationToQuaternion(Vector3 c1, Vector3 c2, Vector3 c3)
    {


        Matrix4x4 t_RotationMatrix = new Matrix4x4(new Vector4(c1.x, c1.y, c1.z, 0), new Vector4(c2.x, c2.y, c2.z, 0), new Vector4(c3.x, c3.y, c3.z, 0), new Vector4(0,0,0,1));
        //Matrix4x4 t_RotationMatrix = new Matrix4x4(new Vector4(c1.x, c2.y, c3.z, 0), new Vector4(c1.x, c2.y, c3.z, 0), new Vector4(c1.x, c2.y, c3.z, 0), new Vector4(0,0,0,1));

        Quaternion t_q = Quaternion.identity;
        float tr = t_RotationMatrix[0, 0] + t_RotationMatrix[1, 1] + t_RotationMatrix[2, 2];

        if (tr > 0)
        {
            float S = Mathf.Sqrt(tr + 1) * 2; // S=4*qw 
            t_q.w = 0.25f * S;
            t_q.x = (t_RotationMatrix[2, 1] - t_RotationMatrix[1, 2]) / S;
            t_q.y = (t_RotationMatrix[0, 2] - t_RotationMatrix[2, 0]) / S;
            t_q.z = (t_RotationMatrix[1, 0] - t_RotationMatrix[0, 1]) / S;
        }
        else if ((t_RotationMatrix[0, 0] > t_RotationMatrix[1, 1]) & (t_RotationMatrix[0, 0] > t_RotationMatrix[2, 2]))
        {
            float S = Mathf.Sqrt(1.0f + t_RotationMatrix[0, 0] - t_RotationMatrix[1, 1] - t_RotationMatrix[2, 2]) * 2; // S=4*qx 
            t_q.w = (t_RotationMatrix[2, 1] - t_RotationMatrix[1, 2]) / S;
            t_q.x = 0.25f * S;
            t_q.y = (t_RotationMatrix[0, 1] + t_RotationMatrix[1, 0]) / S;
            t_q.z = (t_RotationMatrix[0, 2] + t_RotationMatrix[2, 0]) / S;
        }
        else if (t_RotationMatrix[1, 1] > t_RotationMatrix[2, 2])
        {
            float S = Mathf.Sqrt(1.0f + t_RotationMatrix[1, 1] - t_RotationMatrix[0, 0] - t_RotationMatrix[2, 2]) * 2; // S=4*qy
            t_q.w = (t_RotationMatrix[0, 2] - t_RotationMatrix[2, 0]) / S;
            t_q.x = (t_RotationMatrix[0, 1] + t_RotationMatrix[1, 0]) / S;
            t_q.y = 0.25f * S;
            t_q.z = (t_RotationMatrix[1, 2] + t_RotationMatrix[2, 1]) / S;
        }
        else
        {
            float S = Mathf.Sqrt(1.0f + t_RotationMatrix[2, 2] - t_RotationMatrix[0, 0] - t_RotationMatrix[1, 1]) * 2; // S=4*qz
            t_q.w = (t_RotationMatrix[1, 0] - t_RotationMatrix[0, 1]) / S;
            t_q.x = (t_RotationMatrix[0, 2] + t_RotationMatrix[2, 0]) / S;
            t_q.y = (t_RotationMatrix[1, 2] + t_RotationMatrix[2, 1]) / S;
            t_q.z = 0.25f * S;
        }
        return t_q;
    }


    public Vector3 ToEulerAngles(Quaternion q, bool isRad)
    {
        Vector3 angles = Vector3.zero;
        float sinr_cosp = 2 * (q.w * q.x + q.y * q.z);
        float cosr_cosp = 1 - 2 * (q.x * q.x + q.y * q.y);
        angles.x = Mathf.Atan2(sinr_cosp, cosr_cosp);

        // pitch (y-axis rotation)
        float sinp = 2 * (q.w * q.y - q.z * q.x);
        if (Mathf.Abs(sinp) >= 1)
            angles.y = 3.14f / 2 * Mathf.Sign(sinp); // use 90 degrees if out of range
        else
            angles.y = Mathf.Asin(sinp);

        // yaw (z-axis rotation)
        float siny_cosp = 2 * (q.w * q.z + q.x * q.y);
        float cosy_cosp = 1 - 2 * (q.y * q.y + q.z * q.z);
        angles.z = Mathf.Atan2(siny_cosp, cosy_cosp);

        // check the angle is correct
        Quaternion rot = ToQuaternion(angles, true);
        if (Mathf.Sign(rot.x) != Mathf.Sign(q.x) || Mathf.Sign(rot.x) != Mathf.Sign(q.x))
            angles = new Vector3(angles.x + 3.14f, (3.14f - Mathf.Abs(angles.y)) * Mathf.Sign(angles.y), angles.z + 3.14f);

        if (isRad)
            return angles;
        else
            return angles * 180f / 3.14f;
    }

    public Quaternion ToQuaternion(Vector3 t_eulerangle, bool isRad)
    {
        float alpha = t_eulerangle.x;
        float beta = t_eulerangle.y;
        float gamma = t_eulerangle.z;
        if (!isRad)
        {
            alpha *= Mathf.Deg2Rad;
            beta *= Mathf.Deg2Rad;
            gamma *= Mathf.Deg2Rad;
        }

        float w = Mathf.Cos(alpha / 2) * Mathf.Cos(beta / 2) * Mathf.Cos(gamma / 2) + Mathf.Sin(alpha / 2) * Mathf.Sin(beta / 2) * Mathf.Sin(gamma / 2);
        float x = Mathf.Sin(alpha / 2) * Mathf.Cos(beta / 2) * Mathf.Cos(gamma / 2) - Mathf.Cos(alpha / 2) * Mathf.Sin(beta / 2) * Mathf.Sin(gamma / 2);
        float y = Mathf.Cos(alpha / 2) * Mathf.Sin(beta / 2) * Mathf.Cos(gamma / 2) + Mathf.Sin(alpha / 2) * Mathf.Cos(beta / 2) * Mathf.Sin(gamma / 2);
        float z = Mathf.Cos(alpha / 2) * Mathf.Cos(beta / 2) * Mathf.Sin(gamma / 2) - Mathf.Sin(alpha / 2) * Mathf.Sin(beta / 2) * Mathf.Cos(gamma / 2);
        Quaternion rot = new Quaternion(x, y, z, w);
        return rot;
    }

    public Quaternion URRotationToQuaternion(Vector3 t_URRot)
    {
        float halfangle = t_URRot.magnitude / 2;
        Vector3 axisNormal = t_URRot.normalized;
        Quaternion q = Quaternion.identity;
        q.x = axisNormal.x * Mathf.Sin(halfangle);
        q.y = axisNormal.y * Mathf.Sin(halfangle);
        q.z = axisNormal.z * Mathf.Sin(halfangle);
        q.w = Mathf.Cos(halfangle);
        return q;
    }

    public double[] URRotationToQuaternion(double t_URRotx, double t_URRoty, double t_URRotz)
    {
        double[] res = new double[] { 0, 0, 0, 0 };
        double mag = System.Math.Sqrt(t_URRotx * t_URRotx + t_URRoty * t_URRoty + t_URRotz * t_URRotz);
        double halfangle = mag / 2;
        double[] axisNormal = new double[] { t_URRotx / mag, t_URRoty / mag, t_URRotz / mag };
        res[0] = axisNormal[0] * System.Math.Sin(halfangle);
        res[1] = axisNormal[1] * System.Math.Sin(halfangle); ;
        res[2] = axisNormal[2] * System.Math.Sin(halfangle); ;
        res[3] = System.Math.Cos(halfangle); ;        
        return res;
    }


    public Quaternion AxisAngleToQuaternion(float rx, float ry, float rz)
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

    public Quaternion AxisAngleToQuaternion(Vector3 r)
    {
        return AxisAngleToQuaternion(r.x, r.y, r.z);
    }

    public Vector3 QuaternionToAxisAngle(Quaternion q)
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
