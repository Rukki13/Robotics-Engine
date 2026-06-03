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
