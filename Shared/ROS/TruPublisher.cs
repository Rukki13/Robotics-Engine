using UnityEngine;
using RosSharp.RosBridgeClient;


public class TruPublisher<T> where T : Message
{
    public readonly string topic;
    private string publicationId;

    private TruRosConnector _rosConnector;

    public TruPublisher(TruRosConnector rosConnector, string topic)
    {
        this.topic = topic;
        _rosConnector = rosConnector;
        publicationId = _rosConnector.RosSocket.Advertise<T>(topic);
    }

    ~TruPublisher()
    {
        _rosConnector.RosSocket.Unadvertise(topic);
    }

    public void Publish(T message)
    {
        _rosConnector.RosSocket.Publish(publicationId, message);
    }
}
