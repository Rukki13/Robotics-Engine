using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Text;

using System.Threading;
using System.Threading.Tasks;
using TruCan;
using TruIo;
using TruLogger;

namespace TruCanOpen
{
    // Written for Arduino MKRZero with Ethernet and CAN shields.
    public class CanOpenArduino : CanOpen
    {
        // This is called TruIo, but should work for Arduino as well 
        // (for now - in case it does not, make a new class)
        private readonly TruIoTcpConnection arduino;

        private Task receiveTask = null;
        private CancellationTokenSource receiveCancel = null;
        private TimeSpan receiveTaskWait = TimeSpan.FromMilliseconds(10);
        private readonly string receiveTaskName = "CanOpen Receive";

        private Task sendTask = null;
        private CancellationTokenSource sendCancel = null;
        private TimeSpan connectionTaskWait = TimeSpan.FromMilliseconds(10);
        private readonly string connectionTaskName = "CanOpen Send";

        private TimeSpan responseWait = TimeSpan.FromMilliseconds(10);
        private byte[] sendQueue = null;
        private readonly object sendLock = new object();

        private readonly byte[] emptyMessage = new byte[] { 12, 34, 56, TruIoTcpConnection.endline };

        private readonly byte readByte = 110;
        private readonly byte write1Byte = 121;
        private readonly byte write2Byte = 122;
        private readonly byte write3Byte = 123;
        private readonly byte write4Byte = 124;

        private Action<byte[]> messageCallback = null;

        public CanOpenArduino(IPAddress arduinoIp, int arduinoPort)
        {
            arduino = TruIoTcpConnection.Get(arduinoIp, arduinoPort);
        }

        public override void Connect()
        {
            StartSendTask();
            StartReceiveTask();
            arduino.Connect();
        }

        public override void Disconnect()
        {
            StopSendTask();
            StopReceiveTask();
            arduino.Disconnect();
        }

        public override Task<byte[]> CanOpenSdoRead(byte canOpenId, byte indexOne, byte indexTwo, byte subIndex)
        {
            // ID ignored currently, because it is hardcoded on the Arduino
            return CanOpenSdoSendAndGetResponse(new byte[] { readByte, indexOne, indexTwo, subIndex });
        }

        public override Task<byte[]> CanOpenSdoWrite(byte canOpenId, byte indexOne, byte indexTwo, byte subIndex, byte[] data)
        {
            // ID ignored currently, because it is hardcoded on the Arduino
            switch (data.Length)
            {
                case 1:
                    return CanOpenSdoWrite(indexOne, indexTwo, subIndex, data[0]);
                case 2:
                    return CanOpenSdoWrite(indexOne, indexTwo, subIndex, data[0], data[1]);
                case 3:
                    return CanOpenSdoWrite(indexOne, indexTwo, subIndex, data[0], data[1], data[2]);
                case 4:
                    return CanOpenSdoWrite(indexOne, indexTwo, subIndex, data[0], data[1], data[2], data[3]);
                default:
                    Logger.Error($"Invalid data array for SDO write: {string.Join(" ", data)} (length must be 1-4)");
                    throw new ArgumentException($"Invalid data array for SDO write: {string.Join(" ", data)} (length must be 1-4)");
            }
        }

        private Task<byte[]> CanOpenSdoWrite(byte indexOne, byte indexTwo, byte subIndex, byte data1)
        {
            return CanOpenSdoSendAndGetResponse(new byte[] { write1Byte, indexOne, indexTwo, subIndex, data1 });
        }

        private Task<byte[]> CanOpenSdoWrite(byte indexOne, byte indexTwo, byte subIndex, byte data1, byte data2)
        {
            return CanOpenSdoSendAndGetResponse(new byte[] { write2Byte, indexOne, indexTwo, subIndex, data1, data2 });
        }

        private Task<byte[]> CanOpenSdoWrite(byte indexOne, byte indexTwo, byte subIndex, byte data1, byte data2, byte data3)
        {
            return CanOpenSdoSendAndGetResponse(new byte[] { write3Byte, indexOne, indexTwo, subIndex, data1, data2, data3 });
        }

