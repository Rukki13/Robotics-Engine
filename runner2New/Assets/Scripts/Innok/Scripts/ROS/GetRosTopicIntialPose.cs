using System.Collections;
using System.Collections.Generic;
using RosMessageTypes.Geometry;
using UnityEngine;

public class GetRosTopicIntialPose : RosConnector
{
    public override void StopRosTopic()
    {

    }

    public override void StartPublisherROSTopic()
    {
        GetNodeHandle().RegisterPublisher<PoseWithCovarianceStampedMsg>(RosTopic_Name);

        Debug.Log("Started publisher on topic " + RosTopic_Name);
    }

    public override void StartSubscriberROSTopic()
    {

    }

    public void PublishVelocity()
    {
        // Create message
        PoseWithCovarianceStampedMsg msg = new PoseWithCovarianceStampedMsg();
        msg.header = new RosMessageTypes.Std.HeaderMsg();
        GetNodeHandle().Publish(RosTopic_Name, msg);

    }
}
