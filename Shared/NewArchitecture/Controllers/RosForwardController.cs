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

    [Configurable]
    public RobotObject targetObject;
    [Configurable]
    public string variableName;
    [Configurable]
    public string messageType;
    [Configurable]
    public MiControllDriver mi;

    TruPublisher<RosSharp.RosBridgeClient.MessageTypes.Std.Float64> asdf;

    VarInfo field;
    public override void Initialize() {
        base.Initialize();
        try {

            field = VarInfo.Create(targetObject.GetType(), variableName);

            if (rosComType == RosComType.Subscribe) {
                rosDevice.Subscribe<RosSharp.RosBridgeClient.MessageTypes.Geometry.PoseWithCovarianceStamped>(topicName, OnReceive);

            } else {
                asdf = rosDevice.GetPublisher<RosSharp.RosBridgeClient.MessageTypes.Std.Float64>(topicName);
            }
        } catch (System.Exception ex) {
            Debug.LogException(ex);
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
    void OnReceive(RosSharp.RosBridgeClient.Message msg) {

    }

    protected override void OnDestroy() {
        base.OnDestroy();

    }
    /*
      private TruRosConnector _rosConnector;

    public TruPublisher(TruRosConnector rosConnector, string topic)
    {
        this.topic = topic;
        _rosConnector = rosConnector;
        publicationId = _rosConnector.RosSocket.Advertise<T>(topic);
    }

    ~TruPublisher()
    {
        _rosConnector.RosSocket.Unadvertise(topic);
    }

    public void Publish(T message)
    {
        _rosConnector.RosSocket.Publish(publicationId, message);
    }
    */

}
