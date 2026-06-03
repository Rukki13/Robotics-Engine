using System;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Threading;
using Scepter_enums;
using Scepter_types;
using Scepter_api;

namespace VzenseBridge
{
    using ScDeviceHandle = System.IntPtr;

    /// <summary>
    /// Standalone bridge process that captures depth + color frames from the Vzense NYX650
    /// via ScepterSDK and writes them into shared memory for Unity to read.
    ///
    /// Shared memory layout (name: "VzenseNYX650_PointCloud"):
    ///   Header (24 bytes):
    ///     [0..7]   frameId    (long)  - incremented each frame
    ///     [8..11]  pointCount (int)   - number of valid XYZ points
    ///     [12..15] status     (int)   - 0=idle, 1=writing, 2=ready
    ///     [16..23] reserved
    ///   Body (offset 24):
    ///     pointCount * 12 bytes of float3 (x, y, z) in meters
    ///
    /// Shared memory layout (name: "VzenseNYX650_RGB"):
    ///   Header (24 bytes):
    ///     [0..7]   frameId    (long)  - incremented each color frame
    ///     [8..11]  width      (int)   - image width in pixels
    ///     [12..15] height     (int)   - image height in pixels
    ///     [16..19] status     (int)   - 0=idle, 1=writing, 2=ready
    ///     [20..23] reserved
    ///   Body (offset 24):
    ///     width * height * 3 bytes of BGR888 pixel data
    /// </summary>
    class Program
    {
        // Point cloud shared memory
        const string SharedMemoryPrefix = "VzenseNYX650_PointCloud";
        const int MaxPoints = 500_000;
        const int PCHeaderSize = 24;
        const int PCSharedMemorySize = PCHeaderSize + MaxPoints * 12;

        const int PCFrameIdOffset = 0;
        const int PCPointCountOffset = 8;
        const int PCStatusOffset = 12;

        // RGB shared memory
        const string RGBSharedMemoryPrefix = "VzenseNYX650_RGB";
        const int RGBColorWidth = 640;
        const int RGBColorHeight = 480;
        const int RGBHeaderSize = 24;
        const int RGBBodySize = RGBColorWidth * RGBColorHeight * 3; // BGR888
        const int RGBSharedMemorySize = RGBHeaderSize + RGBBodySize;

        const int RGBFrameIdOffset = 0;
        const int RGBWidthOffset = 8;
        const int RGBHeightOffset = 12;
        const int RGBStatusOffset = 16;

        // Shared status values
        const int StatusWriting = 1;
        const int StatusReady = 2;

        static volatile bool _running = true;
        static string _targetIp = null;
        static string _sharedMemoryName;
        static string _rgbSharedMemoryName;

        static void Main(string[] args)
        {
            Console.CancelKeyPress += (s, e) =>
            {
                e.Cancel = true;
                _running = false;
            };

            // Parse --ip argument
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "--ip")
                {
                    _targetIp = args[i + 1];
                    break;
                }
            }

            string suffix = string.IsNullOrEmpty(_targetIp) ? "" : "_" + _targetIp.Replace(".", "_");
            _sharedMemoryName = SharedMemoryPrefix + suffix;
            _rgbSharedMemoryName = RGBSharedMemoryPrefix + suffix;

            Console.WriteLine("[VzenseBridge] Starting..." + (string.IsNullOrEmpty(_targetIp) ? "" : " target IP: " + _targetIp));

            ScepterAPI api = new ScepterAPI();

            // Initialize SDK
            ScStatus status = api.VN_Initialize();
            if (status != ScStatus.SC_OK)
            {
                Console.Error.WriteLine("[VzenseBridge] VN_Initialize failed: " + status);
                return;
            }

