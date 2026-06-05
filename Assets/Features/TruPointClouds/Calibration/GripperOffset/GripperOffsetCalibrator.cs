using System;
using System.Collections.Generic;
using TruOS.Features.Hardware.RoboticArms;
using TruOS.Features.TruPointClouds.Calibration.HandEye;
using UnityEngine;

namespace TruOS.Features.TruPointClouds.Calibration.GripperOffset
{
    /// <summary>
    /// Phase B — camera-free TCP teach. The operator touches one fixed reference tip with the
    /// gripper contact point from several wrist orientations; this solves the constant position of
    /// that contact point in the flange/TCP frame (the offset <c>g</c>). With it, the caller can
    /// command the TCP so the GRIPPER point lands on a target: <c>tcp = target − R_tcp · g</c>.
    ///
    /// Lightweight and synchronous (no camera, no server, no threads): a touch reads the live TCP
    /// pose, the solve is a tiny linear least-squares. Same event style as the Phase A calibrator.
    /// </summary>
    public class GripperOffsetCalibrator : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Device (auto-found if empty)")]
        [SerializeField] private ArmDevice _armDevice;

        [Header("Teach")]
        [Tooltip("Fairino reports TCP position in mm; convert to metres for the offset.")]
        [SerializeField] private bool _armPositionInMillimetres = true;
        [Tooltip("Suggested number of touches (from well-varied wrist orientations).")]
        [SerializeField] private int _recommendedTouches = 5;
        [Tooltip("Below this orientation spread the offset is poorly observable — vary the wrist more.")]
        [SerializeField] private float _minCoverageDeg = 20f;

        #endregion

        #region Events

        /// <summary>Lifecycle state changed.</summary>
        public event Action<GripperOffsetState> StateChanged;
        /// <summary>A touch was recorded.</summary>
        public event Action<GripperTouch> TouchAdded;
        /// <summary>A touch was removed; arg is its id.</summary>
        public event Action<int> TouchRemoved;
        /// <summary>Re-solved; carries the fresh result (null until there are enough touches).</summary>
        public event Action<GripperOffsetResult> Solved;
        /// <summary>An operation failed; arg is the message.</summary>
        public event Action<string> ErrorOccurred;

        #endregion

        #region Public Properties

        public GripperOffsetState State { get; private set; } = GripperOffsetState.Idle;
        public GripperOffsetResult CurrentResult { get; private set; }
        public IReadOnlyList<GripperTouch> Touches => _touches;

        /// <summary>Which guided capture the single <see cref="Capture"/> press performs next.</summary>
        public GripperTeachStep Step { get; private set; } = GripperTeachStep.Touch;

        // Look-axis teach progress.
        public bool HasTubeEndA => _haveEndA;
        public bool HasTubeEndB => _haveEndB;
        public bool HasAimPose => _haveAim;
        public bool HasAimRightPose => _haveAimRight;

        #endregion

        #region Private Fields

        private const int MinTouches = 4;
        private readonly List<GripperTouch> _touches = new();
        private int _nextId = 1;

        // Look-axis teach captures.
        private bool _haveEndA, _haveEndB, _haveAim, _haveAimRight;
        private Vector3 _endAPosM, _endAEuler, _endBPosM, _endBEuler, _aimEuler, _aimRightEuler;

        #endregion

        #region Public API

        /// <summary>Begin a fresh teach: clears touches.</summary>
        public void StartSession()
        {
            _touches.Clear();
            _nextId = 1;
            _haveEndA = _haveEndB = _haveAim = _haveAimRight = false;
            Step = GripperTeachStep.Touch;
            CurrentResult = null;
            SetState(GripperOffsetState.Collecting);
            Solved?.Invoke(null);
        }

        /// <summary>
        /// Single guided capture — does the right thing for the current <see cref="Step"/>: records a
        /// position touch (until the offset is confident), then the tube's two ends, then the look-axis
        /// aim pose, then the right-axis aim pose.
        /// </summary>
        public void Capture()
        {
            if (State == GripperOffsetState.Idle) { RaiseError("Call StartSession first."); return; }
            switch (Step)
            {
                case GripperTeachStep.Touch:
                    CaptureTouch();
                    if (State == GripperOffsetState.Ready) AdvanceStep(GripperTeachStep.TubeEndA);
                    break;
                case GripperTeachStep.TubeEndA:
                    CaptureTubeEndA();
                    if (_haveEndA) AdvanceStep(GripperTeachStep.TubeEndB);
                    break;
                case GripperTeachStep.TubeEndB:
                    CaptureTubeEndB();
                    if (_haveEndB) AdvanceStep(GripperTeachStep.Aim);
                    break;
                case GripperTeachStep.Aim:
                    CaptureAim();
                    if (_haveAim) AdvanceStep(GripperTeachStep.AimRight);
                    break;
                case GripperTeachStep.AimRight:
                    CaptureAimRight();
                    if (_haveAimRight) AdvanceStep(GripperTeachStep.Done);
                    break;
            }
        }

