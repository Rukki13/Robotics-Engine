using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;
using TruMirManager;
using System;

public class MiRDriver : Driver, ILocalizationDriver, IBatteryDriver {

    public MiRApi api = new MiRApi();

    [Configurable]
    public LocalizationComponent localizationComponent;

    [Configurable]
    public string robotIP = "192.168.12.40";

    [Configurable]
    public string apiKey = "RGlzdHJpYnV0b3I6NjJmMmYwZjFlZmYxMGQzMTUyYzk1ZjZmMDU5NjU3NmU0ODJiYjhlNDQ4MDY0MzNmNGNmOTI5NzkyODM0YjAxNA==";
    [SerializeField]
    public int MIRStateId { get; private set; } = -1;
    [SerializeField]
    public string MIRstatus { get; private set; } = "";
    [SerializeField]
    public string MIRmapID { get; private set; } = "";
    [SerializeField]
    public string url { get; private set; } = "";
    [SerializeField]
    public float linearVelocity { get; private set; } = 0;
    [SerializeField]
    public float angularVelocity { get; private set; } = 0;
    [SerializeField]
    public float battery_percentage { get; private set; } = 0;
    [SerializeField]
    public string mission_text /*{ get; private set; } = ""*/;

    [SerializeField]
    public int currentMissionQueueID /*{ get; private set; }*/ = 0;

    [SerializeField]
    public string currentOrder { get; private set; } = "";

    [SerializeField]
    public string MiRName { get; private set; } = "";
    [SerializeField]
    public string robotName { get; private set; } = "";

    public int lastMissionQueueID { get; private set; } = -1;
    public bool connectionEstablished = false;

    Thread updateThread;


    public override void Initialize() {
        base.Initialize();
        if(ownership == Ownership.Local) {
            InitMIR();
        }
    }

    public void InitMIR() {
        if (!connectionEstablished) {
            api.apiKey = apiKey;
            url = api.GetAddressMIRAPI(robotIP);
            updateThread?.Abort();
            updateThread = new Thread(UpdateThread);
            updateThread.Start();

        }
    }

    public override void StopExecution()
    {
        PauseRobot();
        ClearMissions();
    }

    protected override void OnDestroy() {
        base.OnDestroy();
        updateThread?.Abort();
    }
    protected override void OnApplicationQuit() {
        base.OnApplicationQuit();
        updateThread?.Abort();
    }

    private void UpdateThread() {
        bool checkConnectivity = false;

        Thread.Sleep(1000);
        while (true) {
            Thread.Sleep(500);

            var t_mirstatus = api.GetMIRStatus(url);
            if (t_mirstatus != null) {
                localizationComponent.position = new Vector3(t_mirstatus.position.x,0, t_mirstatus.position.y);
                localizationComponent.rotation = Quaternion.Euler(new Vector3(0, 90-t_mirstatus.position.orientation, 0));

                localizationComponent.root.robotTransform.localPosition = localizationComponent.position;
                localizationComponent.root.robotTransform.localRotation = localizationComponent.rotation;

                MIRstatus = t_mirstatus.state_text;
                MIRStateId = t_mirstatus.state_id;
                MIRmapID = t_mirstatus.map_id;
                linearVelocity = t_mirstatus.velocity.linear;
                angularVelocity = t_mirstatus.velocity.angular;
                battery_percentage = t_mirstatus.battery_percentage;
                mission_text = t_mirstatus.mission_text;
                MiRName = t_mirstatus.robot_name + " " + t_mirstatus.serial_number;
                robotName = t_mirstatus.robot_name;
                connectionEstablished = true;
                if (!checkConnectivity) {

                    //connected?.Invoke(true);
                    checkConnectivity = true;
                }

                if (currentMissionQueueID != t_mirstatus.mission_queue_id) {
                    if (t_mirstatus.mission_queue_id == 0) {
                        currentOrder = "None";
                    } else {
                        var q_m = api.GetMissionQueue(url, t_mirstatus.mission_queue_id);
                        var g_m = api.GetMissionData(url, q_m.mission_id);
                        currentOrder = g_m.name;
                    }

                }
                currentMissionQueueID = t_mirstatus.mission_queue_id;
            } else {
                MIRstatus = "No Connection";
                Debug.Log("No connection " + robotIP);
                if (!checkConnectivity) {
                    //connected?.Invoke(false);
                    Debug.Log("Connection Lost restarting " + robotIP);
                    checkConnectivity = true;
                }
                connectionEstablished = false;
            }



            if (!connectionEstablished) {
                Thread.Sleep(1000);
            }
        }

    }

