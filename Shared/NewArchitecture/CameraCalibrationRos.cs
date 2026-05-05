using System.Threading;
using TruOS.Shared;
using UnityEngine;

public class CameraCalibrationRos : RobotDevice {
    [Configurable]
    public RosDevice rosDevice;

    [ExportFunction("capture")]
    public void Capture([ExportParameter("waittime", defaultValue = 10000)] int waittime) {
        Debug.Log("ROS Calib start");
        Thread.Sleep(waittime);
        bool done = false;
        bool success = false;
        rosDevice.CallService<RosSharp.RosBridgeClient.MessageTypes.Std.Empty, RosSharp.RosBridgeClient.MessageTypes.Std.TriggerResponse>("/handeye_calibration/capture", new RosSharp.RosBridgeClient.MessageTypes.Std.Empty(), 
            delegate (RosSharp.RosBridgeClient.MessageTypes.Std.TriggerResponse response) {
                done = true;
                success = response.success;
                Debug.Log("ROS Calib " + response.success + " " + response.message);
        });
        while (!done) {
            Thread.Sleep(1);
        }

        if (!success) {
            throw new System.Exception("Detect marker did not work");
        }
    }

   

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
