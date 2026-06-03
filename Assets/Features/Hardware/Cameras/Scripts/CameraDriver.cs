using UnityEngine;
using System.Collections;
using System.IO.MemoryMappedFiles;
using System.Threading;
using System.Runtime.InteropServices;
using UnityEngine.Rendering;

/// <summary>
/// CameraDriver – Manages a system camera and optionally publishes frames to shared memory.
/// </summary>
public class CameraDriver : MonoBehaviour
{
    [Header("Camera Selection")]
    public int cameraIndex = 0;
    public int requestedWidth = 640;
    public int requestedHeight = 480;
    public int requestedFPS = 30;

    [Header("Shared Memory Publishing")]
    public bool publishToSharedMemory = true;
    public string sharedMemoryName = "TruOSCameraFeed";
    public PixelFormat pixelFormat = PixelFormat.RGB24;
    [Tooltip("Limit shared memory updates to reduce CPU load (0 = every frame).")]
    public int updateEveryNFrames = 1;
    [Tooltip("Use AsyncGPUReadback for better performance (requires DX11/12, Metal, Vulkan).")]
    public bool useAsyncReadback = true;

    [Header("Output")]
    public RenderTexture targetRenderTexture;
    public bool autoStart = true;
    public bool showDebugLogs = false;

    public enum PixelFormat { RGB24, RGBA32 }

    // Runtime data
    private WebCamTexture webCamTexture;
    private bool isStreaming = false;
    private WebCamDevice[] devices;
    private int frameCounter = 0;

    // Shared memory objects
    private MemoryMappedFile mmf;
    private MemoryMappedViewAccessor accessor;
    private Mutex mutex;
    private int frameSizeBytes;
    private byte[] pixelBuffer;
    private Texture2D readbackTexture;
    private bool asyncReadbackPending = false;
    private int lastFrameWidth, lastFrameHeight;

    // Header structure (fixed size)
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct FrameHeader
    {
        public int width;
        public int height;
        public int pixelFormat; // 0 = RGB24, 1 = RGBA32
        public int bytesPerPixel;
        public int stride;
        public long timestampTicks;
    }

    public bool IsStreaming => isStreaming;
    public WebCamTexture CameraTexture => webCamTexture;
    public WebCamDevice[] AvailableDevices => devices;
    public string CurrentCameraName => (devices != null && cameraIndex >= 0 && cameraIndex < devices.Length) ? devices[cameraIndex].name : "None";

    #region Unity Lifecycle
    private void Start()
    {
        RefreshCameraList();
        if (autoStart)
            StartCamera();
    }

    private void OnEnable()
    {
        if (autoStart && !isStreaming)
            StartCamera();
    }

    private void OnDisable()
    {
        StopCamera();
    }

    private void OnDestroy()
    {
        StopCamera();
        if (targetRenderTexture != null && targetRenderTexture.IsCreated())
            targetRenderTexture.Release();
        if (readbackTexture != null)
            Destroy(readbackTexture);
    }

    private void Update()
    {
        if (!isStreaming || webCamTexture == null || !webCamTexture.isPlaying)
            return;

        // Update RenderTexture if assigned
        if (targetRenderTexture != null && webCamTexture.didUpdateThisFrame)
            Graphics.Blit(webCamTexture, targetRenderTexture);

        // Publish to shared memory
        if (publishToSharedMemory && (updateEveryNFrames <= 1 || (frameCounter++ % updateEveryNFrames == 0)))
        {
            PublishToSharedMemory();
        }
    }
    #endregion

    #region Public API
    public void RefreshCameraList()
    {
        devices = WebCamTexture.devices;
        if (showDebugLogs)
            Debug.Log($"[CameraDriver] Found {devices.Length} cameras.");
    }

    public void StartCamera()
    {
        if (isStreaming) return;
        if (devices == null || devices.Length == 0)
        {
            Debug.LogError("[CameraDriver] No camera devices found.");
            return;
        }
        if (cameraIndex < 0 || cameraIndex >= devices.Length)
        {
            Debug.LogError($"[CameraDriver] Invalid camera index {cameraIndex}.");
            return;
        }

        string deviceName = devices[cameraIndex].name;
        if (showDebugLogs)
            Debug.Log($"[CameraDriver] Starting camera: {deviceName} ({requestedWidth}x{requestedHeight} @ {requestedFPS} FPS)");

        webCamTexture = new WebCamTexture(deviceName, requestedWidth, requestedHeight, requestedFPS);
        webCamTexture.Play();
        isStreaming = true;

        // Prepare for asynchronous readback if needed
        if (useAsyncReadback && SystemInfo.supportsAsyncGPUReadback)
        {
            readbackTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        }

        StartCoroutine(WaitForCameraReady());

        // Initialize shared memory
        if (publishToSharedMemory)
            InitSharedMemory();
    }

