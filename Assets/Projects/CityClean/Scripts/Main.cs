using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using TruOS.Features.Hardware.RoboticArms;
using TruOS.Features.TruPointClouds.Calibration.HandEye;
using TruOS.Features.TruPointClouds.Calibration.GripperOffset;
using TruOS.Projects.GY_Tires;

namespace TruOS.Projects.CityClean
{
    /// <summary>
    /// Test harness: on a button click, scan the carpet with the existing
    /// <see cref="CarpetPerceptionService"/>, take the camera-frame grab point + direction, and
    /// compose them through the saved Phase A (camera->flange) and Phase B (gripper offset + look
    /// axis) calibrations into the TCP command that puts the GRIPPER POINT on the target, aimed
    /// along the grab direction — logged only.
    ///
    /// Layer 2 (the Fairino flange-pose adapter) lives inline here for now; it'll be extracted
    /// once the pipeline is verified.
    /// </summary>
    public class Main : MonoBehaviour
    {
        [Header("Scan")]
        [SerializeField] private Button _scanButton;
        [SerializeField] private CarpetPerceptionService _perception;
        [SerializeField] private VzenseNYX650Driver _camera;
        [SerializeField] private ArmDevice _armDevice;

        [Header("Calibration")]
        [Tooltip("Calibration file name inside persistentDataPath. Empty -> newest *handeye_phaseA*.json.")]
        [SerializeField] private string _calibrationFileName;
        [Tooltip("Fairino reports TCP position in mm; convert to metres to match the calibration.")]
        [SerializeField] private bool _armPositionInMillimetres = true;

        [Header("Gripper offset (Phase B)")]
        [Tooltip("Gripper-offset file name inside persistentDataPath. Empty -> newest *gripper_offset*.json.")]
        [SerializeField] private string _gripperFileName;

        [Header("Orientation")]
        [Tooltip("The fold line has no inherent direction; the gripper's third axis is auto-aimed up " +
                 "(+base Z). Tick to flip the fold direction 180° if the jaws come in upside-down.")]
        [SerializeField] private bool _flipFoldDirection;

        [Header("Approach")]
        [Tooltip("Distance (mm) to back the gripper off the furrow along the look/approach axis " +
                 "for the approach waypoint, so the arm slides in instead of dropping onto the carpet. " +
                 "0 -> no approach point.")]
        [SerializeField] private float _approachBackoffMm = 100f;

        [Tooltip("Insertion depth (mm): drive the gripper point FORWARD along the look/approach axis " +
                 "past the detected fold point, so it presses into the carpet instead of stopping on " +
                 "the surface. 0 -> stop exactly on the detected point.")]
        [SerializeField] private float _depthMm;

        private const int MaxPoints = 500_000;
        private readonly Vector3[] _cloudBuffer = new Vector3[MaxPoints];

        private Matrix4x4 _scanPose;     // base<-flange at the instant the scanned cloud was grabbed
        private bool _awaitingScan;

        private void Awake()
        {
            if (_scanButton) _scanButton.onClick.AddListener(OnScanClicked);
        }

        private void OnEnable()
        {
            ResolveRefs();
            if (_perception != null)
            {
                _perception.CarpetPointCloudProvider = ProvideCloud;
                _perception.FurrowDetected += OnFurrow;
                _perception.DetectionFailed += OnFailed;
            }
        }

        private void OnDisable()
        {
            if (_perception == null) return;
            _perception.FurrowDetected -= OnFurrow;
            _perception.DetectionFailed -= OnFailed;
            if (_perception.CarpetPointCloudProvider == ProvideCloud)
                _perception.CarpetPointCloudProvider = null;
        }

        private void OnScanClicked()
        {
            if (_camera == null || !_camera.IsBridgeConnected)
            {
                Debug.LogWarning("[Main] Camera not streaming — can't scan.");
                return;
            }
            _awaitingScan = true;
            Debug.Log("[Main] Scan armed — waiting for the next carpet detection…");
        }

        /// <summary>
        /// Invoked on the MAIN thread each poll tick by the perception service. Returns a cloud only
        /// while a scan is armed, so the service stays idle until the button is pressed. Stamps the
        /// flange pose at the grab instant (the arm is parked during detection).
        /// </summary>
        private Vector3[] ProvideCloud()
        {
            if (!_awaitingScan || _camera == null) return null;

            int count = _camera.TryGetPointCloudVectors(_cloudBuffer, out _);
            if (count <= 0) return null;

            _scanPose = ReadBaseFromFlange();
            var cloud = new Vector3[count];
            Array.Copy(_cloudBuffer, cloud, count);
            return cloud;
        }

