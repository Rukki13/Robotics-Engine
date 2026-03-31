using System;
using System.Net;
using System.Net.Sockets;
using fairino;

namespace Fairino
{
    // FR Robot TCP Communication Class  
    // Chinese comments translated with DeepL
    internal class TCPClient
    {
        private string ip;
        private int port;

        public Socket mSocket;
        private NetworkStream mNetworkStream;
        private bool isConnected = false;
        private bool reconnEnable = false;  // Reconnection enabled  
        private int reconnTimes = 100;     // Number of reconnection attempts  
        private int curReconnTimes = 0;    // Current number of reconnection attempts  
        private int reconnPeriod = 200;    // Reconnection interval (milliseconds)  
        private bool reconnState = false;  // Current reconnection status  
        private Log log;

        public TCPClient(string ip, int port)
        {
            this.ip = ip;
            this.port = port;
        }

        /// <summary>  
        /// Sets the TCPClient reconnection parameters  
        /// </summary>  
        /// <param name="enable">Whether to enable; true: enabled, false: disabled</param>  
        /// <param name="times">Number of retry attempts</param>  
        /// <param name="period">Retry interval (milliseconds)</param>  
        /// <returns>Error code (always returns 0 in this example)</returns>
        public int SetReconnectParam(bool enable, int times, int period)
        {
            try
            {
                reconnEnable = enable;
                reconnTimes = times;
                reconnPeriod = period;
            }
            catch (Exception)
            {
                return -1;
            }
            return 0;
        }

        /// <summary>  
        /// Get the TCPClient reconnection status  
        /// </summary>  
        /// <returns>Reconnection status: true – reconnecting; false – not reconnecting</returns>  
        public bool GetReconnState()
        {
            return reconnState;
        }

        /// <summary>  
        /// Reconnect TCPClient  
        /// </summary>  
        /// <returns>Reconnection status: true – reconnection successful; false – reconnection failed</returns>  
        public bool ReConnect()
        {
            curReconnTimes = 0;
            reconnState = true;
            //if (reconnEnable==true)
            //{
            //    Console.WriteLine("reconnEnable" + reconnEnable);
            //}
            if (!reconnEnable)
            {

                reconnState = false;
                return false;
            }

            while (curReconnTimes < reconnTimes)
            {
                Close();
                if (Connect())
                {
                    if (log != null)
                    {
                        //log.LogInfo("SDK Disconnected from robot, try to reconnect robot success! ");
                    }

                    reconnState = false;
                    return true;
                }
                else
                {
                    curReconnTimes++;
                    //Console.WriteLine(“reconnPeriod   Reconnection interval” + reconnPeriod);
                    //Console.WriteLine(“reconnTimes    Number of reconnection attempts” + reconnTimes);
                    if (log != null)
                    {

                        //log.LogInfo($“SDK Disconnected from robot, attempt to reconnect robot failed 999! {curReconnTimes} / {reconnTimes}”);
                    }
                    System.Threading.Thread.Sleep(reconnPeriod); // Wait for the reconnection interval  
                }
            }
            reconnState = false;
            return false;
        }

        public bool Connect()
        {
            this.mSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            IPEndPoint iPEndPoint = new IPEndPoint(IPAddress.Parse(ip), port);


            try
            {
                this.mSocket.Connect(iPEndPoint);
                //Console.WriteLine(“Connection successful”);
                //mNetworkStream = new NetworkStream(mSocket);
                //mSocket.NoDelay = true;
                //mSocket.ReceiveTimeout = reconnPeriod;
                //mSocket.SendTimeout = reconnPeriod;
                this.isConnected = true;
                return this.isConnected;
            }
            catch (Exception)
            {
                this.isConnected = false;
                return this.isConnected;

            }

        }

        public void Close()
        {
            if (this.mSocket != null)
            {
                try
                {
                    this.mSocket.Shutdown(SocketShutdown.Both);
                    this.mSocket.Close();
                    this.mSocket = null;
                }
                catch (Exception)
                {
                }
            }
            isConnected = false;
        }

        public void SetLog(Log logger)
        {
            log = logger;
        }

        public bool IsConnected()
        {
            return isConnected;
        }
    }



}