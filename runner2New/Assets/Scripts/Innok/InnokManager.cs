using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using UnityEngine.UIElements;

public class InnokManager : MonoBehaviour
{
    //public SpriteRenderer spriteRenderer_newmap;
    public GameObject robotObject_newMap;




    //public TMP_Dropdown mission_dropdown;

    //public TextMeshProUGUI currentMission;
    //public TextMeshProUGUI battery;


    public DateTime lastSetCurrentMissionRunning = DateTime.Now;
    public string currentMissionRunning = "";
    public List<string> activeMissions = new List<string>();
    public float currentBattery = 0;
    public List<string> innokMissionList = new List<string>();

    public static InnokManager main;

    private void Awake()
    {
        main = this;
    }


    public string masterIp = "10.21.34.10";
    //public string localIp = "10.21.34.172";
    // Start is called before the first frame update
    void Start()
    {
        //StartCoroutine(StartStuff());
        ROSConfig.main.InitializedROS(masterIp);
        ROSConfig.main.ConfigEnteredBtn();

        StartCoroutine(UpdateInnokService());
    }


    IEnumerator StartStuff() {
        yield return new WaitForSecondsRealtime(10);
        
    }


    public Vector2 position;
    public float rotation;
    // Update is called once per frame
    void Update()
    {

       // Debug.Log("currentMissionRunning" + currentMissionRunning);
        //if (rostopicMapUpdated && !rosUpdateMapisRunning)
        //{
        //    StartCoroutine(UpdateMapFromROS());
        //    rostopicMapUpdated = false;
        //}
        position = new Vector3(poseRobot_newMap.x - offestTwoMaps.x, poseRobot_newMap.y - offestTwoMaps.y);
        rotation = -orientationRobot_newMap - angleTwoMaps;
        robotObject_newMap.transform.position = new Vector3(position.x, robotObject_newMap.transform.position.y, position.y);
        robotObject_newMap.transform.eulerAngles = new Vector3(0, -orientationRobot_newMap - angleTwoMaps, 0);

        lock (activeMissions)
        {
            if (activeMissions.Count == 0)
            {
                currentMissionRunning = "";
            }
        }
        //KILL IT WITH FIRE BEFORE IT LAYS EGGS>>>>>>>>>>>>>>>>>>>>>>>>>
        if (!string.IsNullOrWhiteSpace(getCurrentMapName))
        {
            getCurrentMapResult = GetCurrentMap(getCurrentMapName);
            getCurrentMapName = "";
        }
        //<<<<<<<<<<<<<<<<<<<<<<<KILL IT WITH FIRE BEFORE IT LAYS EGGS

        //currentMission.text = $"Current mission: {currentMissionRunning}";
        //battery.text = $"Battery: {currentBattery.ToString("F0")} %";
    }

    #region ROSMap

    private bool rostopicMapUpdated = false;
    private bool rosUpdateMapisRunning = false;
    private float requestmapScale_ros;
    private int requestheightmap_ros;
    private int requestwidthmap_ros;
    private sbyte[] dataMap;
    private Texture2D txt_map_ros;
    private Vector3 rosPosOffsetMap;
    private Quaternion rosRotOffsetMap;

    private Vector2 poseRobot_newMap;
    private float orientationRobot_newMap;

    private Vector2 offestTwoMaps;
    private float angleTwoMaps;

    //private IEnumerator UpdateMapFromROS()
    //{
    //    rosUpdateMapisRunning = true;
    //    yield return new WaitForSeconds(10);
    //    txt_map_ros = new Texture2D(requestwidthmap_ros, requestheightmap_ros);
    //    var colors = txt_map_ros.GetPixels32();
    //
    //    List<sbyte> data = new List<sbyte>(dataMap);
    //    for (int i = 0; i < dataMap.Length; i++)
    //    {
    //        //if (dataMap[i] > 5)
    //        //    colors[i] = Color.gray;
    //        if (dataMap[i] > 0)
    //        {
    //            colors[i] = Color.black;
    //        }
    //        else if (dataMap[i] == 0)
    //            colors[i] = Color.white;
    //        else
    //        {
    //            colors[i] = Color.gray;
    //
    //        }
    //    }
    //    txt_map_ros.SetPixels32(colors);
    //    txt_map_ros.Apply();
    //
    //
    //    Vector2 t_size = new Vector2((float)txt_map_ros.width / requestmapScale_ros, (float)txt_map_ros.height / requestmapScale_ros);
    //    Vector2 offsetMap = new Vector2(rosPosOffsetMap.x, rosPosOffsetMap.y) - offestTwoMaps;
    //    //+ new Vector2 (mirmanagerSelected.robotGameObject.transform.position.x, mirmanagerSelected.robotGameObject.transform.position.z);
    //
    //    Vector3 planeposition = new Vector3(t_size.x / 2 + offsetMap.x, 0, t_size.y / 2 + offsetMap.y);
    //
    //    spriteRenderer_newmap.transform.eulerAngles = new Vector3(90, 0, 0);
    //    spriteRenderer_newmap.transform.localScale = new Vector3(1, 1, 1);
    //    var mapImage = Sprite.Create(txt_map_ros, new Rect(0, 0, txt_map_ros.width, txt_map_ros.height), new Vector2(0, 0));
    //    spriteRenderer_newmap.sprite = mapImage;
    //    Vector3 t_scaleImage = spriteRenderer_newmap.bounds.extents * 2;
    //    spriteRenderer_newmap.transform.localScale = new Vector3(t_size.x / t_scaleImage.x, t_size.y / t_scaleImage.z, 1);
    //    spriteRenderer_newmap.transform.position = new Vector3(planeposition.x - spriteRenderer_newmap.bounds.extents.x, 0,
    //        planeposition.z - spriteRenderer_newmap.bounds.extents.z);
    //
    //
    //    spriteRenderer_newmap.transform.RotateAround(robotObject_newMap.transform.position, new Vector3(0, 1, 0), -angleTwoMaps);// = new Vector3(90, -angleTwoMaps, 0);
    //
    //    yield return new WaitForSeconds(20);
    //    rosUpdateMapisRunning = false;
    //
    //}

