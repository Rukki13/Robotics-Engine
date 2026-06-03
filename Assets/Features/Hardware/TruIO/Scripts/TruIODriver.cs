using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TruOS.Features;
using UnityEngine;

namespace TruOS.Features.Hardware.TruIO
{
    public class TruIODriver : Driver, IDIODriver, ICanDriver, ILightDriver
    {
        public void UpdateLight(int address, int offset, int count, Color[] colors) => throw new NotImplementedException();

        [Configurable]
        public string ip;

        [Configurable]
        public int port;

        private TcpClient client;
        private NetworkStream stream;
        private readonly List<byte> intermediateBuffer = new List<byte>();
        [LogParameter]
        public Thread connectionThread;

        private Task connectionTask;
        private CancellationTokenSource cancel;
#if ROBOT

    protected override void OnDestroy()
    {
        OnApplicationQuit();
    }
    protected override void OnApplicationQuit()
    {
        cancel?.Cancel();
    }



    public override void Initialize()
    {
        try
        {
            OperationState = OperationState.Connecting;
            base.Initialize();
            AddListener("rc", delegate (byte[] payload)
            {
                canMessageEvent?.Invoke(new CanMessage(payload));
            });
            cancel = new CancellationTokenSource();
            CancellationToken cancellationToken = cancel.Token;
            connectionTask = Task.Run(() => ConnectionTask(cancellationToken));

        }
        catch (Exception e)
        {
            OperationState = OperationState.Fault;
            Debug.LogException(e);
        }
    }




    private static object sendLock = new object();
    public delegate void CallbackFunction(byte[] payload);
    private Dictionary<string, CallbackFunction> callbacks = new Dictionary<string, CallbackFunction>();

    public void AddListener(string method, CallbackFunction callback)
    {
        lock (callbacks)
        {
            if (!callbacks.ContainsKey(method))
            {
                callbacks.Add(method, callback);
            }
            else
            {
                callbacks[method] += callback;
            }
        }
    }

