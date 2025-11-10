using System;
using System.Threading;
using RosSharp.RosBridgeClient;
using RosSharp.RosBridgeClient.Protocols;
using UnityEngine;

/// <summary>
/// This is just the RosSharp.RosBridgeClient.RosConnector class without the inheritance from MonoBehaviour.
/// </summary>
public class TruRosConnector 
{
    public enum ConnState { Connecting, Connected, Failed }

    public RosVersion selectedRosVersion = RosVersion.ROS2;
    public TimeSpan timeout = TimeSpan.FromSeconds(10);
    public RosSocket RosSocket { get; private set; }
    public RosSocket.SerializerEnum Serializer;
    public Protocol protocol;
    public string RosBridgeServerUrl = "ws://localhost:9090";

    public ManualResetEvent IsConnected { get; private set; }

    public ConnState ConnectionState { get; private set; } = ConnState.Connecting;

    public TruRosConnector(string rosBridgeServerUrl, TimeSpan timeout, RosSocket.SerializerEnum serializer, Protocol protocol, RosVersion selectedRosVersion = RosVersion.ROS2)
    {
        this.selectedRosVersion = selectedRosVersion;
        this.timeout = timeout;
        Serializer = serializer;
        this.protocol = protocol;
        RosBridgeServerUrl = rosBridgeServerUrl;

        IsConnected = new ManualResetEvent(false);
        new Thread(ConnectAndWait).Start();
    }

    ~TruRosConnector()
    {
        RosSocket.Close();
    }

    protected void ConnectAndWait()
    {
        RosSocket = ConnectToRos(protocol, RosBridgeServerUrl, OnConnected, OnClosed, Serializer);

        if (!IsConnected.WaitOne(timeout))
        { 
            Debug.LogError("Failed to connect to RosBridge at: " + RosBridgeServerUrl);
            ConnectionState = ConnState.Failed;
        }
        else
        {
            ConnectionState = ConnState.Connected;
        }
    }

    public static RosSocket ConnectToRos(Protocol protocolType, string serverUrl, EventHandler onConnected = null, EventHandler onClosed = null, RosSocket.SerializerEnum serializer = RosSocket.SerializerEnum.Microsoft)
    {
        IProtocol protocol = ProtocolInitializer.GetProtocol(protocolType, serverUrl);
        protocol.OnConnected += onConnected;
        protocol.OnClosed += onClosed;

        return new RosSocket(protocol, serializer);
    }

    private void OnConnected(object sender, EventArgs e)
    {
        IsConnected.Set();
        Debug.Log("Connected to RosBridge: " + RosBridgeServerUrl);
    }

    private void OnClosed(object sender, EventArgs e)
    {
        IsConnected.Reset();
        Debug.Log("Disconnected from RosBridge: " + RosBridgeServerUrl);
    }

}
