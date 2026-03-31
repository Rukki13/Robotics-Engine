using System;
using System.Linq;
using fairino;
using UnityEngine;

public class Fairino : MonoBehaviour
{
    private Robot robot;

    private void Start()
    {
        Initialize();
    }

    private void Initialize()
    {
        robot = new Robot();
        string path = "D://log/";
        robot.LoggerInit(FrLogType.BUFFER, FrLogLevel.INFO, path, 5, 5);
        // robot.SetLoggerLevel(FrLogLevel.INFO);
        robot.SetReconnectParam(false, 100, 1000);
        int rrpc = robot.RPC("192.168.58.2");

        string ip = "";
        string version = "";

        robot.GetSDKVersion(ref version);
        Debug.Log($"SDK version : {version}");
        robot.GetControllerIP(ref ip);
        Debug.Log($"controller ip : {ip}");

        DescPose pose = new();
        robot.GetActualTCPPose(0, ref pose);
        Debug.Log($"pose: {pose.tran.x:F4}, {pose.tran.y:F4}, {pose.tran.z:F4}  {pose.rpy.rx:F4}, {pose.rpy.ry:F4}, {pose.rpy.rz:F4}");

        JointPos joints = new();
        robot.GetActualJointPosDegree(0, ref joints);

        Debug.Log($"joints: {string.Join(", ", from j in joints.jPos select $"{j:F4}")}");
    }
}
