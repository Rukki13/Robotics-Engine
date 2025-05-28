using Newtonsoft.Json.Linq;
using Renci.SshNet;
using RosMessageTypes.InnokBackend;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Web;
using TruMirManager;
using UnityEditor.VersionControl;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;
using UnityEngine.XR;
using static MapManager;
using static MarkerDetection;
using static TruMirManager.MIRMainController;

public class AgvServer : MonoBehaviour
{
    public static AgvServer main;

    public string dataPath;
    public string persistentDataPath;

    public AgvState debugAgvState;
    public string fleetIp;
    public string agvGuid;

    public AgvInfo agvInfo;

    public List<string> modules = new List<string>();
    public delegate void Callback<T>(T result);

    private List<Action> playerLoopRequests = new List<Action>();



    private void Awake() {
        main = this;
        dataPath = Application.persistentDataPath + "/Data/";
        persistentDataPath = Application.persistentDataPath + "/";
    }

    public IEnumerator Initialize() {
        Awake();
        if (File.Exists(dataPath + "agvInfo.json")) {
            this.agvInfo = JsonUtility.FromJson<AgvInfo>(File.ReadAllText(dataPath + "agvInfo.json"));
        } else {
            agvInfo = new AgvInfo(Guid.NewGuid().ToString(), "TruRunner", "-", false);
            File.WriteAllText(dataPath + "agvInfo.json", JsonUtility.ToJson(agvInfo));
        }
        yield return null;
    }
    private void Update() {
        var modulesType = FindObjectsOfType<Module>(false).Select(val => val.GetType()).ToList();
        var modulesAll = new List<string>();
        for (int i = 0; i < modulesType.Count; i++) {
            var currentType = modulesType[i];
            while (currentType != typeof(Module)) {
                if (currentType.GetCustomAttribute<ModuleName>() != null) {
                    modulesAll.Add(currentType.GetCustomAttribute<ModuleName>().name);
                }
                currentType = currentType.BaseType;
            }

        }
        modules = modulesAll;
        List<Action> _playerLoopRequests;
        lock (playerLoopRequests) {
            _playerLoopRequests = playerLoopRequests.ToList();
            playerLoopRequests.Clear();
        }
        for (int i = 0; i < _playerLoopRequests.Count; i++) {
            _playerLoopRequests[i].Invoke();
        }
    }

    private void AddPlayerLoopRequest(Action action) {
        lock (playerLoopRequests) { playerLoopRequests.Add(action); }
    }

    public HttpResponse<long> GetClock() {
        return new HttpResponse<long>() { result = DateTime.Now.Ticks };
    }

    public HttpResponse<bool> RealtimeCommand(string postdata) {
        //Debug.Log("Realtime " + postdata);
        RealtimeControllManager.main.AddRealtimeCommand(RealtimeControllCommand.Deserialize(postdata));
        return new HttpResponse<bool>() { result = false };
    }
    public HttpResponse<List<DiscoveredNodeInfo>> GetClusterNodes() {
        return new HttpResponse<List<DiscoveredNodeInfo>>() { result =  Cluster.main.discoveredNodesList.Prepend(Cluster.main.node.nodeDiscoveryInfo).ToList() };
    }



    public HttpResponse<bool> CheckPassword(string password) {
        try {
            var passwordPath = persistentDataPath + "/password.txt";
            if (File.Exists(passwordPath)) {
                password = HttpUtility.UrlDecode(password);
                return new HttpResponse<bool>() { result = File.ReadAllText(passwordPath).Replace("\n", "") == password };
            }
            return new HttpResponse<bool>() { result = true };

        } catch (Exception e) {
            Debug.LogException(e);
        }
        return new HttpResponse<bool>() { result = false };
    }
    public HttpResponse<string> GetConfiguration() {
        try {
            string configuration = "";
            bool done = false;
            AddPlayerLoopRequest(delegate () {
                try {
                    configuration = ConfigurationUtillity.SerializeConfiguration(ConfigurationManager.main.configuration, typeof(Configurable), out _);
                } catch (Exception e) {
                    Debug.LogException(e);
                }
                done = true;
            });
            while (!done) {
                Thread.Sleep(1);
            }
            return new HttpResponse<string>() { result = configuration }; 
        } catch (Exception e) {
            Debug.LogException(e);
        }
        return new HttpResponse<string>() { result = "" };
    }

