using UnityEngine;

public class RosForwardController : RobotController
{
    [Configurable]
    public RosDevice rosDevice;
    [Configurable]
    public string topicName = "robot_pose";
    [Configurable]
    public RosComType rosComType;
    public enum RosComType {
        Subscribe,
        Publish,
    }

    public RobotObject targetObject;
    public string variableName;
    public string messageType;
    [Configurable]
    public MiControllDriver mi;

    TruPublisher<RosSharp.RosBridgeClient.MessageTypes.Std.Float64> asdf;
    public override void Initialize() {
        base.Initialize();

        Debug.Log("Subscribe " + topicName);
        if (rosComType == RosComType.Subscribe) {
        rosDevice.Subscribe<RosSharp.RosBridgeClient.MessageTypes.Geometry.PoseWithCovarianceStamped>(topicName, OnScan);
        } else {
            asdf = rosDevice.GetPublisher<RosSharp.RosBridgeClient.MessageTypes.Std.Float64>(topicName);
        }

    }

    protected override void Update() {
#if ROBOT
        asdf?.Publish(new RosSharp.RosBridgeClient.MessageTypes.Std.Float64(mi.txPdo1.VEL_ActualVel));
#endif
    }


    void OnScan(RosSharp.RosBridgeClient.MessageTypes.Geometry.PoseWithCovarianceStamped scan) {
        Debug.Log("receive " + topicName + " " + scan.ToString());

    }

  
}
