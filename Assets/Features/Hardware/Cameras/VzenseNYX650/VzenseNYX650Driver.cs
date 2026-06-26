using System;
using System.Diagnostics;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Threading;
using TruOS.Features.Utilities.Connections;
using TruOS.Features;
using UnityEngine;
using Debug = UnityEngine.Debug;
using TruOS.Shared;

namespace TruOS.Projects.GY_Tires
{
    /// <summary>
    /// Reads point cloud data from the VzenseBridge process via shared memory.
    /// The bridge captures frames from the NYX650 camera using ScepterSDK and
    /// writes them into a memory-mapped file that this driver reads zero-copy.
    /// </summary>
    public class VzenseNYX650Driver : Driver
    {
        #region Shared Memory Layout

        // Header (24 bytes):
        //   [0..7]   frameId    (long)   - incremented by bridge each frame
        //   [8..11]  pointCount (int)    - number of valid XYZ points
        //   [12..15] status     (int)    - 0=idle, 1=writing, 2=ready
        //   [16..19] reserved
        //   [20..23] reserved
        // Body (offset 24):
        //   pointCount * 12 bytes of float3 (x, y, z) in meters

        const int HeaderSize = 24;
        const int FrameIdOffset = 0;
        const int PointCountOffset = 8;
        const int StatusOffset = 12;
        const int BodyOffset = HeaderSize;

        const int StatusReady = 2;

        const string SharedMemoryPrefix = "VzenseNYX650_PointCloud";
        const int MaxPoints = 500_000;
        const int SharedMemorySize = HeaderSize + MaxPoints * 12;

        // RGB shared memory layout (24-byte header + BGR888 body)
        const string RGBSharedMemoryPrefix = "VzenseNYX650_RGB";
        const int RGBFrameIdOffset = 0;
        const int RGBWidthOffset = 8;
        const int RGBHeightOffset = 12;
        const int RGBStatusOffset = 16;
        const int RGBHeaderSize = 24;
        const int RGBMaxWidth = 640;
        const int RGBMaxHeight = 480;
        const int RGBSharedMemorySize = RGBHeaderSize + RGBMaxWidth * RGBMaxHeight * 3;
        #endregion

        #region Serialized Fields
        [Configurable] public string CameraIp = "";
        [Configurable] public bool AutoStartBridge = true;
        [Configurable] public string BridgeFullPath = "VzenseBridge/bin/Release/net8.0/VzenseBridge.exe";
        [Configurable] public bool CreateWindowForBridge = false;

        [UnityEngine.Tooltip("When enabled, the latest point cloud is pushed to a PointCloudRenderer each frame.")]
        [Configurable] public bool RenderPointCloud = false;

        [UnityEngine.Tooltip("Renderer used to display the point cloud. Auto-resolved from this GameObject when " +
                 "left empty and rendering is enabled.")]
        [SerializeField] private PointCloudRenderer _pointCloudRenderer;

        [UnityEngine.Tooltip("Logs point-cloud render stats (~1/sec) so you can tell whether frames are " +
                 "arriving and where the cloud lands in world space.")]
        [Configurable] public bool RenderDebugLog = false;
        #endregion

        #region Public State

        /// <summary>The renderer this camera pushes its cloud into (null until resolved/enabled).</summary>
        public PointCloudRenderer PointCloudRenderer => _pointCloudRenderer;

        /// <summary>Frame ID of the latest frame written by the bridge.</summary>
        public long LatestFrameId
        {
            get
            {
                if (_accessor == null) return -1;
                return _accessor.ReadInt64(FrameIdOffset);
            }
        }

        /// <summary>True if a new frame is available that hasn't been consumed yet.</summary>
        public bool HasNewFrame => LatestFrameId > _lastConsumedFrameId;

        /// <summary>True if the shared memory is open and the bridge is presumably running.</summary>
        public bool IsBridgeConnected => _accessor != null;

        /// <summary>
        /// Connection state of the actual camera. Connected only while new frames
        /// are being produced — covers both shared-memory access AND the camera
        /// actively streaming. Heartbeat times out if frames stop arriving.
        /// </summary>
        public ManagedConnection Connection { get; private set; } = new("Vzense NYX650 Camera", new ManagedConnection.Policy
        {
            MaxRetries = -1,
            RetryDelay = 1f,
            BackoffMultiplier = 1f,
            MaxRetryDelay = 0f,
            HeartbeatTimeout = 2f,
        });

        /// <summary>True if the RGB shared memory is open and receiving color frames.</summary>
        public bool IsRGBConnected => _rgbAccessor != null;

