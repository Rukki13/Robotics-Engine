using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System;
using System.Threading;
using System.Linq;

public class SerialPortTcpClient : SerialPortClient
{
    public string ip;
    public int port;
    TcpClient client;
    NetworkStream stream;
    bool connect = true;


    public static object connectionLock = new object();
    public override bool connected {get { return client != null ? client.Connected : false; } }
    public void Initialize(string ip, int port) {
        this.ip = ip;
        this.port = port;
    }

    private void Awake() {
        Connect();
    }

    public override void Connect() {
        connect = true;
    }

    private void OnApplicationQuit() {
        Disconnect();
    }
    // Start is called before the first frame update
    void CheckConnection() {
        lock (connectionLock) {
            if (connect) {
                while (connect && !connected) {
                    //Debug.Log("SPClient Connected 1 " + ((client == null) ? "" : client.Connected));
                    try {

                        try { stream?.Close(); } catch { }
                        try { client?.Close(); } catch { }
                        Thread.Sleep(500);

                        client = new TcpClient();
                        client.Connect(new IPEndPoint(IPAddress.Parse(ip), port));
                        //Debug.Log("SPClient Connected 2 " + client.Connected);
                        stream = client.GetStream();
                        stream.ReadTimeout = 1500;
                        stream.WriteTimeout = 1500;
                        //Debug.Log("SPClient Connected 3 " + client.Connected);
                    } catch (Exception e) {
                        Debug.LogException(e);
                    }
                }
            }
        }
    }

    public override void  Disconnect() {
        connect = false;
        try { stream?.Close(); } catch { }
        try { client?.Close(); } catch { }
    }

    string intermediateBuffer = "";
    public override string ReadLine() {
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
                    return message;
                }
            } catch(Exception e) {
                Debug.LogException(e);
            }
        }
        throw new Exception("Not Connected");
    }



    public void Send(string method, byte[] payload) {
        try {
            while (connect) {
                CheckConnection();

                //Debug.Log("Send: " + method + " " + string.Join(" ", payload.Select(val => ((byte)val).ToString())));



                byte[] msg = new byte[method.Length + 1 + payload.Length * 2 + 1];
                int l = 0;

                for (int i = 0; i < method.Length; i++) {
                    msg[l] = (byte)method[i];
                    l++;
                }

                msg[l] = (byte)' ';
                l++;

                for (int i = 0; i < payload.Length; i++) {
                    byte c = payload[i];
                    if (c == (byte)'\\') {
                        msg[l] = (byte)'\\';
                        l++;
                        msg[l] = (byte)'\\';
                        l++;

                    } else if (c == (byte)'\n') {
                        msg[l] = (byte)'\\';
                        l++;
                        msg[l] = (byte)'n';
                        l++;
                    } else {
                        msg[l] = payload[i];
                        l++;
                    }
                }
                msg[l] = (byte)'\n';
                l++;



                //CheckConnection();
                //string escapedPayload = payload.Replace("\\", "\\\\").Replace("\n", "\\n");
                //byte[] bytes = Encoding.Default.GetBytes(method + " " + escapedPayload + "\n");
                stream.Write(msg, 0, l);
                return;
            }

        } catch (Exception e) {
            Debug.LogException(e);
            Thread.Sleep(1);
        }
        throw new Exception("Not Connected");
    }
    public override void WriteLine(string message) {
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

}
