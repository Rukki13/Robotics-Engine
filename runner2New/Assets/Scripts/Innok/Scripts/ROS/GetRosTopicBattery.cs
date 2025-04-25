using System.Collections;
using System.Collections.Generic;
using RosMessageTypes.Sensor;
using UnityEngine;

public class GetRosTopicBattery : RosConnector
{
    public void stringCallback(BatteryStateMsg msg)
    {
        InnokManager.main.UpdateBattery(msg.percentage);
    }

    public override void StopRosTopic()
    {

    }

    public override void StartPublisherROSTopic()
    {

    }

    public override void StartSubscriberROSTopic()
    {
        GetNodeHandle().Subscribe<BatteryStateMsg>(RosTopic_Name, stringCallback);
        Debug.Log("Started subscriber for topic " + RosTopic_Name);
    }
}