        private void OnFurrow(CarpetFurrowDto dto)
        {
            if (!_awaitingScan) return;
            _awaitingScan = false;

            if (dto?.grab?.midpoint == null || dto.grab.midpoint.Length < 3)
            {
                Debug.Log($"[Main] No grab line detected (mode={dto?.mode}, conf={dto?.confidence:0.00}).");
                return;
            }

            HandEyeCalibration calib = LoadCalibration();
            if (calib == null) return;

            // Where the GRIPPER point must go (Phase A: camera -> base).
            Vector3 pointCam = new(dto.grab.midpoint[0], dto.grab.midpoint[1], dto.grab.midpoint[2]);
            Vector3 targetBase = calib.CameraPointToBase(pointCam, _scanPose);

            GripperOffsetResult grip = LoadGripperOffset();
            if (grip == null)
            {
                Vector3 mm = targetBase * 1000f;
                Debug.Log($"[Main] (no gripper offset) TCP target ({mm.x:0.0}, {mm.y:0.0}, {mm.z:0.0}) mm");
                return;
            }

            // Orientation. With BOTH gripper axes taught (Phase B), fully lock the gripper: its look
            // axis along the LOOK direction (⟂ the fold, into the carpet) and its right axis along the
            // fold DIRECTION line — so the jaws align flat to slide under the top carpet. With only the
            // look axis taught, fall back to levelling that axis parallel to the floor. With neither,
            // keep the current orientation. Either way the gripper POINT lands on the furrow target;
            // the gripper mounting offset is taken out via grip.OffsetM below.
            Matrix4x4 rTcp = _scanPose;                  // default: keep current orientation
            string dirNote = " (no look dir — kept current orientation)";
            Vector3 insertDir = Vector3.zero;            // approach dir (into carpet); zero if none

            bool haveLook  = grip.HasLookAxis  && dto.grab.look      is { Length: >= 3 };
            bool haveRight = grip.HasRightAxis && dto.grab.direction is { Length: >= 3 };

            if (haveLook && haveRight)
            {
                Vector3 lookBase = calib.CameraDirToBase(
                    new(dto.grab.look[0], dto.grab.look[1], dto.grab.look[2]), _scanPose);
                Vector3 dirBase = calib.CameraDirToBase(
                    new(dto.grab.direction[0], dto.grab.direction[1], dto.grab.direction[2]), _scanPose);

                if (SolveFullOrientation(grip.LookAxisFlange, grip.RightAxisFlange,
                                         lookBase, dirBase, _flipFoldDirection, out rTcp))
                {
                    insertDir = lookBase.normalized;
                    dirNote = _flipFoldDirection ? " (look→look, right→fold, flipped)"
                                                 : " (look→look, right→fold)";
                }
                else
                {
                    rTcp = _scanPose;
                    dirNote = " (look ∥ fold line — can't lock orientation, kept current)";
                }
            }
            else if (haveLook)
            {
                Vector3 lookBase = calib.CameraDirToBase(
                    new(dto.grab.look[0], dto.grab.look[1], dto.grab.look[2]), _scanPose);
                Vector3 lookLevel = new(lookBase.x, lookBase.y, 0f);   // drop vertical → ∥ floor
                if (lookLevel.sqrMagnitude < 1e-6f)
                    dirNote = " (look dir near-vertical — kept current orientation)";
                else
                {
                    insertDir = lookLevel.normalized;
                    rTcp = AimMinimal(_scanPose, grip.LookAxisFlange, insertDir);
                    dirNote = " (look axis ∥ floor — no right axis taught)";
                }
            }

            // Insertion depth: drive the gripper point FORWARD along the look/approach axis past the
            // detected fold point, so it presses into the carpet rather than stopping on the surface.
            // Applied here so BOTH the approach waypoint and the final target use the pushed-in point.
            if (insertDir != Vector3.zero && _depthMm != 0f)
                targetBase += insertDir.normalized * (_depthMm * 0.001f);

            // Approach waypoint: same orientation, gripper point backed off the furrow. The back-off
            // direction is the approach axis FLATTENED into the base floor plane (base +Z up), so the
            // APPROACH→TARGET move is purely horizontal — the TCP slides in parallel to the floor
            // instead of dropping along the tilted look axis. Run this FIRST as a MoveL, then MoveL
            // straight in to the TARGET below (same Z, so the whole slide stays level).
            if (insertDir != Vector3.zero && _approachBackoffMm > 0f)
            {
                Vector3 slideDir = new(insertDir.x, insertDir.y, 0f);   // drop vertical → ∥ floor
                if (slideDir.sqrMagnitude < 1e-6f)
                {
                    Debug.LogWarning("[Main] Approach axis is near-vertical — can't flatten the slide; skipping approach point.");
                }
                else
                {
                    slideDir = slideDir.normalized;
                    Vector3 approachBase = targetBase - slideDir * (_approachBackoffMm * 0.001f);
                    Vector3 appMm = (approachBase - rTcp.MultiplyVector(grip.OffsetM)) * 1000f;
                    Vector3 appRpy = HandEyeMath.MatrixToFairinoRpy(rTcp);
                    Debug.Log($"[Main] Gripper -> APPROACH (MoveL) ({appMm.x:0.0}, {appMm.y:0.0}, {appMm.z:0.0}) mm, " +
                              $"RPY ({appRpy.x:0.0}, {appRpy.y:0.0}, {appRpy.z:0.0})° (−{_approachBackoffMm:0} mm ∥ floor)");
                }
            }

            // Position: command the TCP so the gripper POINT (not the TCP) lands on the target.
            Vector3 tcpMm = (targetBase - rTcp.MultiplyVector(grip.OffsetM)) * 1000f;
            Vector3 rpy = HandEyeMath.MatrixToFairinoRpy(rTcp);

            string depthNote = (insertDir != Vector3.zero && _depthMm != 0f)
                ? $" (+{_depthMm:0} mm depth along look)" : "";
            Debug.Log($"[Main] Gripper -> TARGET (MoveL) ({tcpMm.x:0.0}, {tcpMm.y:0.0}, {tcpMm.z:0.0}) mm, " +
                      $"RPY ({rpy.x:0.0}, {rpy.y:0.0}, {rpy.z:0.0})°{dirNote}{depthNote}");
        }

