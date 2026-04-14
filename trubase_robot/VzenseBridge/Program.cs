using System;
using System.IO.MemoryMappedFiles;
using System.Threading;
using Scepter_enums;
using Scepter_types;
using Scepter_api;

namespace VzenseBridge
{
    using ScDeviceHandle = System.IntPtr;

    /// <summary>
    /// Standalone bridge process that captures depth frames from the Vzense NYX650
    /// via ScepterSDK and writes point cloud data into shared memory for Unity to read.
    ///
    /// Shared memory layout (name: "VzenseNYX650_PointCloud"):
    ///   Header (24 bytes):
    ///     [0..7]   frameId    (long)  - incremented each frame
    ///     [8..11]  pointCount (int)   - number of valid XYZ points
    ///     [12..15] status     (int)   - 0=idle, 1=writing, 2=ready
    ///     [16..23] reserved
    ///   Body (offset 24):
    ///     pointCount * 12 bytes of float3 (x, y, z) in meters
    /// </summary>
    class Program
    {
        const string SharedMemoryName = "VzenseNYX650_PointCloud";
        const int MaxPoints = 500_000;
        const int HeaderSize = 24;
        const int SharedMemorySize = HeaderSize + MaxPoints * 12;

        const int FrameIdOffset = 0;
        const int PointCountOffset = 8;
        const int StatusOffset = 12;

        const int StatusWriting = 1;
        const int StatusReady = 2;

        static volatile bool _running = true;

        static void Main(string[] args)
        {
            Console.CancelKeyPress += (s, e) =>
            {
                e.Cancel = true;
                _running = false;
            };

            Console.WriteLine("[VzenseBridge] Starting...");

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

            ScDeviceInfo info = deviceInfoList[0];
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

                // Create shared memory
                using (var mmf = MemoryMappedFile.CreateOrOpen(SharedMemoryName, SharedMemorySize))
                using (var accessor = mmf.CreateViewAccessor(0, SharedMemorySize))
                {
                    Console.WriteLine("[VzenseBridge] Shared memory created. Capturing frames...");
                    CaptureLoop(api, deviceHandle, accessor);
                }
            }
            finally
            {
                api.VN_StopStream(deviceHandle);
                api.VN_CloseDevice(ref deviceHandle);
                Console.WriteLine("[VzenseBridge] Camera closed.");
            }
        }

        static void CaptureLoop(ScepterAPI api, ScDeviceHandle deviceHandle, MemoryMappedViewAccessor accessor)
        {
            long frameId = 0;
            ScFrameReady frameReady = new ScFrameReady();
            ScFrame depthFrame = new ScFrame();

            // Pre-allocate buffers
            // We'll size the worldV array once we know the resolution from the first frame
            ScVector3f[] worldV = null;
            float[] floatBuf = new float[MaxPoints * 3];
            byte[] bodyBytes = new byte[MaxPoints * 12];

            while (_running)
            {
                try
                {
                    ScStatus status = api.VN_GetFrameReady(deviceHandle, 1200, ref frameReady);
                    if (status != ScStatus.SC_OK)
                        continue;

                    if (frameReady.depth != 1)
                        continue;

                    status = api.VN_GetFrame(deviceHandle, ScFrameType.SC_DEPTH_FRAME, ref depthFrame);
                    if (status != ScStatus.SC_OK || depthFrame.pFrameData == IntPtr.Zero)
                    {
                        Console.Error.WriteLine("[VzenseBridge] VN_GetFrame failed: " + status);
                        continue;
                    }

                    int totalPixels = depthFrame.width * depthFrame.height;

                    // Allocate/resize point cloud array if needed
                    if (worldV == null || worldV.Length < totalPixels)
                        worldV = new ScVector3f[totalPixels];

                    // Convert entire depth frame to point cloud in one call
                    ScFrame srcFrame = depthFrame;
                    status = api.VN_ConvertDepthFrameToPointCloudVector(deviceHandle, ref srcFrame, ref worldV[0]);
                    if (status != ScStatus.SC_OK)
                    {
                        Console.Error.WriteLine("[VzenseBridge] VN_ConvertDepthFrameToPointCloudVector failed: " + status);
                        continue;
                    }

                    // Filter invalid points and convert mm -> meters
                    int validCount = 0;
                    for (int i = 0; i < totalPixels && validCount < MaxPoints; i++)
                    {
                        float x = worldV[i].x;
                        float y = worldV[i].y;
                        float z = worldV[i].z;

                        // Skip zero/negative depth and non-finite values
                        if (z <= 0f || float.IsNaN(x) || float.IsNaN(y) || float.IsNaN(z) ||
                            float.IsInfinity(x) || float.IsInfinity(y) || float.IsInfinity(z))
                            continue;

                        int off = validCount * 3;
                        floatBuf[off]     = x * 0.001f; // mm to meters
                        floatBuf[off + 1] = y * 0.001f;
                        floatBuf[off + 2] = z * 0.001f;
                        validCount++;
                    }

                    if (validCount == 0)
                        continue;

                    // Write to shared memory
                    frameId++;
                    int byteCount = validCount * 12;

                    // Signal writing
                    accessor.Write(StatusOffset, StatusWriting);

                    // Write point cloud body
                    Buffer.BlockCopy(floatBuf, 0, bodyBytes, 0, byteCount);
                    accessor.WriteArray(HeaderSize, bodyBytes, 0, byteCount);

                    // Write header fields
                    accessor.Write(PointCountOffset, validCount);
                    accessor.Write(FrameIdOffset, frameId);

                    // Signal ready
                    accessor.Write(StatusOffset, StatusReady);

                    if (frameId % 30 == 0)
                        Console.WriteLine("[VzenseBridge] Frame " + frameId + ": " + validCount + " points (" + depthFrame.width + "x" + depthFrame.height + ")");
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
