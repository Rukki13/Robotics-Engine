using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using TruLogger;

namespace TruIo
{
    public class TruIoTcpConnection
    {
        private static Dictionary<string, TruIoTcpConnection> instances = new Dictionary<string, TruIoTcpConnection>();

        private readonly IPEndPoint arduinoAddress;
        private TcpClient arduinoTcpClient = new TcpClient();

        private Task connectionTask = null;
        private CancellationTokenSource connectionCancel = null;
        private TimeSpan connectionTaskWait = TimeSpan.FromMilliseconds(100);
        private readonly string connectionTaskName = "Connection";

        private Task sendTask = null;
        private CancellationTokenSource sendCancel = null;
        private TimeSpan sendTaskWait = TimeSpan.FromMilliseconds(25);
        private readonly string sendTaskName = "Sending";
        private readonly TimeSpan sendTimeLimit = TimeSpan.FromSeconds(2);

        private Task receiveTask = null;
        private CancellationTokenSource receiveCancel = null;
        private TimeSpan receiveTaskWait = TimeSpan.FromMilliseconds(25);
        private readonly string receiveTaskName = "Receive";

        private readonly ConcurrentQueue<byte[]> receiveQueue = new ConcurrentQueue<byte[]>();

        private byte[] receiveBuffer = new byte[1024];
        public static readonly byte endline = System.Text.Encoding.UTF8.GetBytes("\n")[0];
        private static readonly object sendLock = new object();

        public static TruIoTcpConnection Get(IPAddress arduinoIp, int arduinoPort)
        {
            string connectionData = arduinoIp + ":" + arduinoPort;
            if (!instances.ContainsKey(connectionData))
            {
                instances.Add(connectionData, new TruIoTcpConnection(arduinoIp, arduinoPort));
            }
            return instances[connectionData];
        }

        private TruIoTcpConnection(IPAddress arduinoIp, int arduinoPort)
        {
            arduinoAddress = new IPEndPoint(arduinoIp, arduinoPort);
        }

        ~TruIoTcpConnection()
        {
            Disconnect();
        }

        public Task Send(params byte[] message)
        {
            return StartSendTask(message);
        }

        public byte[] Receive()
        {
            List<byte> receivedBytes = new List<byte>();
            while (!receiveQueue.IsEmpty && receivedBytes.Count < 4096)
            {
                byte[] tmp;
                while (!receiveQueue.TryDequeue(out tmp))
                {
                    Thread.Sleep(TimeSpan.FromMilliseconds(5));
                }

                receivedBytes.AddRange(tmp);
            }

            return receivedBytes.ToArray();
        }

        public void Connect()
        {
            StartConnectionTask();

            DateTime start = DateTime.Now;
            while (!arduinoTcpClient.Connected && DateTime.Now - start < TimeSpan.FromSeconds(5.0))
            {
                Thread.Sleep(TimeSpan.FromMilliseconds(50));
            }

            StartReceiveTask();
        }

        public void Disconnect()
        {
            StopConnectionTask();
            StopSendTask();
            StopReceiveTask();

            try
            {
                arduinoTcpClient.Close();
            }
            catch (Exception ex)
            {
                Logger.Error($"Exception while closing connection: {ex}");
            }
        }

        private void StartReceiveTask()
        {
            StopReceiveTask();
            receiveCancel = new CancellationTokenSource();
            CancellationToken token = receiveCancel.Token;

            receiveTask = Task.Run(() =>
            {
                while (!token.IsCancellationRequested)
                {
                    if (arduinoTcpClient != null)
                    {
                        break;
                    }
                }
                while (!token.IsCancellationRequested)
                {
                    var received = ReceiveInternal();
                    if(received != null && received.Length > 0) {
                        receiveQueue.Enqueue(received);
                    }
                }

                Logger.Trace($"Aborted {receiveTaskName} task for receiving from {arduinoAddress}");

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
                    Logger.Error($"{receiveTaskName} task did not finish in time.");
                }
                receiveTask = null;
            }

            if (receiveCancel != null)
            {
                receiveCancel.Dispose();
                receiveCancel = null;
            }
        }

        private byte[] ReceiveInternal()
        {
            try
            {
                if (arduinoTcpClient.Connected)
                {
                    if (arduinoTcpClient.Available > 0)
                    {
                        int read = arduinoTcpClient.GetStream().Read(
                            receiveBuffer, 0,
                            Math.Min(receiveBuffer.Length, arduinoTcpClient.Available));

                        byte[] receivedBytes = new byte[read];
                        Array.Copy(receiveBuffer, receivedBytes, read);
                        return receivedBytes;
                    }
                }
            }
            catch (SocketException ex)
            {
                Logger.Error($"Socket Exception while receiving from {arduinoAddress}: {ex.Message} (error code: {ex.ErrorCode})");
            }
            catch (System.IO.IOException ex)
            {
                Logger.Error($"IO Exception while receiving from {arduinoAddress}: {ex.Message}");
            }
            catch (Exception ex)
            {
                Logger.Error($"General Exception while receiving from {arduinoAddress}: {ex}");
            }
            return Array.Empty<byte>();
        }

