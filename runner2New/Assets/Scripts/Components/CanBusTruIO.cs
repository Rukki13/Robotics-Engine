using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Threading;

using UnityEngine;

using System.Net.Sockets;
using System.Text;
using System.Linq;
using System.Reflection;

public class CanBusTruIO : CanBusInterface {
    public override bool ready { get { return truio != null ? truio.ready : false; ; } }

    //public string ip;
    //public int port;
    public THE_TruIO truio;
   

    private void Awake() {
        //Connect();
    }
    protected override void Start() {
        useReceiveThread = false;
        base.Start();
        truio.AddListener("rc", OnReceive);

    }
    protected override void Update() {
        base.Update();
    }

    protected override void OnApplicationQuit() {
        base.OnApplicationQuit();
       // try { Disconnect(); } catch { }
    }

    void OnReceive(byte[] bytes) {
        ProcessMessage(new CanMessage(bytes));
    }

    protected override void Send(CanSdoRequest request) {
        truio.Write("wc", request.ToBytes());
    }

    /*
     * 
    NetworkStream stream;
    bool connect = false;
    public static object connectionLock = new object();
  
    public void Connect() {
        connect = true;
    }

    // Start is called before the first frame update
    void CheckConnection() {
        lock (connectionLock) {
            if (connect) {
                while (connect && !ready) {

                    Debug.Log("SPClient Connected 1 " + ((client == null) ? "false" : client.Connected));
                    try {

                        try { stream?.Close(); } catch { }
                        try { client?.Close(); } catch { }
                        Thread.Sleep(500);

                        client = new TcpClient();
                        client.Connect(new IPEndPoint(IPAddress.Parse(ip), port));
                        Debug.Log("SPClient Connected 2 " + client.Connected);
                        stream = client.GetStream();
                        stream.ReadTimeout = 1500;
                        stream.WriteTimeout = 1500;
                        Debug.Log("SPClient Connected 3 " + client.Connected);
                    } catch (Exception e) {
                        Debug.LogException(e);
                    }
                }
            }
        }
    }



    string intermediateBuffer = "";

    public string ReadLine() {
        while (connect) {
            try {
                CheckConnection();
                if (!intermediateBuffer.Contains('\n')) {
                    byte[] buffer = new byte[1024];
                    int length = stream.Read(buffer, 0, buffer.Length);
                    intermediateBuffer += Encoding.Default.GetString(buffer, 0, length);
                } else {
                    int nli = intermediateBuffer.IndexOf('\n');
                    string message = intermediateBuffer.Substring(0, nli);
                    intermediateBuffer = intermediateBuffer.Remove(0, nli + 1);
                    Debug.Log(message);

                    return message;
                }
            } catch (Exception e) {
                Debug.LogException(e);
            }
        }
        throw new Exception("Not Connected");
    }

    public  void WriteLine(string message) {
        Debug.Log(message);
        while (connect) {
            try {
                CheckConnection();
                byte[] bytes = Encoding.Default.GetBytes(message + "\n");
                stream.Write(bytes, 0, bytes.Length);
                return;
            } catch (Exception e) {
                Debug.LogException(e);
                Thread.Sleep(1);
            }
        }
        throw new Exception("Not Connected");

    }


    //public byte[] ReadLine() {
    //    while (connect) {
    //        try {
    //            CheckConnection();
    //
    //            if (!(intermediateBuffer.Contains((byte)'\n') && intermediateBuffer.Count >= 1 + intermediateBuffer[0] + 10)) {
    //                byte[] buffer = new byte[1024];
    //                int length = stream.Read(buffer, 0, buffer.Length);
    //                intermediateBuffer.AddRange(buffer.Take(length));
    //            } else {
    //                if(intermediateBuffer[intermediateBuffer[0] + 1 + 10] != (byte)'\n') {
    //                    Debug.LogError("Error while receiving message");
    //                }
    //                byte[] message = intermediateBuffer.Take(intermediateBuffer[0] + 10).ToArray();
    //                intermediateBuffer.RemoveRange(0, 1 + intermediateBuffer[0] + 10);
    //                return message;
    //
    //
    //            }
    //        } catch (Exception e) {
    //            Debug.LogException(e);
    //        }
    //    }
    //    throw new Exception("Not Connected");
    //}
    //
    //public void WriteLine(byte[] message) {
    //    while (connect) {
    //        try {
    //            CheckConnection();
    //            stream.Write(message, 0, message.Length);
    //            return;
    //        } catch (Exception e) {
    //            Debug.LogException(e);
    //            Thread.Sleep(1);
    //        }
    //    }
    //    throw new Exception("Not Connected");
    //
    //}
    //List<byte> intermediateBuffer = new List<byte>();

    public void Disconnect() {
        connect = false;
        try { stream?.Close(); } catch { }
        try { client?.Close(); } catch { }
    }
  */
}


