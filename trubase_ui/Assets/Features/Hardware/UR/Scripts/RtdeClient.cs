using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace TruOS.Features.Hardware.UniversalRobots
{
    public class RtdeClient
    {
        private readonly RtdeRequestableData[] _requestedData;
        private RtdeDataType[] _requestedDataTypes;

        public bool[] BoolData => _boolData;
        public byte[] Uint8Data => _uint8Data;
        public uint[] Uint32Data => _uint32Data;
        public ulong[] Uint64Data => _uint64Data;
        public int[] Int32Data => _int32Data;
        public double[] DoubleData => _doubleData;

        private bool[] _boolData;
        private byte[] _uint8Data;
        private uint[] _uint32Data;
        private ulong[] _uint64Data;
        private int[] _int32Data;
        private double[] _doubleData;

        public readonly Dictionary<RtdeRequestableData, RtdeDataLocation> requestToTypeAndIndexMap = new();

        private Task rtdeTask = null;
        private CancellationTokenSource rtdeCancel = null;
        private Task connectionTask = null;
        private CancellationTokenSource connectionCancel = null;

        private readonly IPEndPoint _rtdeEndpoint;
        private Socket connection;

        public bool connected = false;

        private readonly RtdeInputVariable[] _inputVariables;
        private byte inputRecipeId;
        private bool inputReady;
        private byte[] inputDataBuffer;
        private Dictionary<RtdeInputVariable, int> _inputOffsets;
        private readonly object sendLock = new();

        public RtdeClient(IPAddress urIp, RtdeRequestableData[] requestedData, RtdeInputVariable[] inputVariables = null, int rtdePort = 30004)
        {
            _rtdeEndpoint = new IPEndPoint(urIp, rtdePort);
            this._requestedData = requestedData;
            this._inputVariables = inputVariables;
        }

        public void StartClient()
        {
            Debug.Log($"Starting RTDE ({_rtdeEndpoint.Address}) client");
            MakeConnection().Wait();
            if (connectionTask.IsFaulted || connectionTask.IsCanceled)
            {
                return;
            }

            byte[] buffer = new byte[1024];
            try
            {
                GetUrControlVersion rtdeMessage = new();
                connection.Send(rtdeMessage.ToBytes());

                connection.Receive(buffer);

                GetUrControlVersionResponse controlVersion = new(buffer);
                Debug.Log($"UR Version (RTDE {_rtdeEndpoint.Address}): {controlVersion.major}.{controlVersion.minor}.{controlVersion.bugfix}.{controlVersion.build}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"Problem setting up RTDE ({_rtdeEndpoint.Address}): {ex}");
                return;
            }

            try
            {
                RequestProtocolVersion rtdeMessage = new(2);
                connection.Send(rtdeMessage.ToBytes());

                connection.Receive(buffer);

                RequestProtocolVersionResponse protocolRequest = new(buffer);
                Debug.Log($"UR Protocol set to 2 (RTDE {_rtdeEndpoint.Address}): {protocolRequest.accepted == 1}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"Problem setting up RTDE ({_rtdeEndpoint.Address}): {ex}");
                return;
            }

            try
            {
                string setupMessageString = string.Join(",", _requestedData);
                Debug.Log($"Setting RTDE ({_rtdeEndpoint.Address}) up for \"{setupMessageString}\"");

                // The frequency of messages is set here in the first parameter (in Hz).
                // Maximum: 500 Hz (e-Series) / 125 Hz (CB-series)
                ControlPackageSetupOutputsV2 setupMessage = new(125, setupMessageString);

                byte[] bts = setupMessage.ToBytes();
                connection.Send(bts);

                connection.Receive(buffer);

                ControlPackageSetupOutputsResponseV2 setupResponse = new(buffer);
                _requestedDataTypes = RequestedDataTypesFromString(setupResponse.variableTypes, out RtdeRequestableData[] rejects);
                Debug.Log($"RTDE ({_rtdeEndpoint.Address}) responded with data types: {setupResponse.variableTypes}. There were {rejects.Length} rejects.");

                if (rejects.Length > 0)
                {
                    // If the RTDE server rejects a data request, it will not start.
                    Debug.LogError($"RTDE server rejected the following data requests: {string.Join(", ", rejects.Select(x => x.ToString()))}");
                    StopClient();
                    return;
                }

                if (_inputVariables != null)
                    SetupInputRecipe(buffer);

                ControlPackageStart startMessage = new();
                connection.Send(startMessage.ToBytes());

                connection.Receive(buffer);
                ControlPackageStartResponse startResponse = new(buffer);
                if (startResponse.accepted == 1)
                {
                    Debug.Log($"RTDE ({_rtdeEndpoint.Address}) started.");
                }
                else
                {
                    Debug.Log($"RTDE ({_rtdeEndpoint.Address}) does not want to start.");
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"Problem setting up RTDE ({_rtdeEndpoint.Address}): {ex}");
                return;
            }

            StartRtdeTask();
        }

        public void StopClient()
        {
            StopRtdeTask();
            StopConnecting();
        }

        public void SetInputDouble(RtdeInputVariable variable, double value)
        {
            if (!inputReady || _inputOffsets == null || !_inputOffsets.TryGetValue(variable, out int off)) return;
            long bits = BitConverter.DoubleToInt64Bits(value);
            for (int i = 0; i < 8; i++)
                inputDataBuffer[off + i] = (byte)(bits >> (56 - i * 8));
        }

        public void SetInputInt(RtdeInputVariable variable, int value)
        {
            if (!inputReady || _inputOffsets == null || !_inputOffsets.TryGetValue(variable, out int off)) return;
            inputDataBuffer[off]     = (byte)(value >> 24);
            inputDataBuffer[off + 1] = (byte)(value >> 16);
            inputDataBuffer[off + 2] = (byte)(value >> 8);
            inputDataBuffer[off + 3] = (byte)(value & 0xFF);
        }

        public void SendInputPacket()
        {
            if (!inputReady || connection == null || inputDataBuffer == null)
            {
                Debug.LogWarning($"RTDE ({_rtdeEndpoint.Address}): SendInputPacket skipped — inputReady={inputReady}");
                return;
            }
            ushort totalSize = (ushort)(4 + inputDataBuffer.Length);
            byte[] packet = new byte[totalSize];
            packet[0] = (byte)(totalSize >> 8);
            packet[1] = (byte)(totalSize & 0xFF);
            packet[2] = (byte)RtdePackageType.RTDE_DATA_PACKAGE;
            packet[3] = inputRecipeId;
            Buffer.BlockCopy(inputDataBuffer, 0, packet, 4, inputDataBuffer.Length);
            lock (sendLock)
            {
                try { connection.Send(packet); }
                catch (Exception ex) { Debug.LogError($"RTDE ({_rtdeEndpoint.Address}): SendInputPacket failed: {ex.Message}"); }
            }
        }

        private void SetupInputRecipe(byte[] buffer)
        {
            string variableList = string.Join(",", _inputVariables.Select(v => v.ToString()));
            byte[] nameBytes = System.Text.Encoding.ASCII.GetBytes(variableList);
            ushort size = (ushort)(3 + nameBytes.Length);
            byte[] packet = new byte[size];
            packet[0] = (byte)(size >> 8);
            packet[1] = (byte)(size & 0xFF);
            packet[2] = (byte)RtdePackageType.RTDE_CONTROL_PACKAGE_SETUP_INPUTS;
            Buffer.BlockCopy(nameBytes, 0, packet, 3, nameBytes.Length);
            connection.Send(packet);

            connection.Receive(buffer);
            ushort respSize = (ushort)((buffer[0] << 8) | buffer[1]);
            inputRecipeId = buffer[3];
            string types = respSize > 4 ? System.Text.Encoding.ASCII.GetString(buffer, 4, respSize - 4).Trim('\0') : string.Empty;

            if (types.Contains("NOT_FOUND") || types.Contains("IN_USE"))
            {
                Debug.LogError($"RTDE ({_rtdeEndpoint.Address}): Input recipe rejected: {types}");
                return;
            }

            string[] typeTokens = types.Split(',');
            _inputOffsets = new();
            int byteOffset = 0;
            for (int i = 0; i < typeTokens.Length; i++)
            {
                _inputOffsets[_inputVariables[i]] = byteOffset;
                string t = typeTokens[i].Trim();
                if (t == "DOUBLE") byteOffset += 8;
                else if (t == "INT32" || t == "UINT32") byteOffset += 4;
                else if (t == "BOOL" || t == "UINT8") byteOffset += 1;
                else byteOffset += 8;
            }
            inputDataBuffer = new byte[byteOffset];
            inputReady = true;
            Debug.Log($"RTDE ({_rtdeEndpoint.Address}): Input recipe ready — id={inputRecipeId}, types={types}, fields={typeTokens.Length}");
        }

        private void StartRtdeTask()
        {
            rtdeCancel = new();
            CancellationToken token = rtdeCancel.Token;

            rtdeTask = Task.Run(() =>
            {
                Debug.Log($"Starting RTDE ({_rtdeEndpoint.Address}) task");

                RtdeDataPackage.Automatic rtdeData = new(_requestedDataTypes);
                _boolData = rtdeData.boolData;
                _uint8Data = rtdeData.uint8Data;
                _uint32Data = rtdeData.uint32Data;
                _uint64Data = rtdeData.uint64Data;
                _int32Data = rtdeData.int32Data;
                _doubleData = rtdeData.doubleData;

                byte[] buffer = new byte[65535];

                if (!FindDataStorageLocations())
                {
                    return;
                }

                List<byte> byteBuffer = new();
                int countNoConnection = 0;
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        int received = connection.Receive(buffer);

                        if (received > 0)
                        {
                            byte[] recv = new byte[received];
                            Array.Copy(buffer, recv, received);
                            byteBuffer.AddRange(recv);

                            while (byteBuffer.Count >= rtdeData.contentSize + RtdeMessage.headerSize)
                            {
                                byte[] message = new byte[rtdeData.contentSize + RtdeMessage.headerSize];
                                Array.Copy(byteBuffer.ToArray(), message, message.Length);
                                byteBuffer.RemoveRange(0, message.Length);

                                rtdeData.SetData(message);
                                connected = true;
                            }
                        }
                        else
                        {
                            connected = false;
                            byteBuffer.Clear();
                            Debug.Log($"RTDE ({_rtdeEndpoint.Address}) disconnected");
                            MakeConnection().Wait();
                        }
                        countNoConnection = 0;
                    }
                    catch (SocketException sockEx)
                    {
                        // The message "A blocking operation was interrupted by a call to WSACancelBlockingCall." when
                        // disconnecting is normal.
                        if (!(token.IsCancellationRequested
                              && sockEx.Message.Contains("A blocking operation was interrupted by a call to WSACancelBlockingCall.")))
                        {
                            countNoConnection++;

                            Debug.LogWarning($"RTDE ({_rtdeEndpoint.Address}) problem: {sockEx}");
                            MakeConnection().Wait();
                            if (countNoConnection > 2)
                            {
                                Debug.LogError($"RTDE ({_rtdeEndpoint.Address}) socket error: {sockEx}");
                                connected = false;
                            }
                        }
                    }
                    catch (ArgumentException arg)
                    {
                        connected = false;
                        Debug.LogError(arg.Message);
                    }
                }
                connected = false;
                Debug.Log($"Stopped RTDE ({_rtdeEndpoint.Address}) task");
            }, token);
        }

        private void StopRtdeTask()
        {
            rtdeCancel?.Cancel();

            if (rtdeTask != null)
            {
                bool success = rtdeTask.Wait(TimeSpan.FromMilliseconds(1500));
                if (!success)
                {
                    Debug.LogError($"RTDE ({_rtdeEndpoint.Address}) task did not finish.");
                }
                rtdeTask = null;
            }

            rtdeCancel?.Dispose();
            rtdeCancel = null;
        }

        private void StopConnecting()
        {
            connectionCancel?.Cancel();

            if (connectionTask != null)
            {
                bool success = connectionTask.Wait(TimeSpan.FromMilliseconds(1000));
                if (!success)
                {
                    Debug.LogError($"Connection task for RTDE ({_rtdeEndpoint.Address}) did not finish.");
                }
                connectionTask = null;
            }

            try
            {
                connection?.Close();
            }
            catch
            { }

            connectionCancel?.Dispose();
            connectionCancel = null;
        }

        private Task MakeConnection()
        {
            StopConnecting();

            connectionCancel = new();
            CancellationToken token = connectionCancel.Token;

            connectionTask = Task.Run(() =>
            {
                Socket newConnection = new(_rtdeEndpoint.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                newConnection.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, 1);
                newConnection.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.NoDelay, 1);
                newConnection.SendTimeout = 3000;
                newConnection.ReceiveTimeout = 3000;

                Debug.Log($"RTDE ({_rtdeEndpoint.Address}): Trying to connect to {_rtdeEndpoint}");
                Task connectTask = Task.Run(() => { newConnection.Connect(_rtdeEndpoint); }, token);

                while (!connectTask.IsCompleted)
                {
                    if (token.IsCancellationRequested)
                    {
                        try { newConnection.Close(); } catch { }
                        return;
                    }
                    Task.Delay(TimeSpan.FromMilliseconds(100)).Wait();
                }

                if (connectTask.Exception != null)
                {
                    string exString = $"RTDE ({_rtdeEndpoint.Address}): Connection Error: ";

                    foreach (Exception ex in connectTask.Exception.Flatten().InnerExceptions)
                    {
                        exString += ex.Message + " --- ";
                    }

                    Debug.LogError(exString);
                    try { newConnection.Close(); } catch { }
                }
                else
                {
                    connection = newConnection;
                    Debug.Log($"RTDE ({_rtdeEndpoint.Address}): Connected to {_rtdeEndpoint}");
                }
            }, token);

            return connectionTask;
        }

        private RtdeDataType[] RequestedDataTypesFromString(string rtdeSetupResponse, out RtdeRequestableData[] rejected)
        {
            List<RtdeDataType> result = new();
            List<RtdeRequestableData> rejects = new();
            string[] rtdeSetupResponseSplit = rtdeSetupResponse.Split(',');

            for (int i = 0; i < rtdeSetupResponseSplit.Length; i++)
            {
                string current = rtdeSetupResponseSplit[i];
                if (current == RtdeDataType.BOOL.ToString()) { result.Add(RtdeDataType.BOOL); }
                else if (current == RtdeDataType.UINT8.ToString()) { result.Add(RtdeDataType.UINT8); }
                else if (current == RtdeDataType.UINT32.ToString()) { result.Add(RtdeDataType.UINT32); }
                else if (current == RtdeDataType.UINT64.ToString()) { result.Add(RtdeDataType.UINT64); }
                else if (current == RtdeDataType.INT32.ToString()) { result.Add(RtdeDataType.INT32); }
                else if (current == RtdeDataType.DOUBLE.ToString()) { result.Add(RtdeDataType.DOUBLE); }
                else if (current == RtdeDataType.VECTOR3D.ToString()) { result.Add(RtdeDataType.VECTOR3D); }
                else if (current == RtdeDataType.VECTOR6D.ToString()) { result.Add(RtdeDataType.VECTOR6D); }
                else if (current == RtdeDataType.VECTOR6INT32.ToString()) { result.Add(RtdeDataType.VECTOR6INT32); }
                else if (current == RtdeDataType.VECTOR6UINT32.ToString()) { result.Add(RtdeDataType.VECTOR6UINT32); }
                else if (current == RtdeDataType.STRING.ToString()) { result.Add(RtdeDataType.STRING); }
                else
                {
                    rejects.Add(_requestedData[i]);
                    Debug.LogError($"RTDE ({_rtdeEndpoint.Address}) Server did not recognize data request {_requestedData[i]}.");
                }
            }

            rejected = rejects.ToArray();
            return result.ToArray();
        }

        private bool FindDataStorageLocations()
        {
            if (_requestedData.Length != _requestedDataTypes.Length)
            {
                Debug.LogError($"Something went wrong with the RTDE ({_rtdeEndpoint.Address}) request. Getting data from UR probably does not work.");
                return false;
            }

            int boolIdx = 0;
            int byteIdx = 0;
            int uintIdx = 0;
            int ulongIdx = 0;
            int intIdx = 0;
            int doubleIdx = 0;

            for (int i = 0; i < _requestedData.Length; i++)
            {
                RtdeRequestableData data = _requestedData[i];
                RtdeDataType type = _requestedDataTypes[i];

                switch (type)
                {
                    case RtdeDataType.BOOL:
                        requestToTypeAndIndexMap.Add(data, new RtdeDataLocation(type, boolIdx));
                        boolIdx++;
                        break;
                    case RtdeDataType.UINT8:
                        requestToTypeAndIndexMap.Add(data, new RtdeDataLocation(type, byteIdx));
                        byteIdx++;
                        break;
                    case RtdeDataType.UINT32:
                        requestToTypeAndIndexMap.Add(data, new RtdeDataLocation(type, uintIdx));
                        uintIdx++;
                        break;
                    case RtdeDataType.UINT64:
                        requestToTypeAndIndexMap.Add(data, new RtdeDataLocation(type, ulongIdx));
                        ulongIdx++;
                        break;
                    case RtdeDataType.INT32:
                        requestToTypeAndIndexMap.Add(data, new RtdeDataLocation(type, intIdx));
                        intIdx++;
                        break;
                    case RtdeDataType.DOUBLE:
                        requestToTypeAndIndexMap.Add(data, new RtdeDataLocation(type, doubleIdx));
                        doubleIdx++;
                        break;
                    case RtdeDataType.VECTOR3D:
                        requestToTypeAndIndexMap.Add(data, new RtdeDataLocation(type, doubleIdx));
                        doubleIdx += 3;
                        break;
                    case RtdeDataType.VECTOR6D:
                        requestToTypeAndIndexMap.Add(data, new RtdeDataLocation(type, doubleIdx));
                        doubleIdx += 6;
                        break;
                    case RtdeDataType.VECTOR6INT32:
                        requestToTypeAndIndexMap.Add(data, new RtdeDataLocation(type, intIdx));
                        intIdx += 6;
                        break;
                    case RtdeDataType.VECTOR6UINT32:
                        requestToTypeAndIndexMap.Add(data, new RtdeDataLocation(type, uintIdx));
                        uintIdx += 6;
                        break;
                    case RtdeDataType.STRING:
                        throw new ArgumentException($"Bad RTDE ({_rtdeEndpoint.Address}) data");
                    default:
                        throw new ArgumentException($"Bad RTDE ({_rtdeEndpoint.Address}) data");
                }
            }

            return true;
        }

        public readonly struct RtdeDataLocation
        {
            public readonly RtdeDataType type;
            public readonly int index;

            public RtdeDataLocation(RtdeDataType type, int index)
            {
                this.type = type;
                this.index = index;
            }
        }

        public enum RtdeRequestableData
        {
            // VECTOR6D
            actual_q,
            actual_qd,
            actual_TCP_pose,
            actual_TCP_speed,
            actual_TCP_force,
            // VECTOR3D
            elbow_position,
            elbow_velocity,
            // INT32
            robot_mode,
            safety_mode,
            safety_status,
            // UINT32
            runtime_state,
            robot_status_bits,
            safety_status_bits,
            // DOUBLE
            tcp_force_scalar,
            // UINT64
            actual_digital_input_bits,
            actual_digital_output_bits,
            // INT32 — written by TP program, read by Unity
            output_int_register_0,
            output_int_register_1,
            output_int_register_2,
            output_int_register_3,
            output_int_register_4,
            output_int_register_5,
            output_int_register_6,
            output_int_register_7,
            output_int_register_8,
            output_int_register_9,
            output_int_register_10,
            output_int_register_11,
            output_int_register_12,
            output_int_register_13,
            output_int_register_14,
            output_int_register_15,
            output_int_register_16,
            output_int_register_17,
            output_int_register_18,
            output_int_register_19,
            output_int_register_20,
            output_int_register_21,
            output_int_register_22,
            output_int_register_23,
            // DOUBLE — written by TP program, read by Unity
            output_double_register_0,
            output_double_register_1,
            output_double_register_2,
            output_double_register_3,
            output_double_register_4,
            output_double_register_5,
            output_double_register_6,
            output_double_register_7,
            output_double_register_8,
            output_double_register_9,
            output_double_register_10,
            output_double_register_11,
            output_double_register_12,
            output_double_register_13,
            output_double_register_14,
            output_double_register_15,
            output_double_register_16,
            output_double_register_17,
            output_double_register_18,
            output_double_register_19,
            output_double_register_20,
            output_double_register_21,
            output_double_register_22,
            output_double_register_23,
        }

        // Written by Unity, read by TP program
        public enum RtdeInputVariable
        {
            input_int_register_0,
            input_int_register_1,
            input_int_register_2,
            input_int_register_3,
            input_int_register_4,
            input_int_register_5,
            input_int_register_6,
            input_int_register_7,
            input_int_register_8,
            input_int_register_9,
            input_int_register_10,
            input_int_register_11,
            input_int_register_12,
            input_int_register_13,
            input_int_register_14,
            input_int_register_15,
            input_int_register_16,
            input_int_register_17,
            input_int_register_18,
            input_int_register_19,
            input_int_register_20,
            input_int_register_21,
            input_int_register_22,
            input_int_register_23,
            input_double_register_0,
            input_double_register_1,
            input_double_register_2,
            input_double_register_3,
            input_double_register_4,
            input_double_register_5,
            input_double_register_6,
            input_double_register_7,
            input_double_register_8,
            input_double_register_9,
            input_double_register_10,
            input_double_register_11,
            input_double_register_12,
            input_double_register_13,
            input_double_register_14,
            input_double_register_15,
            input_double_register_16,
            input_double_register_17,
            input_double_register_18,
            input_double_register_19,
            input_double_register_20,
            input_double_register_21,
            input_double_register_22,
            input_double_register_23,
        }
    }
    // Bits 0-3:  Is power on | Is program running | Is teach button pressed | Is power button pressed
    public readonly struct RobotStatus
    {
        public readonly uint bits;
        public readonly bool isPowerOn;
        public readonly bool isProgramRunning;
        public readonly bool isTeachButtonPressed;
        public readonly bool isPowerButtonPressed;

        public RobotStatus(uint bits)
        {
            this.bits = bits;
            isPowerOn = (bits & 1) == 1;
            isProgramRunning = (bits & 2) == 2;
            isTeachButtonPressed = (bits & 4) == 4;
            isPowerButtonPressed = (bits & 8) == 8;
        }

        public override string ToString()
        {
            return $"" +
                $"isPowerOn: {isPowerOn}" + " -- " +
                $"isProgramRunning: {isProgramRunning}" + " -- " +
                $"isTeachButtonPressed: {isTeachButtonPressed}" + " -- " +
                $"isPowerButtonPressed: {isPowerButtonPressed}" + " -- " +
                $"bits: {bits}" +
                $"";
        }
    }

    // Bits 0 - 10: Is normal mode | Is reduced mode | Is protective stopped | Is recovery mode | Is safeguard stopped | Is system emergency stopped | Is robot emergency stopped | Is emergency stopped | Is violation | Is fault | Is stopped due to safety
    public readonly struct SafetyStatus
    {
        public readonly uint bits;
        public readonly bool isNormalMode;
        public readonly bool isReducedMode;
        public readonly bool isProtectiveStopped;
        public readonly bool isRecoveryMode;
        public readonly bool isSafeguardStopped;
        public readonly bool isSystemEmergencyStopped;
        public readonly bool isRobotEmergencyStopped;
        public readonly bool isEmergencyStopped;
        public readonly bool isViolation;
        public readonly bool isFault;
        public readonly bool isStoppedDueToSafety;

        public SafetyStatus(uint bits)
        {
            this.bits = bits;
            isNormalMode = (bits & 1) == 1;
            isReducedMode = (bits & 2) == 2;
            isProtectiveStopped = (bits & 4) == 4;
            isRecoveryMode = (bits & 8) == 8;
            isSafeguardStopped = (bits & 16) == 16;
            isSystemEmergencyStopped = (bits & 32) == 32;
            isRobotEmergencyStopped = (bits & 64) == 64;
            isEmergencyStopped = (bits & 128) == 128;
            isViolation = (bits & 256) == 256;
            isFault = (bits & 512) == 512;
            isStoppedDueToSafety = (bits & 1024) == 1024;
        }

        public override string ToString()
        {
            return $"" +
                $"isNormalMode: {isNormalMode}" + " -- " +
                $"isReducedMode: {isReducedMode}" + " -- " +
                $"isProtectiveStopped: {isProtectiveStopped}" + " -- " +
                $"isRecoveryMode: {isRecoveryMode}" + " -- " +
                $"isSafeguardStopped: {isSafeguardStopped}" + " -- " +
                $"isSystemEmergencyStopped: {isSystemEmergencyStopped}" + " -- " +
                $"isRobotEmergencyStopped: {isRobotEmergencyStopped}" + " -- " +
                $"isEmergencyStopped: {isEmergencyStopped}" + " -- " +
                $"isViolation: {isViolation}" + " -- " +
                $"isFault: {isFault}" + " -- " +
                $"isStoppedDueToSafety: {isStoppedDueToSafety}" + " -- " +
                $"bits: {bits}" +
                $"";
        }
    }

    namespace TruExtensions
    {
        public static class ArraySegmentExtension
        {
            public static double SegmentElement(this ArraySegment<double> arraySegment, int index)
            {
                if (index >= arraySegment.Count)
                {
                    throw new ArgumentOutOfRangeException($"Max index: {arraySegment.Count}; Got: {index}");
                }

                return arraySegment.Array[arraySegment.Offset + index];
            }

            // Duplicates the ArraySegment<T>.ToArray method that is available in some .NET versions
            public static double[] GetAsArrayCopy(this ArraySegment<double> arraySegment)
            {
                double[] array = new double[arraySegment.Count];

                for (int i = 0; i < arraySegment.Count; i++)
                {
                    array[i] = arraySegment.Array[arraySegment.Offset + i];
                }

                return array;
            }
        }
    }
}