using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using TruCan;
using TruIo;
using TruLogger;

namespace TruCanOpen
{
    public class CanOpenTruIo : CanOpen
    {
        public static bool Connected { get; private set; } = false;

        // Given in the standard. The id is 11 bit, but the first 7 bit are not allowed to all be 1.
        public const uint maxStandardCanId = 2023;

        private static TruIoTcpConnection truIo = null;

        private readonly byte MSG_START_BYTE = 170;
        private readonly byte MSG_END_BYTE = 85;
        private readonly CanBaudrate baudrate;

        private Task receiveTask = null;
        private CancellationTokenSource receiveCancel = null;
        private TimeSpan receiveTaskWait = TimeSpan.FromMilliseconds(1);
        private readonly string receiveTaskName = "CanOpen Receive";

        //private Task sendTask = null;
        //private CancellationTokenSource sendCancel = null;
        //private TimeSpan connectionTaskWait = TimeSpan.FromMilliseconds(10);
        //private readonly string connectionTaskName = "CanOpen Send";

        private TimeSpan responseIdleTime = TimeSpan.FromMilliseconds(1);
        private TimeSpan responseTimeout = TimeSpan.FromMilliseconds(500);

        private static event EventHandler<CanMessageArgs> CanMessageEvent;
        private static readonly object connectionLock = new object();
        private static readonly object sendLock = new object();

