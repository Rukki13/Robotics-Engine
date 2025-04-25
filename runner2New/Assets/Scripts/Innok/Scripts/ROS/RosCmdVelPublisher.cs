
using RosMessageTypes.Geometry;
using UnityEngine;

public class RosCmdVelPublisher : RosConnector
{
    public override void StopRosTopic()
    {

    }

    public override void StartPublisherROSTopic()
    {
        GetNodeHandle().RegisterPublisher<TwistStampedMsg>(RosTopic_Name);
        Debug.Log("Started publisher on topic " + RosTopic_Name);
    }

    public override void StartSubscriberROSTopic()
    {

    }

    public void PublishVelocity(UnityEngine.Vector3 linear, UnityEngine.Vector3 angular)
    {
        // Create message

        TwistStampedMsg msgT = new TwistStampedMsg();
        msgT.header = new RosMessageTypes.Std.HeaderMsg();
        msgT.twist = new TwistMsg();

        msgT.twist.linear = new Vector3Msg();
        msgT.twist.angular = new Vector3Msg();

        msgT.twist.linear.x = linear.x;
        msgT.twist.linear.y = linear.y;
        msgT.twist.linear.z = linear.z;

        msgT.twist.angular.x = angular.x;
        msgT.twist.angular.y = angular.y;
        msgT.twist.angular.z = angular.z;
        GetNodeHandle().Publish(RosTopic_Name, msgT);

    }
}
