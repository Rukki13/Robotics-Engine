using System.Collections;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;

public class SocketClientRebel : MonoBehaviour
{
    private string IPAdress = "192.168.0.1";
    private int Port = 8000;
    private Thread socketClientThread;
    public bool isconnected = false;
    private string meesageFromSocket = "";
    Socket sender;

    public CriControllerRebel criControllerRebel;

    public void ConnectToIP(string ip)
    {
        IPAdress = ip;
        Port = 3920;
        StartClient();
    }

    public void StartClient()
    {
        Debug.Log("Executing client");
        socketClientThread = new Thread(new ThreadStart(ExecuteClient));
        socketClientThread.Name = "Socket client";
        socketClientThread.Start();
    }

    private void ExecuteClient()
    {
        try
        {
            IPAddress ipAddr = IPAddress.Parse(IPAdress);
            IPEndPoint localEndPoint = new IPEndPoint(ipAddr, Port);
            Debug.Log("IP Robot: " + IPAdress + " Port: " + Port);
            sender = new Socket(SocketType.Stream, ProtocolType.Tcp);
            sender.Connect(localEndPoint);
            Debug.Log("Socket connected to -> {0} " + sender.RemoteEndPoint.ToString());

            while (true)
            {
                try
                { 
                    // Data buffer 
                    byte[] messageReceived = new byte[1024];
                    int byteRecv = sender.Receive(messageReceived);
                    meesageFromSocket = Encoding.ASCII.GetString(messageReceived, 0, byteRecv);
                    criControllerRebel.ConvertMessage(meesageFromSocket);
                    isconnected = true;
                    Thread.Sleep(1);
                }
                catch (Exception e)
                {
                    Debug.Log("Unexpected exception : {0} " + e.ToString());
                    break;
                }
            }
        }
        catch (Exception e)
        {

            Debug.Log(e.ToString());
        }
        Debug.Log("Robot Disconnected");
        isconnected = false;
        Disconnect();
    }


    public void Send(string msg)
    {
        byte[] messageSent = Encoding.ASCII.GetBytes(msg);
        try
        {
            int byteSent = sender.Send(messageSent);
        }
        catch (Exception e)
        {
            Debug.Log(e.ToString());
        }
    }


    private void OnApplicationQuit()
    {
        Disconnect();
    }

    public void Disconnect()
    {
        if (sender != null)
        {
            sender.Close();
        }
        if (socketClientThread != null)
        {    
            Debug.Log("Aborting thread " + socketClientThread.Name);
            socketClientThread.Abort();

        }
        isconnected = false;
    }

}