    [ExportFunction("PlayProgram")]
    public void PlayProgram(string guid) {
        RunAgainRobot();
        lastMissionQueueID = api.RunMission(url, guid);
        Thread.Sleep(2000);
        while (true)
        {
            if (ProgramController.Paused())
            {
                PauseRobot();
                while (ProgramController.Paused())
                {
                    Thread.Sleep(50);
                }
                RunAgainRobot();
            }

            if (api.GetStatusMissionQueue(url, lastMissionQueueID) == "Done")
            {
                Debug.Log("Mission Done");
                lastMissionQueueID = -1;
                break;
            }
            Thread.Sleep(300);
        }
    }

    public void RunRobot() {
        if (MIRStateId != 3 && MIRStateId != 5) {
            StartCoroutine(api.IERunRobot(url));
        }
    }

    public void PauseRobot() {
        api.StopRobot(url);
    }

    public void RunAgainRobot() {
        api.RunRobot(url);
    }

    public void ClearMissions() {
        api.ClearMissions(url);
    }

    public void RunMission(string t_missionID = "ee777f17-e2dc-11ea-b258-94c691159d44") {
        RunAgainRobot();
        lastMissionQueueID = api.RunMission(url, t_missionID);
        WaitForMission();
    }

    public void ContinueMission() {
        RunAgainRobot();
        WaitForMission();
    }

    public void UpdateDockingMission(string t_guidMarker, string t_missionID = "ee777f17-e2dc-11ea-b258-94c691159d44") {
        api.UpdateDockingMission(url, t_missionID, t_guidMarker);
    }

    public void SaveMarkers(Vector3 t_PoseMarker, List<string> t_markerNames, List<Vector3> t_OffsetPoses) {
        for (int i = 0; i < t_markerNames.Count; i++) {
            api.SaveDockerOnMir(MIRmapID, url, t_markerNames[i], new Vector2(t_PoseMarker.x, t_PoseMarker.y), t_PoseMarker.z,
                new Vector2(t_OffsetPoses[i].x, t_OffsetPoses[i].y), t_OffsetPoses[i].z);
        }
    }


    public void GoToTarget(Vector2 pose, float orientation) {
        lastMissionQueueID = api.MoveToTarget(url, pose, orientation);
        RunAgainRobot();
        WaitForMission();
    }

    public void WaitForMission() {
        Thread.Sleep(2000);
        while (true) {
            if (api.GetStatusMissionQueue(url, lastMissionQueueID) == "Done") {
                Debug.Log("Mission Done");
                lastMissionQueueID = -1;
                break;
            }
            Thread.Sleep(300);
        }
    }



    public void PingMiR(string t_ip, System.Action<bool, string> callback) {
        url = api.GetAddressMIRAPI(t_ip);
        Debug.Log("url:" + url);
        var t_r = api.PingMir(url);
        if (t_r == null) {
            callback?.Invoke(false, "");
        } else {
            callback?.Invoke(true, t_r.robot_name + " " + t_r.serial_number);

        }
    }



    public void GetMarker() {
        var pos = api.GetPosMarker(url, "Elabo marker 6", MIRmapID);

        Debug.Log("Pos Marker = " + pos[0]);
        Debug.Log("Pos Marker = " + pos[1]);
    }

    public string FindGuidMarker(string t_markerName) {
        return api.FindGuidMarker(url, MIRmapID, t_markerName);
    }

