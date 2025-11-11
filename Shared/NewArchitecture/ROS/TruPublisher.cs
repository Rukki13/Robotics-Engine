using UnityEngine;
using RosSharp.RosBridgeClient;

public abstract class TruPublisher {
    public readonly string topic;
    protected string publicationId;

    protected TruRosConnector _rosConnector;

    public void _Publish(Message message) {
        _rosConnector.RosSocket.Publish(publicationId, message);
    }

    public TruPublisher(TruRosConnector rosConnector, string topic) {
        this.topic = topic;
        _rosConnector = rosConnector;
    }
}
public class TruPublisher<T> : TruPublisher where T : Message
{
   

    public TruPublisher(TruRosConnector rosConnector, string topic):base(rosConnector, topic)
    {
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
