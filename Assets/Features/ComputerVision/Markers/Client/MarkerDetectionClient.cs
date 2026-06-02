using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;

namespace TruOS.Features.ComputerVision.Markers
{
    /// <summary>
    /// Pixel-space detection result for a single ArUco marker.
    /// </summary>
    [Serializable]
    public struct MarkerData
    {
        public int Id;
        public float PixelX;
        public float PixelY;
        public float RotationDeg;
        public float WidthPx;
        public float HeightPx;
    }

    /// <summary>
    /// Connects to the Python ArUco detection server via TCP and exposes
    /// real-time marker detections to the rest of the scene.
    ///
    /// Add this component to any GameObject. Subscribe to <see cref="OnMarkersDetected"/>
    /// or poll <see cref="LatestMarkers"/> from any MonoBehaviour.
    /// </summary>
    public class MarkerDetectionClient : MonoBehaviour
    {
        [Header("Server")]
        public string serverHost = "127.0.0.1";
        public int serverPort = 5050;
        [Tooltip("Seconds between reconnection attempts after a drop.")]
        public float reconnectDelay = 2f;
        public bool autoConnect = true;

        /// <summary>Fired on the Unity main thread every time a new detection arrives.</summary>
        public event Action<IReadOnlyList<MarkerData>> OnMarkersDetected;

        /// <summary>The most recent detection result. Safe to read from any MonoBehaviour.Update().</summary>
        public IReadOnlyList<MarkerData> LatestMarkers => _latestMarkers;

        public bool IsConnected => _connected;

        private volatile bool _connected;
        private volatile TcpClient _client;
        private Thread _receiveThread;
        private bool _running;

        // Single-slot mailbox: receive thread writes, Update() drains.
        private List<MarkerData> _pendingMarkers;
        private readonly object _pendingLock = new object();

        private IReadOnlyList<MarkerData> _latestMarkers = new List<MarkerData>();

        private void Start()
        {
            if (autoConnect)
                Connect();
        }

        private void OnDestroy()
        {
            Disconnect();
        }

        private void Update()
        {
            List<MarkerData> pending;
            lock (_pendingLock)
            {
                pending = _pendingMarkers;
                _pendingMarkers = null;
            }

            if (pending == null)
                return;

            _latestMarkers = pending;
            OnMarkersDetected?.Invoke(pending);
        }

        public void Connect()
        {
            if (_running) return;
            _running = true;
            _receiveThread = new Thread(ReceiveLoop)
            {
                IsBackground = true,
                Name = "ArukoReceive"
            };
            _receiveThread.Start();
        }

        public void Disconnect()
        {
            _running = false;
            _client?.Close();
            _receiveThread?.Join(500);
            _connected = false;
        }

        private void ReceiveLoop()
        {
            while (_running)
            {
                TcpClient client = null;
                try
                {
                    client = new TcpClient();
                    _client = client;
                    client.Connect(serverHost, serverPort);
                    _connected = true;
                    Debug.Log($"[ArukoDetectionClient] Connected to {serverHost}:{serverPort}");

                    using var reader = new StreamReader(client.GetStream());
                    while (_running)
                    {
                        string line = reader.ReadLine();
                        if (line == null) break; // server closed the connection
                        ParseAndDeliver(line);
                    }
                }
                catch (Exception e) when (_running)
                {
                    Debug.LogWarning($"[ArukoDetectionClient] {e.Message} — reconnecting in {reconnectDelay}s");
                }
                finally
                {
                    _connected = false;
                    client?.Close();
                    _client = null;
                }

                if (_running)
                    Thread.Sleep((int)(reconnectDelay * 1000));
            }
        }

        private void ParseAndDeliver(string json)
        {
            try
            {
                var payload = JsonUtility.FromJson<DetectionPayload>(json);
                if (payload?.markers == null) return;

                lock (_pendingLock)
                    _pendingMarkers = payload.markers;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[ArukoDetectionClient] Parse error: {e.Message}");
            }
        }

        [Serializable]
        private class DetectionPayload
        {
            public int frame;
            public long ts;
            public List<MarkerData> markers;
        }
    }
}