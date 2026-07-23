using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using TruOS.Projects.GY_Tires;   // VzenseNYX650Driver (Unity-owned camera mode)

namespace TruOS.Features.Hardware.RoboticArms
{
    /// <summary>
    /// Eye-in-hand box "pick" orchestrator for a FIXED 4-tooth test tool (no open/close).
    /// Chains the live Dobot flange pose, the fixed hand-eye calibration, and a box-server
    /// detection into a base-frame target POSITION, then commands a constant straight-down
    /// attitude with a single spin angle. Implements docs/trubase_box_pick_integration.md
    /// §3 (position chain), §4.3 (fixed attitude + ry heading) and §7 (Tool0 + software
    /// tool-length offset).
    ///
    /// Ported to robotics-engine: pose is read from <see cref="DobotDriver.TcpPosition"/> /
    /// <see cref="DobotDriver.TcpEuler"/> (not ArmDevice), and the calibration loader is
    /// <see cref="BoxHandEyeCalibration"/>.
    ///
    /// The arm MUST be stationary at the observation pose when triggered — the server grabs its
    /// Vzense frame at that instant, so the detection must match the pose we read.
    ///
    /// SAFETY: <see cref="dryRun"/> defaults true — it only logs the target and draws a gizmo,
    /// no motion. Verify position first (§6), then attitude, before disabling it.
    /// </summary>
    public class BoxPickController : MonoBehaviour, IBoxPickRunner
    {
        [Header("References")]
        [SerializeField] private DobotDriver dobot;

        [Header("UI buttons")]
        [Tooltip("Compute + log + gizmo only, no motion (safe first test).")]
        [SerializeField] private Button _dryRunButton;
        [Tooltip("Run the pick: pre-grasp -> down -> retreat. Honours 'dryRun' (no motion while it is on).")]
        [SerializeField] private Button _executeButton;
        [Tooltip("Halt the arm mid-motion (clears the queued moves). Soft stop — no e-stop reset needed.")]
        [SerializeField] private Button _stopButton;
        [Tooltip("Move the arm to the manually-entered search/observation position (joint move).")]
        [SerializeField] private Button _searchButton;
        [Tooltip("Pull the tool straight back out to the pre-grasp standoff (after a pick holds at the box).")]
        [SerializeField] private Button _retreatButton;

        [Header("Search position (jog there once, read the pendant, type it in)")]
        [Tooltip("Base-frame TCP position in millimetres (x, y, z).")]
        [SerializeField] private Vector3 _searchPosMm;
        [Tooltip("Base-frame TCP rotation in degrees (rx, ry, rz).")]
        [SerializeField] private Vector3 _searchRotDeg = new Vector3(180f, 0f, 0f);

        [Header("Calibration")]
        [Tooltip("Path to cal_handeye_*.json (camera_to_flange). Solved at Tool0 / flange.")]
        [SerializeField] private string calibrationPath;

        [Header("Box server")]
        [SerializeField] private string boxServerHost = "127.0.0.1";
        [SerializeField] private int boxServerPort = 9880;

        [Header("Camera ownership")]
        [Tooltip("PythonServer = the server grabs its own Vzense frame (Unity sends no cloud; Unity's Vzense driver " +
                 "MUST be disabled). Unity = this project owns the camera, renders the cloud, and SENDS it to the " +
                 "server for detection (needed if you want the point cloud visible in Unity).")]
        [SerializeField] private CameraOwner _cameraOwner = CameraOwner.PythonServer;
        [Tooltip("Required for CameraOwner.Unity — supplies the cloud (camera frame, metres) and renders it.")]
        [SerializeField] private VzenseNYX650Driver _camera;

        public enum CameraOwner { PythonServer, Unity }

        private const int MaxCloudPoints = 500_000;   // matches the driver and the server's MAX_POINTS
        private Vector3[] _cloudBuffer;

        [Header("Orientation — rx/ry kept from the CURRENT pose; only the vertical spin axis changes")]
        [Tooltip("OFF = keep the arm's current orientation exactly (position-only, nothing rotates). " +
                 "ON = spin only the vertical axis (rz on a Z-up base) to the box heading.")]
        [SerializeField] private bool useBoxHeading = false;
        [Tooltip("Which base axis points UP. Z (Dobot standard) spins rz in the X-Y plane; Y spins ry in the X-Z plane. " +
                 "If the tool spins the wrong way, switch this.")]
        [SerializeField] private BaseUpAxis _baseUpAxis = BaseUpAxis.Z;
        [Tooltip("Tool symmetry period for the heading: 90 for a square 4-tooth pattern, 180 if rectangular.")]
        [SerializeField] private float headingPeriodDeg = 90f;
        [Tooltip("Fixed offset added to the box heading (deg). Set 90 if the tool aligns ACROSS the box instead of along it.")]
        [SerializeField] private float headingOffsetDeg = 0f;
        [Tooltip("Flip the heading direction if the tool rotates the opposite way to the box.")]
        [SerializeField] private bool invertHeading = false;

