using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TruOS.Features.Utilities.Connections;
using UnityEngine;

namespace TruOS.Features.Hardware.UniversalRobots
{
    public class DashboardClient : IDisposable
    {
        private readonly IPEndPoint _endpoint;
        private readonly bool _verbose;
        private readonly object _socketLock = new();
        private Socket _socket;
        private Thread _worker;
        private CancellationTokenSource _cts;
        private bool _disposed;

        private readonly ManagedConnection _managed;
        private readonly ConcurrentQueue<CommandRequest> _outgoingQueue = new();
        private readonly ConcurrentDictionary<int, TaskCompletionSource<string>> _pendingRequests = new();
        private int _nextRequestId = 1;

        private const string DashboardGreeting = "Connected: Universal Robots Dashboard Server\n";

        private class CommandRequest
        {
            public int Id { get; set; }
            public string Message { get; set; }
        }

        public DashboardClient(IPAddress urIp, int dashboardPort = 29999, bool verbose = false)
        {
            _endpoint = new IPEndPoint(urIp, dashboardPort);
            _verbose = verbose;
            _managed = new ManagedConnection($"Dashboard {urIp}", new ManagedConnection.Policy
            {
                MaxRetries = 3,
                RetryDelay = 2f,
                BackoffMultiplier = 1.5f,
                MaxRetryDelay = 10f,
                HeartbeatTimeout = 10f
            });
            _managed.OnConnectRequested += RequestConnect;
            _managed.OnDisconnectRequested += RequestDisconnect;
        }

        public void StartClient()
        {
            if (_worker != null && _worker.IsAlive)
                return;

            _cts = new CancellationTokenSource();
            _worker = new Thread(WorkerLoop) { Name = $"DashboardClient_{_endpoint.Address}", IsBackground = true };
            _worker.Start();
            _managed.RequestConnect();
        }

        public void StopClient()
        {
            _managed.RequestDisconnect();
            _cts?.Cancel();
            _worker?.Join(2000); // Wait up to 2s for worker to exit
            CleanupSocket();
        }

        public string SendMessage(string message)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(DashboardClient));

            var id = Interlocked.Increment(ref _nextRequestId);
            var tcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            _pendingRequests[id] = tcs;
            _outgoingQueue.Enqueue(new CommandRequest { Id = id, Message = message });

            // Wait for response or timeout
            if (tcs.Task.Wait(5000))
                return tcs.Task.Result;

            _pendingRequests.TryRemove(id, out _);
            throw new TimeoutException($"Dashboard command '{message}' timed out after 5 seconds.");
        }

        private void RequestConnect()
        {
            CleanupSocket();
            var socket = new Socket(_endpoint.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
            socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, 1);
            socket.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.NoDelay, 1);
            socket.SendTimeout = 3000;
            socket.ReceiveTimeout = 3000;

            try
            {
                socket.Connect(_endpoint);
                // Read the greeting
                byte[] buffer = new byte[256];
                int received = socket.Receive(buffer);
                string greeting = Encoding.UTF8.GetString(buffer, 0, received);
                if (greeting != DashboardGreeting)
                {
                    socket.Close();
                    _managed.NotifyFailure($"Unexpected greeting: {greeting}");
                    return;
                }

                lock (_socketLock)
                {
                    _socket = socket;
                }
                _managed.NotifyConnected();
            }
            catch (Exception ex)
            {
                socket.Close();
                _managed.NotifyFailure(ex.Message);
            }
        }

        private void RequestDisconnect()
        {
            CleanupSocket();
        }

        private void CleanupSocket()
        {
            lock (_socketLock)
            {
                _socket?.Close();
                _socket?.Dispose();
                _socket = null;
            }
        }

        private void WorkerLoop()
        {
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            float lastUpdateTime = 0f;

            while (!_cts.Token.IsCancellationRequested)
            {
                float deltaTime = (float)stopwatch.Elapsed.TotalSeconds - lastUpdateTime;
                lastUpdateTime = (float)stopwatch.Elapsed.TotalSeconds;
                _managed.Update(Mathf.Clamp(deltaTime, 0f, 0.1f));

                if (_managed.CurrentState == ManagedConnection.State.Connected)
                {
                    // Send queued commands
                    while (_outgoingQueue.TryDequeue(out var cmd))
                    {
                        try
                        {
                            byte[] data = Encoding.UTF8.GetBytes(cmd.Message + "\n");
                            lock (_socketLock)
                            {
                                _socket?.Send(data);
                            }
                        }
                        catch (Exception ex)
                        {
                            _pendingRequests.TryRemove(cmd.Id, out var tcs);
                            tcs?.TrySetException(ex);
                            _managed.NotifyDisconnected();
                            break;
                        }
                    }

                    // Read responses
                    if (_socket != null && _socket.Connected && _socket.Available > 0)
                    {
                        byte[] buffer = new byte[4096];
                        int received;
                        try
                        {
                            received = _socket.Receive(buffer);
                        }
                        catch (SocketException)
                        {
                            _managed.NotifyDisconnected();
                            continue;
                        }

                        if (received == 0)
                        {
                            _managed.NotifyDisconnected();
                            continue;
                        }

                        _managed.NotifyHeartbeat();

                        string response = Encoding.UTF8.GetString(buffer, 0, received).Trim();
                        if (_verbose)
                            Debug.Log($"Dashboard ({_endpoint.Address}) <- {response}");

                        // Simple heuristic: response belongs to the oldest pending request
                        // (dashboard server returns responses in order)
                        if (_pendingRequests.TryRemove(_nextRequestId - _pendingRequests.Count, out var tcs))
                            tcs.TrySetResult(response);
                    }
                }

                // Sleep a bit to avoid busy waiting
                Thread.Sleep(20);
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            StopClient();
            _cts?.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}