        /// <summary>Frame ID of the latest RGB frame written by the bridge.</summary>
        public long LatestRGBFrameId
        {
            get
            {
                if (_rgbAccessor == null) return -1;
                return _rgbAccessor.ReadInt64(RGBFrameIdOffset);
            }
        }

        #endregion

        #region Private Fields

        private string _sharedMemoryName;
        private string _rgbSharedMemoryName;

        MemoryMappedFile _mmf;
        MemoryMappedViewAccessor _accessor;
        long _lastConsumedFrameId = -1;
        long _lastSeenFrameId = -1;
        Process _bridgeProcess;

        // Pre-allocated buffer to avoid per-frame allocation
        byte[] _readBuffer;

        // RGB shared memory
        MemoryMappedFile _rgbMmf;
        MemoryMappedViewAccessor _rgbAccessor;
        long _lastConsumedRGBFrameId = -1;
        byte[] _rgbReadBuffer;

        // Rendering — tracked separately from _lastConsumedFrameId so pushing frames to the
        // renderer never steals frames from external consumers (e.g. TireSegmentationClient).
        long _lastRenderedFrameId = -1;
        byte[] _renderReadBuffer;
        float _renderLogTimer;

        // Bridge restart throttle
        private DateTime _lastBridgeExitTime = DateTime.MinValue;
        private const float BridgeRestartCooldownSec = 1f;

        // Logs the expected shared-memory name once while it can't be found (debug aid).
        private bool _pcWaitLogged;

        #endregion

        #region Unity / Driver Lifecycle

        void Start()
        {
            string suffix = string.IsNullOrEmpty(CameraIp) ? "" : "_" + CameraIp.Replace(".", "_");
            _sharedMemoryName = SharedMemoryPrefix + suffix;
            _rgbSharedMemoryName = RGBSharedMemoryPrefix + suffix;

            Debug.Log($"[VzenseNYX650] Start() — IP: {(string.IsNullOrEmpty(CameraIp) ? "(default)" : CameraIp)}, SharedMem: {_sharedMemoryName}");

            Connection.RequestConnect();

            if (RenderPointCloud)
                EnsureRenderer();

            if (AutoStartBridge)
                StartBridge();

            // Poll for shared memory (the bridge needs a moment to create it)
            StartAsyncRoutine(500, TryConnect);
        }

        protected override void Update()
        {
            base.Update();

            Connection?.Update(Time.deltaTime);

            // New frame arrived → camera is alive
            if (_accessor != null)
            {
                long currentFrameId = _accessor.ReadInt64(FrameIdOffset);
                if (currentFrameId > _lastSeenFrameId)
                {
                    _lastSeenFrameId = currentFrameId;
                    Connection.NotifyConnected();
                }
            }

            if (RenderPointCloud)
                RenderLatestFrame();
        }

        public override void Initialize()
        {
            base.Initialize();
        }

        public override void StopExecution()
        {
            StopAsyncRoutine();
            CloseSharedMemory();
            StopBridge();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            Cleanup();
        }

        protected override void OnApplicationQuit()
        {
            Cleanup();
            base.OnApplicationQuit();
        }

        void Cleanup()
        {
            StopAsyncRoutine();
            CloseSharedMemory();
            StopBridge();
        }

        #endregion

        #region Public Methods - Point Cloud Access

        /// <summary>
        /// Reads the latest point cloud as raw bytes (float32 XYZ triples).
        /// Returns the byte count written into the buffer.
        /// Pass the returned segment directly to TireSegmentationClient.
        /// Zero-allocation if the internal buffer is large enough.
        /// </summary>
        public bool TryGetRawPointCloud(out ArraySegment<byte> data, out int pointCount, out long frameId)
        {
            data = default;
            pointCount = 0;
            frameId = -1;

            if (_accessor == null) return false;

            int status = _accessor.ReadInt32(StatusOffset);
            if (status != StatusReady) return false;

            frameId = _accessor.ReadInt64(FrameIdOffset);
            if (frameId <= _lastConsumedFrameId) return false;

            pointCount = _accessor.ReadInt32(PointCountOffset);
            if (pointCount <= 0 || pointCount > MaxPoints) return false;

            int byteCount = pointCount * 12;

            // Ensure buffer is large enough
            if (_readBuffer == null || _readBuffer.Length < byteCount)
                _readBuffer = new byte[byteCount];

            _accessor.ReadArray(BodyOffset, _readBuffer, 0, byteCount);
            _lastConsumedFrameId = frameId;

            data = new ArraySegment<byte>(_readBuffer, 0, byteCount);
            return true;
        }