    public HttpResponse<string> GetEnvironment() {
        try {
            string configuration = "";
            bool done = false;
            AddPlayerLoopRequest(delegate () {
                try {
                    configuration = ConfigurationUtillity.SerializeConfiguration(EnvironmentManager.main.activeEnvironment.transform, typeof(Configurable), out _);
                } catch (Exception e) {
                    Debug.LogException(e);
                }
                done = true;
            });
            while (!done) {
                Thread.Sleep(1);
            }
            return new HttpResponse<string>() { result = configuration };
        } catch (Exception e) {
            Debug.LogException(e);
        }
        return new HttpResponse<string>() { result = "" };
    }
    //public HttpResponse<string> GetRealtimeInfo() {
    //    try {
    //        string configuration = "";
    //        bool done = false;
    //        AddPlayerLoopRequest(delegate () {
    //            try {
    //                configuration = ConfigurationUtillity.SerializeConfiguration(ConfigurationManager.main.instance.transform, typeof(Realtime), out _);
    //            } catch (Exception e) {
    //                Debug.LogException(e);
    //            }
    //            done = true;
    //        });
    //        while (!done) {
    //            Thread.Sleep(1);
    //        }
    //        return new HttpResponse<string>() { result = configuration };
    //    } catch (Exception e) {
    //        Debug.LogException(e);
    //    }
    //    return new HttpResponse<string>() { result = "" };
    //}

    public HttpResponse<string> GetEnvironmentChanges(long lastStateTime) {
        try {
            string changes = "";
            bool done = false;
            AddPlayerLoopRequest(delegate () {
                try {
                    changes = EnvironmentManager.main.GetEnvironmentChanges(lastStateTime).Serialize();
                } catch (Exception e) {
                    Debug.LogException(e);
                }
                done = true;
            });
            while (!done) {
                Thread.Sleep(1);
            }
            return new HttpResponse<string>() { result = changes };
        } catch (Exception e) {
            Debug.LogException(e);
        }
        return new HttpResponse<string>() { result = "" };
    }
   

    //public HttpResponse<string> CreateEnvironmentObject(string parameters) {
    //    try {
    //        AgvClient.EnvironmentObjectCreateRequest createRequest = JsonUtility.FromJson<AgvClient.EnvironmentObjectCreateRequest>(HttpUtility.UrlDecode(parameters));
    //        string result = "";
    //        bool done = false;
    //        AddPlayerLoopRequest(delegate () {
    //            try {
    //                var createdObject = EnvironmentManager.main.activeEnvironment.CreateEnvironmentObject(SerializationUtility.FindType(createRequest.typeName),
    //                createRequest.name,
    //                EnvironmentManager.main.activeEnvironment.FindEnvironmentObjectById(createRequest.parentId),
    //                createRequest.position,
    //                createRequest.rotation);
    //
    //                result = ConfigurationUtillity.SerializeConfiguration(createdObject.transform, typeof(Configurable), out _);
    //            } catch (Exception e) {
    //                Debug.LogException(e);
    //            }
    //            done = true;
    //        });
    //        while (!done) {
    //            Thread.Sleep(1);
    //        }
    //        return new HttpResponse<string>() { result = result };
    //    } catch (Exception e) {
    //        Debug.LogException(e);
    //    }
    //    return new HttpResponse<string>() { result = "" };
    //}
  
    

    public HttpResponse<List<string>> GetBackupsList() {
        try {
            return new HttpResponse<List<string>>() { result = BackupManager.main.GetBackupsList() };
        } catch (Exception e) {
            Debug.LogException(e);
            return new HttpResponse<List<string>>() { result = new List<string>() };
        }
    }