    public void StopCamera()
    {
        if (webCamTexture != null)
        {
            if (webCamTexture.isPlaying)
                webCamTexture.Stop();
            Destroy(webCamTexture);
            webCamTexture = null;
        }
        isStreaming = false;
        CloseSharedMemory();
        if (showDebugLogs)
            Debug.Log("[CameraDriver] Camera stopped.");
    }

    public void SwitchCamera(int newIndex)
    {
        if (newIndex == cameraIndex && isStreaming) return;
        cameraIndex = newIndex;
        if (autoStart || isStreaming)
        {
            StopCamera();
            StartCamera();
        }
    }

    public WebCamTexture GetCameraTexture() => webCamTexture;
    public void AssignToRawImage(UnityEngine.UI.RawImage rawImage)
    {
        if (rawImage != null) rawImage.texture = webCamTexture;
    }
    public void AssignToMaterial(Material material, string texturePropertyName = "_MainTex")
    {
        if (material != null) material.SetTexture(texturePropertyName, webCamTexture);
    }
    public void SetTargetRenderTexture(RenderTexture rt) => targetRenderTexture = rt;
    #endregion

    #region Shared Memory Implementation
    private void InitSharedMemory()
    {
        int bytesPerPixel = (pixelFormat == PixelFormat.RGB24) ? 3 : 4;
        frameSizeBytes = requestedWidth * requestedHeight * bytesPerPixel;
        int totalSize = Marshal.SizeOf<FrameHeader>() + frameSizeBytes;

        try
        {
            // Create or open existing named mutex
            mutex = new Mutex(false, sharedMemoryName + "_Mutex");
            // Create memory mapped file (size fixed)
            mmf = MemoryMappedFile.CreateOrOpen(sharedMemoryName, totalSize);
            accessor = mmf.CreateViewAccessor(0, totalSize);
            pixelBuffer = new byte[frameSizeBytes];

            // Write initial header
            WriteHeader(requestedWidth, requestedHeight, bytesPerPixel);

            if (showDebugLogs)
                Debug.Log($"[CameraDriver] Shared memory '{sharedMemoryName}' created, size {totalSize} bytes.");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[CameraDriver] Failed to initialize shared memory: {e.Message}");
            publishToSharedMemory = false;
        }
    }

    private void CloseSharedMemory()
    {
        accessor?.Dispose();
        mmf?.Dispose();
        mutex?.Dispose();
        accessor = null;
        mmf = null;
        mutex = null;
        pixelBuffer = null;
    }

    private void WriteHeader(int width, int height, int bytesPerPixel)
    {
        if (accessor == null) return;
        FrameHeader header = new FrameHeader
        {
            width = width,
            height = height,
            pixelFormat = (pixelFormat == PixelFormat.RGB24) ? 0 : 1,
            bytesPerPixel = bytesPerPixel,
            stride = width * bytesPerPixel,
            timestampTicks = System.DateTime.UtcNow.Ticks
        };
        accessor.Write(0, ref header);
    }

    private void PublishToSharedMemory()
    {
        if (accessor == null || pixelBuffer == null || webCamTexture == null || !webCamTexture.isPlaying)
            return;

        // Use AsyncGPUReadback if supported, otherwise fallback to synchronous ReadPixels
        if (useAsyncReadback && SystemInfo.supportsAsyncGPUReadback && targetRenderTexture != null)
        {
            if (!asyncReadbackPending)
            {
                asyncReadbackPending = true;
                AsyncGPUReadback.Request(targetRenderTexture, 0, TextureFormat.RGBA32, OnAsyncReadbackComplete);
            }
        }
        else
        {
            // Synchronous path – slower but always works
            CopyTextureToBufferSynchronous();
        }
    }

