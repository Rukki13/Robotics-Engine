using UnityEngine;

namespace TruOS.Features.TruPointClouds.Calibration.HandEye
{
    /// <summary>Small shared helpers used by both the calibrator and the result I/O.</summary>
    public static class HandEyeMath
    {
        /// <summary>
        /// Fairino fixed-axis (extrinsic) XYZ RPY in degrees -> rotation matrix (R = Rz·Ry·Rx),
        /// built explicitly to match the Python solver (NOT Unity's Quaternion.Euler order).
        /// </summary>
        public static Matrix4x4 FairinoRpyToMatrix(Vector3 rpyDeg)
        {
            float rx = rpyDeg.x * Mathf.Deg2Rad, ry = rpyDeg.y * Mathf.Deg2Rad, rz = rpyDeg.z * Mathf.Deg2Rad;
            float cx = Mathf.Cos(rx), sx = Mathf.Sin(rx);
            float cy = Mathf.Cos(ry), sy = Mathf.Sin(ry);
            float cz = Mathf.Cos(rz), sz = Mathf.Sin(rz);

            Matrix4x4 m = Matrix4x4.identity;
            m.m00 = cz * cy; m.m01 = cz * sy * sx - sz * cx; m.m02 = cz * sy * cx + sz * sx;
            m.m10 = sz * cy; m.m11 = sz * sy * sx + cz * cx; m.m12 = sz * sy * cx - cz * sx;
            m.m20 = -sy;     m.m21 = cy * sx;                m.m22 = cy * cx;
            return m;
        }

        /// <summary>
        /// Inverse of <see cref="FairinoRpyToMatrix"/>: a rotation matrix -> Fairino fixed-axis XYZ
        /// RPY in degrees (R = Rz·Ry·Rx). Feed the result straight to a Cartesian move command.
        /// </summary>
        public static Vector3 MatrixToFairinoRpy(Matrix4x4 m)
        {
            float sy = Mathf.Clamp(-m.m20, -1f, 1f);
            float ry = Mathf.Asin(sy);
            float rx, rz;
            if (Mathf.Abs(sy) < 0.99999f)
            {
                rx = Mathf.Atan2(m.m21, m.m22);
                rz = Mathf.Atan2(m.m10, m.m00);
            }
            else // gimbal lock (pitch ~= +/-90 deg)
            {
                rx = Mathf.Atan2(-m.m12, m.m11);
                rz = 0f;
            }
            return new Vector3(rx, ry, rz) * Mathf.Rad2Deg;
        }

        /// <summary>Parse a quality band name; unknown/empty -> <see cref="QualityBand.Unknown"/>.</summary>
        public static QualityBand ParseBand(string b) => b switch
        {
            "Excellent" => QualityBand.Excellent,
            "Good" => QualityBand.Good,
            "Fair" => QualityBand.Fair,
            "Poor" => QualityBand.Poor,
            _ => QualityBand.Unknown,
        };
    }
}