    public HttpResponse<bool> CreateBackup(string backupname) {
        return new HttpResponse<bool>() { result = BackupManager.main.CreateBackup(backupname) };
    }

    public HttpResponse<bool> RestoreBackup(string backupname) {
        return new HttpResponse<bool>() { result = BackupManager.main.RestoreBackup(backupname) };
    }

    #region Programs
   // public HttpResponse<string> GetProgram(string name) {
   //     return new HttpResponse<string>() { result = ProgramManager.main.LoadSerializedProgram(name) };
   // }
   // public HttpResponse<bool> SaveSerializedProgram(string name, string postdata) {
   //     ProgramManager.main.SaveSerializedProgram(name, postdata);
   //     return new HttpResponse<bool>() { result = true };
   // }
   // public HttpResponse<bool> DeleteProgram(string name) {
   //     ProgramManager.main.DeleteProgram(name);
   //     return new HttpResponse<bool>() { result = true };
   // }
    #endregion




    public HttpResponse<AgvInfo> GetAgvInfo() {
        return new HttpResponse<AgvInfo>() {
            result = agvInfo
        };
    }

    //public HttpResponse<AgvRealtimeInfo> GetRealtimeInfo() {
    //    return new HttpResponse<AgvRealtimeInfo>() { result = new AgvRealtimeInfo() {
    //        //statusText = string.Join(" > ", MissionManager.main.currentMission?.mission.status),
    //        batteryPercentage = (AgvModule.main != null) ? Mathf.RoundToInt(AgvModule.main.realtimeInfo.batteryPercentage) : 0,
    //        state = debugAgvState,
    //        navStatus =  (Navigation.NavigationAgent.main != null && Navigation.NavigationAgent.main.state.path != null) ? Navigation.NavigationAgent.main.state.path.status : NavigationStatus.None,
    //        mappingStatus = (LocalizationModule.main != null) ? LocalizationModule.main.mappingStatus : MappingStatus.None,
    //        //emergencyStop = (AgvInterface.main != null) ? AgvInterface.main.emergencyStop : false,
    //        mapPosition = (AgvModule.main != null) ? AgvModule.main.realtimeInfo.position : Vector2.zero,
    //        mapRotation = (AgvModule.main != null) ? AgvModule.main.realtimeInfo.rotation : 0,
    //        mapId = StartTruOS.main.parametersTruOS.map.info.id,
    //        laserData = (AgvModule.main != null) ? AgvModule.main.realtimeInfo.laserPointsDownsampled : new List<Vector2>(),
    //        navigationPath = (AgvModule.main != null) ? AgvModule.main.realtimeInfo.navigationPath : new List<Vector2>(),
    //        hasStation = (Navigation.NavigationAgent.main != null) ? Navigation.NavigationAgent.main.state.hasStation : false,
    //        trailerAngle = (TrailerHookModule.main != null && Navigation.NavigationAgent.main != null && Navigation.NavigationAgent.main.state.hasTrailer) ? TrailerHookModule.main.trailerAngle : -999,
    //        footprintRect = (Navigation.NavigationAgent.main != null) ? Navigation.NavigationAgent.main.state.footprintRect : new Rect(0,0,0,0),
    //        modules = this.modules.ToArray(),
    //        charging = (AgvModule.main != null) ? AgvModule.main.realtimeInfo.charging : false,
    //        lifterPosition = (LifterModule.main != null) ? LifterModule.main.GetLifterHeight() : 0,
    //        armJoints = (AgvModule.main != null) ? AgvModule.main.realtimeInfo.armJoints : null,
    //        armPos = (AgvModule.main != null) ? AgvModule.main.realtimeInfo.armPos : Vector3.zero,
    //        armRot = (AgvModule.main != null) ? AgvModule.main.realtimeInfo.armRot : Vector3.zero,
    //    } };
    //}

  
    #region Modules
    public HttpResponse<string> GetModuleRealtimeInfos() {
        return new HttpResponse<string>() {
            result = ModuleRealtimeInfo.Serialize(ModuleManager.main.GetRealtimeInfo())
        };
    }

