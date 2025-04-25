using System;
using System.Threading;
using System.Threading.Tasks;

using Peak.Can.Basic;
using TruCan;
using TruLogger;

namespace TruCanOpen
{
    public class CanOpenPeak : CanOpen
    {
        byte m_PcanHandle = 81;                    // Handle for PCAN hardware
        TPCANBaudrate m_Baudrate;                        // Baudrate
        //TPCANType m_HwType = TPCANType.PCAN_TYPE_ISA;   // Type of hardware
        public static bool Connected { get; private set; } = false;

        private Task receiveTask = null;
        private CancellationTokenSource receiveCancel = null;
        private readonly TimeSpan receiveTaskWait = TimeSpan.FromMilliseconds(100);
        private readonly string receiveTaskName = "Receive Task";

        private static event EventHandler<CanMessageArgs> CanMessageEvent;
        private TimeSpan responseWait = TimeSpan.FromMilliseconds(10);

        private static readonly object sendLock = new object();
        private static readonly object connectionLock = new object();

        public CanOpenPeak(CanBaudrate baudrate)
        {
            m_Baudrate = GetPCANBaudrate(baudrate);
        }

        public override Task<byte[]> CanOpenSdoRead(byte canOpenId, byte indexOne, byte indexTwo, byte subIndex)
        {
            return CanOpenSdoSendAndGetResponse(canOpenId, new byte[]
            { 0x40, indexTwo, indexOne, subIndex, 0, 0, 0, 0 });
        }

        public override Task<byte[]> CanOpenSdoWrite(byte canOpenId, byte indexOne, byte indexTwo, byte subIndex, byte[] data)
        {
            switch (data.Length)
            {
                case 1:
                    return CanOpenSdoSendAndGetResponse(canOpenId, new byte[]
                    { 0x2F, indexTwo, indexOne, subIndex, data[0], 0, 0, 0});
                case 2:
                    return CanOpenSdoSendAndGetResponse(canOpenId, new byte[]
                    { 0x2B, indexTwo, indexOne, subIndex, data[1], data[0], 0 ,0 });
                case 3:
                    return CanOpenSdoSendAndGetResponse(canOpenId, new byte[]
                    { 0x27, indexTwo, indexOne, subIndex, data[2], data[1], data[0], 0 });
                case 4:
                    return CanOpenSdoSendAndGetResponse(canOpenId, new byte[]
                    { 0x23, indexTwo, indexOne, subIndex, data[3], data[2], data[1], data[0] });
                default:
                    Logger.Error($"Invalid data array for SDO write: {string.Join(" ", data)} (length must be 1-4)");
                    throw new ArgumentException($"Invalid data array for SDO write: {string.Join(" ", data)} (length must be 1-4)");
            }
        }

        public override void Connect()
        {
            // Make sure that we only connect once to the CAN-Bus
            lock (connectionLock)
            {
                if (!Connected)
                {
                    TPCANStatus stsResult;
                    try
                    {
                        // Connects a selected PCAN-Basic channel
                        //stsResult = PCANBasic.Initialize(m_PcanHandle, m_Baudrate, m_HwType, 100, 3);
                        stsResult = PCANBasic.Initialize(m_PcanHandle, m_Baudrate);

                        if (stsResult != TPCANStatus.PCAN_ERROR_OK)
                        {
                            Connected = false;
                            Logger.Error($"Cannot connect to PCAN USB interface. Error: {stsResult:G}");
                            return;
                        }
                        else
                        {
                            StartReceiveTask();
                            Connected = true;
                            Logger.Error($"PEAK Connected");
                        }

                        Logger.Info($"Connected PCAN to CAN-Bus.");
                    }
                    catch (Exception ex)
                    {
                        Connected = false;
                        Logger.Error($"Cannot connect to PCAN USB interface. Error: {ex}");
                    }
                }
            }
        }

        public override void Disconnect()
        {
            lock (connectionLock)
            {
                if (Connected)
                {
                    StopReceiveTask();
                    PCANBasic.Uninitialize(m_PcanHandle);
                    Connected = false;
                }
            }
        }

        private Task<byte[]> CanOpenSdoSendAndGetResponse(uint id, byte[] message)
        {
            return Task.Run(() =>
            {
                byte[] response = null;
                void TmpCallback(object sender, CanMessageArgs args)
                {
                    // CanOpen SDO Read/Write response means a CAN id 0x580 + CanOpen node id
                    if (args.canId - 0x580 == id  && !args.extended)
                    {
                        response = args.data;
                    }
                }
                CanMessageEvent += TmpCallback;

                // CanOpen SDO Read/Write request means a CAN id 0x600 + CanOpen node id
                SendMessage(0x600 + id, message);
                while (response == null)
                {
                    Thread.Sleep(responseWait);
                }

                CanMessageEvent -= TmpCallback;

                if (response.Length != 8)
                {
                    Logger.Error($"CANOpen SDO message {CanMsgDataToString(message)} received invalid response {CanMsgDataToString(response)}");
                    return Array.Empty<byte>();
                }

                // Check if the object index of the response matches the message
                if ((response[1] != message[1]) || (response[2] != message[2]) || (response[3] != message[3]))
                {
                    Logger.Warning($"CANOpen SDO message {CanMsgDataToString(message)} received response {CanMsgDataToString(response)}");
                }

                // Only return the actual data bytes of the message
                byte[] responseData;
                switch (response[0])
                {
                    // Read response, 1 byte
                    case 0x4F:
                        responseData = new byte[1];
                        break;
                    // Read response, 2 bytes
                    case 0x4B:
                        responseData = new byte[2];
                        break;
                    // Read response, 3 bytes
                    case 0x47:
                        responseData = new byte[3];
                        break;
                    // Read response, 4 bytes
                    case 0x43:
                        responseData = new byte[4];
                        break;
                    // Write response, write successful 
                    case 0x60:
                        return new byte[1] { writeSuccessByte };
                    // Read/Write error response; data contains error code
                    case 0x80:
                        Logger.Error($"CANOpen SDO message {CanMsgDataToString(message)} received error response {CanMsgDataToString(response)}");
                        responseData = new byte[4];
                        break;
                    default:
                        Logger.Error($"CANOpen SDO message {CanMsgDataToString(message)} received unknown type of response {CanMsgDataToString(response)}");
                        responseData = new byte[4];
                        break;
                }

                Array.Copy(response, 4, responseData, 0, responseData.Length);
                return responseData;
            });
        }

