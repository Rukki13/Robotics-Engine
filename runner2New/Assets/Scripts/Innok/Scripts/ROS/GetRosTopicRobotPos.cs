using System.Collections;
using System.Collections.Generic;
using RosMessageTypes.Geometry;
using UnityEngine;

public class GetRosTopicRobotPos : RosConnector
{
    public void stringCallback(PoseWithCovarianceStampedMsg msg)
    {
        UnityEngine.Vector3 translation = new UnityEngine.Vector3();
        UnityEngine.Quaternion rotation = new UnityEngine.Quaternion();

        translation.x = (float)msg.pose.pose.position.x;
        translation.y = (float)msg.pose.pose.position.y;
        translation.z = (float)msg.pose.pose.position.z;

        rotation.x = (float)msg.pose.pose.orientation.x;
        rotation.y = (float)msg.pose.pose.orientation.y;
        rotation.z = (float)msg.pose.pose.orientation.z;
        rotation.w = (float)msg.pose.pose.orientation.w;

        InnokManager.main.UpdateRosPose(translation, rotation);
    }


    public override void StopRosTopic()
    {
  
    }

    public override void StartPublisherROSTopic()
    {

    }

    public override void StartSubscriberROSTopic()
    {

        GetNodeHandle().Subscribe<PoseWithCovarianceStampedMsg>(RosTopic_Name, stringCallback);
        Debug.Log("Started subscriber for topic " + RosTopic_Name);
    }
}