    public HttpResponse<long> ModuleRealtimeControll(string cmds) {
        cmds = System.Web.HttpUtility.UrlDecode(cmds);
        var lines = cmds.Split('\n');
        DateTime sendTime = new DateTime(long.Parse(lines[0]));

        List<ModuleRealtimeControll> realtimeComands = new List<ModuleRealtimeControll>();
        for (int i = 1; i < lines.Length; i++) {
            var line = lines[i];
            var colonIndex = line.IndexOf(':');
            string typeName = line.Substring(0, colonIndex);
            string cmdString = line.Substring(colonIndex + 1, line.Length - (colonIndex + 1));
            if (ModuleManager.main.moduleRealtimeCommandTypes.TryGetValue(typeName, out Type type)) {
                var cmd = JsonUtility.FromJson(cmdString, type) as ModuleRealtimeControll;
                ModuleManager.main.ExecuteRealtimeCommand(sendTime, cmd);
            }

        }
        return new HttpResponse<long>() { result = DateTime.Now.Ticks };// + TimeSpan.FromSeconds(3).Ticks
    }

    #endregion




    #region Missions

    public HttpResponse<List<Variable>> GetVariables() {
        return new HttpResponse<List<Variable>>() { result = MissionManager.main.GetVariables() };
    }
    public HttpResponse<Variable> GetVariable(string name) {
        return new HttpResponse<Variable>() { result = MissionManager.main.GetVariable(HttpUtility.UrlDecode(name)) };
    }
    public HttpResponse<bool> DeleteVariable(string name) {
        MissionManager.main.DeleteVariable(HttpUtility.UrlDecode(name));
        return new HttpResponse<bool>() { result = true };
    }
    public HttpResponse<bool> SetVariable(string name, string value) {
        MissionManager.main.SetVariable( HttpUtility.UrlDecode(name), HttpUtility.UrlDecode(value));
        return new HttpResponse<bool>() { result = true };
    }

    public HttpResponse<List<string>> GetMissionsList() {
        return new HttpResponse<List<string>>() { result = MissionManager.main.GetMissionNames() };
    }

    public HttpResponse<string> GetMission(string missionName) {
        return new HttpResponse<string>() { result = MissionManager.main.GetMissionByName(System.Web.HttpUtility.UrlDecode(missionName)).Serialize() };
    }
    public HttpResponse<bool> SaveMission(string missionSerialized) {
        return new HttpResponse<bool>() { result = MissionManager.main.SaveMission(System.Web.HttpUtility.UrlDecode(missionSerialized)) };
    }
    public HttpResponse<bool> DeleteMission(string missionName) {
        return new HttpResponse<bool>() { result = MissionManager.main.DeleteMission(System.Web.HttpUtility.UrlDecode(missionName)) };
    }

    #endregion

    #region Order
    public HttpResponse<bool> Pause() {
        try {
            MissionManager.main.Pause();
            return new HttpResponse<bool>() { result = true };

        } catch (Exception e) {
            Debug.LogException(e);
        }
        return new HttpResponse<bool>() { result = false };
    }
    public HttpResponse<bool> Continue() {
        try {
            MissionManager.main.Play();
            return new HttpResponse<bool>() { result = true };

        } catch (Exception e) {
            Debug.LogException(e);
        }
        return new HttpResponse<bool>() { result = false };
    }

    public HttpResponse<bool> CancelAllOrders() {
        try {
            MissionManager.main.CancelAll();
            return new HttpResponse<bool>() { result = true };

        } catch (Exception e) {
            Debug.LogException(e);
        }
        return new HttpResponse<bool>() { result = false };
    }