            try
            {
                Run(api);
            }
            finally
            {
                api.VN_Shutdown();
                Console.WriteLine("[VzenseBridge] Shutdown complete.");
            }
        }

        static void Run(ScepterAPI api)
        {
            // Discover devices
            Console.WriteLine("[VzenseBridge] Searching for camera...");
            UInt32 deviceCount = 0;
            ScStatus status = api.VN_GetDeviceCount(ref deviceCount, 5000);
            if (status != ScStatus.SC_OK || deviceCount == 0)
            {
                Console.Error.WriteLine("[VzenseBridge] No cameras found (status=" + status + ", count=" + deviceCount + ").");
                return;
            }

            ScDeviceInfo[] deviceInfoList = new ScDeviceInfo[deviceCount];
            status = api.VN_GetDeviceInfoList(deviceCount, deviceInfoList);
            if (status != ScStatus.SC_OK)
            {
                Console.Error.WriteLine("[VzenseBridge] VN_GetDeviceInfoList failed: " + status);
                return;
            }

            // Select device by IP if specified, otherwise use first available
            ScDeviceInfo info = default;
            bool found = false;

            if (!string.IsNullOrEmpty(_targetIp))
            {
                for (int i = 0; i < deviceInfoList.Length; i++)
                {
                    if (deviceInfoList[i].ip == _targetIp)
                    {
                        info = deviceInfoList[i];
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    Console.Error.WriteLine("[VzenseBridge] Camera with IP " + _targetIp + " not found. Available:");
                    for (int i = 0; i < deviceInfoList.Length; i++)
                        Console.Error.WriteLine("  - " + deviceInfoList[i].ip + " (serial: " + deviceInfoList[i].serialNumber + ", status: " + deviceInfoList[i].status + ")");
                    return;
                }
            }
            else
            {
                info = deviceInfoList[0];
                found = true;
            }

            if (info.status != ScConnectStatus.SC_CONNECTABLE)
            {
                Console.Error.WriteLine("[VzenseBridge] Device not connectable, status: " + info.status);
                return;
            }

            Console.WriteLine("[VzenseBridge] Found camera: serial=" + info.serialNumber + ", ip=" + info.ip);

            // Open device
            ScDeviceHandle deviceHandle = IntPtr.Zero;
            status = api.VN_OpenDeviceBySN(info.serialNumber, ref deviceHandle);
            if (status != ScStatus.SC_OK)
            {
                Console.Error.WriteLine("[VzenseBridge] VN_OpenDeviceBySN failed: " + status);
                return;
            }

            Console.WriteLine("[VzenseBridge] Camera opened.");

            try
            {
                // Set color resolution before starting stream
                status = api.VN_SetColorResolution(deviceHandle, RGBColorWidth, RGBColorHeight);
                if (status != ScStatus.SC_OK)
                    Console.Error.WriteLine("[VzenseBridge] VN_SetColorResolution failed: " + status + " (color stream may not be available)");
                else
                    Console.WriteLine("[VzenseBridge] Color resolution set to " + RGBColorWidth + "x" + RGBColorHeight);

                // Start stream
                status = api.VN_StartStream(deviceHandle);
                if (status != ScStatus.SC_OK)
                {
                    Console.Error.WriteLine("[VzenseBridge] VN_StartStream failed: " + status);
                    return;
                }

                Console.WriteLine("[VzenseBridge] Stream started.");

                // Let the camera warm up
                Thread.Sleep(1000);

                // Create shared memory for both point cloud and RGB
                using (var pcMmf = MemoryMappedFile.CreateOrOpen(_sharedMemoryName, PCSharedMemorySize))
                using (var pcAccessor = pcMmf.CreateViewAccessor(0, PCSharedMemorySize))
                using (var rgbMmf = MemoryMappedFile.CreateOrOpen(_rgbSharedMemoryName, RGBSharedMemorySize))
                using (var rgbAccessor = rgbMmf.CreateViewAccessor(0, RGBSharedMemorySize))
                {
                    Console.WriteLine("[VzenseBridge] Shared memory created. Capturing frames...");
                    CaptureLoop(api, deviceHandle, pcAccessor, rgbAccessor);
                }
            }
            finally
            {
                api.VN_StopStream(deviceHandle);
                api.VN_CloseDevice(ref deviceHandle);
                Console.WriteLine("[VzenseBridge] Camera closed.");
            }
        }

        static void CaptureLoop(ScepterAPI api, ScDeviceHandle deviceHandle,
            MemoryMappedViewAccessor pcAccessor, MemoryMappedViewAccessor rgbAccessor)
        {
            long pcFrameId = 0;
            long rgbFrameId = 0;
            ScFrameReady frameReady = new ScFrameReady();
            ScFrame depthFrame = new ScFrame();
            ScFrame colorFrame = new ScFrame();

            // Pre-allocate buffers for point cloud
            ScVector3f[] worldV = null;
            float[] floatBuf = new float[MaxPoints * 3];
            byte[] pcBodyBytes = new byte[MaxPoints * 12];

            // Pre-allocate buffer for RGB
            byte[] rgbBytes = new byte[RGBBodySize];

            while (_running)
            {
                try
                {
                    ScStatus status = api.VN_GetFrameReady(deviceHandle, 1200, ref frameReady);
                    if (status != ScStatus.SC_OK)
                        continue;

                    // --- Depth / Point Cloud ---
                    if (frameReady.depth == 1)
                    {
                        status = api.VN_GetFrame(deviceHandle, ScFrameType.SC_DEPTH_FRAME, ref depthFrame);
                        if (status == ScStatus.SC_OK && depthFrame.pFrameData != IntPtr.Zero)
                        {
                            int totalPixels = depthFrame.width * depthFrame.height;

                            if (worldV == null || worldV.Length < totalPixels)
                                worldV = new ScVector3f[totalPixels];

                            ScFrame srcFrame = depthFrame;
                            status = api.VN_ConvertDepthFrameToPointCloudVector(deviceHandle, ref srcFrame, ref worldV[0]);
                            if (status == ScStatus.SC_OK)
                            {
                                int validCount = 0;
                                for (int i = 0; i < totalPixels && validCount < MaxPoints; i++)
                                {
                                    float x = worldV[i].x;
                                    float y = worldV[i].y;
                                    float z = worldV[i].z;

                                    if (z <= 0f || float.IsNaN(x) || float.IsNaN(y) || float.IsNaN(z) ||
                                        float.IsInfinity(x) || float.IsInfinity(y) || float.IsInfinity(z))
                                        continue;

                                    int off = validCount * 3;
                                    floatBuf[off]     = x * 0.001f;
                                    floatBuf[off + 1] = y * 0.001f;
                                    floatBuf[off + 2] = z * 0.001f;
                                    validCount++;
                                }

                                if (validCount > 0)
                                {
                                    pcFrameId++;
                                    int byteCount = validCount * 12;

                                    pcAccessor.Write(PCStatusOffset, StatusWriting);
                                    Buffer.BlockCopy(floatBuf, 0, pcBodyBytes, 0, byteCount);
                                    pcAccessor.WriteArray(PCHeaderSize, pcBodyBytes, 0, byteCount);
                                    pcAccessor.Write(PCPointCountOffset, validCount);
                                    pcAccessor.Write(PCFrameIdOffset, pcFrameId);
                                    pcAccessor.Write(PCStatusOffset, StatusReady);
                                }
                            }
                        }
                    }

                    // --- Color / RGB ---
                    if (frameReady.color == 1)
                    {
                        status = api.VN_GetFrame(deviceHandle, ScFrameType.SC_COLOR_FRAME, ref colorFrame);
                        if (status == ScStatus.SC_OK && colorFrame.pFrameData != IntPtr.Zero)
                        {
                            int w = colorFrame.width;
                            int h = colorFrame.height;
                            int expectedLen = w * h * 3;

                            if (expectedLen > 0 && expectedLen <= RGBBodySize)
                            {
                                Marshal.Copy(colorFrame.pFrameData, rgbBytes, 0, expectedLen);

                                rgbFrameId++;
                                rgbAccessor.Write(RGBStatusOffset, StatusWriting);
                                rgbAccessor.WriteArray(RGBHeaderSize, rgbBytes, 0, expectedLen);
                                rgbAccessor.Write(RGBWidthOffset, w);
                                rgbAccessor.Write(RGBHeightOffset, h);
                                rgbAccessor.Write(RGBFrameIdOffset, rgbFrameId);
                                rgbAccessor.Write(RGBStatusOffset, StatusReady);
                            }
                        }
                    }

                    if (pcFrameId % 30 == 0 && pcFrameId > 0)
                        Console.WriteLine("[VzenseBridge] Frame " + pcFrameId + " (RGB " + rgbFrameId + ")");
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine("[VzenseBridge] Frame error: " + ex.Message);
                    Thread.Sleep(100);
                }
            }
        }
    }
}