        private void OnFailed(string msg)
        {
            if (!_awaitingScan) return;
            _awaitingScan = false;
            Debug.LogWarning($"[Main] Detection failed: {msg}");
        }

        // ── helpers ────────────────────────────────────────────────────────

        private GripperOffsetResult LoadGripperOffset()
        {
            string dir = Application.persistentDataPath;
            string path = string.IsNullOrWhiteSpace(_gripperFileName)
                ? GripperOffsetIO.FindLatest(dir)
                : Path.Combine(dir, _gripperFileName);

            if (path == null) { Debug.LogWarning($"[Main] No gripper-offset file found in {dir}."); return null; }
            try
            {
                GripperOffsetResult grip = GripperOffsetIO.Load(path);
                if (grip == null) Debug.LogWarning($"[Main] '{path}' is not a valid gripper-offset file.");
                else Debug.Log($"[Main] Gripper offset: {Path.GetFileName(path)} " +
                               $"(g {grip.OffsetM * 1000f} mm, look axis {(grip.HasLookAxis ? grip.LookAxisFlange.ToString("0.00") : "—")}, " +
                               $"right axis {(grip.HasRightAxis ? grip.RightAxisFlange.ToString("0.00") : "—")}).");
                return grip;
            }
            catch (Exception e) { Debug.LogWarning($"[Main] Failed to load gripper offset: {e.Message}"); return null; }
        }

        /// <summary>
        /// Full gripper orientation (base&lt;-flange): map the taught gripper look axis onto
        /// <paramref name="lookBase"/> and the taught right axis onto <paramref name="dirBase"/> (the
        /// fold line, made ⟂ to look). The fold line has no inherent sign, so the sign is auto-picked
        /// to point the gripper's third axis up (+base Z); <paramref name="flip"/> inverts it 180°.
        /// Returns false (and leaves <paramref name="rot"/> identity) if the inputs are degenerate
        /// (taught axes collinear, or look ∥ fold line).
        /// </summary>
        private static bool SolveFullOrientation(Vector3 lookFlange, Vector3 rightFlange,
                                                 Vector3 lookBase, Vector3 dirBase, bool flip,
                                                 out Matrix4x4 rot)
        {
            rot = Matrix4x4.identity;

            // Gripper triad in the flange frame (orthonormal; re-orthogonalize for safety).
            Vector3 gl = lookFlange.normalized;
            Vector3 gr = rightFlange - Vector3.Dot(rightFlange, gl) * gl;
            if (gr.sqrMagnitude < 1e-8f) return false;
            gr = gr.normalized;
            Vector3 gu = Vector3.Cross(gl, gr);

            // Target triad in the base frame: look axis -> lookBase, right axis -> fold line (⟂ look).
            Vector3 tl = lookBase.normalized;
            Vector3 tr = dirBase - Vector3.Dot(dirBase, tl) * tl;
            if (tr.sqrMagnitude < 1e-8f) return false;
            tr = tr.normalized;
            Vector3 tu = Vector3.Cross(tl, tr);
            if (tu.z < 0f) { tr = -tr; tu = -tu; }   // fold-line sign: third axis up (+base Z)
            if (flip)      { tr = -tr; tu = -tu; }   // manual override if the jaws come in flipped

            rot = Basis(tl, tr, tu) * Basis(gl, gr, gu).transpose;   // maps gripper triad -> target triad
            return true;
        }

