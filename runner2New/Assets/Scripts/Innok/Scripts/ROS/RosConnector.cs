using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Robotics.ROSTCPConnector;
using System;


public abstract class RosConnector : MonoBehaviour {


	protected ROSConnection RosMasterNode = null;

	[HideInInspector]
	public string RosTopic_Name = "/robot_pose";

	protected ROSConnection GetNodeHandle()
    {
		if (RosMasterNode == null) {
			// Make sure to set RosMasterNode!
			throw new Exception ("Ros Master Node is null! Please create a RosMaster script and connect it to this script.");
		}
		return RosMasterNode;
    }

	public void SetRosMaster(ROSConnection t_rosmaster)
    {
		RosMasterNode = t_rosmaster;
	}

    public abstract void StopRosTopic();

	public abstract void StartPublisherROSTopic();
	public abstract void StartSubscriberROSTopic();



}
