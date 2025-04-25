using System.Collections;
using System.Collections.Generic;
using Unity.Robotics.ROSTCPConnector;
using RosMessageTypes.InnokBackend;
using UnityEngine;

public class GetRosTopicActiveMissions : RosConnector
{
    public void stringCallback(MissionListMsg msg)
    {
        string[] mission_names = new string[msg.missions.Length];
        for (int i =0; i < msg.missions.Length; i++)
        {
            mission_names[i] = msg.missions[i].mission_id;
        }
        InnokManager.main.ActiveMissionRos(mission_names);
    }


    public override void StopRosTopic()
    {

    }

    public override void StartPublisherROSTopic()
    {

    }

    public override void StartSubscriberROSTopic()
    {
        GetNodeHandle().Subscribe<MissionListMsg>(RosTopic_Name, stringCallback);
        Debug.Log("Started subscriber for topic " + RosTopic_Name);
    }
}

