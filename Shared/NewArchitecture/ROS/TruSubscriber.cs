using System;
using System.Threading.Tasks;
using RosSharp.RosBridgeClient;
using UnityEngine;

public enum SubscriberCompression { None, Png, Cbor, CborRaw }

public class TruSubscriber<T> where T : Message
{
    public readonly string topic;
    public readonly float timeStep;
    public readonly int queueLength;
    public readonly int fragtmentSize;
    public readonly SubscriberCompression compression;
    public readonly bool ensureThreadSafety = false;

    public Action<T> callback;

    private readonly TimeSpan _subscriptionTimeout = TimeSpan.FromSeconds(1);
    private readonly TruRosConnector _rosConnector;
    private bool _subscribed = false;

    public TruSubscriber(TruRosConnector rosConnector,
                         string topic,
                         Action<T> callback,
                         TimeSpan timeStep,
                         int queueLength,
                         int fragtmentSize,
                         SubscriberCompression compression,
                         bool ensureThreadSafety)
    {
        this.topic = topic;
        this.timeStep = (float)timeStep.TotalSeconds;
        this.ensureThreadSafety = ensureThreadSafety;
        this.callback = callback;
        this.queueLength = queueLength;
        this.fragtmentSize = fragtmentSize;
        this.compression = compression;
        _rosConnector = rosConnector;

        Task task = Task.Run(Subscribe);
    }

    public TruSubscriber(TruRosConnector rosConnector, string topic, Action<T> callback) : this(rosConnector, topic,
        callback, TimeSpan.Zero, 1, int.MaxValue, SubscriberCompression.None, false)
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

        string compressionString = compression switch
        {
            SubscriberCompression.None => "none",
            SubscriberCompression.Png => "png",
            SubscriberCompression.Cbor => "cbor",
            SubscriberCompression.CborRaw => "cbor-raw",
            _ => throw new NotImplementedException(),
        };

        _rosConnector.RosSocket.Subscribe<T>(
            topic,
            ReceiveMessage,
            (int)(timeStep * 1000),  // the rate(in ms in between messages) at which to throttle the topics
            queueLength,
            fragtmentSize,
            compressionString,
            ensureThreadSafety);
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
            Debug.LogException(ex);
        }
    }
}
