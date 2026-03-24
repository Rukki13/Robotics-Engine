using System;
using System.Threading;
using System.Threading.Tasks;
using Sres.Net.EEIP;
using UnityEngine;

namespace Features.EtherNetIP
{
    /// <summary>
    /// Base EtherNet/IP client that manages connection lifecycle on a background thread.
    /// Supports both explicit messaging (on-demand register reads/writes) and
    /// implicit messaging (cyclic I/O exchange).
    /// </summary>
    public class EthernetIpClient : MonoBehaviour
    {
        [Header("Connection")]
        public string DeviceIp = "192.168.12.183";

        [Header("Status (read-only)")]
        public bool IsConnected;
        public string LastError;

        private EEIPClient _client;
        private readonly object _lock = new();
        private CancellationTokenSource _cts;
        private Task _connectionTask;

        /// <summary>
        /// The underlying EEIP client. Use inside lock(_lock) for thread safety.
        /// </summary>
        public EEIPClient Client => _client;
        public object Lock => _lock;

        #region Unity Lifecycle

        void Start()
        {
            Connect();
        }

        void OnDestroy()
        {
            Disconnect();
        }

        #endregion

        #region Public Methods

        public void Connect()
        {
            Disconnect();

            _cts = new CancellationTokenSource();
            var token = _cts.Token;

            _connectionTask = Task.Run(() =>
            {
                try
                {
                    Debug.Log($"[EIP] Connecting to {DeviceIp}...");
                    var client = new EEIPClient();
                    client.IPAddress = DeviceIp;
                    client.RegisterSession();

                    lock (_lock)
                    {
                        _client = client;
                    }

                    IsConnected = true;
                    LastError = null;
                    Debug.Log($"[EIP] Connected to {DeviceIp}");
                }
                catch (Exception ex)
                {
                    IsConnected = false;
                    LastError = ex.Message;
                    Debug.LogError($"[EIP] Connection failed: {ex.Message}");
                }
            }, token);
        }

        public void Disconnect()
        {
            _cts?.Cancel();

            if (_connectionTask != null)
            {
                _connectionTask.Wait(TimeSpan.FromSeconds(3));
                _connectionTask = null;
            }

            _cts?.Dispose();
            _cts = null;

            lock (_lock)
            {
                if (_client != null)
                {
                    try
                    {
                        _client.UnRegisterSession();
                        Debug.Log("[EIP] Disconnected.");
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[EIP] Disconnect error: {ex.Message}");
                    }
                    _client = null;
                }
            }

            IsConnected = false;
        }

        /// <summary>
        /// Read a single CIP attribute. Thread-safe.
        /// </summary>
        public byte[] GetAttributeSingle(int classId, int instanceId, int attributeId)
        {
            lock (_lock)
            {
                if (_client == null) return null;
                return _client.GetAttributeSingle(classId, instanceId, attributeId);
            }
        }

        /// <summary>
        /// Write a single CIP attribute. Thread-safe.
        /// </summary>
        public void SetAttributeSingle(int classId, int instanceId, int attributeId, byte[] data)
        {
            lock (_lock)
            {
                if (_client == null) return;
                _client.SetAttributeSingle(classId, instanceId, attributeId, data);
            }
        }

        /// <summary>
        /// Read all attributes of a CIP object instance. Thread-safe.
        /// </summary>
        public byte[] GetAttributeAll(int classId, int instanceId)
        {
            lock (_lock)
            {
                if (_client == null) return null;
                return _client.GetAttributeAll(classId, instanceId);
            }
        }
        
        #endregion
    }
}