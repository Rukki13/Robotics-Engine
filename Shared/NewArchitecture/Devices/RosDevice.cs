using System;
using System.Threading;
using RosSharp.RosBridgeClient;
using RosSharp.RosBridgeClient.Protocols;
using UnityEngine;

public class RosDevice : RobotDevice
{
    [Configurable]
    public RosVersion selectedRosVersion = RosVersion.ROS2;
    
    [Configurable]
    public int SecondsTimeout = 10;
    
    [Configurable]
    public RosSocket.SerializerEnum Serializer;
    
    [Configurable]
    public Protocol protocol;
    
    [Configurable]
    public string RosBridgeServerUrl = "ws://localhost:9090";

    private TruRosConnector _connector = null;

    public override void Initialize()
    {
        base.Initialize();
        operationState = OperationState.Initializing;

        _connector = new(RosBridgeServerUrl, TimeSpan.FromSeconds(SecondsTimeout), Serializer, protocol, selectedRosVersion);

        while (_connector.ConnectionState == TruRosConnector.ConnState.Connecting)
        {
            Thread.Sleep(25);
        }

        if (_connector.ConnectionState == TruRosConnector.ConnState.Failed)
        {
            operationState = OperationState.Fault;
        }
    }

    protected override void Update()
    {
        base.Update();
        operationState = OperationState.Ready;

        // Device update code
    }

    /// <summary>
    /// Look in the namespace RosSharp.RosBridgeClient.MessageTypes for available message types.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="topic"></param>
    /// <param name="callback"></param>
    public void Subscribe<T>(string topic, System.Action<T> callback) where T : RosSharp.RosBridgeClient.Message
    {
        new TruSubscriber<T>(_connector, topic, callback);
    }

    /// <summary>
    /// Look in the namespace RosSharp.RosBridgeClient.MessageTypes for available message types.
    /// Use the Publish() function of the returned object to publish.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="topic"></param>
    /// <returns></returns>
    public TruPublisher<T> GetPublisher<T>(string topic) where T : RosSharp.RosBridgeClient.Message
    {
        return new TruPublisher<T>(_connector, topic);
    }
}
