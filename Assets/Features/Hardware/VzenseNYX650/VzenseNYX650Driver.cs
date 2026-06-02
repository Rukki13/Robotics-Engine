using System;
using System.Diagnostics;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Threading;
using TruOS.Features.Utilities.Connections;
using TruOS.Shared;
using UnityEngine;
using Debug = UnityEngine.Debug;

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

        const int StatusIdle = 0;
        const int StatusWriting = 1;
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
        #endregion

        #region Public State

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

        // Bridge restart throttle
        private DateTime _lastBridgeExitTime = DateTime.MinValue;
        private const float BridgeRestartCooldownSec = 1f;

        #endregion

        #region Unity / Driver Lifecycle

        void Start()
        {
            string suffix = string.IsNullOrEmpty(CameraIp) ? "" : "_" + CameraIp.Replace(".", "_");
            _sharedMemoryName = SharedMemoryPrefix + suffix;
            _rgbSharedMemoryName = RGBSharedMemoryPrefix + suffix;

            Debug.Log($"[VzenseNYX650] Start() — IP: {(string.IsNullOrEmpty(CameraIp) ? "(default)" : CameraIp)}, SharedMem: {_sharedMemoryName}");

            Connection.RequestConnect();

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

        void OnDestroy()
        {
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
                    Debug.Log("[VzenseNYX650] Point cloud shared memory connected.");
                }
                catch (FileNotFoundException) { }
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

            // Application.dataPath = .../trubase_robot/Assets, so parent is the project root
            // string projectRoot = Path.GetDirectoryName(Application.dataPath);
            // string fullPath = Path.GetFullPath(Path.Combine(projectRoot, BridgeFullPath));
            string fullPath = BridgeFullPath;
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

                var startInfo = new ProcessStartInfo
                {
                    FileName = fullPath,
                    Arguments = args,
                    WorkingDirectory = Path.GetDirectoryName(fullPath),
                    UseShellExecute = false,
                    CreateNoWindow = !CreateWindowForBridge,
                    WindowStyle = CreateWindowForBridge ? ProcessWindowStyle.Normal : ProcessWindowStyle.Hidden
                };

                _bridgeProcess = Process.Start(startInfo);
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
