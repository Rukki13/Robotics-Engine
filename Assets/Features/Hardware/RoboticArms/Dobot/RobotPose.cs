using UnityEngine;

/// <summary>
/// Robot-convention pose &lt;-&gt; matrix math. Fixed-axis (extrinsic) XYZ RPY with
/// R = Rz * Ry * Rx, degrees in / degrees out — an exact port of
/// CityCleanDetection <c>handeye/transforms.py</c>
/// (<c>fairino_rpy_to_matrix</c> / <c>matrix_to_fairino_rpy</c>).
///
/// Do NOT substitute Unity's <see cref="Quaternion.Euler"/> here: it uses the Z*X*Y
/// intrinsic order and would silently break the hand-eye chain (see
/// docs/trubase_box_pick_integration.md §5 rule 1). Matrix4x4 is used purely as a
/// 4x4 container — no Unity coordinate-system semantics are involved.
/// </summary>
public static class RobotPose
{
    /// <summary>Rotation matrix (zero translation) for extrinsic XYZ RPY, R = Rz*Ry*Rx.</summary>
    public static Matrix4x4 RpyToMatrix(Vector3 rpyDeg)
    {
        float rx = rpyDeg.x * Mathf.Deg2Rad;
        float ry = rpyDeg.y * Mathf.Deg2Rad;
        float rz = rpyDeg.z * Mathf.Deg2Rad;
        float cx = Mathf.Cos(rx), sx = Mathf.Sin(rx);
        float cy = Mathf.Cos(ry), sy = Mathf.Sin(ry);
        float cz = Mathf.Cos(rz), sz = Mathf.Sin(rz);

        Matrix4x4 m = Matrix4x4.identity;
        m[0, 0] = cz * cy; m[0, 1] = cz * sy * sx - sz * cx; m[0, 2] = cz * sy * cx + sz * sx;
        m[1, 0] = sz * cy; m[1, 1] = sz * sy * sx + cz * cx; m[1, 2] = sz * sy * cx - cz * sx;
        m[2, 0] = -sy;     m[2, 1] = cy * sx;                m[2, 2] = cy * cx;
        return m;
    }

    /// <summary>Homogeneous transform from a position and extrinsic XYZ RPY (degrees). Units follow <paramref name="pos"/>.</summary>
    public static Matrix4x4 PoseToMatrix(Vector3 pos, Vector3 rpyDeg)
    {
        Matrix4x4 m = RpyToMatrix(rpyDeg);
        m[0, 3] = pos.x; m[1, 3] = pos.y; m[2, 3] = pos.z;
        return m;
    }

    /// <summary>Overload for the calibration loader's raw float[] fields.</summary>
    public static Matrix4x4 PoseToMatrix(float[] xyz, float[] rpyDeg)
        => PoseToMatrix(new Vector3(xyz[0], xyz[1], xyz[2]),
                        new Vector3(rpyDeg[0], rpyDeg[1], rpyDeg[2]));

    /// <summary>
    /// Extract position (matrix units) and extrinsic XYZ RPY (degrees), R = Rz*Ry*Rx.
    /// Mirrors <c>matrix_to_fairino_rpy</c>, including the gimbal-lock branch.
    /// </summary>
    public static void MatrixToPose(Matrix4x4 m, out Vector3 pos, out Vector3 rpyDeg)
    {
        pos = new Vector3(m[0, 3], m[1, 3], m[2, 3]);

        float sy = Mathf.Clamp(-m[2, 0], -1f, 1f);
        float ry = Mathf.Asin(sy);
        float rx, rz;
        if (Mathf.Abs(sy) < 0.99999f)
        {
            rx = Mathf.Atan2(m[2, 1], m[2, 2]);
            rz = Mathf.Atan2(m[1, 0], m[0, 0]);
        }
        else // gimbal lock (pitch ~= +/-90 deg)
        {
            rx = Mathf.Atan2(-m[1, 2], m[1, 1]);
            rz = 0f;
        }
        rpyDeg = new Vector3(rx * Mathf.Rad2Deg, ry * Mathf.Rad2Deg, rz * Mathf.Rad2Deg);
    }
}
