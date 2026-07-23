using System;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace TruOS.Features.Hardware.RoboticArms
{
    /// <summary>
    /// Loads an eye-in-hand calibration file (<c>cal_handeye_*.json</c>) produced by
    /// CityCleanDetection's flow-viz eye-in-hand mode, and exposes it as the fixed transform
    /// <see cref="FlangeFromCamera"/> = T_flange_camera (flange &lt;- camera).
    ///
    /// Named <c>BoxHandEyeCalibration</c> to avoid clashing with robotics-engine's own
    /// <c>HandEyeCalibration</c>; this one only reads the flow-viz JSON — no recalibration.
    ///
    /// The file's <c>camera_to_flange</c> block is X = (robot moving frame) &lt;- camera, rotation
    /// extrinsic R = Rz*Ry*Rx in degrees, translation in metres. The active tool during
    /// calibration determines the moving frame — here it is Tool0 / flange.
    /// </summary>
    public class BoxHandEyeCalibration
    {
        /// <summary>T_flange_camera — maps a point in the camera frame into the flange frame. Metres.</summary>
        public Matrix4x4 FlangeFromCamera { get; private set; }

        public float QualityScore { get; private set; }
        public string QualityBand { get; private set; }
        public float PosRmsMm { get; private set; }
        public float DirRmsDeg { get; private set; }
        public int SampleCount { get; private set; }

        public static BoxHandEyeCalibration Load(string path)
        {
            CalibFile f = JsonConvert.DeserializeObject<CalibFile>(File.ReadAllText(path));
            if (f?.camera_to_flange?.translation_m == null || f.camera_to_flange.rpy_deg == null)
                throw new Exception($"[HandEye] '{path}' is missing camera_to_flange.translation_m / rpy_deg.");

            var cal = new BoxHandEyeCalibration
            {
                FlangeFromCamera = RobotPose.PoseToMatrix(f.camera_to_flange.translation_m, f.camera_to_flange.rpy_deg),
                SampleCount = f.n_samples,
            };
            if (f.quality != null)
            {
                cal.QualityScore = f.quality.score;
                cal.QualityBand = f.quality.band;
                cal.PosRmsMm = f.quality.pos_rms_mm;
                cal.DirRmsDeg = f.quality.dir_rms_deg;
            }
            return cal;
        }

        [Serializable] private class Pose { public float[] translation_m; public float[] rpy_deg; }
        [Serializable] private class Quality { public float score; public string band; public float pos_rms_mm; public float dir_rms_deg; }
        [Serializable] private class CalibFile { public Pose camera_to_flange; public Quality quality; public int n_samples; }
    }
}