        /// <summary>
        /// Reads the latest point cloud into a pre-existing Vector3 array.
        /// Returns the number of points written, or 0 if no new frame.
        /// </summary>
        public int TryGetPointCloudVectors(Vector3[] output, out long frameId)
        {
            frameId = -1;
            if (_accessor == null) return 0;

            int status = _accessor.ReadInt32(StatusOffset);
            if (status != StatusReady) return 0;

            frameId = _accessor.ReadInt64(FrameIdOffset);
            if (frameId <= _lastConsumedFrameId) return 0;

            int pointCount = _accessor.ReadInt32(PointCountOffset);
            if (pointCount <= 0 || pointCount > MaxPoints) return 0;
            if (output == null || output.Length < pointCount) return 0;

            int byteCount = pointCount * 12;
            if (_readBuffer == null || _readBuffer.Length < byteCount)
                _readBuffer = new byte[byteCount];

            _accessor.ReadArray(BodyOffset, _readBuffer, 0, byteCount);
            _lastConsumedFrameId = frameId;

            // Convert float3 bytes to Vector3
            for (int i = 0; i < pointCount; i++)
            {
                int off = i * 12;
                float x = BitConverter.ToSingle(_readBuffer, off);
                float y = BitConverter.ToSingle(_readBuffer, off + 4);
                float z = BitConverter.ToSingle(_readBuffer, off + 8);
                output[i] = new Vector3(x, y, z);
            }

            return pointCount;
        }

        /// <summary>
        /// Returns the point count of the latest frame without reading the data.
        /// </summary>
        public int PeekPointCount()
        {
            if (_accessor == null) return 0;
            int status = _accessor.ReadInt32(StatusOffset);
            if (status != StatusReady) return 0;
            return _accessor.ReadInt32(PointCountOffset);
        }

        /// <summary>
        /// Reads the latest BGR888 color frame from shared memory.
        /// Returns true if a new frame was available and read successfully.
        /// The returned byte array contains RGB data (swizzled from BGR) suitable for Texture2D.LoadRawTextureData.
        /// </summary>
        public bool TryGetRGBFrame(out byte[] rgb, out int width, out int height, out long frameId)
        {
            rgb = null;
            width = 0;
            height = 0;
            frameId = -1;

            if (_rgbAccessor == null) return false;

            int status = _rgbAccessor.ReadInt32(RGBStatusOffset);
            if (status != StatusReady) return false;

            frameId = _rgbAccessor.ReadInt64(RGBFrameIdOffset);
            if (frameId <= _lastConsumedRGBFrameId) return false;

            width = _rgbAccessor.ReadInt32(RGBWidthOffset);
            height = _rgbAccessor.ReadInt32(RGBHeightOffset);
            if (width <= 0 || height <= 0 || width > RGBMaxWidth || height > RGBMaxHeight) return false;

            int byteCount = width * height * 3;

            if (_rgbReadBuffer == null || _rgbReadBuffer.Length != byteCount)
                _rgbReadBuffer = new byte[byteCount];

            _rgbAccessor.ReadArray(RGBHeaderSize, _rgbReadBuffer, 0, byteCount);
            _lastConsumedRGBFrameId = frameId;

            // Swizzle BGR -> RGB in-place
            for (int i = 0; i < byteCount; i += 3)
            {
                byte tmp = _rgbReadBuffer[i];
                _rgbReadBuffer[i] = _rgbReadBuffer[i + 2];
                _rgbReadBuffer[i + 2] = tmp;
            }

            rgb = _rgbReadBuffer;
            return true;
        }

        /// <summary>
        /// Resolves the renderer reference: uses the inspector-assigned one, else an existing
        /// component on this GameObject, else adds one. Mirrors how the ROS driver self-attaches a
        /// renderer so the cloud shows up without any manual scene setup.
        /// </summary>
        void EnsureRenderer()
        {
            if (_pointCloudRenderer != null) return;

            _pointCloudRenderer = GetComponent<PointCloudRenderer>();
            if (_pointCloudRenderer == null)
            {
                _pointCloudRenderer = gameObject.AddComponent<PointCloudRenderer>();
                Debug.Log("[VzenseNYX650] Added a PointCloudRenderer to render the point cloud.");
            }
        }