        public CanOpenTruIo(IPAddress arduinoIp, int arduinoPort, CanBaudrate baudrate)
        {
            if (truIo == null)
            {
                truIo = TruIoTcpConnection.Get(arduinoIp, arduinoPort);
            }
            this.baudrate = baudrate;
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

        private Task<byte[]> CanOpenSdoSendAndGetResponse(uint id, byte[] message)
        {
            return Task.Run(() =>
            {
                uint canId = 0x600 + id;

                byte[] response = null;
                void TmpCallback(object sender, CanMessageArgs args) {
                    // CanOpen SDO Read/Write response means a CAN id 0x580 + CanOpen node id
                    if (args.canId - 0x580 == id && !args.extended) {
                        response = args.data;
                    }
                }


                lock (sendLock)
                {
                    //Logger.Info($"Sending: {new CanMsg(canId, message)}");
                    CanMessageEvent += TmpCallback;
                    WriteCanMessage(new CanMsg(canId, message));
                    // CanOpen SDO Read/Write request means a CAN id 0x600 + CanOpen node id
                    //SendMessage(0x600 + id, message);
                    //Logger.Info($"Response to: {new CanMsg(canId, message)} is: {string.Join(" ", response)}");
                }

                DateTime start = DateTime.Now;
                while (response == null && (DateTime.Now - start) < responseTimeout) {
                    Thread.Sleep(responseIdleTime);
                }
                CanMessageEvent -= TmpCallback;

                if(response == null) {
                    Logger.Error($"CANOpen SDO message 0x{canId:X} - {CanMsgDataToString(message)} timeout { responseTimeout.Milliseconds }ms");
                    return Array.Empty<byte>();
                }

                if (response.Length != 8)
                {
                    Logger.Error($"CANOpen SDO message 0x{canId:X} - {CanMsgDataToString(message)} received invalid response {CanMsgDataToString(response)}");
                    return Array.Empty<byte>();
                }

                // Check if the object index of the response matches the message
                if ((response[1] != message[1]) || (response[2] != message[2]) || (response[3] != message[3]))
                {
                    Logger.Warning($"CANOpen SDO message 0x{canId:X} - {CanMsgDataToString(message)} received response {CanMsgDataToString(response)}");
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
                        Logger.Error($"CANOpen SDO message 0x{canId:X} - {CanMsgDataToString(message)} received error response {CanMsgDataToString(response)}");
                        responseData = new byte[4];
                        break;
                    default:
                        Logger.Error($"CANOpen SDO message 0x{canId:X} - {CanMsgDataToString(message)} received unknown type of response {CanMsgDataToString(response)}");
                        responseData = new byte[4];
                        break;
                }

                Array.Copy(response, 4, responseData, 0, responseData.Length);
                return responseData;
            });
        }

        public override void Connect()
        {
            lock (connectionLock)
            {
                if (!Connected)
                {
                    truIo.Connect();

                    byte baudByte;
                    switch (baudrate)
                    {
                        case CanBaudrate.BAUD_1M:
                            baudByte = 100;
                            break;
                        case CanBaudrate.BAUD_800K:
                            baudByte = 80;
                            break;
                        case CanBaudrate.BAUD_500K:
                            baudByte = 50;
                            break;
                        case CanBaudrate.BAUD_250K:
                            baudByte = 25;
                            break;
                        case CanBaudrate.BAUD_125K:
                            baudByte = 12;
                            break;
                        case CanBaudrate.BAUD_100K:
                            baudByte = 10;
                            break;
                        default:
                            throw new NotImplementedException();
                    }

                    truIo.Send(new byte[] { MSG_START_BYTE, MSG_START_BYTE, baudByte, MSG_END_BYTE, MSG_END_BYTE, 0, 0, 0, 0, 0 }).Wait();
                    Thread.Sleep(TimeSpan.FromSeconds(1.0));
                    truIo.Disconnect();

                    truIo.Connect();
                    //truIo.Send(new byte[] { TruIoTcpConnection.endline }).Wait();
                    StartReceiveTask();
                    Connected = true;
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
                    truIo.Disconnect();
                    Connected = false;
                }
            }
        }

        private void StartReceiveTask()
        {
            StopReceiveTask();

            receiveCancel = new CancellationTokenSource();
            CancellationToken token = receiveCancel.Token;

            receiveTask = Task.Run(async () =>
            {
                Logger.Debug($"Starting {receiveTaskName} task");

                int errors = 0;

                List<byte> incompleteMsg = new List<byte>();
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        incompleteMsg.AddRange(truIo.Receive());
                        byte[] msg = incompleteMsg.ToArray();

                        //Logger.Info($"Msg: ---{string.Join(" ", msg)}---");

                        int idx = 0;
                        bool allMessagesProcessed = false;
                        while (!allMessagesProcessed)
                        {
                            // Message format:
                            // Length of CAN ID in byte [1 byte]
                            // CAN ID [2 byte or 4 byte]
                            // Length of data [1 byte]
                            // CAN data [1 byte to 8 byte]

                            allMessagesProcessed = false;
                            if (msg.Length - idx > 1)
                            {
                                byte idLen = msg[idx]; 
                                idx++;

                                if (msg.Length - idx > idLen + 1)
                                {
                                    uint canId;
                                    switch (idLen)
                                    {
                                        case 2:
                                            canId = BitConverter.ToUInt16(msg, idx);
                                            //Logger.Info("Standard CAN");
                                            break;
                                        case 4:
                                            canId = BitConverter.ToUInt32(msg, idx);
                                            //Logger.Info("Extended CAN");
                                            break;
                                        default:
                                            // Not sure if it is possible to recover from this
                                            Logger.Error($"Bad message length: {idLen}");
                                            allMessagesProcessed = true;
                                            continue;
                                    }

                                    idx += idLen;
                                    byte length = msg[idx];
                                    idx++;

                                    // +1 because the message ends with an '\n'
                                    if (msg.Length - idx >= length + 1)
                                    {
                                        byte[] data = new byte[length];
                                        for (int i = 0; i < length; i++)
                                        {
                                            data[i] = msg[idx];
                                            idx++;
                                        }

                                        // Check if the message is followed by \n
                                        if (msg[idx] != 10)
                                        {
                                            Logger.Error($"TruIO sent message in unexpected format: \"{string.Join(" ", msg)}\"");
                                            errors++;
                                        }
                                        idx++;

                                        CanMessageEvent?.Invoke(this, new CanMessageArgs(canId, data, idLen == 4));
                                    }
                                    else
                                    {
                                        // If we have an incomplete message, we have to reset the index
                                        // Bit clunky but works
                                        idx = idx - (idLen + 1 + 1);
                                        allMessagesProcessed = true;
                                    }
                                }
                                else
                                {
                                    // If we have an incomplete message, we have to reset the index
                                    // Bit clunky but works
                                    idx = idx - 1;
                                    allMessagesProcessed = true;
                                }
                            }
                            else
                            {
                                allMessagesProcessed = true;
                            }
                        }

                        incompleteMsg.Clear();

                        if (idx < msg.Length)
                        {
                            for (int i = idx; i < msg.Length; i++)
                            {
                                incompleteMsg.Add(msg[i]);
                            }
                        }

                        //Logger.Info($"Incomp: ---{string.Join(" ", incompleteMsg)}---");
                    }
                    catch (Exception ex)
                    {
                        Logger.Error($"CAN msg error {ex}");
                        errors++;
                    }

                    //Logger.Info($"Got {errors} errors.");
                    await Task.Delay(receiveTaskWait);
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
                bool success = receiveTask.Wait(TimeSpan.FromMilliseconds(receiveTaskWait.TotalMilliseconds * 100));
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

        public override void RegisterCanMessageHandler(Action<CanMsg> handler)
        {
            CanMessageEvent += (sender, args) =>
            {
                handler.Invoke(new CanMsg(args.canId, args.data, args.extended));
            };
        }

        public override void UnregisterCanMessageHandler(Action<CanMsg> handler)
        {
            throw new NotImplementedException();
        }

        public override void WriteCanMessage(CanMsg msg)
        {
            List<byte> msgBytes = new List<byte>();
            msgBytes.AddRange(BitConverter.GetBytes((ushort)msg.canId));
            msgBytes.AddRange(msg.data);
            Console.WriteLine("Send Message " + String.Join(", " , msgBytes));
            truIo.Send(msgBytes.ToArray());
        }
    }
}
