using System.Linq;
using TruOS.Shared;
using UnityEngine;

public class RosLidarDriver : Driver, ILidarDriver {
     [Configurable]
    public LidarDevice lidarDevice;

    [Configurable]
    public RosDevice rosDevice;

    [Configurable]
    public string topicName = "/scan/filtered";




    public override void Initialize() {
        base.Initialize();
        if (Ownership == Ownership.Local) {
            Debug.Log("Subscribe " + topicName);
            //rosDevice.Subscribe<RosSharp.RosBridgeClient.MessageTypes.Sensor.LaserScan>(topicName, OnScan);
            //rosDevice.Subscribe<RosSharp.RosBridgeClient.MessageTypes.Sensor.LaserScan>(topicName, OnScan, System.TimeSpan.FromMilliseconds(0), 1, int.MaxValue, SubscriberCompression.Cbor, false);
            rosDevice.Subscribe<RosSharp.RosBridgeClient.MessageTypes.Sensor.LaserScan>(topicName, OnScan, System.TimeSpan.FromMilliseconds(0), 1, int.MaxValue, SubscriberCompression.None, false);
            Debug.Log("Subscribe 2" + topicName);
        }

    }

    void OnScan(RosSharp.RosBridgeClient.MessageTypes.Sensor.LaserScan scan) {
        Debug.Log("Receive " + topicName);
        lidarDevice.SetLocalPoints(scan.ranges.Select((val, index) => RotatePoint(new Vector2(val, 0), scan.angle_min + (index * scan.angle_increment))).Where(val => val.sqrMagnitude != 0 && !float.IsNaN(val.x) && !float.IsNaN(val.y)).ToList());
    }

    private static Vector2 RotatePoint(Vector2 point, float angle) {
        float cos = Mathf.Cos(angle);
        float sin = Mathf.Sin(angle);
        return new Vector2(
            cos * point.x - sin * point.y,
            sin * point.x + cos * point.y
        );
    }
}