    public void RequestUpdateMapFromROS(int t_widthmap, int t_heightmap, sbyte[] t_dataMap, float t_mapScale, Vector3 t_offset, Quaternion t_rot)
    {
        requestheightmap_ros = t_heightmap;
        requestwidthmap_ros = t_widthmap;
        dataMap = t_dataMap;
        rostopicMapUpdated = true;
        requestmapScale_ros = t_mapScale;
        rosPosOffsetMap = t_offset;
        rosRotOffsetMap = t_rot;
        
    }


    #endregion


    public void UpdateRosPose(Vector3 t_pose, Quaternion t_q)
    {
        poseRobot_newMap = new Vector2(t_pose.x, t_pose.y);
        orientationRobot_newMap = t_q.eulerAngles.z;
        Debug.Log($"orientationRobot_newMap: {orientationRobot_newMap} , poseRobot_newMap { poseRobot_newMap}");
    }

    public void CurrentMissionRos(string t_name)
    {
        currentMissionRunning = t_name;
        lastSetCurrentMissionRunning = DateTime.Now;
        //Debug.Log("currentMissionRunning  " + currentMissionRunning);
    }

    public void ActiveMissionRos(string[] t_names)
    {
        lock (activeMissions)
        {
            activeMissions.Clear();
            activeMissions.AddRange(t_names);
        }
    }

    public void UpdateBattery(float value)
    {
        currentBattery = value;
    }
    //KILL IT WITH FIRE BEFORE IT LAYS EGGS>>>>>>>>>>>>>>>>>>>>>>>>>

    public string getCurrentMapName;
    public Map getCurrentMapResult;
    public Map GetCurrentMap(string mapName) {
        ROSConfig.main.getRosTopicMap.SetRosMaster(ROSConfig.main.rosMaster);
        bool done = false;
        Map map = new Map();
        map.mapVersion = 2;
        map.info.name = mapName;
        map.info.id = mapName + System.Guid.NewGuid().ToString().Replace("-", "");




       for (int i = 0; i < 100 && !rostopicMapUpdated; i++) {
           Thread.Sleep(100);
       }
        Debug.Log("rostopicMapUpdated " + rostopicMapUpdated);
       float scaleMap = requestmapScale_ros;
       UnityEngine.Quaternion q = rosRotOffsetMap;
       UnityEngine.Vector3 pose = rosPosOffsetMap;
       
       txt_map_ros = new Texture2D(requestwidthmap_ros, requestheightmap_ros);
       var colors = txt_map_ros.GetPixels32();
       
       sbyte[] data = dataMap;
       for (int i = 0; i < data.Length; i++)
       {
           if (data[i] > 0)
           {
               colors[i] = Color.red;
           }
           //else if (data[i] == 0)
           //    colors[i] = Color.black;
           else
           {
               colors[i] = Color.black;
           }
       }
       txt_map_ros.SetPixels32(colors);
       txt_map_ros.Apply();
       map.SetMapTexture(txt_map_ros);
       map.info.size = new Vector2((float)txt_map_ros.width / scaleMap, (float)txt_map_ros.height / scaleMap);
       map.info.offset = new Vector2(pose.x, pose.y);
       map.info.resolution = new Vector2Int(txt_map_ros.width, txt_map_ros.height);
       
       
       MapManager.main.SaveMap(map);
       StartTruOS.main.ChangeMapOnParameterTruOS(map);

        return map;

    }




    //<<<<<<<<<<<<<<<<<<<<<<<KILL IT WITH FIRE BEFORE IT LAYS EGGS


    private IEnumerator UpdateInnokService()
    {

        while (true) {
            if (ROSConfig.main.rosIsConnected) {

                Debug.Log("Debug1 " + ROSConfig.main);
                Debug.Log("Debug2 " + ROSConfig.main.rosInnokService);
                if (ROSConfig.main.rosInnokService == null) {
                    ROSConfig.main.rosInnokService = FindObjectOfType<RosInnokService>();
                }
                Debug.Log("Debug3 " + ROSConfig.main.rosInnokService);
                yield return ROSConfig.main.rosInnokService.GetListMissions(callback => {
                    lock (innokMissionList) {
                        innokMissionList.Clear();
                        innokMissionList.AddRange(callback);
                    }
                });
            }
            yield return new WaitForSeconds(5);
        }
    }

    public void StartMission(string missionName = "Test")
    {
        lock (innokMissionList) {
            StartCoroutine(ROSConfig.main.rosInnokService.StartMission(missionName, "0", callback => {

            }));
        }
    }

    public void PauseMission()
    {
        StartCoroutine(ROSConfig.main.rosInnokService.SetPauseAction(true, callback => {

        }));
    }

    public void ContinueMission()
    {
        StartCoroutine(ROSConfig.main.rosInnokService.SetPauseAction(false, callback => {

        }));
    }

    public void StopMission()
    {
        StartCoroutine(ROSConfig.main.rosInnokService.StopMission(false, callback => {

        }));
    }



   





}