    public HttpResponse<bool> CancelOrder(string orderGuid) {
        try {
            if ((MissionManager.main.currentMission != null && MissionManager.main.currentMission.guid == orderGuid)) {
                MissionManager.main.Cancel(orderGuid);
            } else {
                MissionManager.main.RemoveMission(orderGuid);
            }
            return new HttpResponse<bool>() { result = true };

        } catch (Exception e) {
            Debug.LogException(e);
        }
        return new HttpResponse<bool>() { result = false };
    }


    public HttpResponse<bool> AddOrder(string missionName, string orderGuid) {
        try {
            bool success = MissionManager.main.AddOrder(missionName, orderGuid);
            if (success) {
                debugAgvState = AgvState.Busy;
                return new HttpResponse<bool>() { result = true };
            }
        } catch (Exception e) {
            Debug.LogException(e);
        }
        return new HttpResponse<bool>() { result = false };
    }
    //public IEnumerator CheckIfMissionExistsInQueue(string missionName, Callback<bool> callback) {
    //    bool exits = false;
    //    yield return HandleButtonRequest("http://" + AgvServer.main.fleetIp + $"/GetOrderQueue", delegate (List<MissionOrder> r) {
    //        exits = r.Any(val => val.missionName == missionName && val.executingAgv.id == agvGuid && ((int)val.status < (int)MissionStatus._________THRESHOLD_ISDONE_________));
    //    });
    //    callback.Invoke(exits);
    //}


    public HttpResponse<bool> AddCustomOrder(string missionserialized, string orderGuid) {
        try {
            string missionSerialized = System.Web.HttpUtility.UrlDecode(missionserialized);
            Mission mission = Mission.Deserialize(missionSerialized);
            if ((MissionManager.main.currentMission == null || string.IsNullOrEmpty(MissionManager.main.currentMission.guid)) && MissionManager.main.queuedMissions.Count == 0) {
                bool success = MissionManager.main.AddOrder(mission, orderGuid);
                if (success) {
                    debugAgvState = AgvState.Busy;
                    return new HttpResponse<bool>() { result = true };
                }
            }
        } catch (Exception e) {
            Debug.LogException(e);
        }
        return new HttpResponse<bool>() { result = false };
    }
    public HttpResponse<bool> TryExecuteFleetMissionNow(string missionserialized, string orderGuid) {
        try {
            string missionSerialized = System.Web.HttpUtility.UrlDecode(missionserialized);
            Mission mission = Mission.Deserialize(missionSerialized);
            if ((MissionManager.main.currentMission == null || string.IsNullOrEmpty(MissionManager.main.currentMission.guid)) && MissionManager.main.queuedMissions.Count == 0) {
                bool success = MissionManager.main.AddOrder(mission, orderGuid);
                if (success) {
                    debugAgvState = AgvState.Busy;
                    return new HttpResponse<bool>() { result = true };
                }
            }
        } catch (Exception e) {
            Debug.LogException(e);
        }
        return new HttpResponse<bool>() { result = false };
    }


    public HttpResponse<MissionEntry> GetOrder(string guid) {
        return new HttpResponse<MissionEntry>() { result = MissionManager.main.GetOrder(guid) };
    }
    public HttpResponse<List<MissionEntry>> GetOrders() {
        return new HttpResponse<List<MissionEntry>>() { result = MissionManager.main.GetOrders() };
    }
    
    public HttpResponse<bool> ResetMissionError(string guid) {
        if (MissionManager.main.currentMission.guid == guid) {
            MissionManager.main.currentMission.mission.ResetError();
            MissionManager.main.currentMission.status = MissionStatus.Executing;
            return new HttpResponse<bool>() { result = true };
        }
        return new HttpResponse<bool>() { result = false };

    }

    #endregion


    #region Mapping 