        private void AdvanceStep(GripperTeachStep step)
        {
            Step = step;
            Solved?.Invoke(CurrentResult);   // nudge the UI to re-read the step
        }

        /// <summary>Record the current TCP pose as a touch (gripper point on the fixed tip), then re-solve.</summary>
        public void CaptureTouch()
        {
            if (State == GripperOffsetState.Idle) { RaiseError("Call StartSession first."); return; }
            if (!ResolveArm(out string err)) { RaiseError(err); return; }

            IArmDriver arm = _armDevice.ArmDriver;
            var touch = new GripperTouch
            {
                Id = _nextId++,
                ArmPositionM = _armPositionInMillimetres ? arm.TcpPosition * 0.001f : arm.TcpPosition,
                ArmEulerDeg = arm.TcpEuler,
            };
            _touches.Add(touch);
            Resolve();
            TouchAdded?.Invoke(touch.Clone());
            Solved?.Invoke(CurrentResult);
        }

        /// <summary>Remove a touch and re-solve.</summary>
        public void RemoveTouch(int id)
        {
            if (_touches.RemoveAll(t => t.Id == id) == 0) return;
            Resolve();
            if (Step != GripperTeachStep.Touch && CurrentResult is not { Ok: true })
                Step = GripperTeachStep.Touch;   // offset no longer solved -> back to touches
            TouchRemoved?.Invoke(id);
            Solved?.Invoke(CurrentResult);
        }

        /// <summary>Discard all touches.</summary>
        public void ClearTouches()
        {
            _touches.Clear();
            _haveEndA = _haveEndB = _haveAim = _haveAimRight = false;
            Step = GripperTeachStep.Touch;
            CurrentResult = null;
            SetState(GripperOffsetState.Collecting);
            Solved?.Invoke(null);
        }

        /// <summary>Write the solved offset to a JSON file. False if there's nothing solved.</summary>
        public bool Save(string path)
        {
            if (CurrentResult is not { Ok: true }) { RaiseError("No solved gripper offset to save yet."); return false; }
            try { GripperOffsetIO.Save(CurrentResult, path); return true; }
            catch (Exception e) { RaiseError($"Failed to save: {e.Message}"); return false; }
        }

        #endregion

        #region Solve

        private void Resolve()
        {
            if (_touches.Count < MinTouches) { CurrentResult = null; SetState(GripperOffsetState.Collecting); return; }

            int n = _touches.Count;
            var R = new Matrix4x4[n];
            var p = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                R[i] = HandEyeMath.FairinoRpyToMatrix(_touches[i].ArmEulerDeg);
                p[i] = _touches[i].ArmPositionM;
            }

            // Solve [g; M] minimising Σ |R_i·g + p_i − M|^2 via the structured normal equations:
            //   [ n·I   −ΣRᵀ ] [g]   [ −ΣRᵀp ]
            //   [ −ΣR    n·I  ] [M] = [   Σp   ]
            var sumR = new double[3, 3];
            var sumRtP = new double[3];
            var sumP = new double[3];
            for (int i = 0; i < n; i++)
            {
                for (int r = 0; r < 3; r++)
                {
                    sumP[r] += p[i][r];
                    for (int c = 0; c < 3; c++)
                    {
                        double rij = R[i][r, c];
                        sumR[r, c] += rij;
                        sumRtP[c] += rij * p[i][r];   // (Rᵀp)_c = Σ_r R[r,c]·p[r]
                    }
                }
            }

            var A = new double[6, 6];
            var b = new double[6];
            for (int r = 0; r < 3; r++)
            {
                A[r, r] = n;
                A[3 + r, 3 + r] = n;
                b[r] = -sumRtP[r];
                b[3 + r] = sumP[r];
                for (int c = 0; c < 3; c++)
                {
                    A[r, 3 + c] = -sumR[c, r];   // −ΣRᵀ  (transpose)
                    A[3 + r, c] = -sumR[r, c];   // −ΣR
                }
            }

            if (!SolveDense(A, b, out double[] x))
            {
                CurrentResult = null;
                SetState(GripperOffsetState.Collecting);
                return;
            }

            var g = new Vector3((float)x[0], (float)x[1], (float)x[2]);
            var marker = new Vector3((float)x[3], (float)x[4], (float)x[5]);

