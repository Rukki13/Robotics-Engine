using System.Collections.Generic;
using UnityEngine;

namespace TruOS.Features.TruPointClouds.Calibration.HandEye
{
    /// <summary>Lifecycle state of a Phase A calibration session.</summary>
    public enum CalibrationState
    {
        Idle,        // no session started
        Collecting,  // session active, waiting for the operator to capture
        Capturing,   // a capture is in flight (cloud sent, awaiting detect+solve)
        Ready,       // enough good samples that the calibration is usable
        Error        // last operation failed (see the Error event)
    }

    /// <summary>Qualitative quality band mirrored from the solver.</summary>
    public enum QualityBand { Unknown, Poor, Fair, Good, Excellent }

    /// <summary>
    /// One capture: the arm flange pose (base frame) paired with what the camera
    /// reported for the cylinder marker. This is exactly the "pose + its camera
    /// reading" row a UI list would show.
    /// </summary>
    public class HandEyeSample
    {
        public int Id;
        public float CaptureTime;            // Time.time when captured

        // Arm flange pose, robot BASE frame. Position already converted to METRES.
        public Vector3 ArmPositionM;
        public Vector3 ArmEulerDeg;          // Fairino fixed-axis XYZ degrees

        // Camera reading, CAMERA frame, metres.
        public Vector3 AxisPointCam;
        public Vector3 AxisDirectionCam;
        public float Radius;
        public float DetectorRms;
        public int FacePoints;
        public string DetectReason;

        // Filled in after a solve: how far this sample sits from the fitted model.
        public float PosErrorMm = -1f;
        public float DirErrorDeg = -1f;

        /// <summary>Shallow copy so worker-thread mutations don't race the UI snapshot.</summary>
        public HandEyeSample Clone() => (HandEyeSample)MemberwiseClone();
    }

    /// <summary>Result of the eye-in-hand solve (camera -> flange) + quality metrics.</summary>
    public class HandEyeResult
    {
        public bool Ok;
        public string Reason;
        public int SampleCount;

        // Camera -> flange transform, in the robot BASE/flange convention (metres).
        public Matrix4x4 CameraToFlange;
        public Vector3 TranslationM;
        public Vector3 RpyDeg;

        // The recovered fixed marker, in base frame.
        public Vector3 MarkerPointBaseM;
        public Vector3 MarkerDirectionBase;

        // Fit residuals.
        public float PosRmsMm;
        public float DirRmsDeg;
        public float PosMaxMm;
        public float DirMaxDeg;

        // Observability + stability.
        public float Coverage;               // 0..1 rotational diversity
        public bool HasStability;            // false until enough samples
        public float LooRotationDeg;
        public float LooTranslationMm;

        // Single headline number, computed by the Python solver (SolidCylinder/calibration.py,
        // _quality_score), NOT here. It is a weighted blend, not a direct read of the RMSEs:
        //   score = 100 * (0.45*residual + 0.25*coverage + 0.30*stability)
        // where residual = 0.6*pos + 0.4*dir, with pos scoring 1mm->1, 15mm->0 and dir 0.3deg->1,
        // 5deg->0; coverage is the 0..1 rotational diversity; stability is leave-one-out drift
        // (0.5 until enough samples). The score is then capped to 40/55 for weak coverage
        // (<0.2 / <0.4) and to 60 for <6 samples. Bands: >=85 Excellent, >=70 Good, >=45 Fair, else Poor.
        public float Score;                  // 0..100
        public QualityBand Band;
    }

    /// <summary>
    /// Result of a verification "locate": where the camera-detected marker lands in the
    /// arm BASE frame, given the current arm pose and the solved calibration. Jog the TCP
    /// to <see cref="TargetPositionBaseMm"/> to check it reaches the marker.
    /// </summary>
    public class MarkerLocation
    {
        public bool DetectorOk;
        public string DetectReason;

        public Vector3 TargetPositionBaseM;    // marker point in base, metres
        public Vector3 TargetPositionBaseMm;   // same, millimetres (Fairino TCP units)
        public Vector3 MarkerDirectionBase;    // marker axis in base (≈ vertical if good)

        public Vector3 ArmPositionMmAtDetect;  // TCP pose used for the conversion
        public Vector3 ArmEulerAtDetect;

        public float DetectorRms;
        public int FacePoints;
    }

    /// <summary>Immutable snapshot handed to the UI after every change.</summary>
    public class CalibrationStatus
    {
        public CalibrationState State;
        public int SampleCount;
        public int RecommendedCaptures;
        public bool Sufficient;              // crossed coverage+stability+count thresholds
        public HandEyeResult Result;         // null until there are enough samples to solve
        public IReadOnlyList<HandEyeSample> Samples;
    }
}
