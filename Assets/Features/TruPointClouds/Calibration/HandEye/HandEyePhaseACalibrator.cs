using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using TruOS.Features.Hardware.RoboticArms;
using TruOS.Projects.GY_Tires;
using UnityEngine;

namespace TruOS.Features.TruPointClouds.Calibration.HandEye
{
    /// <summary>
    /// Phase A eye-in-hand calibration: collects captures of one fixed solid-cylinder
    /// marker from several arm poses and solves the constant camera -> flange transform.
    /// Detection & solve run on a worker thread, while every event is raised on the Unity
    /// main thread.
    /// </summary>
    public class HandEyePhaseACalibrator : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Server")]
        [SerializeField] private string _serverHost = "127.0.0.1";
        [SerializeField] private int _serverPort = 9879;

        [Header("Devices (auto-found if empty)")]
        [SerializeField] private ArmDevice _armDevice;
        [SerializeField] private VzenseNYX650Driver _camera;

        [Header("Calibration")]
        [Tooltip("Fairino reports tool position in mm; convert to metres to match the cloud.")]
        [SerializeField] private bool _armPositionInMillimetres = true;
        [Tooltip("Suggested number of well-spread poses to capture.")]
        [SerializeField] private int _recommendedCaptures = 12;
        [Tooltip("Weight (m) that scales the direction residual relative to position.")]
        [SerializeField] private float _directionWeightM = 0.05f;

        [Header("Capture robustness (burst + outlier rejection)")]
        [Tooltip("Mutually-agreeing readings of the stationary pose to commit per capture.")]
        [SerializeField] private int _burstTargetReadings = 3;
        [Tooltip("Minimum agreeing readings to accept a capture (else it's rejected).")]
        [SerializeField] private int _burstMinReadings = 2;
        [Tooltip("Two readings 'agree' if their detected points are within this distance (mm).")]
        [SerializeField] private float _burstToleranceMm = 4f;
        [Tooltip("Max camera frames to try per capture while gathering agreeing readings.")]
        [SerializeField] private int _burstMaxAttempts = 6;

        #endregion

        #region Events

        /// <summary>Calibration lifecycle state changed.</summary>
        public event Action<CalibrationState> StateChanged;
        /// <summary>A capture was triggered and is now in flight.</summary>
        public event Action CaptureStarted;
        /// <summary>A capture succeeded and was added as a sample.</summary>
        public event Action<HandEyeSample> SampleAdded;
        /// <summary>A capture was discarded; arg is the reason.</summary>
        public event Action<string> SampleRejected;
        /// <summary>A sample was removed; arg is its id.</summary>
        public event Action<int> SampleRemoved;
        /// <summary>The solve was re-run; carries the fresh status (score, residuals, samples).</summary>
        public event Action<CalibrationStatus> CalibrationUpdated;
        /// <summary>An operation failed; arg is the message.</summary>
        public event Action<string> ErrorOccurred;
        /// <summary>A verification "locate" finished — where the marker lands in arm coords.</summary>
        public event Action<MarkerLocation> MarkerLocated;

        #endregion

        #region Public Properties

        /// <summary>Current lifecycle state.</summary>
        public CalibrationState State { get; private set; } = CalibrationState.Idle;
        /// <summary>Latest published status (null before the first publish).</summary>
        public CalibrationStatus CurrentStatus { get; private set; }
        /// <summary>The captured samples in the latest status.</summary>
        public IReadOnlyList<HandEyeSample> Samples => CurrentStatus?.Samples ?? Array.Empty<HandEyeSample>();
        /// <summary>True while a capture burst is in flight.</summary>
        public bool IsCapturing => State == CalibrationState.Capturing;

        #endregion

        #region Private Fields

        private BlockingCollection<Command> _commands;
        private readonly ConcurrentQueue<Action> _mainThreadActions = new();
        private Thread _worker;
        private volatile bool _workerRunning;
        private int _nextSampleId = 1;

        #endregion

        #region Unity Lifecycle

