using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class HandEyeKinova : MonoBehaviour
{



    


    public TruRobotCommand.RobotCommandControllerKinova robotCommandControllerKinova;


    public Transform rgbPoint;
    public Transform boardPoint;

    public Transform tcpPoint;
    public Transform coordinatesystemKinova;
    public Transform targetPoint;

    
    public Transform parentSavePoses;
    public Transform scanPoint;
    // Start is called before the first frame update
    void Start()
    {
        poses_string = "np.array([";
        rot_string = "";

        rgbPoint.localPosition = new Vector3(-0.00251211f, 0.05871209f, -0.00903579f);

        Vector3 C1 = new Vector3(-0.99979839f, -0.01973518f, -0.00370076f);
        Vector3 C2 = new Vector3(0.01968749f, -0.99972793f, 0.01250859f);
        Vector3 C3 = new Vector3(-0.00394662f, 0.01243321f, 0.99991492f);


        Quaternion rot = TransformationManager.main.RotationToQuaternion(C1, C2, C3);
        Quaternion rotUnity = new Quaternion(rot.x, -rot.y, -rot.z, rot.w);
        rgbPoint.localRotation = rotUnity;


        string path = Application.streamingAssetsPath + "/json_points.txt";
        //Read the text from directly from the test.txt file
        StreamReader reader = new StreamReader(path);
        LoadPointsFromJson(reader.ReadToEnd());
        reader.Close();




    }


//    [[ 0.00251211]
//    [ 0.05871209]
//    [-0.00903579]] 
//Rotation: 
//[[-0.99979839  0.01968749 -0.00394662]
//    [-0.01973518 -0.99972793  0.01243321]
//    [-0.00370076  0.01250859  0.99991492]]

    // Update is called once per frame
    void Update()
    {
        //boardPoint.transform.localPosition = new Vector3(-robotCommandControllerKinova.MarkerPose.x,
        //    robotCommandControllerKinova.MarkerPose.y,
        //    robotCommandControllerKinova.MarkerPose.z);
        //
        //Quaternion q = TransformationManager.main.AxisAngleToQuaternion(robotCommandControllerKinova.MarkerRote);
        //boardPoint.transform.localRotation = new Quaternion(q.x, -q.y, -q.z, q.w);



    }


    //float[] savedPoint = new float[6];
    //bool saved = false;
    public void SavePose()
    {
        GameObject go = new GameObject();
         
        go.transform.SetParent(parentSavePoses);
        go.name = "point " + go.transform.GetSiblingIndex();
        go.transform.position = tcpPoint.position;
        go.transform.rotation = tcpPoint.rotation;
    }

    public void SaveGripper()
    {
        GameObject go = new GameObject();

        go.transform.SetParent(parentSavePoses);
        go.name = "CloseGripper " + go.transform.GetSiblingIndex();
        go.transform.position = tcpPoint.position;
        go.transform.rotation = tcpPoint.rotation;
    }


    public void SaveDetectionPoint()
    {
        scanPoint.position = tcpPoint.position;
        scanPoint.rotation = tcpPoint.rotation;
    }


    public void RunTest()
    {
        StartCoroutine(IERunTest());
    }

    public IEnumerator IERunTest()
    {
        yield return new WaitForSeconds(1);

        robotCommandControllerKinova.SetTCP(GetKinovaTcpCommand(scanPoint.position, scanPoint.rotation));

        while (true)
        {
            if (Vector3.Distance(tcpPoint.position, scanPoint.position) < 0.03)
                break;
            yield return new WaitForSeconds(1);
        }
        Debug.Log("reach detection point");
        yield return new WaitForSeconds(2);
        FindMarker();
        yield return new WaitForSeconds(6);

        // update points


        for (int i = 0; i < parentSavePoses.childCount; i++)
        {
            if (parentSavePoses.GetChild(i).name.Contains("CloseGripper"))
            {
                robotCommandControllerKinova.CloseGripper();
                yield return new WaitForSeconds(2);
            }
            else if (parentSavePoses.GetChild(i).name.Contains("OpenGripper"))
            {
                robotCommandControllerKinova.OpenGripper();
                yield return new WaitForSeconds(2);
            }
            else if (parentSavePoses.GetChild(i).name.Contains("GlobalPoint"))
            {
                robotCommandControllerKinova.SetTCP(GetKinovaTcpCommandBasedonCS(kinovaPoints.poses[i + 2], Quaternion.Euler(kinovaPoints.rots[i + 2])));
                while (true)
                {
                    if (Vector3.Distance(tcpPoint.localPosition, kinovaPoints.poses[i + 2]) < 0.03)
                        break;

                    yield return new WaitForSeconds(1);
                }
            }
            else
            {
                robotCommandControllerKinova.SetTCP(GetKinovaTcpCommand(parentSavePoses.GetChild(i).position, parentSavePoses.GetChild(i).rotation));
                while (true)
                {
                    if (Vector3.Distance(tcpPoint.position, parentSavePoses.GetChild(i).position) < 0.03)
                        break;

                    yield return new WaitForSeconds(1);
                }
            }


            yield return new WaitForSeconds(2);
            Debug.Log("reach point");
        }

    }

    public void GoToPose()
    {
        //if (saved)
        //{
        //    robotCommandControllerKinova.SetTCP(savedPoint);
        //}
    }

    public void GoToTarget()
    {

        robotCommandControllerKinova.SetTCP(GetKinovaTcpCommand(targetPoint.position, targetPoint.rotation));

    }

    private float[] GetKinovaTcpCommand(Vector3 pose_global, Quaternion rot_global)
    {
        Vector3 pose = coordinatesystemKinova.InverseTransformPoint(pose_global);
        Quaternion rot = Quaternion.Inverse(coordinatesystemKinova.rotation) * rot_global;

        Vector3 roteuler_kinova = TransformationManager.main.ToEulerAngles(new Quaternion(rot.x, -rot.y, -rot.z, rot.w), false);
        Vector3 poseKinova = pose;
        poseKinova.x = -poseKinova.x;
        return new float[6] {
                poseKinova.x, poseKinova.y, poseKinova.z, roteuler_kinova.x, roteuler_kinova.y, roteuler_kinova.z };
    }

    private float[] GetKinovaTcpCommandBasedonCS(Vector3 pose, Quaternion rot)
    {


        Vector3 roteuler_kinova = TransformationManager.main.ToEulerAngles(new Quaternion(rot.x, -rot.y, -rot.z, rot.w), false);
        Vector3 poseKinova = pose;
        poseKinova.x = -poseKinova.x;
        return new float[6] {
                poseKinova.x, poseKinova.y, poseKinova.z, roteuler_kinova.x, roteuler_kinova.y, roteuler_kinova.z };
    }



    private string poses_string = "";
    private string rot_string = "";


    public void FindMarker()
    {
        robotCommandControllerKinova.SendMarkerCommand();
        StartCoroutine(IEFindMarker());
    }

    private IEnumerator IEFindMarker()
    {
        yield return new WaitForSeconds(5);
        boardPoint.transform.position = rgbPoint.TransformPoint(new Vector3(-robotCommandControllerKinova.MarkerPose.x,
    robotCommandControllerKinova.MarkerPose.y,
    robotCommandControllerKinova.MarkerPose.z));

        Quaternion q = TransformationManager.main.AxisAngleToQuaternion(robotCommandControllerKinova.MarkerRote);
        var q_unity = new Quaternion(q.x, -q.y, -q.z, q.w);
        boardPoint.transform.rotation = rgbPoint.transform.rotation * q_unity;
    }

    public void ButtonClicked()
    {

        poses_string += "[" +
            robotCommandControllerKinova.CurrentTcp[0].ToString("F8") + "," +
            robotCommandControllerKinova.CurrentTcp[1].ToString("F8") + "," +
            robotCommandControllerKinova.CurrentTcp[2].ToString("F8") + "],\n";

        Quaternion q = TransformationManager.main.ToQuaternion( new Vector3(
            robotCommandControllerKinova.CurrentTcp[3],
            robotCommandControllerKinova.CurrentTcp[4],
            robotCommandControllerKinova.CurrentTcp[5]), false);

        Vector3 rotaxis = TransformationManager.main.QuaternionToAxisAngle(q);

        rot_string += "[" +
            rotaxis.x.ToString("F8") + "," +
            rotaxis.y.ToString("F8") + "," +
            rotaxis.z.ToString("F8") + "],\n";

    }

    public void PrintPose()
    {
        Debug.Log(poses_string + "])");
        Debug.Log(rot_string + "])");

    }


    public void SavePointToJson()
    {
        KinovaPoints kinovaPoints = new KinovaPoints();


        kinovaPoints.poses.Add(scanPoint.position);
        kinovaPoints.rots.Add(scanPoint.eulerAngles);
        kinovaPoints.typeMovement.Add(0);

        kinovaPoints.poses.Add(boardPoint.position);
        kinovaPoints.rots.Add(boardPoint.eulerAngles);
        kinovaPoints.typeMovement.Add(0);

        for (int i = 0; i < parentSavePoses.childCount; i++)
        {
            kinovaPoints.poses.Add(parentSavePoses.GetChild(i).localPosition);
            kinovaPoints.rots.Add(parentSavePoses.GetChild(i).localEulerAngles);

            if (parentSavePoses.GetChild(i).name.Contains("CloseGripper"))
            {
                kinovaPoints.typeMovement.Add(1);
            }
            else if (parentSavePoses.GetChild(i).name.Contains("OpenGripper"))
            {
                kinovaPoints.typeMovement.Add(2);
            }
            else
            {
                kinovaPoints.typeMovement.Add(0);
            }
            
        }

        string json = JsonUtility.ToJson(kinovaPoints);


        Debug.Log("json: " + json);

    }

    public KinovaPoints kinovaPoints;
    public void LoadPointsFromJson(string t_json)
    {
        kinovaPoints = JsonUtility.FromJson<KinovaPoints>(t_json);

        scanPoint.position = kinovaPoints.poses[0];
        scanPoint.eulerAngles = kinovaPoints.rots[0];

        boardPoint.position = kinovaPoints.poses[1];
        boardPoint.eulerAngles = kinovaPoints.rots[1];

        for (int i =2; i < kinovaPoints.poses.Count; i++)
        {
            GameObject go = new GameObject();

            go.transform.SetParent(parentSavePoses);

            if (kinovaPoints.typeMovement[i] == 0)
            {
                go.name = "point " + go.transform.GetSiblingIndex();
            }
            else if (kinovaPoints.typeMovement[i] == 1)
            {
                go.name = "CloseGripper " + go.transform.GetSiblingIndex();
            }
            else if (kinovaPoints.typeMovement[i] == 2)
            {
                go.name = "OpenGripper " + go.transform.GetSiblingIndex();
            }
            else if (kinovaPoints.typeMovement[i] == 3)
            {
                go.name = "GlobalPoint " + go.transform.GetSiblingIndex();
            }

            go.transform.localPosition = kinovaPoints.poses[i];
            go.transform.localEulerAngles = kinovaPoints.rots[i];

        }

    }

    [System.Serializable]
    public class KinovaPoints
    {
        public List<Vector3> poses = new List<Vector3>();
        public List<Vector3> rots = new List<Vector3>();
        public List<int> typeMovement = new List<int>();


    }



}