        public enum BaseUpAxis { Z, Y }

        [Header("Tool offset: flange -> tool centre (§7, measured)")]
        [Tooltip("X=Y=0 for a centred mount; Z = tool length (flange face to tooth tips), metres.")]
        [SerializeField] private Vector3 flangeToToolMeters = new Vector3(0f, 0f, 0.15f);
        [Tooltip("Base-frame position trim added to the box centre (mm). Null a consistent offset — " +
                 "e.g. set X to cancel the ~2 cm side error. Valid because you always observe from the same search pose.")]
        [SerializeField] private Vector3 _positionTrimMm = Vector3.zero;

        [Header("Motion")]
        [Tooltip("Standoff above the target along base +Z, millimetres.")]
        [SerializeField] private float standoffMm = 100f;
        [Tooltip("Extra descent past the box centre, along the approach (base -Z), millimetres. e.g. 50 = go 5 cm deeper in.")]
        [SerializeField] private float plungeDepthMm = 0f;
        [Range(1, 100)][SerializeField] private float speedPercent = 20f;

        [Header("Safety")]
        [Tooltip("When true: compute + log + gizmo only, NO motion.")]
        [SerializeField] private bool dryRun = true;

        private BoxClient _boxClient;
        private BoxHandEyeCalibration _calibration;
        private volatile bool _busy;   // guards the single BoxClient socket against overlapping Detect() calls
        private Vector3 _lastPreGraspMm, _lastRotDeg;   // set by a pick, used by the Retreat button
        private bool _hasRetreatTarget;

        // Latest computed points (base frame, metres) for the gizmo. Written from a worker thread.
        private volatile bool _hasTarget;
        private Vector3 _boxCenterBase, _graspBase, _preGraspBase;

        private void Awake()
        {
            if (_dryRunButton) _dryRunButton.onClick.AddListener(DryRun);
            if (_executeButton) _executeButton.onClick.AddListener(Execute);
            if (_stopButton) _stopButton.onClick.AddListener(StopRobot);
            if (_searchButton) _searchButton.onClick.AddListener(GoToSearch);
            if (_retreatButton) _retreatButton.onClick.AddListener(Retreat);
        }

        /// <summary>Pull the tool straight back out to the last pre-grasp standoff (only after a pick).</summary>
        [ContextMenu("Box Pick / Retreat")]
        public void Retreat()
        {
            if (dobot == null) { Debug.LogError("[BoxPick] dobot reference not set."); return; }
            if (!_hasRetreatTarget) { Debug.LogWarning("[BoxPick] nothing to retreat from — run a pick first."); return; }
            dobot.SetSpeedFactor(speedPercent);
            dobot.MoveLinear(_lastPreGraspMm, _lastRotDeg, speedPercent);
            Debug.Log("[BoxPick] Retreat to pre-grasp standoff.");
        }

        /// <summary>Move to the manually-entered search/observation pose (joint move, base frame).</summary>
        [ContextMenu("Box Pick / Go To Search Position")]
        public void GoToSearch()
        {
            if (dobot == null) { Debug.LogError("[BoxPick] dobot reference not set."); return; }
            dobot.EnableRobot();
            dobot.SetSpeedFactor(speedPercent);
            dobot.MoveJointPose(_searchPosMm, _searchRotDeg, speedPercent);
            Debug.Log($"[BoxPick] Go to search  pos(mm)=({_searchPosMm.x:F1},{_searchPosMm.y:F1},{_searchPosMm.z:F1}) " +
                $"rpy(deg)=({_searchRotDeg.x:F1},{_searchRotDeg.y:F1},{_searchRotDeg.z:F1})");
        }

        [ContextMenu("Box Pick / Dry Run")]
        public void DryRun() => RunPick(execute: false);

        [ContextMenu("Box Pick / Execute")]
        public void Execute() => RunPick(execute: true);

        /// <summary>Soft-stop: clear the queued moves and halt. No e-stop reset needed.</summary>
        [ContextMenu("Box Pick / Stop")]
        public void StopRobot() => dobot?.StopMotion();

