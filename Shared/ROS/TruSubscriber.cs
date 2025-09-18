using System;
using System.Threading.Tasks;
using RosSharp.RosBridgeClient;
using UnityEngine;

public class TruSubscriber<T> where T : Message
{
    public readonly string topic;
    public readonly float timeStep;
    public readonly bool ensureThreadSafety = false;

    public Action<T> callback;

    private readonly TimeSpan _subscriptionTimeout = TimeSpan.FromSeconds(1);
    private TruRosConnector _rosConnector;
    private bool _subscribed = false;

    public TruSubscriber(TruRosConnector rosConnector, string topic, Action<T> callback, TimeSpan timeStep, bool ensureThreadSafety)
    {
        this.topic = topic;
        this.timeStep = (float)timeStep.TotalSeconds;
        this.ensureThreadSafety = ensureThreadSafety;
        this.callback = callback;
        _rosConnector = rosConnector;

        Task task = Task.Run(Subscribe);
    }

    public TruSubscriber(TruRosConnector rosConnector, string topic, Action<T> callback) : this(
        rosConnector, topic, callback, TimeSpan.Zero, false)
    { }

    ~TruSubscriber()
    {
        if (_subscribed)
        {
            _rosConnector.RosSocket.Unsubscribe(topic);
        }
    }

    private void Subscribe()
    {
        if (!_rosConnector.IsConnected.WaitOne(_subscriptionTimeout))
        {
            Debug.LogError("Failed to subscribe: RosConnector not connected");
            return;
        }

        _rosConnector.RosSocket.Subscribe<T>(topic, ReceiveMessage, (int)(timeStep * 1000), ensureThreadSafety: ensureThreadSafety); // the rate(in ms in between messages) at which to throttle the topics
        _subscribed = true;
    }

    private void ReceiveMessage(T message)
    {
        try
        {
            callback(message);
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error in subscription callback for topic {topic}: {ex}");
        }
    }
}