            // Residuals: how well every touch agrees on the one fixed point.
            float sumSq = 0f, maxErr = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector3 predicted = R[i].MultiplyVector(g) + p[i];
                float errMm = (predicted - marker).magnitude * 1000f;
                _touches[i].ErrorMm = errMm;
                sumSq += errMm * errMm;
                maxErr = Mathf.Max(maxErr, errMm);
            }

            CurrentResult = new GripperOffsetResult
            {
                Ok = true,
                OffsetM = g,
                ReferencePointBaseM = marker,
                ResidualMm = Mathf.Sqrt(sumSq / n),
                MaxErrorMm = maxErr,
                CoverageDeg = OrientationSpreadDeg(R),
                TouchCount = n,
            };
            ApplyAxis();   // re-fit the look axis (if taught) against the new offset

            bool good = CurrentResult.CoverageDeg >= _minCoverageDeg && _touches.Count >= _recommendedTouches;
            SetState(good ? GripperOffsetState.Ready : GripperOffsetState.Collecting);
        }

        /// <summary>Max pairwise geodesic angle between the touch orientations (observability hint).</summary>
        private static float OrientationSpreadDeg(Matrix4x4[] R)
        {
            float max = 0f;
            for (int i = 0; i < R.Length; i++)
                for (int j = i + 1; j < R.Length; j++)
                {
                    // angle of R_iᵀ R_j: trace = sum of (col i of R_i)·(col j of R_j)
                    float trace = 0f;
                    for (int a = 0; a < 3; a++)
                        for (int k = 0; k < 3; k++)
                            trace += R[i][k, a] * R[j][k, a];
                    float ang = Mathf.Acos(Mathf.Clamp((trace - 1f) * 0.5f, -1f, 1f)) * Mathf.Rad2Deg;
                    max = Mathf.Max(max, ang);
                }
            return max;
        }

        /// <summary>Dense linear solve A x = b (Gaussian elimination, partial pivot). False if singular.</summary>
        private static bool SolveDense(double[,] A, double[] b, out double[] x)
        {
            int n = b.Length;
            x = new double[n];
            var m = (double[,])A.Clone();
            var v = (double[])b.Clone();

            for (int col = 0; col < n; col++)
            {
                int pivot = col;
                for (int r = col + 1; r < n; r++)
                    if (Math.Abs(m[r, col]) > Math.Abs(m[pivot, col])) pivot = r;
                if (Math.Abs(m[pivot, col]) < 1e-12) return false;

                if (pivot != col)
                {
                    for (int c = 0; c < n; c++) (m[col, c], m[pivot, c]) = (m[pivot, c], m[col, c]);
                    (v[col], v[pivot]) = (v[pivot], v[col]);
                }
                for (int r = 0; r < n; r++)
                {
                    if (r == col) continue;
                    double f = m[r, col] / m[col, col];
                    for (int c = col; c < n; c++) m[r, c] -= f * m[col, c];
                    v[r] -= f * v[col];
                }
            }
            for (int i = 0; i < n; i++) x[i] = v[i] / m[i, i];
            return true;
        }

        #endregion

        #region Look-axis teach

        /// <summary>Record the gripper point on one end of the reference tube.</summary>
        public void CaptureTubeEndA()
        {
            if (ReadPose(out Vector3 p, out Vector3 e)) { _endAPosM = p; _endAEuler = e; _haveEndA = true; AfterAxisCapture(); }
        }

        /// <summary>Record the gripper point on the other end of the reference tube.</summary>
        public void CaptureTubeEndB()
        {
            if (ReadPose(out Vector3 p, out Vector3 e)) { _endBPosM = p; _endBEuler = e; _haveEndB = true; AfterAxisCapture(); }
        }

        /// <summary>Record a pose with the gripper's look axis aimed parallel to the tube.</summary>
        public void CaptureAim()
        {
            if (ReadPose(out _, out Vector3 e)) { _aimEuler = e; _haveAim = true; AfterAxisCapture(); }
        }

        /// <summary>Record a pose with the gripper's right (jaw-opening) axis aimed parallel to the tube.</summary>
        public void CaptureAimRight()
        {
            if (ReadPose(out _, out Vector3 e)) { _aimRightEuler = e; _haveAimRight = true; AfterAxisCapture(); }
        }

        /// <summary>Discard the look/right-axis captures.</summary>
        public void ClearAxis()
        {
            _haveEndA = _haveEndB = _haveAim = _haveAimRight = false;
            if (CurrentResult != null)
            {
                CurrentResult.HasLookAxis = false;  CurrentResult.LookAxisFlange = Vector3.zero;
                CurrentResult.HasRightAxis = false; CurrentResult.RightAxisFlange = Vector3.zero;
            }
            Solved?.Invoke(CurrentResult);
        }

        private void AfterAxisCapture()
        {
            ApplyAxis();
            Solved?.Invoke(CurrentResult);
        }

        /// <summary>
        /// Solve the look axis (flange frame) once the offset is known and all three captures exist:
        /// the tube direction in base (its two ends located via g) back-rotated by the aim pose. If
        /// the optional right-axis aim pose also exists, solve that too (made ⟂ to the look axis).
        /// </summary>
        private void ApplyAxis()
        {
            if (CurrentResult is not { Ok: true } || !_haveEndA || !_haveEndB || !_haveAim) return;

            Vector3 g = CurrentResult.OffsetM;
            Vector3 aBase = _endAPosM + HandEyeMath.FairinoRpyToMatrix(_endAEuler).MultiplyVector(g);
            Vector3 bBase = _endBPosM + HandEyeMath.FairinoRpyToMatrix(_endBEuler).MultiplyVector(g);
            Vector3 tubeDir = bBase - aBase;
            if (tubeDir.sqrMagnitude < 1e-8f) { RaiseError("Tube ends are too close — touch the two ends apart."); return; }
            Vector3 tubeDirN = tubeDir.normalized;

            // look axis in flange = aim orientationᵀ · tube direction in base
            Vector3 lookAxis = HandEyeMath.FairinoRpyToMatrix(_aimEuler).transpose.MultiplyVector(tubeDirN).normalized;
            CurrentResult.LookAxisFlange = lookAxis;
            CurrentResult.HasLookAxis = true;

            // right axis in flange = aim-right orientationᵀ · tube direction in base, made ⟂ to look.
            if (!_haveAimRight) return;
            Vector3 rightAxis = HandEyeMath.FairinoRpyToMatrix(_aimRightEuler).transpose.MultiplyVector(tubeDirN);
            rightAxis -= Vector3.Dot(rightAxis, lookAxis) * lookAxis;   // orthogonalize against the look axis
            if (rightAxis.sqrMagnitude < 1e-6f)
            {
                CurrentResult.HasRightAxis = false;
                RaiseError("Right axis came out parallel to the look axis — aim it across the gripper, not along the look axis.");
                return;
            }
            CurrentResult.RightAxisFlange = rightAxis.normalized;
            CurrentResult.HasRightAxis = true;
        }

        private bool ReadPose(out Vector3 posM, out Vector3 euler)
        {
            posM = euler = Vector3.zero;
            if (!ResolveArm(out string err)) { RaiseError(err); return false; }
            IArmDriver arm = _armDevice.ArmDriver;
            posM = _armPositionInMillimetres ? arm.TcpPosition * 0.001f : arm.TcpPosition;
            euler = arm.TcpEuler;
            return true;
        }

        #endregion

        #region Helpers

        private void SetState(GripperOffsetState s)
        {
            if (State == s) return;
            State = s;
            StateChanged?.Invoke(s);
        }

        private bool ResolveArm(out string error)
        {
            if (_armDevice == null) _armDevice = FindFirstObjectByType<ArmDevice>();
            if (_armDevice?.ArmDriver == null) { error = "No arm device found in the scene."; return false; }
            error = null;
            return true;
        }

        private void RaiseError(string msg)
        {
            Debug.LogWarning($"[GripperOffset] {msg}");
            ErrorOccurred?.Invoke(msg);
        }

        #endregion
    }

    #region Types

    public enum GripperOffsetState { Idle, Collecting, Ready }

    /// <summary>Guided capture steps driven by a single Capture button.</summary>
    public enum GripperTeachStep { Touch, TubeEndA, TubeEndB, Aim, AimRight, Done }

    /// <summary>One touch: the TCP pose recorded with the gripper point on the fixed reference tip.</summary>
    public class GripperTouch
    {
        public int Id;
        public Vector3 ArmPositionM;   // base frame, metres
        public Vector3 ArmEulerDeg;    // Fairino fixed-axis RPY
        public float ErrorMm = -1f;    // per-touch residual after solve

        public GripperTouch Clone() => (GripperTouch)MemberwiseClone();
    }

    /// <summary>Solved gripper offset (+ a reserved look-axis slot for the orientation step).</summary>
    public class GripperOffsetResult
    {
        public bool Ok;
        public Vector3 OffsetM;              // g: gripper point in the flange frame, metres
        public Vector3 ReferencePointBaseM;  // M: the touched fixed point, base frame
        public float ResidualMm;             // RMS touch agreement
        public float MaxErrorMm;
        public float CoverageDeg;            // orientation spread across touches (observability)
        public int TouchCount;

        // Gripper orientation axes in the flange frame (Phase B orientation step).
        public Vector3 LookAxisFlange = Vector3.zero;   // approach axis (into the fold)
        public bool HasLookAxis;
        public Vector3 RightAxisFlange = Vector3.zero;  // jaw-opening axis (⟂ look), locked to the fold line
        public bool HasRightAxis;
    }

    #endregion
}