        /// <summary>
        /// Pushes the latest point cloud frame into <see cref="_pointCloudRenderer"/> if a new one
        /// is available. Uses its own frame cursor and read buffer so it doesn't interfere with the
        /// frames consumed by <see cref="TryGetRawPointCloud"/> / <see cref="TryGetPointCloudVectors"/>.
        /// </summary>
        void RenderLatestFrame()
        {
            bool logNow = RenderDebugLog && (_renderLogTimer += Time.deltaTime) >= 1f;
            if (logNow) _renderLogTimer = 0f;

            if (_accessor == null)
            {
                if (logNow)
                    Debug.Log("[VzenseNYX650] Not rendering — shared memory not connected " +
                              $"(IsBridgeConnected={IsBridgeConnected}). Camera/bridge not streaming yet.");
                return;
            }

            if (_pointCloudRenderer == null) EnsureRenderer();
            if (_pointCloudRenderer == null) return;

            int status = _accessor.ReadInt32(StatusOffset);
            long frameId = _accessor.ReadInt64(FrameIdOffset);

            if (status != StatusReady || frameId <= _lastRenderedFrameId)
            {
                // No fresh frame to push — surface why so a blank view is diagnosable.
                if (logNow)
                    Debug.Log($"[VzenseNYX650] No new frame to render — status={status} " +
                              $"(ready={StatusReady}), frameId={frameId}, lastRendered={_lastRenderedFrameId}.");
                return;
            }

            int pointCount = _accessor.ReadInt32(PointCountOffset);
            if (pointCount <= 0 || pointCount > MaxPoints) return;

            int byteCount = pointCount * 12;
            if (_renderReadBuffer == null || _renderReadBuffer.Length < byteCount)
                _renderReadBuffer = new byte[byteCount];

            _accessor.ReadArray(BodyOffset, _renderReadBuffer, 0, byteCount);
            _lastRenderedFrameId = frameId;

            // Fill the renderer's scratch buffer with the float3 XYZ points, then commit (O(1) swap).
            Vector3[] points = _pointCloudRenderer.AcquireBuffer(pointCount);
            Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
            for (int i = 0; i < pointCount; i++)
            {
                int off = i * 12;
                var p = new Vector3(
                    BitConverter.ToSingle(_renderReadBuffer, off),
                    BitConverter.ToSingle(_renderReadBuffer, off + 4),
                    BitConverter.ToSingle(_renderReadBuffer, off + 8));
                points[i] = p;
                min = Vector3.Min(min, p);
                max = Vector3.Max(max, p);
            }
            _pointCloudRenderer.Commit(pointCount);

            if (logNow)
            {
                Vector3 centerWorld = transform.TransformPoint((min + max) * 0.5f);
                Debug.Log($"[VzenseNYX650] Rendered {pointCount} pts (frame {frameId}). " +
                          $"Local bounds {min}..{max}; world center {centerWorld}.");
            }
        }

        #endregion

        #region Private Methods - Connection