        private void Update()
        {
            while (_mainThreadActions.TryDequeue(out Action a))
            {
                try { a(); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }

        private void OnDestroy() => StopSession();

        #endregion

        #region Public API

        /// <summary>Begin a fresh session: clears samples and starts the worker.</summary>
        public void StartSession()
        {
            StopSession();
            EnsureWorkerRunning();
            _nextSampleId = 1;
            SetState(CalibrationState.Collecting);
            PublishStatus(null, Array.Empty<HandEyeSample>());
        }

        /// <summary>End the session and stop the worker.</summary>
        public void StopSession()
        {
            _workerRunning = false;
            try { _commands?.CompleteAdding(); } catch { /* ignore */ }
            _commands = null;
            _worker = null;
            if (State != CalibrationState.Idle) SetState(CalibrationState.Idle);
        }

        /// <summary>
        /// Capture one sample: reads the arm pose now (arm must be parked) and dispatches a
        /// burst that takes several readings and commits the consensus. Ignored while busy.
        /// </summary>
        public void Capture()
        {
            if (_commands == null) { RaiseError("Capture called before StartSession."); return; }
            if (IsCapturing) return;
            if (!ResolveDevices(out string err)) { SampleRejected?.Invoke(err); return; }

            IArmDriver arm = _armDevice.ArmDriver;
            _commands.Add(new BurstCaptureCommand
            {
                Camera = _camera,
                ArmPositionM = ToMetres(arm.TcpPosition),
                ArmEulerDeg = arm.TcpEuler,
                SampleId = _nextSampleId++,
                CaptureTime = Time.time,
                TargetReadings = Mathf.Max(1, _burstTargetReadings),
                MinReadings = Mathf.Clamp(_burstMinReadings, 1, Mathf.Max(1, _burstTargetReadings)),
                ToleranceM = Mathf.Max(0.0001f, _burstToleranceMm * 0.001f),
                MaxAttempts = Mathf.Max(_burstTargetReadings, _burstMaxAttempts),
            });
            SetState(CalibrationState.Capturing);
            CaptureStarted?.Invoke();
        }

        /// <summary>
        /// Verification: detect the marker now and report where it lands in the arm BASE frame,
        /// using the current arm pose and the active calibration. Fires <see cref="MarkerLocated"/>.
        /// </summary>
        public void LocateMarker()
        {
            if (_commands == null) { RaiseError("Start a session and solve a calibration first."); return; }
            HandEyeResult result = CurrentStatus?.Result;
            if (result == null || !result.Ok) { RaiseError("No solved calibration to verify yet."); return; }
            if (!ResolveDevices(out string err)) { RaiseError(err); return; }
            if (!GrabCloud(out byte[] cloud, out int pointCount))
            {
                RaiseError("No fresh point cloud from the camera — try again.");
                return;
            }

            IArmDriver arm = _armDevice.ArmDriver;
            _commands.Add(new LocateCommand
            {
                Cloud = cloud,
                PointCount = pointCount,
                ArmPositionM = ToMetres(arm.TcpPosition),
                ArmEulerDeg = arm.TcpEuler,
                CameraToFlange = result.CameraToFlange,
            });
        }

        /// <summary>Remove a previously captured sample and re-solve.</summary>
        public void RemoveSample(int sampleId) => _commands?.Add(new RemoveCommand { SampleId = sampleId });

        /// <summary>Discard all samples (keeps the session open).</summary>
        public void ClearSamples() => _commands?.Add(new ClearCommand());

        /// <summary>Write the active camera->flange result to a JSON file. False if there is none.</summary>
        public bool SaveResult(string path)
        {
            HandEyeResult r = CurrentStatus?.Result;
            if (r == null || !r.Ok) { RaiseError("No solved calibration to save yet."); return false; }
            try { HandEyeCalibrationIO.Save(r, path); return true; }
            catch (Exception e) { RaiseError($"Failed to save: {e.Message}"); return false; }
        }

        /// <summary>
        /// Load a saved calibration JSON and make it the active result so you can verify
        /// (LocateMarker) without re-running the calibration. Starts the worker if needed.
        /// </summary>
        public bool LoadResult(string path)
        {
            HandEyeResult r;
            try { r = HandEyeCalibrationIO.Load(path); }
            catch (Exception e) { RaiseError($"Failed to load '{path}': {e.Message}"); return false; }
            if (r == null) { RaiseError($"'{path}' is not a valid calibration file."); return false; }

            EnsureWorkerRunning();
            var status = new CalibrationStatus
            {
                State = CalibrationState.Ready,
                SampleCount = r.SampleCount,
                RecommendedCaptures = _recommendedCaptures,
                Sufficient = true,
                Result = r,
                Samples = Array.Empty<HandEyeSample>(),
            };
            CurrentStatus = status;
            SetState(CalibrationState.Ready);
            CalibrationUpdated?.Invoke(status);
            return true;
        }

        /// <summary>Load the most recently saved calibration from the persistent-data folder.</summary>
        public bool LoadLatestResult()
        {
            string dir = Application.persistentDataPath;
            string newest;
            try { newest = HandEyeCalibrationIO.FindLatest(dir); }
            catch (Exception e) { RaiseError($"Couldn't scan '{dir}': {e.Message}"); return false; }

            if (newest == null) { RaiseError($"No saved calibration found in {dir}."); return false; }
            return LoadResult(newest);
        }

        #endregion

        #region Worker

        private void EnsureWorkerRunning()
        {
            if (_commands != null) return;
            _commands = new BlockingCollection<Command>();
            _workerRunning = true;
            _worker = new Thread(WorkerLoop) { IsBackground = true, Name = "HandEyePhaseA" };
            _worker.Start();
        }

        private void WorkerLoop()
        {
            var client = new SolidCylinderClient(_serverHost, _serverPort);
            var samples = new List<HandEyeSample>();
            try
            {
                foreach (Command cmd in _commands.GetConsumingEnumerable())
                {
                    if (!_workerRunning) break;
                    try { HandleCommand(client, samples, cmd); }
                    catch (Exception e)
                    {
                        Post(() => { RaiseError(e.Message); SetState(CalibrationState.Error); });
                        client.Close();
                    }
                }
            }
            catch (InvalidOperationException) { /* CompleteAdding -> normal shutdown */ }
            finally { client.Dispose(); }
        }

        private void HandleCommand(SolidCylinderClient client, List<HandEyeSample> samples, Command cmd)
        {
            switch (cmd)
            {
                case BurstCaptureCommand cap:
                {
                    BurstResult br = RunBurst(client, cap);
                    if (!br.Ok) { Post(() => { SampleRejected?.Invoke(br.Reason); BackToCollecting(); }); return; }
                    samples.Add(new HandEyeSample
                    {
                        Id = cap.SampleId,
                        CaptureTime = cap.CaptureTime,
                        ArmPositionM = cap.ArmPositionM,
                        ArmEulerDeg = cap.ArmEulerDeg,
                        AxisPointCam = br.Point,
                        AxisDirectionCam = br.Direction,
                        Radius = br.Radius,
                        DetectorRms = br.Rms,
                        FacePoints = br.FacePoints,
                        DetectReason = $"consensus {br.Inliers}/{br.Attempts}",
                    });
                    // Solve, then snapshot on THIS (worker) thread before posting to the main thread.
                    HandEyeResult result = SolveIfReady(client, samples);
                    HandEyeSample added = samples[^1].Clone();
                    List<HandEyeSample> snap = CloneAll(samples);
                    Post(() => { SampleAdded?.Invoke(added); PublishStatus(result, snap); });
                    break;
                }

                case RemoveCommand rem:
                {
                    samples.RemoveAll(s => s.Id == rem.SampleId);
                    HandEyeResult result = SolveIfReady(client, samples);
                    List<HandEyeSample> snap = CloneAll(samples);
                    Post(() => { SampleRemoved?.Invoke(rem.SampleId); PublishStatus(result, snap); });
                    break;
                }

                case ClearCommand:
                    samples.Clear();
                    Post(() => PublishStatus(null, Array.Empty<HandEyeSample>()));
                    break;

                case LocateCommand loc:
                    MarkerLocation ml = BuildLocation(client.Detect(loc.Cloud, loc.PointCount * 12), loc);
                    Post(() => RaiseLocate(ml));
                    break;
            }
        }

        /// <summary>
        /// Take several detections of the (stationary) pose, discard the ones that disagree, and
        /// return the consensus (mean of the largest agreeing cluster). Runs on the worker thread,
        /// so it grabs fresh camera frames directly and may sleep between them.
        /// </summary>
        private static BurstResult RunBurst(SolidCylinderClient client, BurstCaptureCommand cap)
        {
            var dets = new List<Det>();
            int attempts = 0, idleSpins = 0;
            long lastFrame = -1;
            int maxKeep = cap.TargetReadings + 3;

            while (attempts < cap.MaxAttempts && dets.Count < maxKeep)
            {
                if (!cap.Camera.TryGetRawPointCloud(out ArraySegment<byte> seg, out int pc, out long fid) || fid == lastFrame)
                {
                    if (++idleSpins > 300) break;   // ~4.5s without a fresh frame -> give up
                    Thread.Sleep(15);
                    continue;
                }
                idleSpins = 0;
                lastFrame = fid;
                attempts++;

                int byteCount = pc * 12;
                var cloud = new byte[byteCount];
                Buffer.BlockCopy(seg.Array, seg.Offset, cloud, 0, byteCount);

                ScDetectDto d = client.Detect(cloud, byteCount);
                if (d == null || !d.ok || d.axis_point == null) continue;

                dets.Add(new Det { P = ToVec(d.axis_point), D = ToVec(d.axis_direction), Rms = d.rms, Face = d.n_face_points, Radius = d.radius });
                if (LargestCluster(dets, cap.ToleranceM).Count >= cap.TargetReadings) break;   // enough agree
            }

            List<Det> cluster = LargestCluster(dets, cap.ToleranceM);
            if (cluster.Count < cap.MinReadings)
                return new BurstResult
                {
                    Ok = false,
                    Attempts = attempts,
                    Reason = attempts == 0
                        ? "No fresh frames / no valid detection — is the marker in view?"
                        : $"Detections inconsistent (best {cluster.Count} of {dets.Count}) — recapture.",
                };

            Vector3 p = Vector3.zero, dir = Vector3.zero;
            float rms = 0f, radius = 0f; int face = 0;
            foreach (Det d in cluster) { p += d.P; dir += d.D; rms += d.Rms; radius += d.Radius; face += d.Face; }
            int n = cluster.Count;
            return new BurstResult
            {
                Ok = true,
                Point = p / n,
                Direction = (dir / n).normalized,
                Rms = rms / n,
                Radius = radius / n,
                FacePoints = face / n,
                Inliers = n,
                Attempts = attempts,
            };
        }

        /// <summary>Largest group of detections whose points all sit within tol of a seed.</summary>
        private static List<Det> LargestCluster(List<Det> dets, float tol)
        {
            var best = new List<Det>();
            for (int i = 0; i < dets.Count; i++)
            {
                var group = new List<Det>();
                for (int j = 0; j < dets.Count; j++)
                    if (Vector3.Distance(dets[j].P, dets[i].P) <= tol) group.Add(dets[j]);
                if (group.Count > best.Count) best = group;
            }
            return best;
        }

        /// <summary>Solve once there are enough samples; maps per-sample residuals back onto them.</summary>
        private HandEyeResult SolveIfReady(SolidCylinderClient client, List<HandEyeSample> samples)
        {
            if (samples.Count < 3) return null;

            var dtos = new List<ScSampleDto>(samples.Count);
            foreach (HandEyeSample s in samples)
                dtos.Add(new ScSampleDto
                {
                    arm_pos_m = Arr(s.ArmPositionM),
                    arm_euler_deg = Arr(s.ArmEulerDeg),
                    axis_point = Arr(s.AxisPointCam),
                    axis_direction = Arr(s.AxisDirectionCam),
                });

            ScSolveDto dto = client.Solve(dtos, _directionWeightM);
            if (dto == null || !dto.ok) return null;

            if (dto.per_sample != null)
                foreach (ScPerSampleDto ps in dto.per_sample)
                    if (ps.index >= 0 && ps.index < samples.Count)
                    {
                        samples[ps.index].PosErrorMm = ps.pos_err_mm;
                        samples[ps.index].DirErrorDeg = ps.dir_err_deg;
                    }
            return ToResult(dto);
        }

        /// <summary>Compose detection + arm pose + calibration into a base-frame target.</summary>
        private static MarkerLocation BuildLocation(ScDetectDto d, LocateCommand loc)
        {
            var ml = new MarkerLocation { ArmPositionMmAtDetect = loc.ArmPositionM * 1000f, ArmEulerAtDetect = loc.ArmEulerDeg };
            if (d == null || !d.ok || d.axis_point == null)
            {
                ml.DetectorOk = false;
                ml.DetectReason = d?.reason ?? "no_response";
                return ml;
            }

            // base <- flange (Fairino fixed-axis RPY) <- camera
            Matrix4x4 baseFromFlange = HandEyeMath.FairinoRpyToMatrix(loc.ArmEulerDeg);
            baseFromFlange.m03 = loc.ArmPositionM.x;
            baseFromFlange.m13 = loc.ArmPositionM.y;
            baseFromFlange.m23 = loc.ArmPositionM.z;
            Vector3 flangePt = loc.CameraToFlange.MultiplyPoint3x4(ToVec(d.axis_point));

            ml.DetectorOk = true;
            ml.DetectReason = d.reason;
            ml.TargetPositionBaseM = baseFromFlange.MultiplyPoint3x4(flangePt);
            ml.TargetPositionBaseMm = ml.TargetPositionBaseM * 1000f;
            ml.MarkerDirectionBase = baseFromFlange.MultiplyVector(loc.CameraToFlange.MultiplyVector(ToVec(d.axis_direction))).normalized;
            ml.DetectorRms = d.rms;
            ml.FacePoints = d.n_face_points;
            return ml;
        }

        #endregion

        #region Helpers

        private void SetState(CalibrationState s)
        {
            if (State == s) return;
            State = s;
            StateChanged?.Invoke(s);
        }

        private void PublishStatus(HandEyeResult result, IReadOnlyList<HandEyeSample> samples)
        {
            bool sufficient = result is { Ok: true } &&
                              samples.Count >= 6 && result.Band >= QualityBand.Good && result.Coverage >= 0.6f;
            var status = new CalibrationStatus
            {
                State = sufficient ? CalibrationState.Ready : CalibrationState.Collecting,
                SampleCount = samples.Count,
                RecommendedCaptures = _recommendedCaptures,
                Sufficient = sufficient,
                Result = result,
                Samples = samples,
            };
            CurrentStatus = status;
            SetState(status.State);
            CalibrationUpdated?.Invoke(status);
        }

        private void BackToCollecting()
        {
            if (State == CalibrationState.Capturing)
                SetState(CurrentStatus?.Sufficient == true ? CalibrationState.Ready : CalibrationState.Collecting);
        }

        private void RaiseLocate(MarkerLocation ml)
        {
            if (ml.DetectorOk)
                Debug.Log($"[HandEye] TCP target {ml.TargetPositionBaseMm} mm, axis {ml.MarkerDirectionBase} — jog there.");
            else
                Debug.LogWarning($"[HandEye] Locate failed: {ml.DetectReason}");
            MarkerLocated?.Invoke(ml);
        }

        private bool ResolveDevices(out string error)
        {
            if (_armDevice == null) _armDevice = FindFirstObjectByType<ArmDevice>();
            if (_camera == null) _camera = FindFirstObjectByType<VzenseNYX650Driver>();

            if (_armDevice?.ArmDriver == null) { error = "No arm device found in the scene."; return false; }
            if (_camera == null) { error = "No VzenseNYX650 camera found in the scene."; return false; }
            if (!_camera.IsBridgeConnected) { error = "Camera is not streaming yet."; return false; }
            error = null;
            return true;
        }

        private bool GrabCloud(out byte[] cloud, out int pointCount)
        {
            cloud = null;
            if (!_camera.TryGetRawPointCloud(out ArraySegment<byte> seg, out pointCount, out _)) return false;
            cloud = new byte[pointCount * 12];
            Buffer.BlockCopy(seg.Array, seg.Offset, cloud, 0, cloud.Length);
            return true;
        }

        private void RaiseError(string msg)
        {
            Debug.LogWarning($"[HandEyePhaseA] {msg}");
            ErrorOccurred?.Invoke(msg);
        }

        private void Post(Action a) => _mainThreadActions.Enqueue(a);

        private Vector3 ToMetres(Vector3 raw) => _armPositionInMillimetres ? raw * 0.001f : raw;

        private static float[] Arr(Vector3 v) => new[] { v.x, v.y, v.z };

        private static Vector3 ToVec(float[] a) => a is { Length: >= 3 } ? new Vector3(a[0], a[1], a[2]) : Vector3.zero;

        private static List<HandEyeSample> CloneAll(List<HandEyeSample> src)
        {
            var list = new List<HandEyeSample>(src.Count);
            foreach (HandEyeSample s in src) list.Add(s.Clone());
            return list;
        }

        private static HandEyeResult ToResult(ScSolveDto d)
        {
            var m = Matrix4x4.identity;
            if (d.camera_to_flange?.matrix != null)
                for (int r = 0; r < 4; r++)
                    for (int c = 0; c < 4; c++)
                        m[r, c] = d.camera_to_flange.matrix[r][c];

            return new HandEyeResult
            {
                Ok = true,
                Reason = d.reason,
                SampleCount = d.n_samples,
                CameraToFlange = m,
                TranslationM = ToVec(d.camera_to_flange?.translation_m),
                RpyDeg = ToVec(d.camera_to_flange?.rpy_deg),
                MarkerPointBaseM = ToVec(d.marker?.point_base_m),
                MarkerDirectionBase = ToVec(d.marker?.direction_base),
                PosRmsMm = d.residuals?.pos_rms_mm ?? 0f,
                DirRmsDeg = d.residuals?.dir_rms_deg ?? 0f,
                PosMaxMm = d.residuals?.pos_max_mm ?? 0f,
                DirMaxDeg = d.residuals?.dir_max_deg ?? 0f,
                Coverage = d.coverage,
                HasStability = d.stability?.loo_rotation_deg != null,
                LooRotationDeg = d.stability?.loo_rotation_deg ?? -1f,
                LooTranslationMm = d.stability?.loo_translation_mm ?? -1f,
                Score = d.score,   // solver-side 0..100; formula documented on HandEyeResult.Score
                Band = HandEyeMath.ParseBand(d.band),
            };
        }

        #endregion

        #region Types

        private abstract class Command { }
        private sealed class RemoveCommand : Command { public int SampleId; }
        private sealed class ClearCommand : Command { }

        private sealed class BurstCaptureCommand : Command
        {
            public VzenseNYX650Driver Camera;
            public Vector3 ArmPositionM, ArmEulerDeg;
            public int SampleId;
            public float CaptureTime;
            public int TargetReadings, MinReadings, MaxAttempts;
            public float ToleranceM;
        }

        private sealed class LocateCommand : Command
        {
            public byte[] Cloud;
            public int PointCount;
            public Vector3 ArmPositionM, ArmEulerDeg;
            public Matrix4x4 CameraToFlange;
        }

        private struct Det { public Vector3 P, D; public float Rms, Radius; public int Face; }

        private sealed class BurstResult
        {
            public bool Ok;
            public string Reason;
            public Vector3 Point, Direction;
            public float Rms, Radius;
            public int FacePoints, Inliers, Attempts;
        }

        #endregion
    }
}