    public HttpResponse<string> GetRecordingMapId() {
        if (LocalizationModule.main.mappingStatus == MappingStatus.Recording) {
            return new HttpResponse<string>() { result = LocalizationModule.main.recordingMapId };
        } else {
            return new HttpResponse<string>() { result = "" };
        }
    }
    public HttpResponse<bool> StartMapRecording(string mapId, string mapname) {
        //GeneratingMap.main.RequestRecordingMap(mapId, mapname);
       // AddPlayerLoopRequest(() => GeneratingMap.main.StartCoroutine(GeneratingMap.main.RecordingMap()));
        AddPlayerLoopRequest(() => LocalizationModule.main.StartCoroutine(LocalizationModule.main.RecordMap(mapId, mapname)));
        return new HttpResponse<bool>() { result = true };
    }

    public HttpResponse<bool> StopMapRecording() {
        LocalizationModule.main.StopRecordingAndSaveMap();
        return new HttpResponse<bool>() { result = true };
    }

    public HttpResponse<bool> CancelMapRecording() {
        //GeneratingMap.main.CancelRecording();
        return new HttpResponse<bool>() { result = true };
    }


    public HttpResponse<Map> GetMap(string mapid) {
        var map = MapManager.main.maps.FirstOrDefault(val => val.info.id == mapid);
        if (map == null) {
            map = new Map();
        }
        return new HttpResponse<Map>() { result = map };
    }
    public HttpResponse<List<MapInfo>> GetMapInfos() {
        return new HttpResponse<List<MapInfo>>() { result = MapManager.main.GetMapInfos() };
    }
    public HttpResponse<bool> SaveMap(string postdata) {
        try {
            Debug.Log((postdata));
            Map map = JsonUtility.FromJson<Map>(postdata);
            MapManager.main.SaveMap(map);

            ////map.mapGrid = new Texture2D(1, 1);
            ////map.mapGrid.LoadImage(System.Convert.FromBase64String(map.base64Map));
            //lock (maps) {
            //    int mapIndex = maps.FindIndex(val => val.info.id == map.info.id);
            //    if (mapIndex != -1) {
            //        maps[mapIndex] = map;
            //    } else {
            //        maps.Add(map);
            //    }
            //}
            //SaveMap(map);

            return new HttpResponse<bool>() { result = true };
        } catch (Exception e) {
            Debug.LogException(e);
            return new HttpResponse<bool>() { result = false };
        }
    }


    //KILL IT WITH FIRE BEFORE IT LAYS EGGS ... nvmd too late >>>>>>>>>>>>>>>>>>>>>>>>>
    public HttpResponse<Map> TryGetLocalMap(string mapName) {
        //if (modules.Contains(typeof(InnokModule).GetCustomAttribute<ModuleName>().name)) {
        InnokManager.main.getCurrentMapName = mapName;

        for (int i = 0; i < 200 && !string.IsNullOrWhiteSpace(InnokManager.main.getCurrentMapName); i++) {
            Thread.Sleep(100);
        }
        return new HttpResponse<Map>() { result = InnokManager.main.getCurrentMapResult };
        //}
        return new HttpResponse<Map>();
    }
    public HttpResponse<ImportData> TryImportLocalMap() {

        //if(FindObjectOfType<MirModule>(false) != null) {
        var mapData = MIRMainController.main.GetMapData(MIRManager.main.url, MIRManager.main.MIRmapID);
        var importedMap = new Map();

        importedMap.info = new MapInfo() {
            id = MIRManager.main.MIRmapID,
            name = mapData.name,
            offset = new Vector2(mapData.origin_x, mapData.origin_y),
            resolution = new Vector2Int(mapData.meta_data.width, mapData.meta_data.height),
            size = new Vector2(mapData.meta_data.width, mapData.meta_data.height) * 0.05f,
        };

        importedMap.base64Map = mapData.map;
        List<MapMarker> importedMarkers = new List<MapMarker>();
        MIRManager.main.GetMarkers(delegate (List<MirMapPositionData> mapPositionDatas) {
            Debug.Log(string.Join("\n,", mapPositionDatas.Select(val => JsonUtility.ToJson(val, true))));
            var vlMarkers = mapPositionDatas.Where(val => val.type_id == 11).ToList();
            for (int i = 0; i < mapPositionDatas.Count; i++) {
                var mapPosData = mapPositionDatas[i];
                switch (mapPosData.type_id) {
                    case 11:
                        Vector3 pos = MIRManager.main.GetMarkerPos(mapPosData.guid);
                        importedMarkers.Add(new MapMarker() {
                            guid = mapPosData.guid, name = mapPosData.name, mapId = importedMap.info.id, markerType = MapMarkerType.VL,
                            x = pos.x, y = pos.y, r = pos.y
                        });
                        break;
                }
            }
        });

        return new HttpResponse<ImportData>() { result = new ImportData() { map = importedMap, markers = importedMarkers } };
        //} else {
        //    return new HttpResponse<Map>() { result = null };
        //}

    }