    public void GetPoseNames(System.Action<string[], string[]> callback) {
        api.GetPoseNames(url, MIRmapID, (n, g) => {
            callback(n, g);
        });
    }

    public Vector3[] GetPositionWithGuid(string t_guid) {
        return api.GetPositionWithGuid(url, t_guid);
    }



    public void GetMarkerNames(System.Action<string[], string[]> callback) {
        api.GetMarkerNames(url, MIRmapID, (n, g) => {
            callback(n, g);
        });
    }

    public void UpdateMarkerOffset(string guid, Vector3 offset) {
        api.UpdatePosMarker(url, guid, offset, true);
    }

    public void TestUpdateMarker() {
        api.UpdatePosMarker(url, "Elabo marker 6", new Vector3(10.4f, 10.4f, -15), false);
    }

    public void SaveMirImageOnFolder(System.Action<string> callback, string t_fileName = "map.png") {
        if (connectionEstablished) {
            var t_imgdata = api.GetMapImage(url, MIRmapID);
            var pathImage = Application.persistentDataPath + "/" + t_fileName;
            File.WriteAllBytes(pathImage, t_imgdata);
            callback?.Invoke(pathImage);
        } else
            callback?.Invoke("");
    }

    public void GetImageData(System.Action<byte[]> callback, string t_fileName = "map.png") {
        var t_path = Application.persistentDataPath + "/" + t_fileName;
        if (File.Exists(t_path)) {

            byte[] img = File.ReadAllBytes(t_path);
            callback?.Invoke(img);
        } else {
            if (connectionEstablished) {
                var t_imgdata = api.GetMapImage(url, MIRmapID);
                callback?.Invoke(t_imgdata);
            } else
                callback?.Invoke(null);
        }
    }




    public List<(string name, string guid)> GetMissions() {
        return api.GetMissions(url);
    }

    public string GetDetailMiR() {
        string det = string.Format("MiR Status: {0}\n" +
            "Battery Percentage: {1}%\n" +
            "Mission Text: {2}\n"
            , MIRstatus, battery_percentage.ToString("F0"), mission_text);
        return det;
    }

    Thread recordingThread;
    void ILocalizationDriver.StartMapping(EnvironmentMap map) {
        if (recordingThread == null) {
            mapping = true;
            recordingThread = new Thread(() => RecordingThread(map));
            recordingThread.Start();
        }
    }
    bool mapping;
    void ILocalizationDriver.StopMapping() {
        mapping = false;
    }


    void ILocalizationDriver.SetSeedPosition(Transformation seedTransformation) {
        //throw new System.NotImplementedException();
    }



    public void RecordingThread(EnvironmentMap map) {
        try {
            Debug.Log("Start Mapping");
            long recordingStart = DateTime.Now.Ticks;

            while (mapping) {
                Thread.Sleep(100);
            }

            Debug.Log("Import Map " + map.name);
            
            var mapData = api.GetMapData(url, MIRmapID);
            var t_imgdata = mapData.base_map;
            PlayerLoopActionManager.main.AddPlayerLoopAction(delegate () {


                var tex = new Texture2D(1,1);
                tex.filterMode = FilterMode.Point;
                tex.LoadImage(System.Convert.FromBase64String(t_imgdata));
                map.lastRecordingTime = recordingStart;

                map.size = new Vector2((float)tex.width * 0.05f, (float)tex.height * 0.05f);
                map.mapOrigin = new Vector2(-mapData.origin_x, -mapData.origin_y);


                map.mapTexture = tex;
                map.Initialize();
                map.SetDirty();

            }).WaitOne(10_000);

        } catch (Exception e) {
            Debug.LogException(e);
        } finally {
            recordingThread = null;
        }
    }

    BatteryChargeInfo IBatteryDriver.GetBatteryChargeInfo() {
        return new BatteryChargeInfo(battery_percentage, false);
    }

    void ILocalizationDriver.ImportCurrentMap(EnvironmentMap map)
    {
        throw new NotImplementedException();
    }
}