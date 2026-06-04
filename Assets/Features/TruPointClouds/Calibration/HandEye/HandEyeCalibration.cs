using UnityEngine;

namespace TruOS.Features.TruPointClouds.Calibration.HandEye
{
    /// <summary>
    /// Runtime hand-eye calibration: the constant camera -> flange transform (and a reserved slot
    /// for the gripper offset, Phase B). Arm- and scene-agnostic — it only maps between the camera
    /// frame and the arm BASE frame given the current flange pose. Build it with
    /// <see cref="FromResult"/> from a solved/loaded <see cref="HandEyeResult"/>.
    /// </summary>
    public class HandEyeCalibration
    {
        /// <summary>Camera optical frame -> flange frame (metres). The core calibration.</summary>
        public Matrix4x4 CameraToFlange { get; }

        /// <summary>Flange -> gripper contact point. Reserved for Phase B; identity until calibrated.</summary>
        public Matrix4x4 FlangeToGripper { get; } = Matrix4x4.identity;

        /// <summary>Quality score of the calibration this was built from (0..100), or -1 if unknown.</summary>
        public float Score { get; }

        public HandEyeCalibration(Matrix4x4 cameraToFlange, float score = -1f)
        {
            CameraToFlange = cameraToFlange;
            Score = score;
        }

        /// <summary>Build from a solved/loaded result, or null if the result is null.</summary>
        public static HandEyeCalibration FromResult(HandEyeResult r) =>
            r == null ? null : new HandEyeCalibration(r.CameraToFlange, r.Score);

        /// <summary>
        /// Map a camera-frame point into the arm BASE frame. <paramref name="baseFromFlange"/> is the
        /// flange pose in the base frame (metres) at the instant the point was observed.
        /// </summary>
        public Vector3 CameraPointToBase(Vector3 pointCam, Matrix4x4 baseFromFlange) =>
            baseFromFlange.MultiplyPoint3x4(CameraToFlange.MultiplyPoint3x4(pointCam));

        /// <summary>Map a camera-frame direction into the arm BASE frame (rotation only).</summary>
        public Vector3 CameraDirToBase(Vector3 dirCam, Matrix4x4 baseFromFlange) =>
            baseFromFlange.MultiplyVector(CameraToFlange.MultiplyVector(dirCam)).normalized;
    }
}
