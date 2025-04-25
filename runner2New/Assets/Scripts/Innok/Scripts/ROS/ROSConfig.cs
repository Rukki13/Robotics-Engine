using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Robotics.ROSTCPConnector;
using UnityEngine.UI;
using System.Threading.Tasks;
using System;
using System.Linq;

public class ROSConfig : MonoBehaviour
{
    public static ROSConfig main = null;

    public ROSConnection rosMaster;

    public System.Action ConfigDone;

    public string MasterIP { get; private set; }

    [Header("Rostopic")]

    public RosCmdVelPublisher velocityPublisher;
    public RosInnokService rosInnokService;

    public GetRosTopicCurrentMission getRosTopicCurrentMission;
    public GetRosTopicBattery getRosTopicBattery;

    public GetRosTopicRobotPos getRosTopicRobotPos;
    public GetRosTopicMap getRosTopicMap;

    public GetRosTopicActiveMissions getRosTopicActiveMissions;

    public GetRosTopicIntialPose getRosTopicIntialPose;

    public bool rosIsConnected { get; private set; } = false;

    private void Awake()
    {
        if (main == null)
        {
            main = this;
        }
        else
        {
            Debug.LogError("Multiple RosConfig!");
        }
    }

    private List<RosConnectorScripts> rosConnectorScripts = new List<RosConnectorScripts>();
    private void Start()
    {
        // publish velocity

        //rosConnectorScripts.Add(new RosConnectorScripts()
        //{
        //    name = "velocity",
        //    rosScript = velocityPublisher,
        //    isActive = true,
        //    //rosTopicName = "/cmd_vel"
        //    rosTopicName = "/cmd_vel",
        //    isPublisher = true
        //}) ;

        rosConnectorScripts.Add(new RosConnectorScripts()
        {
            name = "map",
            rosScript = getRosTopicMap,
            isActive = true,
            //rosTopicName = "/cmd_vel"
            rosTopicName = "/map",
            isPublisher = false
        });

        rosConnectorScripts.Add(new RosConnectorScripts()
        {
            name = "pose",
            rosScript = getRosTopicRobotPos,
            isActive = true,
            //rosTopicName = "/cmd_vel"
            rosTopicName = "/amcl_pose",
            isPublisher = false
        });

        rosConnectorScripts.Add(new RosConnectorScripts()
        {
            name = "service",
            rosScript = rosInnokService,
            isActive = true,
            rosTopicName = "",
            isPublisher = true
        });
        
        rosConnectorScripts.Add(new RosConnectorScripts()
        {
            name = "battery",
            rosScript = getRosTopicBattery,
            isActive = true,
            //rosTopicName = "/cmd_vel"
            rosTopicName = "/battery_state",
            isPublisher = false
        });
        
        rosConnectorScripts.Add(new RosConnectorScripts()
        {
            name = "current_mission",
            rosScript = getRosTopicCurrentMission,
            isActive = true,
            //rosTopicName = "/cmd_vel"
            rosTopicName = "/current_mission",
            isPublisher = false
        });

        rosConnectorScripts.Add(new RosConnectorScripts()
        {
            name = "active_mission",
            rosScript = getRosTopicActiveMissions,
            isActive = true,
            //rosTopicName = "/cmd_vel"
            rosTopicName = "/active_missions",
            isPublisher = false
        });

        //rosConnectorScripts.Add(new RosConnectorScripts()
        //{
        //    name = "set_initial_pose",
        //    rosScript = getRosTopicIntialPose,
        //    isActive = true,
        //    //rosTopicName = "/cmd_vel"
        //    rosTopicName = "/initialpose",
        //    isPublisher = true
        //});

    }

    private void OnApplicationQuit()
    {
        CloseConnections();
    }

    public void CloseConnections()
    {

        foreach (var r in rosConnectorScripts)
        {
            if (r.rosScript != null)
                r.rosScript.StopRosTopic();
        }

        rosMaster.Disconnect();
    }

    private void AddRosTopics()
    {
        Task addtopic = Task.Run(() =>
        {
            //Debug.Log("RosScripts Active: " + string.Join("\n", rosConnectorScripts.Select(r => r.name + " " + r.rosScript + " " + r.isActive)));
            foreach (var r in rosConnectorScripts)
            {

                try {

                    if (r.rosScript != null)
                    {
                        if (r.isActive)
                        {
                            //Debug.Log("Starting ROSSCript " + r.name);
                            r.rosScript.RosTopic_Name = r.rosTopicName;
                            r.rosScript.SetRosMaster(rosMaster);
                            if (r.isPublisher)
                            {
                                r.rosScript.StartPublisherROSTopic();
                            }
                            else
                            {
                                r.rosScript.StartSubscriberROSTopic();
                            }
                        }
                    }
                }
                catch (Exception e)
                {
                    Debug.LogError($"Can not add topic {r.rosTopicName}, {e}");
                }


            }
        });

    }

    public void InitializedROS(string t_masterip)
    {
        MasterIP = t_masterip;
    }

    public void ConfigEnteredBtn() // Gui function
    {
        //ROSConnection.SetIPPref(MasterIP);
        if (rosMaster == null)
            rosMaster = ROSConnection.GetOrCreateInstance();        
        StartCoroutine(CheckRosConnection());
    }


    private IEnumerator CheckRosConnection()
    {
        bool startApp = false;
        float lastTimedisconnection = Time.time;
        float waitTime = 3;
        yield return new WaitForSeconds(5);
        while (true)
        {
            if (rosMaster != null)
            {
                if (!startApp)
                {
                    rosIsConnected = true;
                    Debug.Log("Connect to ROS at " + MasterIP + ":10000");
                    if (ConfigDone != null)
                        ConfigDone();
                    // sometimes you need waitting time to connect topic to ROS
                    yield return new WaitForSeconds(10);
                    AddRosTopics();
                    startApp = true;
                    waitTime = 60;
                }
                lastTimedisconnection = Time.time;
            }
            else
            {
                if (Time.time - lastTimedisconnection > waitTime * 2)
                {
                    // Ros Disconneted and app should be restarted
                    rosIsConnected = false;
                    break;
                }
            }
            yield return new WaitForSeconds(waitTime);
        }
        string error = "Error: TruOS FAILED TO CONTACT MASTER AT " + MasterIP + ":11311.";
        Debug.Log(error);
    }


  



    [System.Serializable]
    public class RosConnectorScripts
    {
        public string name;
        public RosConnector rosScript;
        public string rosTopicName;
        public bool isActive;
        public bool isPublisher;
    }



}

[System.Serializable]
public class RosIPs
{
    public string masterIP = "";
    public string localIP = "";
}