    private void CopyTextureToBufferSynchronous()
    {
        if (webCamTexture == null || !webCamTexture.isPlaying) return;

        Color32[] pixels;
        int width, height;

        if (targetRenderTexture != null)
        {
            // Read from RenderTexture into a Texture2D
            RenderTexture.active = targetRenderTexture;
            if (readbackTexture == null || readbackTexture.width != targetRenderTexture.width || readbackTexture.height != targetRenderTexture.height)
            {
                if (readbackTexture != null) Destroy(readbackTexture);
                readbackTexture = new Texture2D(targetRenderTexture.width, targetRenderTexture.height, TextureFormat.RGBA32, false);
            }
            readbackTexture.ReadPixels(new Rect(0, 0, targetRenderTexture.width, targetRenderTexture.height), 0, 0);
            readbackTexture.Apply();
            pixels = readbackTexture.GetPixels32();
            width = readbackTexture.width;
            height = readbackTexture.height;
            RenderTexture.active = null;
        }
        else
        {
            // Use WebCamTexture directly
            pixels = webCamTexture.GetPixels32();
            width = webCamTexture.width;
            height = webCamTexture.height;
        }

        int bytesPerPixel = (pixelFormat == PixelFormat.RGB24) ? 3 : 4;
        int stride = width * bytesPerPixel;
        byte[] rawData = new byte[width * height * bytesPerPixel];

        for (int i = 0; i < pixels.Length; i++)
        {
            int destIndex = i * bytesPerPixel;
            rawData[destIndex] = pixels[i].r;
            rawData[destIndex + 1] = pixels[i].g;
            rawData[destIndex + 2] = pixels[i].b;
            if (bytesPerPixel == 4)
                rawData[destIndex + 3] = pixels[i].a;
        }

        WriteToSharedMemory(rawData, width, height, bytesPerPixel, stride);
    }

    private void WriteToSharedMemory(byte[] rawData, int width, int height, int bytesPerPixel, int stride)
    {
        try
        {
            bool gotMutex = mutex.WaitOne(10);
            if (gotMutex)
            {
                var header = new FrameHeader
                {
                    width = width,
                    height = height,
                    pixelFormat = (pixelFormat == PixelFormat.RGB24) ? 0 : 1,
                    bytesPerPixel = bytesPerPixel,
                    stride = stride,
                    timestampTicks = System.DateTime.UtcNow.Ticks
                };
                accessor.Write(0, ref header);
                accessor.WriteArray(Marshal.SizeOf<FrameHeader>(), rawData, 0, rawData.Length);
                mutex.ReleaseMutex();
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[CameraDriver] Shared memory write error: {e.Message}");
        }
    }

    private void OnAsyncReadbackComplete(AsyncGPUReadbackRequest request)
    {
        asyncReadbackPending = false;
        if (request.hasError || !isStreaming)
            return;

        // Convert from RGBA32 to desired pixel format
        int bytesPerPixel = (pixelFormat == PixelFormat.RGB24) ? 3 : 4;
        int width = targetRenderTexture.width;
        int height = targetRenderTexture.height;
        int requiredSize = width * height * bytesPerPixel;

        // If using RGBA32 and we need RGB24, convert; otherwise copy directly
        byte[] finalData;
        if (pixelFormat == PixelFormat.RGBA32)
        {
            finalData = request.GetData<byte>().ToArray();
        }
        else // RGB24 – drop alpha channel
        {
            var rgba = request.GetData<byte>().ToArray();
            finalData = new byte[width * height * 3];
            for (int i = 0, j = 0; i < rgba.Length; i += 4, j += 3)
            {
                finalData[j] = rgba[i];
                finalData[j + 1] = rgba[i + 1];
                finalData[j + 2] = rgba[i + 2];
            }
        }

        // Write to shared memory
        try
        {
            bool gotMutex = mutex.WaitOne(5);
            if (gotMutex)
            {
                var header = new FrameHeader
                {
                    width = width,
                    height = height,
                    pixelFormat = (pixelFormat == PixelFormat.RGB24) ? 0 : 1,
                    bytesPerPixel = bytesPerPixel,
                    stride = width * bytesPerPixel,
                    timestampTicks = System.DateTime.UtcNow.Ticks
                };
                accessor.Write(0, ref header);
                accessor.WriteArray(Marshal.SizeOf<FrameHeader>(), finalData, 0, finalData.Length);
                mutex.ReleaseMutex();
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[CameraDriver] Async shared memory write error: {e.Message}");
        }
    }
    #endregion

    #region Private Helpers
    private IEnumerator WaitForCameraReady()
    {
        while (webCamTexture != null && webCamTexture.width < 100)
            yield return null;
        if (webCamTexture != null && showDebugLogs)
            Debug.Log($"[CameraDriver] Camera ready: {webCamTexture.width}x{webCamTexture.height}");
        // Update header dimensions if different from requested
        if (publishToSharedMemory && webCamTexture != null && (webCamTexture.width != requestedWidth || webCamTexture.height != requestedHeight))
        {
            requestedWidth = webCamTexture.width;
            requestedHeight = webCamTexture.height;
            InitSharedMemory(); // reinitialize with correct size
        }
    }

    [UnityEngine.ContextMenu("Log Camera List")]
    private void LogCameraList()
    {
        RefreshCameraList();
        for (int i = 0; i < devices.Length; i++)
            Debug.Log($"[CameraDriver] Camera {i}: {devices[i].name}");
    }

    [UnityEngine.ContextMenu("Restart Camera")]
    private void RestartCamera()
    {
        StopCamera();
        StartCamera();
    }
    #endregion
}