        private Task<byte[]> CanOpenSdoWrite(byte indexOne, byte indexTwo, byte subIndex, byte data1, byte data2, byte data3, byte data4)
        {
            return CanOpenSdoSendAndGetResponse(new byte[] { write4Byte, indexOne, indexTwo, subIndex, data1, data2, data3, data4 });
        }

        private Task<byte[]> CanOpenSdoSendAndGetResponse(byte[] message)
        {
            return Task.Run(() =>
            {
                lock (sendLock)
                {
                    byte[] response = null;
                    Action<byte[]> tmpCallback = (b) => { response = b; };
                    messageCallback += tmpCallback;

                    SetNextMessage(message);
                    while (response == null)
                    {
                        Thread.Sleep(responseWait);
                    }
                    messageCallback -= tmpCallback;

                    if (response.Length != 8)
                    {
                        Logger.Warning($"CANOpen SDO message {string.Join(" ", message)} received invalid response {string.Join(" ", response)}");
                        return Array.Empty<byte>();
                    }

                    // Check if the object index of the response matches the message
                    // Note that the index bytes in the response are switched compared to the request message
                    // (because the bytes for the request message are flipped in the Arduino)
                    if ((response[2] != message[1]) || (response[1] != message[2]) || (response[3] != message[3]))
                    {
                        Logger.Warning($"CANOpen SDO message {string.Join(" ", message)} received response {string.Join(" ", response)}");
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
                        //break;
                        // Read/Write error response; data contains error code
                        case 0x80:
                            Logger.Warning($"CANOpen SDO message {string.Join(" ", message)} received error response {string.Join(" ", response)}");
                            responseData = new byte[4];
                            break;
                        default:
                            Logger.Warning($"CANOpen SDO message {string.Join(" ", message)} received unknown type of response {string.Join(" ", response)}");
                            responseData = new byte[4];
                            break;
                    }

                    Array.Copy(response, 4, responseData, 0, responseData.Length);
                    return responseData;
                }
            });
        }

        private void SetNextMessage(byte[] message)
        {
            sendQueue = message;
        }

        private void HandleCanOpenMessage(byte[] message)
        {
            //Logger.Debug(string.Join(" ", message));
            messageCallback?.Invoke(message);
        }

        private void StartSendTask()
        {
            StopSendTask();

            sendCancel = new CancellationTokenSource();
            CancellationToken token = sendCancel.Token;

            sendTask = Task.Run(async () =>
            {
                Logger.Debug($"Starting {connectionTaskName} task");

                byte[] message;
                while (!token.IsCancellationRequested)
                {
                    if (sendQueue != null)
                    {
                        message = sendQueue;
                        sendQueue = null;
                    }
                    else
                    {
                        message = emptyMessage;
                    }

                    try
                    {
                        await arduino.Send(message);
                    }
                    catch (AggregateException aex)
                    {
                        foreach (Exception ex in aex.Flatten().InnerExceptions)
                        {
                            if (!(ex is TaskCanceledException))
                            {
                                Logger.Error($"Exception while waiting on Send task: {ex}");
                            }
                        }
                    }
                    await Task.Delay(connectionTaskWait);
                }

                Logger.Debug($"Stopped {connectionTaskName} task");
            }, token);
        }

        private void StopSendTask()
        {
            if (sendCancel != null)
            {
                sendCancel.Cancel();
            }

            if (sendTask != null)
            {
                bool success = sendTask.Wait(TimeSpan.FromMilliseconds(connectionTaskWait.TotalMilliseconds * 10));
                if (!success)
                {
                    Logger.Error($"{connectionTaskName} task did not finish.");
                }
                sendTask = null;
            }

            if (sendCancel != null)
            {
                sendCancel.Dispose();
                sendCancel = null;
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

                while (!token.IsCancellationRequested)
                {
                    HandleCanOpenMessage(arduino.Receive());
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
            throw new NotImplementedException();
        }

        public override void UnregisterCanMessageHandler(Action<CanMsg> handler)
        {
            throw new NotImplementedException();
        }

        public override void WriteCanMessage(CanMsg msg)
        {
            throw new NotImplementedException();
        }
    }
}
