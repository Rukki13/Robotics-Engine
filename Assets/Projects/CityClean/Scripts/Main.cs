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

        [Header("Approach")]
        [Tooltip("Distance (mm) to back the gripper off the furrow along the (horizontal) look axis " +
                 "for the approach waypoint, so the arm slides in level. 0 -> no approach point.")]
        [SerializeField] private float _approachBackoffMm = 100f;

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

            // Orientation: aim the gripper look axis along the LOOK direction (⟂ the furrow line,
            // into the carpet), NOT grab.direction (that's the line itself), but levelled so the
            // look axis lies parallel to the floor (base XY plane — base +Z is up). The jaws (the
            // gripper point) still land on the furrow target; any gripper mounting offset from the
            // TCP is taken out via grip.OffsetM below.
            Matrix4x4 rTcp = _scanPose;                  // default: keep current orientation
            string dirNote = " (no look dir — kept current orientation)";
            Vector3 insertDir = Vector3.zero;            // horizontal look dir (into carpet); zero if none
            if (grip.HasLookAxis && dto.grab.look is { Length: >= 3 })
            {
                Vector3 lookCam = new(dto.grab.look[0], dto.grab.look[1], dto.grab.look[2]);
                Vector3 lookBase = calib.CameraDirToBase(lookCam, _scanPose);
                Vector3 lookLevel = new(lookBase.x, lookBase.y, 0f);   // drop vertical → ∥ floor
                if (lookLevel.sqrMagnitude < 1e-6f)
                    dirNote = " (look dir near-vertical — kept current orientation)";
                else
                {
                    insertDir = lookLevel.normalized;
                    rTcp = AimMinimal(_scanPose, grip.LookAxisFlange, insertDir);
                    dirNote = " (look axis ∥ floor)";
                }
            }

            // Approach waypoint: same orientation, gripper point backed off the furrow along the
            // (horizontal) look axis so the arm slides in level instead of dropping onto the carpet.
            // Run this FIRST as a MoveL, then MoveL straight in to the TARGET below.
            if (insertDir != Vector3.zero && _approachBackoffMm > 0f)
            {
                Vector3 approachBase = targetBase - insertDir * (_approachBackoffMm * 0.001f);
                Vector3 appMm = (approachBase - rTcp.MultiplyVector(grip.OffsetM)) * 1000f;
                Vector3 appRpy = HandEyeMath.MatrixToFairinoRpy(rTcp);
                Debug.Log($"[Main] Gripper -> APPROACH (MoveL) ({appMm.x:0.0}, {appMm.y:0.0}, {appMm.z:0.0}) mm, " +
                          $"RPY ({appRpy.x:0.0}, {appRpy.y:0.0}, {appRpy.z:0.0})° (−{_approachBackoffMm:0} mm along look axis)");
            }

            // Position: command the TCP so the gripper POINT (not the TCP) lands on the target.
            Vector3 tcpMm = (targetBase - rTcp.MultiplyVector(grip.OffsetM)) * 1000f;
            Vector3 rpy = HandEyeMath.MatrixToFairinoRpy(rTcp);

            Debug.Log($"[Main] Gripper -> TARGET (MoveL) ({tcpMm.x:0.0}, {tcpMm.y:0.0}, {tcpMm.z:0.0}) mm, " +
                      $"RPY ({rpy.x:0.0}, {rpy.y:0.0}, {rpy.z:0.0})°{dirNote}");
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
                               $"(g {grip.OffsetM * 1000f} mm, look axis {(grip.HasLookAxis ? grip.LookAxisFlange.ToString("0.00") : "—")}).");
                return grip;
            }
            catch (Exception e) { Debug.LogWarning($"[Main] Failed to load gripper offset: {e.Message}"); return null; }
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