        private void RunPick(bool execute)
        {
            if (dobot == null)
            {
                Debug.LogError("[BoxPick] dobot reference not set.");
                return;
            }
            if (_busy)
            {
                Debug.LogWarning("[BoxPick] busy — a detection/pick is already running; ignoring this trigger.");
                return;
            }
            if (!EnsureCalibration()) return;

            // Snapshot the live flange pose on the calling (main) thread — arm must be stationary.
            // DobotDriver exposes it in mm / deg; convert to metres for the chain.
            Vector3 tcpPosMm = dobot.TcpPosition;
            Vector3 tcpRotDeg = dobot.TcpEuler;
            float currentRx = tcpRotDeg.x;
            float currentRy = tcpRotDeg.y;
            float currentRz = tcpRotDeg.z;
            Matrix4x4 tBaseFlange = RobotPose.PoseToMatrix(tcpPosMm * 0.001f, tcpRotDeg);
            Matrix4x4 baseFromCamera = tBaseFlange * _calibration.FlangeFromCamera;

            // Unity-owned camera: grab the cloud HERE, on the main thread, right beside the pose
            // snapshot — so the cloud and the flange pose are from the same instant.
            Vector3[] cloud = null;
            int cloudCount = 0;
            if (_cameraOwner == CameraOwner.Unity)
            {
                if (_camera == null)
                {
                    Debug.LogError("[BoxPick] CameraOwner.Unity but no VzenseNYX650Driver assigned.");
                    return;
                }
                _cloudBuffer ??= new Vector3[MaxCloudPoints];
                cloudCount = _camera.TryGetPointCloudVectors(_cloudBuffer, out _);
                if (cloudCount <= 0)
                {
                    Debug.LogWarning("[BoxPick] No new point-cloud frame from the camera — try again.");
                    return;
                }
                cloud = _cloudBuffer;
            }

            _busy = true;
            // Detection blocks (BoxClient must never run on the main thread), so do the chain on a
            // worker. The move is issued back here too; DobotControl.SendRequest serializes the
            // command socket, so it is safe alongside the driver's own traffic.
            Task.Run(() =>
            {
                try
                {
                    // PythonServer mode: trigger-only, the server grabs its own Vzense frame.
                    // Unity mode: send the cloud we just grabbed (camera frame, metres).
                    BoxDto det = _cameraOwner == CameraOwner.Unity
                        ? GetBoxClient().Detect(cloud, cloudCount)
                        : GetBoxClient().Detect();
                    if (det == null || !det.found || det.box == null)
                    {
                        Debug.LogWarning($"[BoxPick] No box detected (found={det?.found}, conf={det?.confidence:F2}).");
                        return;
                    }

                    // POSITION from the chain: box centre -> base frame (metres). The box basis
                    // orientation is intentionally NOT used (§3 step d).
                    Vector3 boxCenterBase = baseFromCamera.MultiplyPoint3x4(V(det.box.center));
                    boxCenterBase += _positionTrimMm * 0.001f;   // null a consistent base-frame offset (mm -> m)

                    // ORIENTATION: fixed straight-down attitude, optionally spinning ry to the heading (§4.3).
                    // Keep the arm's CURRENT attitude — rx/ry are never touched; only the vertical
                    // spin axis changes below (and only when useBoxHeading is on).
                    Vector3 rotDeg = new Vector3(currentRx, currentRy, currentRz);
                    if (useBoxHeading)
                    {
                        // Follow the box's long side: project it into the flat (horizontal) plane and
                        // spin only the vertical axis to line the tool up with it.
                        Vector3 la = baseFromCamera.MultiplyVector(V(det.box.long_axis));
                        if (_baseUpAxis == BaseUpAxis.Z)   // Dobot standard: Z up -> spin rz, heading in X-Y
                        {
                            float yaw = Mathf.Atan2(la.y, la.x) * Mathf.Rad2Deg;
                            yaw = (invertHeading ? -yaw : yaw) + headingOffsetDeg;
                            rotDeg.z = NearestEquivalent(yaw, currentRz, headingPeriodDeg);
                        }
                        else                                // Y up -> spin ry, heading in X-Z
                        {
                            float yaw = Mathf.Atan2(la.z, la.x) * Mathf.Rad2Deg;
                            yaw = (invertHeading ? -yaw : yaw) + headingOffsetDeg;
                            rotDeg.y = NearestEquivalent(yaw, currentRy, headingPeriodDeg);
                        }
                    }

                    // Tool-length offset (§7): back the flange off along the tool axis so the TOOL
                    // CENTRE, not the flange, lands on the box centre.
                    Matrix4x4 toolCentreTarget = RobotPose.PoseToMatrix(boxCenterBase, rotDeg);
                    Matrix4x4 invToolOffset = RobotPose.PoseToMatrix(flangeToToolMeters, Vector3.zero).inverse;
                    RobotPose.MatrixToPose(toolCentreTarget * invToolOffset, out Vector3 flangeM, out _);
                    flangeM.z -= plungeDepthMm * 0.001f;                            // go deeper into the box (approach = base -Z)

                    Vector3 graspMm = flangeM * 1000f;                              // flange target, mm
                    Vector3 preGraspMm = graspMm + new Vector3(0f, 0f, standoffMm); // standoff along base +Z

                    _boxCenterBase = boxCenterBase;
                    _graspBase = flangeM;
                    _preGraspBase = flangeM + new Vector3(0f, 0f, standoffMm * 0.001f);
                    _hasTarget = true;

                    Debug.Log($"[BoxPick] conf={det.confidence:F2} calib band={_calibration.QualityBand} " +
                        $"posRMS={_calibration.PosRmsMm:F1}mm heading={(useBoxHeading ? "on" : "fixed")}\n" +
                        $"  pre-grasp pos(mm)=({preGraspMm.x:F1},{preGraspMm.y:F1},{preGraspMm.z:F1})\n" +
                        $"  grasp     pos(mm)=({graspMm.x:F1},{graspMm.y:F1},{graspMm.z:F1}) " +
                        $"rpy(deg)=({rotDeg.x:F1},{rotDeg.y:F1},{rotDeg.z:F1})");

                    if (!execute || dryRun)
                    {
                        Debug.Log("[BoxPick] Dry-run only — no motion. Verify position first (§6), then clear 'dryRun'.");
                        return;
                    }

                    ExecuteMoves(preGraspMm, graspMm, rotDeg);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[BoxPick] {ex.Message}");
                    // A socket error (e.g. desync) leaves the client unusable — drop it so the
                    // next trigger reconnects fresh instead of reading garbage forever.
                    _boxClient?.Dispose();
                    _boxClient = null;
                }
                finally { _busy = false; }
            });
        }