    //<<<<<<<<<<<<<<<<<<<<<<<<<<<<KILL IT WITH FIRE BEFORE IT LAYS EGGS ... nvmd too late

    #endregion

    #region MapObjects





    public HttpResponse<List<MapPosition>> GetPositions(string mapId) {
        if (string.IsNullOrEmpty(mapId)) {
            return new HttpResponse<List<MapPosition>>() { result = MapManager.main.positions };
        } else {
            return new HttpResponse<List<MapPosition>>() { result = MapManager.main.positions.Where(val => val.mapId == mapId).ToList() };
        }
    }
    public HttpResponse<List<MapMarker>> GetMarkers(string mapId) {
        if (string.IsNullOrEmpty(mapId)) {
            return new HttpResponse<List<MapMarker>>() { result = MapManager.main.markers };
        } else {
            return new HttpResponse<List<MapMarker>>() { result = MapManager.main.markers.Where(val => val.mapId == mapId).ToList() };
        }
    }
    public HttpResponse<List<MapPath>> GetPaths(string mapId) {
        if (string.IsNullOrEmpty(mapId)) {
            return new HttpResponse<List<MapPath>>() { result = MapManager.main.paths };
        } else {
            return new HttpResponse<List<MapPath>>() { result = MapManager.main.paths.Where(val => val.mapId == mapId).ToList() };
        }
    }

    public HttpResponse<List<MapArea>> GetAreas(string mapId) {
        if (string.IsNullOrEmpty(mapId)) {
            return new HttpResponse<List<MapArea>>() { result = MapManager.main.areas };
        } else {
            return new HttpResponse<List<MapArea>>() { result = MapManager.main.areas.Where(val => val.mapId == mapId).ToList() };
        }
    }



    public HttpResponse<bool> SavePosition(string positionserialized) {
        try {
            positionserialized = System.Web.HttpUtility.UrlDecode(positionserialized);
            var position = JsonUtility.FromJson<MapPosition>(positionserialized);
            return new HttpResponse<bool>() { result = MapManager.main.SavePosition(position) };
        } catch (Exception e) {
            Debug.LogException(e);
            return new HttpResponse<bool>() { result = false };
        }
    }
    public HttpResponse<bool> SaveMarker(string markerserialized) {

        try {

            markerserialized = System.Web.HttpUtility.UrlDecode(markerserialized);
            var marker = JsonUtility.FromJson<MapMarker>(markerserialized);
            return new HttpResponse<bool>() { result = MapManager.main.SaveMarker(marker) };
        } catch (Exception e) {
            Debug.LogException(e);
            return new HttpResponse<bool>() { result = false };
        }
    }
    public HttpResponse<bool> SavePath(string pathserialized) {
        try {
            pathserialized = System.Web.HttpUtility.UrlDecode(pathserialized);
            var path = JsonUtility.FromJson<MapPath>(pathserialized);
            return new HttpResponse<bool>() { result = MapManager.main.SavePath(path) };
        } catch (Exception e) {
            Debug.LogException(e);
            return new HttpResponse<bool>() { result = false };
        }
    }
    public HttpResponse<bool> SaveArea(string areaserialized) {
        try {
            areaserialized = System.Web.HttpUtility.UrlDecode(areaserialized);
            var area = JsonUtility.FromJson<MapArea>(areaserialized);
            return new HttpResponse<bool>() { result = MapManager.main.SaveArea(area) };
        } catch (Exception e) {
            Debug.LogException(e);
            return new HttpResponse<bool>() { result = false };
        }
    }


    