        /// <summary>3×3 rotation (as Matrix4x4) with the given orthonormal columns.</summary>
        private static Matrix4x4 Basis(Vector3 c0, Vector3 c1, Vector3 c2)
        {
            Matrix4x4 m = Matrix4x4.identity;
            m.SetColumn(0, new Vector4(c0.x, c0.y, c0.z, 0f));
            m.SetColumn(1, new Vector4(c1.x, c1.y, c1.z, 0f));
            m.SetColumn(2, new Vector4(c2.x, c2.y, c2.z, 0f));
            return m;
        }

        /// <summary>
        /// Rotation (base&lt;-flange) that aims the gripper look axis at <paramref name="dirBase"/> with
        /// the smallest change from the current orientation: rotate just enough to redirect the look
        /// axis, leaving the roll about it unchanged.
        /// </summary>
        private static Matrix4x4 AimMinimal(Matrix4x4 currentRot, Vector3 lookAxisFlange, Vector3 dirBase)
        {
            Vector3 from = currentRot.MultiplyVector(lookAxisFlange).normalized;   // look axis in base now
            return MinimalRotation(from, dirBase.normalized) * currentRot;
        }

        /// <summary>Smallest rotation taking unit <paramref name="from"/> onto unit <paramref name="to"/>.</summary>
        private static Matrix4x4 MinimalRotation(Vector3 from, Vector3 to)
        {
            float d = Mathf.Clamp(Vector3.Dot(from, to), -1f, 1f);
            if (d > 0.99999f) return Matrix4x4.identity;                      // already aligned
            if (d < -0.99999f)                                               // opposite: 180° about any ⟂ axis
            {
                Vector3 perp = Vector3.Cross(from, Vector3.right);
                if (perp.sqrMagnitude < 1e-6f) perp = Vector3.Cross(from, Vector3.up);
                return Rodrigues(perp.normalized, Mathf.PI);
            }
            return Rodrigues(Vector3.Cross(from, to).normalized, Mathf.Acos(d));
        }

        /// <summary>Axis-angle -> rotation matrix (Rodrigues), right-handed (matches HandEyeMath).</summary>
        private static Matrix4x4 Rodrigues(Vector3 k, float angle)
        {
            float c = Mathf.Cos(angle), s = Mathf.Sin(angle), t = 1f - c;
            float x = k.x, y = k.y, z = k.z;
            Matrix4x4 m = Matrix4x4.identity;
            m.m00 = c + x * x * t;     m.m01 = x * y * t - z * s; m.m02 = x * z * t + y * s;
            m.m10 = y * x * t + z * s; m.m11 = c + y * y * t;     m.m12 = y * z * t - x * s;
            m.m20 = z * x * t - y * s; m.m21 = z * y * t + x * s; m.m22 = c + z * z * t;
            return m;
        }

        private HandEyeCalibration LoadCalibration()
        {
            string dir = Application.persistentDataPath;
            string path = string.IsNullOrWhiteSpace(_calibrationFileName)
                ? HandEyeCalibrationIO.FindLatest(dir)
                : Path.Combine(dir, _calibrationFileName);

            if (path == null) { Debug.LogWarning($"[Main] No calibration file found in {dir}."); return null; }
            try
            {
                HandEyeCalibration calib = HandEyeCalibration.FromResult(HandEyeCalibrationIO.Load(path));
                if (calib == null) Debug.LogWarning($"[Main] '{path}' is not a valid calibration file.");
                else Debug.Log($"[Main] Calibration: {Path.GetFileName(path)} (score {calib.Score:0.0}).");
                return calib;
            }
            catch (Exception e) { Debug.LogWarning($"[Main] Failed to load calibration: {e.Message}"); return null; }
        }

        /// <summary>
        /// Layer 2 (Fairino-specific, inline for now): base&lt;-flange transform (metres) from the live
        /// arm pose — TcpPosition (mm-&gt;m) + TcpEuler via the calibration's RPY convention.
        /// </summary>
        private Matrix4x4 ReadBaseFromFlange()
        {
            IArmDriver arm = _armDevice.ArmDriver;
            Vector3 posM = _armPositionInMillimetres ? arm.TcpPosition * 0.001f : arm.TcpPosition;
            Matrix4x4 m = HandEyeMath.FairinoRpyToMatrix(arm.TcpEuler);
            m.m03 = posM.x; m.m13 = posM.y; m.m23 = posM.z;
            return m;
        }

        private void ResolveRefs()
        {
            if (_perception == null) _perception = FindFirstObjectByType<CarpetPerceptionService>();
            if (_camera == null) _camera = FindFirstObjectByType<VzenseNYX650Driver>();
            if (_armDevice == null) _armDevice = FindFirstObjectByType<ArmDevice>();
        }
    }
}
