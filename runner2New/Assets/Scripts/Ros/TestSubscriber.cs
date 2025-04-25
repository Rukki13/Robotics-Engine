using UnityEngine;
using Unity.Robotics.ROSTCPConnector;
using RosMessageTypes;
using System.Linq;
using Intel.RealSense;
using System;

public class TestSubscriber : MonoBehaviour
{
    public GameObject cube;
    void Start() {
       
        ROSConnection.GetOrCreateInstance().Subscribe<RosMessageTypes.Sensor.LaserScanMsg>("/back_scan/filtered", OnScanBack);
        ROSConnection.GetOrCreateInstance().Subscribe<RosMessageTypes.Sensor.LaserScanMsg>("/front_scan/filtered", OnScanFront);
        
    }

    public Vector2[] laserPointsFront;
    public Vector2[] laserPointsBack;
    public Transform frontLaser;
    public Transform backLaser;


    private void Update() {
        for (int i = 0; i < laserPointsFront.Length - 1; i++) {
            Debug.DrawLine(frontLaser.TransformPoint(laserPointsFront[i].AsVector3()), frontLaser.TransformPoint(laserPointsFront[i+1].AsVector3()), Color.red);
        }
        for (int i = 0; i < laserPointsBack.Length - 1; i++) {
            Debug.DrawLine(backLaser.TransformPoint(laserPointsBack[i].AsVector3()), backLaser.TransformPoint(laserPointsBack[i + 1].AsVector3()), Color.blue);
        }

    }

    /*
      public override string ToString()
        {
            return "LaserScanMsg: " +
            "\nheader: " + header.ToString() +
            "\nangle_min: " + angle_min.ToString() +
            "\nangle_max: " + angle_max.ToString() +
            "\nangle_increment: " + angle_increment.ToString() +
            "\ntime_increment: " + time_increment.ToString() +
            "\nscan_time: " + scan_time.ToString() +
            "\nrange_min: " + range_min.ToString() +
            "\nrange_max: " + range_max.ToString() +
            "\nranges: " + System.String.Join(", ", ranges.ToList()) +
            "\nintensities: " + System.String.Join(", ", intensities.ToList());
        }*/



    void OnScanFront(RosMessageTypes.Sensor.LaserScanMsg scan) {
        laserPointsFront= scan.ranges.Select((val, index) => RotatePoint(new Vector2(val, 0), scan.angle_min + (index * scan.angle_increment))).ToArray();
      

    }
    void OnScanBack(RosMessageTypes.Sensor.LaserScanMsg scan) {
        laserPointsBack = scan.ranges.Select((val, index) => RotatePoint(new Vector2(val, 0), scan.angle_min + (index * scan.angle_increment))).ToArray();
       

    }


    private static Vector2 RotatePoint(Vector2 point, float angle) {
        float cos = Mathf.Cos(angle);
        float sin = Mathf.Sin(angle);
        return new Vector2(
            cos * point.x - sin * point.y,
            sin * point.x + cos * point.y
        );
    }
    
    private void OnApplicationQuit() {
       //ROSConnection.GetOrCreateInstance().Unsubscribe("scan/merged");
       //ROSConnection.GetOrCreateInstance().Unsubscribe("pose");
        //ROSConnection.GetOrCreateInstance().Unsubscribe("map");
    }
}