        private Task StartSendTask(byte[] message)
        {
            sendCancel = new CancellationTokenSource();
            CancellationToken token = sendCancel.Token;

            sendTask = Task.Run(async () =>
            {
                //Logger.Trace($"Starting {sendTaskName} task for sending {string.Join(" ", message)} to {arduinoAddress}");
                while (!token.IsCancellationRequested)
                {
                    if (arduinoTcpClient != null)
                    {
                        break;
                    }
                }

                bool sent = false;
                DateTime start = DateTime.Now;
                //while (!sent && !token.IsCancellationRequested && start - DateTime.Now < sendTimeLimit)
                {
                    try
                    {
                        if (arduinoTcpClient.Connected)
                        {
                            lock (sendLock)
                            {
                                //Logger.Trace($"Sending: {string.Join(" ", message)}");
                                List<byte> msgasdf = new List<byte>();
                                msgasdf.AddRange(message);
                                msgasdf.Add(endline);

                                arduinoTcpClient.GetStream().Write(msgasdf.ToArray(), 0, msgasdf.Count);
                                //arduinoTcpClient.GetStream().WriteByte(endline);

                                //if (message[message.Length - 1] != endline)
                                //{
                                //    arduinoTcpClient.GetStream().WriteByte(endline);
                                //}
                                sent = true;
                            }
                        }
                    }
                    catch (SocketException ex)
                    {
                        Logger.Error($"Socket Exception while sending {string.Join(" ", message)} to {arduinoAddress}: {ex.Message} (error code: {ex.ErrorCode})");
                    }
                    catch (System.IO.IOException ex)
                    {
                        Logger.Error($"IO Exception while sending {string.Join(" ", message)} to {arduinoAddress}: {ex.Message}");
                    }
                    catch (Exception ex)
                    {
                        Logger.Error($"General Exception while sending {string.Join(" ", message)} to {arduinoAddress}: {ex}");
                    }
                    await Task.Delay(sendTaskWait);
                }

                if (!sent)
                {
                    Logger.Error($"Sending: {string.Join(" ", message)} failed after {sendTimeLimit}");
                }

                //Logger.Trace($"Finished {sendTaskName} task for sending {string.Join(" ", message)} to {arduinoAddress}");
            }, token);

            return sendTask;
        }

        private void StopSendTask()
        {
            if (sendCancel != null)
            {
                sendCancel.Cancel();
            }

            if (sendTask != null)
            {
                bool success = sendTask.Wait(TimeSpan.FromMilliseconds(sendTaskWait.TotalMilliseconds * 1.5));
                if (!success)
                {
                    Logger.Error($"{sendTaskName} task did not finish in time.");
                }
                sendTask = null;
            }

            if (sendCancel != null)
            {
                sendCancel.Dispose();
                sendCancel = null;
            }
        }

        private void StartConnectionTask()
        {
            StopConnectionTask();
            connectionCancel = new CancellationTokenSource();
            CancellationToken token = connectionCancel.Token;

            connectionTask = Task.Run(async () =>
            {
                Logger.Debug($"Starting {connectionTaskName} task");

                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        if (arduinoTcpClient == null || !arduinoTcpClient.Connected)
                        {
                            Logger.Info($"Trying to connect to {arduinoAddress}");

                            arduinoTcpClient = new TcpClient();
                            Task connectionTask = arduinoTcpClient.ConnectAsync(arduinoAddress.Address, arduinoAddress.Port);

                            while (!connectionTask.IsCompleted)
                            {
                                await Task.Delay(connectionTaskWait);

                                if (token.IsCancellationRequested)
                                {
                                    try
                                    {
                                        arduinoTcpClient.Close();
                                    }
                                    catch (Exception ex)
                                    {
                                        Logger.Error($"Exception while aborting connection: {ex}");
                                    }
                                }
                            }

                            if (arduinoTcpClient.Connected)
                            {
                                Logger.Info($"Connected to: {arduinoAddress}");
                            }
                            else
                            {
                                Logger.Error($"Could not connect to: {arduinoAddress}");
                            }
                        }
                    }
                    catch (SocketException ex)
                    {
                        Logger.Error($"Socket Exception while connecting to {arduinoAddress}: {ex} (error code: {ex.ErrorCode})");
                    }
                    catch (Exception ex)
                    {
                        Logger.Error($"General Exception while connecting to {arduinoAddress}: {ex}");
                    }

                    await Task.Delay(connectionTaskWait);
                }

                Logger.Debug($"Stopped {connectionTaskName} task");
            }, token);
        }

        private void StopConnectionTask()
        {
            if (connectionCancel != null)
            {
                connectionCancel.Cancel();
            }

            if (connectionTask != null)
            {
                bool success = connectionTask.Wait(TimeSpan.FromMilliseconds(connectionTaskWait.TotalMilliseconds * 1.5));
                if (!success)
                {
                    Logger.Error($"{connectionTaskName} task did not finish in time.");
                }
                connectionTask = null;
            }

            if (connectionCancel != null)
            {
                connectionCancel.Dispose();
                connectionCancel = null;
            }
        }
    }
}