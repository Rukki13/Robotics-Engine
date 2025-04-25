using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Robotics.ROSTCPConnector;
using UnityEngine;

public class RosLidar : MonoBehaviour {
    public string topicName = "/scan/filtered";
    public LidarSensor sensor;
    void Start() {
        Debug.Log("Subscribe " + topicName);
        ROSConnection.GetOrCreateInstance().Subscribe<RosMessageTypes.Sensor.LaserScanMsg>(topicName, OnScan);

    }

    void OnScan(RosMessageTypes.Sensor.LaserScanMsg scan) {
        sensor.SetLocalPoints(scan.ranges.Select((val, index) => RotatePoint(new Vector2(val, 0), scan.angle_min + (index * scan.angle_increment))).Where(val => !float.IsNaN(val.x) && !float.IsNaN(val.y)).ToList());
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
