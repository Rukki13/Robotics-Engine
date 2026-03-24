using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Features.EtherNetIP
{
    /// <summary>
    /// Reads FANUC registers via EtherNet/IP explicit messaging.
    /// Polls numeric registers (R[]) and position registers (PR[]) on a background thread.
    ///
    /// FANUC CIP Class IDs:
    ///   0x6B - Numeric Registers (R[])
    ///   0x7C - Position Registers (PR[]) — Cartesian: X,Y,Z,W,P,R
    ///
    /// Attach to the same GameObject as EthernetIpClient.
    /// </summary>
    [RequireComponent(typeof(EthernetIpClient))]
    public class EthernetIpRegisterReader : MonoBehaviour
    {
        [Header("Polling")]
        [UnityEngine.Tooltip("How often to poll registers (seconds)")]
        public float pollInterval = 0.1f;

        [Header("Numeric Registers R[]")]
        [UnityEngine.Tooltip("Which R[] registers to read (1-based index)")]
        public int[] numericRegisterIds = { 1, 2, 3, 4, 5 };

        [Header("Position Registers PR[]")]
        [UnityEngine.Tooltip("Which PR[] registers to read (1-based index)")]
        public int[] positionRegisterIds = { 1 };

        [Header("Read Values (read-only)")]
        /// <summary> Latest values read from the registers. Updated on the polling thread, so may be slightly stale. </summary>
        public int[] numericValues;
        /// <summary>
        /// Latest values read from position registers. Updated on the polling thread, so may be slightly stale.
        /// </summary>
        public PositionRegister[] positionValues;

        [Header("Status")]
        /// <summary> Indicates whether the polling task is currently running.
        /// Note: This only reflects the local polling state, not the actual connection status. 
        /// Check EthernetIpClient.isConnected for that. 
        /// </summary>
        public bool isPolling;
        public string lastPollError;

        private EthernetIpClient _eip;
        private CancellationTokenSource _pollCts;
        private Task _pollTask;

        // FANUC CIP class IDs
        private const int CLASS_NUMERIC_REGISTER = 0x6B;
        private const int CLASS_POSITION_REGISTER = 0x7C;
        // Attribute 3 = data value for FANUC registers
        private const int ATTR_DATA = 3;

        #region Unity Lifecycle

        void Start()
        {
            _eip = GetComponent<EthernetIpClient>();
            numericValues = new int[numericRegisterIds.Length];
            positionValues = new PositionRegister[positionRegisterIds.Length];
        }

        void Update()
        {
            if (_eip.IsConnected && !isPolling)
            {
                StartPolling();
            }
            else if (!_eip.IsConnected && isPolling)
            {
                StopPolling();
            }
        }

        void OnDestroy()
        {
            StopPolling();
        }

        #endregion

        #region Private Methods

        private void StartPolling()
        {
            _pollCts = new CancellationTokenSource();
            var token = _pollCts.Token;
            isPolling = true;

            _pollTask = Task.Run(() =>
            {
                Debug.Log("[EIP] Register polling started");

                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        PollNumericRegisters();
                        PollPositionRegisters();
                        lastPollError = null;
                    }
                    catch (Exception ex)
                    {
                        lastPollError = ex.Message;
                        Debug.LogWarning($"[EIP] Poll error: {ex.Message}");
                    }

                    Task.Delay(Mathf.Max(10, (int)(pollInterval * 1000)), token).Wait(token);
                }
            }, token);
        }

        private void StopPolling()
        {
            _pollCts?.Cancel();
            _pollTask?.Wait(TimeSpan.FromSeconds(2));
            _pollTask = null;
            _pollCts?.Dispose();
            _pollCts = null;
            isPolling = false;
        }

        private void PollNumericRegisters()
        {
            for (int i = 0; i < numericRegisterIds.Length; i++)
            {
                byte[] data = _eip.GetAttributeSingle(CLASS_NUMERIC_REGISTER, numericRegisterIds[i], ATTR_DATA);
                if (data != null && data.Length >= 4)
                {
                    numericValues[i] = BitConverter.ToInt32(data, 0);
                }
            }
        }

        private void PollPositionRegisters()
        {
            for (int i = 0; i < positionRegisterIds.Length; i++)
            {
                byte[] data = _eip.GetAttributeSingle(CLASS_POSITION_REGISTER, positionRegisterIds[i], ATTR_DATA);
                if (data != null && data.Length >= 24)
                {
                    positionValues[i] = new PositionRegister
                    {
                        x = BitConverter.ToSingle(data, 0),
                        y = BitConverter.ToSingle(data, 4),
                        z = BitConverter.ToSingle(data, 8),
                        w = BitConverter.ToSingle(data, 12),
                        p = BitConverter.ToSingle(data, 16),
                        r = BitConverter.ToSingle(data, 20),
                    };
                }
            }
        }

        #endregion

        #region Data Types

        [Serializable]
        public struct PositionRegister
        {
            public float x, y, z;    // mm
            public float w, p, r;    // degrees

            public override string ToString() =>
                $"({x:F2}, {y:F2}, {z:F2}) / ({w:F2}, {p:F2}, {r:F2})";
        }

        #endregion
    }
}