    public HttpResponse<bool> DeletePosition(string positionGuid) {
        return new HttpResponse<bool>() { result = MapManager.main.DeletePosition(positionGuid) };
    }
    
    public HttpResponse<bool> DeleteMarker(string markerGuid) {
        return new HttpResponse<bool>() { result = MapManager.main.DeleteMarker(markerGuid) };
    }
    public HttpResponse<bool> DeletePath(string pathGuid) {
        return new HttpResponse<bool>() { result = MapManager.main.DeletePath(pathGuid) };
    }
    public HttpResponse<bool> DeleteArea(string areaGuid) {
        return new HttpResponse<bool>() { result = MapManager.main.DeleteArea(areaGuid) };
    }

    #endregion

    #region Localization
    public HttpResponse<bool> SetLocalizationSeed(float x, float y, float rotation) {
        AgvModule.main.SetSeedPosition(new Vector2(x, y), rotation);
        return new HttpResponse<bool>() { result = true };
    }

    #endregion





    public HttpResponse<string> GetPickingImage() {
        return new HttpResponse<string>() { result = (PickingModule.main != null ? PickingModule.main.capturedImage_Base64 : "") };
    }
    public HttpResponse<bool> SetPickingUV(float x, float y, float z, float w) {
        PickingModule.main.pickUserUV = new Vector4(x, y, z, w);
        return new HttpResponse<bool>() { result = true };
    }




    
    public HttpResponse<long> ManualMove(string moveCmd) {
        moveCmd = System.Web.HttpUtility.UrlDecode(moveCmd);
        var moveCommand = JsonUtility.FromJson<ManualMoveCommand>(moveCmd);
        AgvModule.main.ManualMove(moveCommand);
        return new HttpResponse<long>() { result = DateTime.Now.Ticks };// + TimeSpan.FromSeconds(3).Ticks
    }
    public HttpResponse<bool> ManualMove6D(float xvel, float yvel, float zpos) {
        AgvModule.main.ManualMove(new ManualMoveCommand(0, new Vector2(xvel, yvel), false, true));
        AxisController.main.SetTargetPosition(zpos);
        return new HttpResponse<bool>() { result = true };
    }
    public HttpResponse<double> ManualMoveArm(string cmd) {
        cmd = System.Web.HttpUtility.UrlDecode(cmd);
        var moveCommand = JsonUtility.FromJson<ArmManualMoveCommand>(cmd);
        var currentTime = System.DateTime.Now.TimeOfDay.TotalMilliseconds;
        //if (moveCommand.cmd.All(val => val == 0) || System.Math.Abs(moveCommand.timestamp - currentTime) < 300) {// 
            KinovaModule.main.ManualMove(moveCommand.cmd);
            if (moveCommand.gripperState != -1) {
                KinovaModule.main.controller.SetGripper(Mathf.RoundToInt(Mathf.Clamp01(moveCommand.gripperState) * 100));
            }
        //}

        return new HttpResponse<double>() { result = System.DateTime.Now.TimeOfDay.TotalMilliseconds };
    }
    // UnityWebRequest webRequest = UnityWebRequest.Get("http://" + agvInfo.ip + $"/StartMapRecording?mapId={map.info.id}&mapname={map.info.name}");

    //GetRecordngMapId? agvId
    //public void SendMapToServer(Map map) {
    //    string serialized = JsonUtility.ToJson(map);
    //    UnityWebRequest webRequest = UnityWebRequest.Get("http://" + AgvServer.main.fleetIp + $"/SaveMap?id={map.info.id}&mapSerialized={System.Web.HttpUtility.UrlEncode(serialized)}");
    //    webRequest.SendWebRequest();
    //}
}