        private void SendMessage(uint id, params byte[] data)
        {
            try
            {
                if (data.Length > 8)
                {
                    Console.WriteLine($"Too much data, max. 8 byte allowed");
                    return;
                }

                TPCANStatus stsResult;

                TPCANMsg CANMsg = new TPCANMsg();
                CANMsg.LEN = (byte)data.Length;
                CANMsg.MSGTYPE = TPCANMessageType.PCAN_MESSAGE_STANDARD;
                CANMsg.ID = id;
                CANMsg.DATA = new byte[8];
                Array.Copy(data, 0, CANMsg.DATA, 0, data.Length);

                Logger.Debug($"Sending: " +
                    $"LEN: {CANMsg.LEN}" + "  " +
                    $"ID: 0x{CANMsg.ID:X}" + "  " +
                    $"DATA: {CanMsgDataToString(CANMsg.DATA)}" + "  " +
                    $"");

                stsResult = PCANBasic.Write(m_PcanHandle, ref CANMsg);
                if (stsResult != TPCANStatus.PCAN_ERROR_OK)
                {
                    throw new Exception($"PCAN: Cannot write, CAN bus error: {stsResult:G}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
            }
        }

        private void StartReceiveTask()
        {
            StopReceiveTask();

            receiveCancel = new CancellationTokenSource();
            CancellationToken token = receiveCancel.Token;

            receiveTask = Task.Run(() =>
            {
                Logger.Debug($"Starting {receiveTaskName} task");

                while (!token.IsCancellationRequested)
                {
                    TPCANMsg CANMsg = new TPCANMsg();
                    TPCANStatus stsResult;

                    stsResult = PCANBasic.Read(m_PcanHandle, out CANMsg, out TPCANTimestamp CANTimeStamp);

                    if (CANMsg.LEN > 0)
                    {
                        if (CANMsg.MSGTYPE == TPCANMessageType.PCAN_MESSAGE_STATUS)
                        {
                            Array.Reverse(CANMsg.DATA, 0, 4);
                            uint status = BitConverter.ToUInt32(CANMsg.DATA, 0);
                            Logger.Warning($"PCAN STATUS: 0x{status:X}: {(TPCANStatus)status:G}");
                        }
                        else
                        {
                            Logger.Debug($"Receive: " +
                                $"LEN: {CANMsg.LEN}" + "  " +
                                $"ID: 0x{CANMsg.ID:X3}" + "  " +
                                $"DATA: {CanMsgDataToString(CANMsg.DATA)}" + "  " +
                                $"TYPE: {CANMsg.MSGTYPE}" + "  " +
                                $"");
                            //messageCallback?.Invoke(CANMsg.ID, CANMsg.DATA);
                            CanMessageEvent?.Invoke(this, new CanMessageArgs(CANMsg.ID, CANMsg.DATA));
                        }
                    }

                    //await Task.Delay(receiveTaskWait);
                }

                Logger.Debug($"Stopped {receiveTaskName} task");
            }, token);
        }

        private void StopReceiveTask()
        {
            if (receiveCancel != null)
            {
                receiveCancel.Cancel();
            }

            if (receiveTask != null)
            {
                bool success = receiveTask.Wait(TimeSpan.FromMilliseconds(receiveTaskWait.TotalMilliseconds * 1.5));
                if (!success)
                {
                    Logger.Error($"{receiveTaskName} task did not finish.");
                }
                receiveTask = null;
            }

            if (receiveCancel != null)
            {
                receiveCancel.Dispose();
                receiveCancel = null;
            }
        }

        private static TPCANBaudrate GetPCANBaudrate(CanBaudrate baudrate)
        {
            switch (baudrate)
            {
                case CanBaudrate.BAUD_1M:
                    return TPCANBaudrate.PCAN_BAUD_1M;
                case CanBaudrate.BAUD_800K:
                    return TPCANBaudrate.PCAN_BAUD_800K;
                case CanBaudrate.BAUD_500K:
                    return TPCANBaudrate.PCAN_BAUD_500K;
                case CanBaudrate.BAUD_250K:
                    return TPCANBaudrate.PCAN_BAUD_250K;
                case CanBaudrate.BAUD_125K:
                    return TPCANBaudrate.PCAN_BAUD_125K;
                case CanBaudrate.BAUD_100K:
                    return TPCANBaudrate.PCAN_BAUD_100K;
                default:
                    throw new ArgumentException($"{baudrate:G}");
            }
        }

        public override void RegisterCanMessageHandler(Action<CanMsg> handler)
        {
            throw new NotImplementedException();
        }

        public override void UnregisterCanMessageHandler(Action<CanMsg> handler)
        {
            throw new NotImplementedException();
        }

        public  override void WriteCanMessage(CanMsg msg)
        {
            throw new NotImplementedException();
        }
    }
}