    private bool clientConnected = false;
    //TcpClient client = null;
    //NetworkStream stream = null;
    public async Task ConnectionTask(CancellationToken token)
    {
        byte[] bytes = new byte[256];
        while (!token.IsCancellationRequested)
        {
            Debug.Log("Waiting for a connection... ");

            try
            {
                client = new TcpClient();
                await client.ConnectAsync(IPAddress.Parse(ip), port);
                Debug.Log("SPClient Connected 2 " + client.Connected);
                client.ReceiveTimeout = 1500;
                client.SendTimeout = 1500;
                stream = client.GetStream();
                clientConnected = true;
                OperationState = OperationState.Ready;
                //Write("led", Enumerable.Repeat(Color.green, 60).Reverse().Select(val => ((Color32)val)).Select(val => (byte)((val.r & 0b11100000) + ((val.g & 0b11100000) >> 3) + ((val.b & 0b11000000) >> 6))).ToArray());

                while (!token.IsCancellationRequested)
                {
                    (var method, var payload) = await Read(token);
                    if (method == null) { continue; }

                    //Debug.Log(method + " " + payload);
                    try
                    {
                        lock (callbacks)
                        {
                            if (callbacks.TryGetValue(method, out var callback))
                            {
                                callback.Invoke(payload);
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e);
                    }
                }

            }
            catch (Exception e)
            {
                OperationState = OperationState.Fault;
                Debug.LogException(e);
            }
            finally
            {
                client?.Close();
                client?.Dispose();
                stream?.Close();
                stream?.Dispose();
                stream = null;
                client = null;
                clientConnected = false;
                intermediateBuffer.Clear();
                Console.WriteLine("Disconnected!");
                Thread.Sleep(100);
            }

        }
    }

    private async Task<(string, byte[])> Read(CancellationToken token)
    {

        while (client.Connected && !token.IsCancellationRequested)
        {

            if (!intermediateBuffer.Contains((byte)'\n'))
            {
                byte[] buffer = new byte[1024];
                int length = await stream.ReadAsync(buffer, 0, buffer.Length, token);
                if (length == 0) throw new Exception("Client disconnected!");

                intermediateBuffer.AddRange(buffer.Take(length));
            }
            else
            {
                int nli = intermediateBuffer.IndexOf((byte)'\n');
                List<byte> message = intermediateBuffer.Take(nli).ToList();
                intermediateBuffer.RemoveRange(0, nli + 1);
                return DecodeMessage(message);
            }
        }
        return (null, null);
    }

    public void Write(string method, string payload)
    {
        Write(method, Encoding.Default.GetBytes(payload));
    }

    public void Write(string method, byte[] payload)
    {
        //Debug.Log("TRUIO: " + method);
        lock (sendLock)
        {
            try
            {
                if (clientConnected)
                {
                    (byte[] msg, int l) = EncodeMessage(method, payload);
                    stream.Write(msg, 0, l);
                    return;
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }
    }

    private static (string, byte[]) DecodeMessage(List<byte> msg)
    {

        int sp = msg.IndexOf((byte)' ');
        string method = Encoding.Default.GetString(msg.Take(sp).ToArray());
        byte[] payload = msg.Skip(sp + 1).ToArray();
        List<byte> unescapedPayload = new List<byte>();
        bool escapeChar = false;
        for (int i = 0; i < payload.Length; i++)
        {
            if (escapeChar)
            {
                escapeChar = false;
                if (payload[i] == (byte)'n')
                {
                    unescapedPayload.Add((byte)'\n');
                    continue;
                }
            }
            else
            {
                if (payload[i] == (byte)'\\')
                {
                    escapeChar = true;
                    continue;
                }
            }
            unescapedPayload.Add((byte)payload[i]);
        }
        return (method, unescapedPayload.ToArray());
    }

    private static (byte[], int) EncodeMessage(string method, byte[] payload)
    {

        byte[] msg = new byte[method.Length + 1 + payload.Length * 2 + 1];
        int l = 0;

        for (int i = 0; i < method.Length; i++)
        {
            msg[l] = (byte)method[i];
            l++;
        }

        msg[l] = (byte)' ';
        l++;

        for (int i = 0; i < payload.Length; i++)
        {
            byte c = payload[i];
            if (c == (byte)'\\')
            {
                msg[l] = (byte)'\\';
                l++;
                msg[l] = (byte)'\\';
                l++;

            }
            else if (c == (byte)'\n')
            {
                msg[l] = (byte)'\\';
                l++;
                msg[l] = (byte)'n';
                l++;
            }
            else
            {
                msg[l] = payload[i];
                l++;
            }
        }
        msg[l] = (byte)'\n';
        l++;
        return (msg, l);
    }



#endif
        //Can
        public ICanDriver.BaudRate baudRate { get { return _baudRate; } set { _baudRate = value; /*todo set baud in device*/ } }


        bool[] IDIODriver.Inputs { get { return inputs; } }

        bool[] IDIODriver.Outputs { get { return outputs; } }

        [Configurable]
        public bool[] inputs;
        [Configurable]
        public bool[] outputs;


        public ICanDriver.BaudRate _baudRate;
        private Action<CanMessage> canMessageEvent;
        void ICanDriver.SetReceiveEvent(Action<CanMessage> onMessage)
        {
            canMessageEvent = onMessage;
        }

        void ICanDriver.Send(CanSdoRequest request)
        {
#if ROBOT

        Write("wc", request.ToBytes());
#endif
        }
        void ICanDriver.Send(CanMessage message)
        {
#if ROBOT
        Write("wc", message.ToBytes());
#endif
        }

        void IDIODriver.SetOutput(int index, bool value)
        {
#if ROBOT
        Write("wpo", new byte[] { (byte)index, (byte)(value ? 1 : 0) });
#endif
        }
    }
}