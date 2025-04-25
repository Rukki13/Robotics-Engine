using System.Collections;
using System.Collections.Generic;
using RosMessageTypes.InnokBackend;
using UnityEngine;

public class GetRosTopicCurrentMission : RosConnector
{
    public void stringCallback(MissionMsg msg)
    {
        InnokManager.main.CurrentMissionRos(msg.mission_id);
    }


    public override void StopRosTopic()
    {

    }

    public override void StartPublisherROSTopic()
    {

    }

    public override void StartSubscriberROSTopic()
    {

        GetNodeHandle().Subscribe<MissionMsg>(RosTopic_Name, stringCallback);
        Debug.Log("Started subscriber for topic " + RosTopic_Name);
    }
}