        void TryConnect()
        {
            // Check if bridge process died
            if (_bridgeProcess != null && _bridgeProcess.HasExited)
            {
                int exitCode = _bridgeProcess.ExitCode;
                Debug.LogWarning($"[VzenseNYX650] Bridge process exited (code {exitCode}).");
                CloseSharedMemory();
                _bridgeProcess.Dispose();
                _bridgeProcess = null;
                _lastBridgeExitTime = DateTime.Now;
                return;
            }

            // Restart bridge after cooldown if it's not running
            if (_bridgeProcess == null && AutoStartBridge)
            {
                if ((DateTime.Now - _lastBridgeExitTime).TotalSeconds >= BridgeRestartCooldownSec)
                {
                    Debug.Log($"[VzenseNYX650] Restarting bridge...");
                    StartBridge();
                }
                return;
            }

            // Already have shared memory — nothing to do
            if (_accessor != null && _rgbAccessor != null)
                return;

            // Point cloud shared memory
            if (_accessor == null)
            {
                try
                {
                    _mmf = MemoryMappedFile.OpenExisting(_sharedMemoryName);
                    _accessor = _mmf.CreateViewAccessor(0, SharedMemorySize, MemoryMappedFileAccess.Read);
                    Debug.Log($"[VzenseNYX650] Point cloud shared memory connected ('{_sharedMemoryName}').");
                    _pcWaitLogged = false;
                }
                catch (FileNotFoundException)
                {
                    if (!_pcWaitLogged)
                    {
                        Debug.LogWarning($"[VzenseNYX650] Waiting for shared memory '{_sharedMemoryName}' — no block with that exact name exists yet. The bridge must create this same name (driver CameraIp='{CameraIp}'). If the bridge log shows a different name/IP, that's the mismatch.");
                        _pcWaitLogged = true;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[VzenseNYX650] Failed to open point cloud shared memory: {ex.Message}");
                }
            }

            // RGB shared memory
            if (_rgbAccessor == null)
            {
                try
                {
                    _rgbMmf = MemoryMappedFile.OpenExisting(_rgbSharedMemoryName);
                    _rgbAccessor = _rgbMmf.CreateViewAccessor(0, RGBSharedMemorySize, MemoryMappedFileAccess.Read);
                    Debug.Log("[VzenseNYX650] RGB shared memory connected.");
                }
                catch (FileNotFoundException) { }
                catch (Exception ex)
                {
                    Debug.LogError($"[VzenseNYX650] Failed to open RGB shared memory: {ex.Message}");
                }
            }
        }

        void CloseSharedMemory()
        {
            bool wasConnected = _accessor != null;
            _lastSeenFrameId = -1;
            _pcWaitLogged = false;

            _accessor?.Dispose();
            _accessor = null;
            _mmf?.Dispose();
            _mmf = null;

            _rgbAccessor?.Dispose();
            _rgbAccessor = null;
            _rgbMmf?.Dispose();
            _rgbMmf = null;

            if (wasConnected && Connection != null && Connection.IsConnected)
                Connection.NotifyDisconnected();
        }

        #endregion

        #region Private Methods - Bridge Process

        void StartBridge()
        {
            if (string.IsNullOrEmpty(BridgeFullPath))
            {
                Debug.LogWarning("[VzenseNYX650] BridgeExePath not set, skipping auto-start.");
                return;
            }

            // Resolve BridgeFullPath against the project root so a relative path works no
            // matter what the Editor's current working directory is. Application.dataPath is
            // .../<project>/Assets, so its parent is the project root. Path.Combine returns an
            // absolute BridgeFullPath unchanged, so both relative and absolute values work.
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string fullPath = Path.GetFullPath(Path.Combine(projectRoot, BridgeFullPath));
            Debug.Log($"[VzenseNYX650] Resolved bridge path: {fullPath}");
            if (!File.Exists(fullPath))
            {
                Debug.LogWarning($"[VzenseNYX650] Bridge executable not found at: {fullPath}");
                return;
            }

            try
            {
                string args = "";
                if (!string.IsNullOrEmpty(CameraIp))
                    args = $"--ip {CameraIp}";

                // CreateWindowForBridge needs UseShellExecute=true — a GUI parent (Unity) won't
                // spawn a console window for the child otherwise. When we don't want a window we
                // instead redirect the bridge's stdout/stderr into the Unity console, which needs
                // UseShellExecute=false. The two are mutually exclusive.
                var startInfo = new ProcessStartInfo
                {
                    FileName = fullPath,
                    Arguments = args,
                    WorkingDirectory = Path.GetDirectoryName(fullPath),
                    UseShellExecute = CreateWindowForBridge,
                    CreateNoWindow = !CreateWindowForBridge,
                    WindowStyle = CreateWindowForBridge ? ProcessWindowStyle.Normal : ProcessWindowStyle.Hidden,
                    RedirectStandardOutput = !CreateWindowForBridge,
                    RedirectStandardError = !CreateWindowForBridge,
                };

                _bridgeProcess = Process.Start(startInfo);

                if (!CreateWindowForBridge && _bridgeProcess != null)
                {
                    _bridgeProcess.OutputDataReceived += (_, e) =>
                    // { if (e.Data != null) Debug.Log($"[VzenseBridge] {e.Data}"); };
                    _bridgeProcess.ErrorDataReceived += (_, e) =>
                    { if (e.Data != null) Debug.LogWarning($"[VzenseBridge] {e.Data}"); };
                    _bridgeProcess.BeginOutputReadLine();
                    _bridgeProcess.BeginErrorReadLine();
                }

                Debug.Log($"[VzenseNYX650] Bridge process started (PID {_bridgeProcess?.Id}).");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[VzenseNYX650] Failed to start bridge: {ex.Message}");
            }
        }

        void StopBridge()
        {
            if (_bridgeProcess == null) return;

            try
            {
                if (!_bridgeProcess.HasExited)
                {
                    _bridgeProcess.Kill();
                    _bridgeProcess.WaitForExit(3000);
                    Debug.Log("[VzenseNYX650] Bridge process stopped.");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[VzenseNYX650] Error stopping bridge: {ex.Message}");
            }
            finally
            {
                _bridgeProcess?.Dispose();
                _bridgeProcess = null;
            }
        }

        #endregion
    }
}
