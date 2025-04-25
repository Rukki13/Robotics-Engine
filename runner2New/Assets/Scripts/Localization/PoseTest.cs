using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PoseTest : MonoBehaviour
{


    public LidarSensor lidarSensorFront;
    public LidarSensor lidarSensorBack;

    private Vector3 lastPos = Vector3.zero;
    private float lastYaw = 0;

    public int lastStateBoschLocalization { get; private set; } = -100;



    private Vector3 RealrobotPos = Vector3.zero;
    private float rotationRealRobot = 0;
    private void Start()
    {
        LocalizationBosch.main.NewPose += PrintPose;
        LocalizationBosch.main.NewScan += PrintScan;
        LocalizationBosch.main.NewScanMap += PrintRecordingPose;
        LocalizationBosch.main.ProcessingNewScanMap += PrintProcessingPose;
        

    }
    void Update() {

        
    }
    public void UpdateRealRobotPos(Vector3 t_pos, float t_rot) {
        RealrobotPos = t_pos;
        rotationRealRobot = ConvertBoschAngleToUnityAngle(t_rot);

        LocalizationBosch.main.pos = new Vector3(RealrobotPos.x, 0, RealrobotPos.z);
        LocalizationBosch.main.rot = Quaternion.Euler(new Vector3(0, 270 + rotationRealRobot, 0));
    }



    private float ConvertBoschAngleToUnityAngle(float t_zAngle) {
        return -t_zAngle - 180;
    }
    private void PrintPose(ClientLocalizationPoseDatagram newPose)
    {
        if (StartTruOS.main.truOSInformation.aGVMode != TruOSMode.RecordingMap)
        {
            if (lastStateBoschLocalization != newPose.LocState)
            {
                //DriveConnection.main.PublishStatusBoschMessage(newPose.LocState);
                //Localization(newPose.LocState);
                lastStateBoschLocalization = newPose.LocState;
            }
            //Debug.Log("newPose.X: " + newPose.X.ToString("F5") + " ; newPose.Y: " + newPose.Y.ToString("F5"));


            if (!float.IsNaN((float)newPose.X) && !float.IsNaN((float)newPose.Y) && !float.IsNaN((float)newPose.Yaw)
                && !float.IsInfinity((float)newPose.X) && !float.IsInfinity((float)newPose.Y) && !float.IsInfinity((float)newPose.Yaw))
            {
                lastPos = new UnityEngine.Vector3((float)newPose.X, 0, (float)newPose.Y);
                lastYaw = (float)newPose.Yaw * Mathf.Rad2Deg;
                UpdateRealRobotPos(lastPos, lastYaw);
            }
        }
    }

    private void PrintScan(ClientLocalizationVisualizationDatagram newScan)
    {
        if (StartTruOS.main.truOSInformation.aGVMode != TruOSMode.RecordingMap)
        {
            //Debug.Log("new Scan: " + newScan.ScanLength + " data = " + newScan.ScanPose[0] + "; " + newScan.ScanPose[1]) ;
            // ToDO: we have to test statePublisher
            //statePublisher.PublishMessage(newScan.LocState);

            if (LocalizationBosch.main.boschVersionF >= 1.5f - 0.05f)
            {
                if (newScan.sensorOffsetsElements.Count == 2)
                {
                    if ((int)newScan.sensorOffsetsElements[1] < newScan.ScanPose.Count)
                    {
                        lidarSensorBack.SetWorldPoints(newScan.ScanPose.GetRange(0, (int)newScan.sensorOffsetsElements[1]));
                        //FollowUnityPath.main.UpdateSensorDataFromBosch(newScan.ScanPose.GetRange(0, (int)newScan.sensorOffsetsElements[1]));
                        lidarSensorFront.SetWorldPoints(newScan.ScanPose.GetRange((int)newScan.sensorOffsetsElements[1], newScan.ScanPose.Count - (int)newScan.sensorOffsetsElements[1]));
                        //FollowUnityPath.main.UpdateBackSensorDataFromBosch(newScan.ScanPose.GetRange((int)newScan.sensorOffsetsElements[1], newScan.ScanPose.Count - (int)newScan.sensorOffsetsElements[1]));
                    }
                }
                else
                {
                    lidarSensorFront.SetWorldPoints(newScan.ScanPose);
                    //FollowUnityPath.main.UpdateSensorDataFromBosch(newScan.ScanPose);
                }

            }
            else
            {
                lidarSensorFront.SetWorldPoints(newScan.ScanPose);
                //FollowUnityPath.main.UpdateSensorDataFromBosch(newScan.ScanPose);
            }

            if (newScan.Delay > 0.9f)
            {
                LogManager.main.PublicLogManager(string.Format("Bosch: delay of Bosch: {0}, The relative delay within the system" +
                    " when processing laser scans. 0 : no delay; 1.0 : delay causes scans to drop." +
                    " For more information, check page 86 in LaserLocalizationSoftware-APIDocumentation", newScan.Delay), 1);
            }
        }

    }

    private int frameoutLaserDataToMap = 30;
    private int countLaserDataToMap = 0;
    
    private void PrintRecordingPose(ClientMapVisualizationDatagram newPose)
    {
        if (!float.IsNaN((float)newPose.X) && !float.IsNaN((float)newPose.Y) && !float.IsNaN((float)newPose.Yaw)
            && !float.IsInfinity((float)newPose.X) && !float.IsInfinity((float)newPose.Y) && !float.IsInfinity((float)newPose.Yaw))
        {
            lastPos = new UnityEngine.Vector3((float)newPose.X, 0, (float)newPose.Y);
            lastYaw = (float)newPose.Yaw * Mathf.Rad2Deg;
            UpdateRealRobotPos(lastPos, lastYaw);
            //FollowUnityPath.main.UpdateSensorDataFromBosch(newPose.ScanPose);
            lidarSensorFront.SetWorldPoints(newPose.ScanPose);
            countLaserDataToMap++;
            if (countLaserDataToMap > frameoutLaserDataToMap)
            {
                //Debug.Log("newPose.ScanPose: " + newPose.ScanPose.Count);
                //Debug.Log("newPose.ScanLength: " + newPose.ScanLength);
                //GeneratingMap.main.PrintMap(newPose.ScanPose);
                countLaserDataToMap = 0;
            }

        }
    }

    private void PrintProcessingPose(ClientMapVisualizationDatagram newPose) {
        Debug.Log("newPose.Progress" + newPose.Progress);
    }


}
