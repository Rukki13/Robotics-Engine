using System.Collections;
using System.Collections.Generic;
using RosMessageTypes.Sensor;
using RosMessageTypes.Nav;

using UnityEngine;

public class GetRosTopicMap : RosConnector
{

    public void stringCallback(OccupancyGridMsg msg)
    {
        float scaleMap = 1 / msg.info.resolution;

        UnityEngine.Quaternion q = new UnityEngine.Quaternion((float)msg.info.origin.orientation.x, (float)msg.info.origin.orientation.y,
            (float)msg.info.origin.orientation.z, (float)msg.info.origin.orientation.w);
        UnityEngine.Vector3 pose = new UnityEngine.Vector3((float)msg.info.origin.position.x, (float)msg.info.origin.position.y, (float)msg.info.origin.position.z);

        InnokManager.main.RequestUpdateMapFromROS((int)msg.info.width, (int)msg.info.height, msg.data, scaleMap, pose, q);
    }

    public override void StopRosTopic()
    {

    }

    public override void StartSubscriberROSTopic()
    {
        GetNodeHandle().Subscribe<OccupancyGridMsg>(RosTopic_Name, stringCallback);
        Debug.Log("Started subscriber for topic " + RosTopic_Name);
    }

    public override void StartPublisherROSTopic()
    {

    }
}


