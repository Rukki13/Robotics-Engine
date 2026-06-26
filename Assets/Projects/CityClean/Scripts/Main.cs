using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using UnityEngine;
using UnityEngine.Rendering;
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
        [Header("Constant Poses")]
        [SerializeField] private FairinoFR20Driver.Pose _sideScanPose;
        [SerializeField] private FairinoFR20Driver.Pose _midAirPose;
        // [SerializeField] private FairinoFR20Driver.Pose _hoverPlacePose;
        [SerializeField] private FairinoFR20Driver.Pose _placePose;
        [SerializeField] private FairinoFR20Driver.Pose _exitPlacePose;
        [SerializeField] private FairinoFR20Driver.Pose _exitGrab;

        [Header("Scan")]
        [SerializeField] private Button _scanSideButton;
        [SerializeField] private Button _scanTopButton;
        [SerializeField] private CarpetPerceptionService _perception;
        [SerializeField] private VzenseNYX650Driver _camera;
        [SerializeField] private FairinoFR20Driver _fairino;
        [SerializeField] private ArmDevice _armDevice;

        [Header("Move")]
        [Tooltip("Press to drive the arm to the pose(s) saved by the last scan (side: approach then " +
                 "target; top: the crease target).")]
        [SerializeField] private Button _moveButton;
        [Tooltip("Move speed as a Fairino percentage (0-100).")]
        [SerializeField, Range(1f, 100f)] private float _moveSpeedPercent = 100f;

        [Header("Test")]
        [Tooltip("Drives the arm to the MidAir pose and then to the side scan/search pose, to test those " +
                 "two poses in isolation.")]
        [SerializeField] private Button _testMidairToSideButton;

        [Header("Auto sequence")]
        [Tooltip("Runs the whole pick in one click: top-view scan -> move to crease -> wait -> " +
                 "side-view scan -> move (approach/target/retreat).")]
        [SerializeField] private Button _runSequenceButton;
        [Tooltip("Seconds to settle after reaching the top-view target before the side-view scan.")]
        [SerializeField] private float _autoSettleSec = 1f;
        [Tooltip("Max seconds to wait for a detection after arming a scan before aborting the sequence.")]
        [SerializeField] private float _scanTimeoutSec = 10f;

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

        [Tooltip("Retreat (mm) along the robot BASE −Y axis after the target, as a final side-view " +
                 "waypoint (e.g. pull the grabbed carpet back). Same orientation as the target. " +
                 "0 -> no retreat point.")]
        [SerializeField] private float _sideYRetreatMm = 100f;

        [Header("Crease (top-view)")]
        [Tooltip("Look-axis depth (mm): moves the target off the detected crease ALONG THE GRIPPER'S " +
                 "LOOK AXIS (applied after orientation/tilt, so it follows the gripper, not the raw " +
                 "detection vector). Positive backs the gripper off the crease along −look; negative " +
                 "drives it in. 0 -> land on the midpoint.")]
        [SerializeField] private float _lookOffsetMm = 100f;

        [Tooltip("Distance (mm) to offset the gripper point along its own VERTICAL/UP axis — " +
                 "perpendicular to the gripper's right+forward plane. Needs both gripper axes taught. " +
                 "0 -> no shift.")]
        [SerializeField] private float _upOffsetMm;

        [Tooltip("Angle (deg) to rotate the gripper about its own RIGHT axis (tips the look/forward " +
                 "axis up or down while the right axis stays on the crease line). Needs both gripper " +
                 "axes taught. 0 -> no tilt.")]
        [SerializeField] private float _rightTiltDeg;

        [Header("Overlay")]
        [Tooltip("Draw the detected line (furrow / crease) + approach (look) direction over the live " +
                 "point cloud, in the camera's own frame so it lines up with the rendered cloud.")]
        [SerializeField] private bool _showOverlay = true;
        [Tooltip("Renderer the camera draws its cloud into. Auto-resolved from the camera when empty.")]
        [SerializeField] private PointCloudRenderer _pointCloudRenderer;
        [Tooltip("Length (m) of the drawn approach/look arrow from the detected midpoint.")]
        [SerializeField] private float _lookArrowLengthMeters = 0.08f;
        [Tooltip("Overlay line width in metres — auto-scaled by the cloud's render scale.")]
        [SerializeField] private float _overlayLineWidthMeters = 0.004f;
        [SerializeField] private Color _lineColor = new(0.1f, 1f, 0.2f);
        [SerializeField] private Color _lookColor = new(0.1f, 0.8f, 1f);
        [Tooltip("DIAGNOSTIC: third axis = direction × look, drawn so jaw/approach/third chirality is visible over the cloud.")]
        [SerializeField] private Color _crossColor = new(1f, 0.5f, 0.1f);

        private const int MaxPoints = 500_000;
        private readonly Vector3[] _cloudBuffer = new Vector3[MaxPoints];

        private Matrix4x4 _scanPose;     // base<-flange at the instant the scanned cloud was grabbed
        private bool _awaitingSide;      // side-view (furrow) scan armed
        private bool _awaitingTop;       // top-view (crease) scan armed

        // TCP waypoints saved by the last scan (position mm + Fairino RPY deg, base frame), executed in
        // order by the Move button. Side view fills approach→target; top view fills the crease target.
        private readonly List<(Vector3 posMm, Vector3 rpy, string label, bool moveL)> _pendingMoves = new();
        private volatile bool _moving;
        private Coroutine _sequence;
        private Coroutine _testMove;

        // Latest detected geometry in the CAMERA frame (metres) — re-projected through the renderer's
        // cloud->world matrix every frame so the overlay stays locked to the cloud as it moves.
        private bool _hasOverlay;
        private Vector3 _lineA, _lineB;   // detected line endpoints (furrow or crease)
        private Vector3 _lookA, _lookB;   // approach/look arrow (midpoint -> into carpet)
        private Vector3 _lookCrossA, _lookCrossB;   // DIAGNOSTIC: direction×look (third axis), camera frame
        private LineRenderer _detLine, _lookLine, _crossLine;
        private Material _overlayMaterial;

        private void Awake()
        {
            if (_scanSideButton) _scanSideButton.onClick.AddListener(OnScanSideClicked);
            if (_scanTopButton) _scanTopButton.onClick.AddListener(OnScanTopClicked);
            if (_moveButton) _moveButton.onClick.AddListener(OnMoveClicked);
            if (_runSequenceButton) _runSequenceButton.onClick.AddListener(OnRunSequenceClicked);
            if (_testMidairToSideButton) _testMidairToSideButton.onClick.AddListener(OnTestMidairToSideClicked);
        }

        private void OnEnable()
        {
            ResolveRefs();
            if (_perception != null)
            {
                _perception.CarpetPointCloudProvider = ProvideSideCloud;
                _perception.TopViewPointCloudProvider = ProvideTopCloud;
                _perception.FurrowDetected += OnFurrow;
                _perception.CreaseDetected += OnCrease;
                _perception.DetectionFailed += OnFailed;
            }
        }

        private void OnDisable()
        {
            if (_perception != null)
            {
                _perception.FurrowDetected -= OnFurrow;
                _perception.CreaseDetected -= OnCrease;
                _perception.DetectionFailed -= OnFailed;
                if (_perception.CarpetPointCloudProvider == ProvideSideCloud)
                    _perception.CarpetPointCloudProvider = null;
                if (_perception.TopViewPointCloudProvider == ProvideTopCloud)
                    _perception.TopViewPointCloudProvider = null;
            }

            SetOverlayActive(false);

            // Coroutines are auto-stopped on disable; drop the handles and disarm so a re-enable starts clean.
            _sequence = null;
            _testMove = null;
            _awaitingSide = _awaitingTop = false;
        }

        private void OnScanTopClicked()
        {
            if (_camera == null || !_camera.IsBridgeConnected)
            {
                Debug.LogWarning("[Main] Camera not streaming — can't scan.");
                return;
            }
            _awaitingTop = true;
            _pendingMoves.Clear();   // invalidate any previously saved target
            Debug.Log("[Main] Top-view scan armed — waiting for the next crease detection…");
        }

        private void OnScanSideClicked()
        {
            if (_camera == null || !_camera.IsBridgeConnected)
            {
                Debug.LogWarning("[Main] Camera not streaming — can't scan.");
                return;
            }
            _awaitingSide = true;
            _pendingMoves.Clear();   // invalidate any previously saved target
            Debug.Log("[Main] Side-view scan armed — waiting for the next furrow detection…");
        }

        /// <summary>
        /// Drive the arm through the pose(s) saved by the last scan. Runs on a background thread so the
        /// blocking Fairino move doesn't freeze Unity; a single sequence runs at a time.
        /// </summary>
        private void OnMoveClicked()
        {
            if (_armDevice == null || _armDevice.ArmDriver == null)
            {
                Debug.LogWarning("[Main] No arm driver — can't move.");
                return;
            }
            if (_pendingMoves.Count == 0) { Debug.LogWarning("[Main] No saved target — scan first."); return; }
            if (_moving) { Debug.LogWarning("[Main] Already moving — ignoring."); return; }

            // Snapshot so a scan mid-move can't mutate the list under the worker.
            (Vector3 posMm, Vector3 rpy, string label, bool moveL)[] moves = _pendingMoves.ToArray();
            ArmDevice armDevice = _armDevice;
            float speed = _moveSpeedPercent;

            // Run off the main thread: GetInverseKinematics is a blocking RPC, so doing it on the main
            // thread would stall Unity if the controller/network is slow.
            _moving = true;
            var thread = new Thread(() =>
            {
                try
                {

                    foreach ((Vector3 posMm, Vector3 rpy, string label, bool moveL) in moves)
                    {
                        armDevice.MoveToPose(posMm, rpy, speed, label, moveL);
                    }
                    Debug.Log("[Main] Move sequence complete.");
                }
                catch (Exception e) { Debug.LogError($"[Main] Move failed: {e.Message}"); }
                finally { _moving = false; }
            })
            { IsBackground = true, Name = "CityCleanMove" };
            thread.Start();
        }

        // ── auto sequence ───────────────────────────────────────────────────

        private void OnRunSequenceClicked()
        {
            if (_sequence != null) { Debug.LogWarning("[Main] Sequence already running."); return; }
            if (_camera == null || !_camera.IsBridgeConnected)
            {
                Debug.LogWarning("[Main] Camera not streaming — can't run the sequence.");
                return;
            }
            if (_moving) { Debug.LogWarning("[Main] Arm is moving — wait before starting the sequence."); return; }
            _sequence = StartCoroutine(RunFullSequence());
        }

        // ── test: midair -> side scan/search pose ───────────────────────────

        /// <summary>
        /// Test button: drive to the MidAir pose, then to the side scan/search pose. Lets those two poses
        /// be exercised on their own without running a scan or the full pick sequence.
        /// </summary>
        private void OnTestMidairToSideClicked()
        {
            if (_armDevice == null || _armDevice.ArmDriver == null)
            {
                Debug.LogWarning("[Main] No arm driver — can't move.");
                return;
            }
            if (_sequence != null) { Debug.LogWarning("[Main] Sequence already running."); return; }
            if (_testMove != null) { Debug.LogWarning("[Main] Test move already running."); return; }
            if (_moving) { Debug.LogWarning("[Main] Arm is moving — wait."); return; }
            _testMove = StartCoroutine(TestMidairToSide());
        }

        private IEnumerator TestMidairToSide()
        {
            Debug.Log("[Main] === Test: MidAir -> side scan pose (MoveJ vs MoveL speed compare) ===");

            // Run the SAME start->side path twice — once as a joint move (MoveJ), once as a linear move
            // (MoveL) — and profile each leg. The joint move is fast; this shows where the linear move
            // loses speed (peak commanded/actual TCP speed + which joint spins fastest).

            // Leg 1: drive to the start pose (MoveJ), then profile start -> side as a JOINT move.
            yield return MoveToPoseAsync(_exitGrab.Position, _midAirPose.Rotation, "Start Pose", false);
            yield return MoveAndProfile(_sideScanPose.Position, _sideScanPose.Rotation, "start->side MoveJ", moveL: false);

            // Leg 2: back to the same start pose (MoveJ), then profile the SAME path as a LINEAR move.
            yield return MoveToPoseAsync(_exitGrab.Position, _midAirPose.Rotation, "Start Pose", false);
            yield return MoveAndProfile(_sideScanPose.Position, _sideScanPose.Rotation, "start->side MoveL", moveL: true);

            Debug.Log("[Main] === Test complete — compare the two [Profile] lines above ===");
            _testMove = null;
        }

        /// <summary>
        /// Drive a single move and, while it runs, sample the driver's TCP speed and joint velocities every
        /// frame, then log a one-line summary: peak/avg actual vs peak commanded TCP speed, and the peak
        /// per-joint velocity. Running this for a MoveJ and a MoveL over the identical path shows why the
        /// linear move is slower — typically the commanded TCP speed is capped lower and one joint
        /// saturates, because MoveL must hold a straight Cartesian line while MoveJ is free to interpolate
        /// joints directly.
        /// </summary>
        private IEnumerator MoveAndProfile(Vector3 position, Vector3 rotation, string label, bool moveL)
        {
            _pendingMoves.Clear();
            _pendingMoves.Add((position, rotation, label, moveL));

            float peakActual = 0f, peakCmd = 0f, sumActual = 0f;
            int samples = 0;
            var peakJointVel = new double[6];

            OnMoveClicked();
            while (_moving)
            {
                if (_fairino != null)
                {
                    peakActual = Mathf.Max(peakActual, _fairino.TcpSpeed);
                    peakCmd = Mathf.Max(peakCmd, _fairino.TcpSpeedCommanded);
                    sumActual += _fairino.TcpSpeed;
                    samples++;
                    for (int i = 0; i < 6 && i < _fairino.JointVelocities.Length; i++)
                        peakJointVel[i] = Math.Max(peakJointVel[i], Math.Abs(_fairino.JointVelocities[i]));
                }
                yield return null;
            }

            float avgActual = samples > 0 ? sumActual / samples : 0f;
            Debug.Log(
                $"[Main][Profile] {label}: peak commanded {peakCmd:0} mm/s | peak actual {peakActual:0} mm/s | " +
                $"avg actual {avgActual:0} mm/s ({samples} samples) | peak joint vel deg/s " +
                $"[{peakJointVel[0]:0.0}, {peakJointVel[1]:0.0}, {peakJointVel[2]:0.0}, " +
                $"{peakJointVel[3]:0.0}, {peakJointVel[4]:0.0}, {peakJointVel[5]:0.0}]");
        }

        [SerializeField] private GameObject _topCam, _sideCam;

        /// <summary>
        /// Full pick in one click: drive to the start/scan pose, arm a SIDE-view scan from there and move
        /// (approach → target → retreat), then grab and place. The scan waits for its detection (up to
        /// <see cref="_scanTimeoutSec"/>) and each move waits for the blocking arm motion to finish.
        /// </summary>
        private IEnumerator RunFullSequence()
        {
            Debug.Log("[Main] === Auto sequence: SIDE-view scan ===");
            _sideCam.SetActive(true);
            _topCam.SetActive(false);

            // Drive to the start pose and side-scan from there (no top-view crease step).
            yield return MoveToPoseAsync(_sideScanPose.Position, _sideScanPose.Rotation, "Go to scan Pose", true);

            yield return ScanThenMove(top: false, "no furrow detected");
            if (_sequence == null) yield break;   // aborted inside ScanThenMove

            _fairino.SetControlBoxDigitalOutput(1, true);
            yield return MoveToPoseAsync(_exitGrab.Position, _exitGrab.Rotation, "Exit from grab", true);
            yield return MoveToPoseAsync(_midAirPose.Position, _midAirPose.Rotation, "Midair Pose", false);
            yield return MoveToPoseAsync(_exitPlacePose.Position, _exitPlacePose.Rotation, "Exit Place Pose", false);
            yield return MoveToPoseAsync(_placePose.Position, _placePose.Rotation, "Place Carpet", false);
            _fairino.SetControlBoxDigitalOutput(1, false);
            yield return MoveToPoseAsync(_exitPlacePose.Position, _exitPlacePose.Rotation, "Exit Place Pose", false);
            yield return MoveToPoseAsync(_midAirPose.Position, _midAirPose.Rotation, "MidAir Pose", false);
            yield return MoveToPoseAsync(_sideScanPose.Position, _sideScanPose.Rotation, "Go to scan Pose", false);

            Debug.Log("[Main] === Auto sequence complete ===");
            _sequence = null;
        }

        private IEnumerator MoveToPoseAsync(Vector3 position, Vector3 rotation, string posemain, bool moveL)
        {
            _pendingMoves.Clear();
            _pendingMoves.Add((position, rotation, posemain, moveL));
            OnMoveClicked();
            while (_moving)
                yield return null;
        }

        /// <summary>
        /// Arm one scan, wait for its detection (or time out), then drive to the saved pose(s) and wait
        /// for the move to finish. On any failure it logs, clears <see cref="_sequence"/> (signalling
        /// abort) and returns.
        /// </summary>
        private IEnumerator ScanThenMove(bool top, string noDetectMsg)
        {
            _pendingMoves.Clear();
            if (top) _awaitingTop = true; else _awaitingSide = true;

            float t = 0f;
            while ((top ? _awaitingTop : _awaitingSide) && t < _scanTimeoutSec)
            {
                t += Time.deltaTime;
                yield return null;
            }

            if (top ? _awaitingTop : _awaitingSide)
            {
                _awaitingTop = _awaitingSide = false;
                Debug.LogWarning("[Main] Auto: scan timed out — aborting sequence.");
                _sequence = null;
                yield break;
            }
            if (_pendingMoves.Count == 0)
            {
                Debug.LogWarning($"[Main] Auto: {noDetectMsg} — aborting sequence.");
                _sequence = null;
                yield break;
            }

            OnMoveClicked();
            while (_moving) yield return null;
        }

        /// <summary>Side-view cloud provider — yields a cloud only while a side scan is armed.</summary>
        private Vector3[] ProvideSideCloud() => _awaitingSide ? GrabCloud() : null;

        /// <summary>Top-view cloud provider — yields a cloud only while a top scan is armed.</summary>
        private Vector3[] ProvideTopCloud() => _awaitingTop ? GrabCloud() : null;

        /// <summary>
        /// Invoked on the MAIN thread by the perception service. Grabs the latest cloud and stamps the
        /// flange pose at the grab instant (the arm is parked during detection).
        /// </summary>
        private Vector3[] GrabCloud()
        {
            if (_camera == null) return null;

            int count = _camera.TryGetPointCloudVectors(_cloudBuffer, out _);
            if (count <= 0) return null;

            _scanPose = ReadBaseFromFlange();
            var cloud = new Vector3[count];
            Array.Copy(_cloudBuffer, cloud, count);
            return cloud;
        }

        private void OnCrease(TopViewDto dto)
        {
            if (!_awaitingTop) return;
            _awaitingTop = false;

            if (dto?.crease?.midpoint == null || dto.crease.midpoint.Length < 3)
            {
                _hasOverlay = false;
                Debug.Log($"[Main] No crease line detected (reason={dto?.reason}).");
                return;
            }

            CaptureOverlay(dto.crease.midpoint, dto.crease.direction, dto.crease.look, dto.crease.length);

            HandEyeCalibration calib = LoadCalibration();
            if (calib == null) return;

            // Where the GRIPPER point must go (Phase A: camera -> base).
            Vector3 pointCam = new(dto.crease.midpoint[0], dto.crease.midpoint[1], dto.crease.midpoint[2]);
            Vector3 targetBase = calib.CameraPointToBase(pointCam, _scanPose);

            // Crease look/approach direction in the base frame (into the carpet). Used both to back
            // the target off the crease (look offset) and to aim the gripper's look axis below.
            Vector3 lookBase = dto.crease.look is { Length: >= 3 }
                ? calib.CameraDirToBase(new(dto.crease.look[0], dto.crease.look[1], dto.crease.look[2]), _scanPose).normalized
                : Vector3.zero;

            // Look depth is applied AFTER the orientation is solved (below), so it rides the gripper's
            // own look axis rather than the raw detection vector.
            string offsetNote = "";

            GripperOffsetResult grip = LoadGripperOffset();
            if (grip == null)
            {
                // No gripper frame to orient — fall back to the detection look axis for the depth.
                if (lookBase != Vector3.zero && _lookOffsetMm != 0f)
                {
                    targetBase -= lookBase * (_lookOffsetMm * 0.001f);
                    offsetNote = $" (−{_lookOffsetMm:0} mm along look)";
                }
                Vector3 mm = targetBase * 1000f;
                Debug.Log($"[Main] (no gripper offset) TCP target ({mm.x:0.0}, {mm.y:0.0}, {mm.z:0.0}) mm{offsetNote}");
                return;
            }

            // Orientation: aim the gripper so its LOOK axis points along the crease look vector and
            // its RIGHT axis runs along the crease line (needs both gripper axes taught + the crease
            // look & direction). That full lock is what makes the gripper's right/up axes well-defined,
            // so the right-axis tilt and the gripper-up offset below only apply when it succeeds.
            Matrix4x4 rTcp = _scanPose;                  // default: keep current orientation
            string dirNote = " (no look/right axis — kept current orientation)";
            bool locked = false;

            bool haveLook = grip.HasLookAxis && lookBase != Vector3.zero;
            bool haveRight = grip.HasRightAxis && dto.crease.direction is { Length: >= 3 };

            if (haveLook && haveRight)
            {
                Vector3 dirBase = calib.CameraDirToBase(
                    new(dto.crease.direction[0], dto.crease.direction[1], dto.crease.direction[2]), _scanPose);
                if (SolveFullOrientation(grip.LookAxisFlange, grip.RightAxisFlange, lookBase, dirBase,
                                         _flipFoldDirection, out rTcp))
                {
                    locked = true;
                    dirNote = _flipFoldDirection ? " (look→look, right→crease, flipped)"
                                                 : " (look→look, right→crease)";
                }
                else
                {
                    rTcp = _scanPose;
                    dirNote = " (look ∥ crease line — can't lock orientation, kept current)";
                }
            }
            else if (haveLook)
                dirNote = " (no right axis taught — kept current orientation)";

            // Right-axis tilt: rotate the gripper about its own RIGHT axis (tips the look/forward axis
            // up or down; the right axis stays on the crease line, so the jaws keep their alignment).
            string tiltNote = "";
            if (locked && _rightTiltDeg != 0f)
            {
                Vector3 rightBase = rTcp.MultiplyVector(grip.RightAxisFlange).normalized;
                rTcp = Rodrigues(rightBase, _rightTiltDeg * Mathf.Deg2Rad) * rTcp;
                tiltNote = $" (tilt {_rightTiltDeg:0}° about right)";
            }

            // Look depth: shift the target along the gripper's own LOOK axis (after the tilt, so it rides
            // the gripper), i.e. the crease point pushed along the look axis by _lookOffsetMm. Positive
            // backs the gripper off the crease along −look. Falls back to the detection look axis if the
            // orientation didn't lock.
            if (_lookOffsetMm != 0f)
            {
                Vector3 lookAxis = locked ? rTcp.MultiplyVector(grip.LookAxisFlange).normalized : lookBase;
                if (lookAxis != Vector3.zero)
                {
                    targetBase -= lookAxis * (_lookOffsetMm * 0.001f);
                    offsetNote = $" (−{_lookOffsetMm:0} mm along look)";
                }
            }

            // Vertical offset: shift the target along the gripper's own UP axis (⟂ to its right+forward
            // plane = look × right), after the tilt so it follows the gripper.
            string upNote = "";
            if (locked && _upOffsetMm != 0f)
            {
                Vector3 rLook = rTcp.MultiplyVector(grip.LookAxisFlange).normalized;
                Vector3 rRight = rTcp.MultiplyVector(grip.RightAxisFlange).normalized;
                Vector3 rUp = Vector3.Cross(rLook, rRight).normalized;
                targetBase += rUp * (_upOffsetMm * 0.001f);
                upNote = $" (+{_upOffsetMm:0} mm along gripper up)";
            }

            // Command the TCP so the gripper POINT (not the TCP) lands on the offset target — the
            // gripper mounting offset is taken out via grip.OffsetM. Save it for the Move button.
            _latestCreasePos = (targetBase - rTcp.MultiplyVector(grip.OffsetM)) * 1000f;
            _latestCreaseRot = HandEyeMath.MatrixToFairinoRpy(rTcp);
            _pendingMoves.Clear();
            _pendingMoves.Add((_latestCreasePos, _latestCreaseRot, "crease", true));
            Debug.Log(
                $"[Main] Saved CREASE target ({_latestCreasePos.x:0.0}, {_latestCreasePos.y:0.0}, {_latestCreasePos.z:0.0}) mm, " +
                $"RPY ({_latestCreaseRot.x:0.0}, {_latestCreaseRot.y:0.0}, {_latestCreaseRot.z:0.0})°{dirNote}{offsetNote}{upNote}{tiltNote} — press Move."
            );
        }

        public void EnableGripper()
        {
            _fairino.SetControlBoxDigitalOutput(0, true);
        }

        public void DisableGripper()
        {
            _fairino.SetControlBoxDigitalOutput(0, false);
        }

        private Vector3 _latestCreasePos, _latestCreaseRot;

        private void OnFurrow(CarpetFurrowDto dto)
        {
            if (!_awaitingSide) return;
            _awaitingSide = false;

            if (dto?.grab?.midpoint == null || dto.grab.midpoint.Length < 3)
            {
                _hasOverlay = false;
                Debug.Log($"[Main] No grab line detected (mode={dto?.mode}, conf={dto?.confidence:0.00}).");
                return;
            }

            CaptureOverlay(dto.grab.midpoint, dto.grab.direction, dto.grab.look, dto.grab.length);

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

            // Fresh scan — drop the previously saved move(s); this furrow's waypoints replace them.
            _pendingMoves.Clear();

            // Orientation. With BOTH gripper axes taught (Phase B), fully lock the gripper: its look
            // axis along the LOOK direction (⟂ the fold, into the carpet) and its right axis along the
            // fold DIRECTION line — so the jaws align flat to slide under the top carpet. With only the
            // look axis taught, fall back to levelling that axis parallel to the floor. With neither,
            // keep the current orientation. Either way the gripper POINT lands on the furrow target;
            // the gripper mounting offset is taken out via grip.OffsetM below.
            Matrix4x4 rTcp = _scanPose;                  // default: keep current orientation
            string dirNote = " (no look dir — kept current orientation)";
            Vector3 insertDir = Vector3.zero;            // approach dir (into carpet); zero if none

            bool haveLook = grip.HasLookAxis && dto.grab.look is { Length: >= 3 };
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
                    LogOrientationDiagnostics("FURROW",
                        new(dto.grab.look[0], dto.grab.look[1], dto.grab.look[2]),
                        new(dto.grab.direction[0], dto.grab.direction[1], dto.grab.direction[2]),
                        lookBase, dirBase,
                        grip.LookAxisFlange, grip.RightAxisFlange, _flipFoldDirection, rTcp);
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
                    _pendingMoves.Add((appMm, appRpy, "approach", true));
                    Debug.Log($"[Main] Saved APPROACH ({appMm.x:0.0}, {appMm.y:0.0}, {appMm.z:0.0}) mm, " +
                              $"RPY ({appRpy.x:0.0}, {appRpy.y:0.0}, {appRpy.z:0.0})° (−{_approachBackoffMm:0} mm ∥ floor)");
                }
            }

            // Position: command the TCP so the gripper POINT (not the TCP) lands on the target.
            Vector3 tcpMm = (targetBase - rTcp.MultiplyVector(grip.OffsetM)) * 1000f;
            _latestFurrowRot = HandEyeMath.MatrixToFairinoRpy(rTcp);

            string depthNote = (insertDir != Vector3.zero && _depthMm != 0f)
                ? $" (+{_depthMm:0} mm depth along look)" : "";
            _pendingMoves.Add((tcpMm, _latestFurrowRot, "target", true));
            Debug.Log($"[Main] Saved TARGET ({tcpMm.x:0.0}, {tcpMm.y:0.0}, {tcpMm.z:0.0}) mm, " +
                      $"RPY ({_latestFurrowRot.x:0.0}, {_latestFurrowRot.y:0.0}, {_latestFurrowRot})°{dirNote}{depthNote} — press Move.");

            // Retreat waypoint: after the target, pull back along the robot BASE −Y axis (same
            // orientation), e.g. to draw the grabbed carpet out.
            if (_sideYRetreatMm != 0f)
            {
                _latestFurrowRetreatPos = new(tcpMm.x, tcpMm.y - _sideYRetreatMm, tcpMm.z);
                _pendingMoves.Add((_latestFurrowRetreatPos, _latestFurrowRot, "retreat", true));
                Debug.Log(
                    $"[Main] Saved RETREAT ({_latestFurrowRetreatPos.x:0.0}, {_latestFurrowRetreatPos.y:0.0}, {_latestFurrowRetreatPos.z:0.0}) mm, " +
                    $"RPY ({_latestFurrowRot.x:0.0}, {_latestFurrowRot.y:0.0}, {_latestFurrowRot.z:0.0})° (−{_sideYRetreatMm:0} mm base Y)."
                );
            }
        }

        private Vector3 _latestFurrowRetreatPos, _latestFurrowRot;

        private void OnFailed(string msg)
        {
            if (!_awaitingSide && !_awaitingTop) return;
            _awaitingSide = _awaitingTop = false;
            _hasOverlay = false;
            Debug.LogWarning($"[Main] Detection failed: {msg}");
        }

        // ── overlay ────────────────────────────────────────────────────────

        /// <summary>
        /// Stash the detected line + approach (look) direction in the CAMERA frame — the same frame
        /// the point cloud is rendered in — so <see cref="DrawOverlay"/> can project them through the
        /// renderer's cloud->world matrix and they land exactly on the cloud. Shared by the side-view
        /// furrow and the top-view crease (both report midpoint / direction / look / length).
        /// </summary>
        private void CaptureOverlay(float[] midpoint, float[] direction, float[] look, float length)
        {
            Vector3 mid = new(midpoint[0], midpoint[1], midpoint[2]);

            Vector3 dir = direction is { Length: >= 3 }
                ? new Vector3(direction[0], direction[1], direction[2]).normalized
                : Vector3.zero;
            float half = Mathf.Max(length, 0.02f) * 0.5f;   // give a near-zero span a visible stub
            _lineA = mid - dir * half;
            _lineB = mid + dir * half;

            Vector3 lookV = look is { Length: >= 3 }
                ? new Vector3(look[0], look[1], look[2]).normalized
                : Vector3.zero;
            _lookA = mid;
            _lookB = mid + lookV * _lookArrowLengthMeters;

            // DIAGNOSTIC third axis: direction × look in the camera/detection frame. With direction along
            // the jaw line and look into the carpet, this should point roughly ALONG the carpet surface,
            // ⟂ to both. Eyeballing it over the cloud reveals any chirality/perpendicularity problem.
            Vector3 crossV = Vector3.Cross(dir, lookV);
            _lookCrossA = mid;
            _lookCrossB = mid + (crossV.sqrMagnitude > 1e-8f ? crossV.normalized : Vector3.zero) * _lookArrowLengthMeters;

            _hasOverlay = true;
        }

        /// <summary>
        /// Project the stashed camera-frame geometry into world space through the cloud renderer's own
        /// mapping and push it into the line renderers, so the overlay tracks the cloud frame by frame
        /// (including any camera-mount movement and the renderer's cloud scale).
        /// </summary>
        private void DrawOverlay()
        {
            PointCloudRenderer renderer = ResolveRenderer();
            if (!_showOverlay || !_hasOverlay || renderer == null)
            {
                SetOverlayActive(false);
                return;
            }

            Matrix4x4 m = renderer.CloudToWorldMatrix;
            float width = _overlayLineWidthMeters * m.GetColumn(0).magnitude;   // cloud render scale

            EnsureLines();
            _detLine.widthMultiplier = width;
            _detLine.SetPosition(0, m.MultiplyPoint3x4(_lineA));
            _detLine.SetPosition(1, m.MultiplyPoint3x4(_lineB));
            _lookLine.widthMultiplier = width;
            _lookLine.SetPosition(0, m.MultiplyPoint3x4(_lookA));
            _lookLine.SetPosition(1, m.MultiplyPoint3x4(_lookB));
            _crossLine.widthMultiplier = width;
            _crossLine.SetPosition(0, m.MultiplyPoint3x4(_lookCrossA));
            _crossLine.SetPosition(1, m.MultiplyPoint3x4(_lookCrossB));
            SetOverlayActive(true);
        }

        private void Update() => DrawOverlay();

        private void EnsureLines()
        {
            if (_detLine == null) _detLine = MakeLine("CarpetDetectionLine", _lineColor);
            if (_lookLine == null) _lookLine = MakeLine("CarpetLookDir", _lookColor);
            if (_crossLine == null) _crossLine = MakeLine("CarpetCrossAxis", _crossColor);
        }

        private LineRenderer MakeLine(string lineName, Color color)
        {
            var go = new GameObject(lineName);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;            // we feed it world points from CloudToWorldMatrix
            lr.positionCount = 2;
            lr.numCapVertices = 4;
            lr.alignment = LineAlignment.View;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.material = OverlayMaterial();
            lr.startColor = lr.endColor = color;
            return lr;
        }

        private Material OverlayMaterial()
        {
            if (_overlayMaterial != null) return _overlayMaterial;
            Shader sh = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
            _overlayMaterial = new Material(sh) { name = "CarpetOverlay (runtime)" };
            return _overlayMaterial;
        }

        private void SetOverlayActive(bool on)
        {
            if (_detLine != null) _detLine.enabled = on;
            if (_lookLine != null) _lookLine.enabled = on;
            if (_crossLine != null) _crossLine.enabled = on;
        }

        private PointCloudRenderer ResolveRenderer()
        {
            if (_pointCloudRenderer != null) return _pointCloudRenderer;
            if (_camera != null)
                _pointCloudRenderer = _camera.PointCloudRenderer ?? _camera.GetComponent<PointCloudRenderer>();
            return _pointCloudRenderer;
        }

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
            if (flip) { tr = -tr; tu = -tu; }   // manual override if the jaws come in flipped

            rot = Basis(tl, tr, tu) * Basis(gl, gr, gu).transpose;   // maps gripper triad -> target triad
            return true;
        }

        // ── TEMPORARY orientation diagnostics (read-only; delete once the orientation bug is closed) ──
        // Mirrors SolveFullOrientation's triad construction EXACTLY and logs every intermediate, so we can
        // see WHERE the gripper orientation diverges: raw vs converted vectors, both triads with their
        // orthonormality + handedness (det should be +1, NOT −1), the final rotation as quaternion/columns/
        // det, the Fairino RPY it decomposes to (incl. gimbal-lock proximity), and a Quaternion.LookRotation
        // reference build for chirality cross-check.
        private static void LogOrientationDiagnostics(
            string tag, Vector3 lookCamRaw, Vector3 dirCamRaw, Vector3 lookBase, Vector3 dirBase,
            Vector3 lookFlange, Vector3 rightFlange, bool flip, Matrix4x4 rTcp)
        {
            // Gripper (flange) triad — identical construction to SolveFullOrientation.
            Vector3 gl = lookFlange.normalized;
            Vector3 gr = (rightFlange - Vector3.Dot(rightFlange, gl) * gl).normalized;
            Vector3 gu = Vector3.Cross(gl, gr);

            // Target (base) triad — pre-flip then final, identical construction to SolveFullOrientation.
            Vector3 tl = lookBase.normalized;
            Vector3 tr0 = (dirBase - Vector3.Dot(dirBase, tl) * tl).normalized;
            Vector3 tu0 = Vector3.Cross(tl, tr0);
            Vector3 tr = tr0, tu = tu0;
            bool zFlip = tu.z < 0f;
            if (zFlip) { tr = -tr; tu = -tu; }
            if (flip) { tr = -tr; tu = -tu; }

            Quaternion q = rTcp.rotation;
            Vector3 c0 = rTcp.GetColumn(0), c1 = rTcp.GetColumn(1), c2 = rTcp.GetColumn(2);
            Vector3 rpy = HandEyeMath.MatrixToFairinoRpy(rTcp);
            float sy = Mathf.Clamp(-rTcp.m20, -1f, 1f);
            bool gimbal = Mathf.Abs(sy) >= 0.99999f;

            // Reference: Unity's LEFT-HANDED LookRotation (approach=forward, base +Z=up). A mismatch vs
            // rTcp is EXPECTED — LookRotation imposes Unity's left-handed basis — so use only as a
            // chirality cross-check, never as the intended robot rotation.
            Quaternion qLook = Quaternion.LookRotation(tl, Vector3.forward);

            Debug.Log(
                $"[OrientDiag:{tag}] === orientation trace ===\n" +
                $"raw  look(cam)={F(lookCamRaw)} dir(cam)={F(dirCamRaw)}  look·dir={Vector3.Dot(lookCamRaw.normalized, dirCamRaw.normalized):0.000}\n" +
                $"conv look(base)={F(lookBase)} dir(base)={F(dirBase)}  look·dir={Vector3.Dot(lookBase.normalized, dirBase.normalized):0.000}\n" +
                $"GRIPPER triad  gl={F(gl)} gr={F(gr)} gu={F(gu)}  det={Det(gl, gr, gu):0.000} (expect +1)\n" +
                $"  ortho gl·gr={Vector3.Dot(gl, gr):0.000} gl·gu={Vector3.Dot(gl, gu):0.000} gr·gu={Vector3.Dot(gr, gu):0.000}  |gl|={gl.magnitude:0.000} |gr|={gr.magnitude:0.000} |gu|={gu.magnitude:0.000}\n" +
                $"TARGET pre-flip tl={F(tl)} tr={F(tr0)} tu={F(tu0)}  det={Det(tl, tr0, tu0):0.000}   zFlip(tu.z<0)={zFlip} manualFlip={flip}\n" +
                $"TARGET final    tl={F(tl)} tr={F(tr)} tu={F(tu)}  det={Det(tl, tr, tu):0.000} (expect +1)\n" +
                $"  ortho tl·tr={Vector3.Dot(tl, tr):0.000} tl·tu={Vector3.Dot(tl, tu):0.000} tr·tu={Vector3.Dot(tr, tu):0.000}\n" +
                $"rTcp quat=({q.x:0.000},{q.y:0.000},{q.z:0.000},{q.w:0.000})  cols c0={F(c0)} c1={F(c1)} c2={F(c2)}  det={Det(c0, c1, c2):0.000} (expect +1)\n" +
                $"Fairino RPY=({rpy.x:0.0},{rpy.y:0.0},{rpy.z:0.0})°  sy={sy:0.000} gimbalLock={gimbal}\n" +
                $"ref LookRotation(approach,+Z)=({qLook.x:0.000},{qLook.y:0.000},{qLook.z:0.000},{qLook.w:0.000}) [left-handed — chirality cross-check only]");
        }

        private static float Det(Vector3 a, Vector3 b, Vector3 c) => Vector3.Dot(Vector3.Cross(a, b), c);
        private static string F(Vector3 v) => $"({v.x:0.000},{v.y:0.000},{v.z:0.000})";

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
            m.m00 = c + x * x * t; m.m01 = x * y * t - z * s; m.m02 = x * z * t + y * s;
            m.m10 = y * x * t + z * s; m.m11 = c + y * y * t; m.m12 = y * z * t - x * s;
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
