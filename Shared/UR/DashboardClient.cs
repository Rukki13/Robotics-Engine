using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;


namespace URModule
{
    public class DashboardClient
    {
        //private Task dashboardTask = null;
        //private CancellationTokenSource dashboardCancel = null;
        private Task connectionTask = null;
        private CancellationTokenSource connectionCancel = null;

        private IPEndPoint dashboardEndpoint;
        private Socket connection;

        private byte[] buffer = new byte[1024];
        private const string dashboardGreeting = "Connected: Universal Robots Dashboard Server\n";
        public const string unlockProtectiveStopGoodAnswer = "Protective stop releasing\n";
        public const string unlockProtectiveStopBadAnswer = "Cannot unlock protective stop until 5s after occurrence. Always inspect cause of protective stop before unlocking\n";

        private bool verbose;
        private readonly object dashboardLock = new();

        public DashboardClient(IPAddress urIp, int dashboardPort = 29999, bool verbose = false)
        {
            dashboardEndpoint = new IPEndPoint(urIp, dashboardPort);
            this.verbose = verbose;
        }

        public void StartClient()
        {
            //OpenConnection();
        }

        public void StopClient()
        {
            StopConnecting();
        }

        public string SendMessage(string message)
        {
            bool done = false;
            string answer = string.Empty;

            lock (dashboardLock)
            {
                OpenConnection();

                while (!done && connectionCancel != null && !connectionCancel.IsCancellationRequested)
                {
                    try
                    {
                        if (verbose)
                        {
                            Debug.Log($"({dashboardEndpoint.Address}) Message to dashboard: \"{message}\"");
                        }
                        connection.Send(System.Text.Encoding.UTF8.GetBytes(message + "\n"));

                        int received = connection.Receive(buffer);
                        answer = System.Text.Encoding.UTF8.GetString(buffer, 0, received).Trim();
                        if (verbose)
                        {
                            Debug.Log($"({dashboardEndpoint.Address}) Answer from dashboard: \"{answer}\"");
                        }

                        connection.Send(System.Text.Encoding.UTF8.GetBytes("quit\n"));
                        // Receive the answer to "quit"
                        connection.Receive(buffer);
                        connection.Close();

                        done = true;
                    }
                    catch (SocketException sockEx)
                    {
                        Debug.LogError($"Dashboard ({dashboardEndpoint.Address}) socket problem: {sockEx.Message}");
                        StopConnecting();
                        OpenConnection();
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"Dashboard ({dashboardEndpoint.Address}) unknown problem: {ex}");
                        StopConnecting();
                        OpenConnection();
                    }
                }
            }

            return answer;
        }

        private void OpenConnection()
        {
            MakeConnection().Wait();

            bool ok = false;
            string answer = string.Empty;

            int received = connection.Receive(buffer);
            if (received > 0)
            {
                answer = System.Text.Encoding.UTF8.GetString(buffer, 0, received);
                ok = answer == dashboardGreeting;
            }

            if (!ok)
            {
                Debug.LogError($"Dashboard ({dashboardEndpoint.Address}) server answered with unexpected message on connection: \"{answer}\"");
            }
        }

        private void StopConnecting()
        {
            connectionCancel?.Cancel();

            if (connectionTask != null)
            {
                bool success = connectionTask.Wait(TimeSpan.FromMilliseconds(1000));
                if (!success)
                {
                    Debug.LogError($"Dashboard ({dashboardEndpoint.Address}) connection task did not finish.");
                }
                connectionTask = null;
            }

            connectionCancel?.Dispose();
            connectionCancel = null;
        }

        private Task MakeConnection()
        {
            connectionCancel = new CancellationTokenSource();
            CancellationToken token = connectionCancel.Token;

            connectionTask = Task.Run(() =>
            {
                Socket newConnection = new Socket(dashboardEndpoint.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                newConnection.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, 1);
                newConnection.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.NoDelay, 1);
                newConnection.SendTimeout = 2500;
                newConnection.ReceiveTimeout = 2500;

                if (verbose)
                {
                    Debug.Log($"UR Dashboard: Trying to connect to {dashboardEndpoint}");
                }
                Task connectTask = Task.Run(() => { newConnection.Connect(dashboardEndpoint); }, token);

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
                    string exString = $"UR Dashboard ({dashboardEndpoint.Address}): Connection Error: ";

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
                    if (verbose)
                    {
                        Debug.Log($"UR Dashboard: Connected to {dashboardEndpoint}");
                    }
                }
            }, token);

            return connectionTask;
        }
    }
}