        // Runs on the worker thread. Fixed tool — no actuation, just touch the box centre and retreat.
        private void ExecuteMoves(Vector3 preGraspMm, Vector3 graspMm, Vector3 rotDeg)
        {
            _lastPreGraspMm = preGraspMm; _lastRotDeg = rotDeg; _hasRetreatTarget = true;   // for the Retreat button

            dobot.EnableRobot();
            dobot.SetSpeedFactor(speedPercent);
            dobot.MoveLinear(preGraspMm, rotDeg, speedPercent);   // standoff above the box
            dobot.MoveLinear(graspMm, rotDeg, speedPercent);      // down into the box, then HOLD there
            // No auto-retreat: the arm stays at the grasp until you press Retreat.
            // No Sync() here: it would hold the command-socket lock and freeze the Stop/Retreat buttons.
        }

        private bool EnsureCalibration()
        {
            if (_calibration != null) return true;
            if (string.IsNullOrEmpty(calibrationPath))
            {
                Debug.LogError("[BoxPick] calibrationPath is empty.");
                return false;
            }
            try
            {
                _calibration = BoxHandEyeCalibration.Load(calibrationPath);
                Debug.Log($"[BoxPick] Loaded calibration '{calibrationPath}' " +
                    $"(band={_calibration.QualityBand}, samples={_calibration.SampleCount}).");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[BoxPick] Failed to load calibration: {ex.Message}");
                return false;
            }
        }

        private BoxClient GetBoxClient()
        {
            _boxClient ??= new BoxClient(boxServerHost, boxServerPort);
            return _boxClient;
        }

        private void OnDestroy()
        {
            if (_dryRunButton) _dryRunButton.onClick.RemoveListener(DryRun);
            if (_executeButton) _executeButton.onClick.RemoveListener(Execute);
            if (_stopButton) _stopButton.onClick.RemoveListener(StopRobot);
            if (_searchButton) _searchButton.onClick.RemoveListener(GoToSearch);
            if (_retreatButton) _retreatButton.onClick.RemoveListener(Retreat);
            _boxClient?.Dispose();
        }

        private static Vector3 V(float[] a) => new Vector3(a[0], a[1], a[2]);

        // Reduce valueDeg into the tool's symmetry period, choosing the equivalent nearest to
        // referenceDeg so the tool never spins a full turn to reach the same tooth pattern.
        private static float NearestEquivalent(float valueDeg, float referenceDeg, float periodDeg)
        {
            float half = periodDeg * 0.5f;
            float diff = Mathf.Repeat(valueDeg - referenceDeg + half, periodDeg) - half;
            return referenceDeg + diff;
        }

        // Approximate visualisation: base-frame metres drawn in this object's local space.
        // For eyeballing only — the logged posMM is the source of truth (§6).
        private void OnDrawGizmosSelected()
        {
            if (!_hasTarget) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.TransformPoint(_boxCenterBase), 0.02f);
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.TransformPoint(_preGraspBase), transform.TransformPoint(_graspBase));
            Gizmos.DrawWireSphere(transform.TransformPoint(_graspBase), 0.015f);
        }
    }
}
