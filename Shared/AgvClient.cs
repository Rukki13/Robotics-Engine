using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Web;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using UnityEngine.XR;
using static ConfigurationUtillity;
using static EnvironmentManager;
using static UnityEngine.Networking.UnityWebRequest;

public class AgvClient : MonoBehaviour
{
    public AgvRealtimeInfo realtimeInfo;
    public AgvInfo agvInfo;

#if UNITY_WEBGL
    [DllImport("__Internal")]
    private static extern string GetURLFromPage();
#endif
    private static AgvClient _main;
    public static AgvClient main {
        get {
            if (_main == null) {
                _main = FindObjectOfType<AgvClient>();
            }
            return _main;
        }
    }

    public string serverUrl;
    public delegate void Callback<T>(T result);

    public bool initialized;
    public IEnumerator Initialize() {
        _main = this;

#if UNITY_EDITOR || UNITY_STANDALONE_WIN

        if (File.Exists(Application.dataPath + "/ip.txt")) {
            serverUrl = $"http://{File.ReadAllText(Application.dataPath + "/ip.txt")}:9421";
        } else {
            File.WriteAllText(Application.dataPath + "/ip.txt", "0.0.0.0");
        }

#else
#if UNITY_WEBGL 
        var url = new Uri(GetURLFromPage());
        serverUrl = url.GetLeftPart(UriPartial.Authority);
        Debug.Log(serverUrl);

        WebGLInput.captureAllKeyboardInput = true;
#endif
#endif



        //StartCoroutine(InitializeAndUpdateRealtimeInfo());
        yield return null;
    }







    public List<MapPosition> mapPositions;
    public List<MapPosition> mapPositionsAlphabetic { get { return mapPositions.OrderBy(val => val.name).ToList(); } }
    public List<MapMarker> mapMarkers;
    public List<MapPath> mapPaths;
    public List<MapArea> mapAreas;
    public List<MapInfo> maps;
    public List<Variable> variables;

    public List<string> missionNames;
     IEnumerator GetRequest<T>(string path, Action<bool,T> callback = null) {
        path = serverUrl + "/" + path;

        using (UnityWebRequest webRequest = UnityWebRequest.Get(path)) {
            yield return webRequest.SendWebRequest();

            switch (webRequest.result) {
                case UnityWebRequest.Result.Success:
                    //Debug.Log(path + ":\nReceived: " + webRequest.downloadHandler.text);
                    try {
                        callback?.Invoke(true, JsonUtility.FromJson<HttpResponse<T>>(webRequest.downloadHandler.text).result);
                    }catch(Exception e) {
                        Debug.LogException(e);
                    }
                    break;
                case UnityWebRequest.Result.ConnectionError:
                case UnityWebRequest.Result.ProtocolError:
                case UnityWebRequest.Result.DataProcessingError:
                default:
                    Debug.Log("TODO Make popup");
                    Debug.LogError(path + ":\nError: " + webRequest.error);
                    callback?.Invoke(false, default(T));
                    break;
            }
        }
    }

    IEnumerator PostRequest(string path, string data = null, Action<bool> callback = null, string contentType = "application/json") {
        path = serverUrl + "/" + path;
        Debug.Log(path);
        
        using (UnityWebRequest webRequest = UnityWebRequest.PostWwwForm(path, data)) {
            webRequest.SetRequestHeader("content-type", contentType);
            yield return webRequest.SendWebRequest();
            switch (webRequest.result) {
                case UnityWebRequest.Result.Success:
                    callback?.Invoke(true);
                    break;
                case UnityWebRequest.Result.ConnectionError:
                case UnityWebRequest.Result.DataProcessingError:
                case UnityWebRequest.Result.ProtocolError:
                    Debug.Log("TODO Make popup");
                    Debug.LogError(path + ":\nHTTP Error: " + webRequest.error);
                    callback?.Invoke(false);
                    break;
            }
        }
    }

    public IEnumerator GetClock(Action<bool, long> c) {
        return GetRequest($"GetClock", c);
    }

    public IEnumerator RealtimeCommand(RealtimeControllCommand cmd) {
        yield return PostRequest($"RealtimeCommand", cmd.Serialize());
    }
    public IEnumerator GetClusterNodes(Action<DiscoveredNodeInfo, List<DiscoveredNodeInfo>> callback) {
        yield return GetRequest<List<DiscoveredNodeInfo>>($"GetClusterNodes", delegate (bool success, List<DiscoveredNodeInfo> nodes) {
            if (success) {
                var middleman = nodes[0];
                middleman.ip = new Uri(serverUrl).Host.ToString();
                callback(middleman, nodes.Skip(1).ToList());
            } else {
                callback(null, null);
            }
        });
    }


    public HttpResponse<List<DiscoveredNodeInfo>> GetClusterNodes() {
        return new HttpResponse<List<DiscoveredNodeInfo>>() { result = Cluster.main.discoveredNodesList };
    }
    public IEnumerator GetConfiguration( Action<bool, SerializedTransform> callback) {
        yield return GetRequest<string>($"GetConfiguration", delegate (bool success, string response) {
            callback(success, ConfigurationUtillity.DeserializeConfiguration(response));
        });
    }
    public IEnumerator CheckPassword(string password, Action<bool, bool> callback) {
        yield return GetRequest($"CheckPassword?password={HttpUtility.UrlEncode(password)}", callback);
    }

    public IEnumerator GetBackupsList(Action<bool,List<string>> c) {
        yield return GetRequest($"GetBackupsList", c);
    }

    public IEnumerator CreateBackup(string backupname, Action<bool, bool> c) {
        yield return GetRequest($"CreateBackup?backupname={backupname}", c);
    }
    public IEnumerator RestoreBackup(string backupname, Action<bool, bool> c) {
        yield return GetRequest($"RestoreBackup?backupname={backupname}", c);
    }


    public static IEnumerator GetEnvironment(Action<bool, SerializedTransform> callback) {


        yield return main.GetRequest<string>($"GetEnvironment", delegate (bool success, string response) {
            SerializedTransform result = null;
            try {
                result = ConfigurationUtillity.DeserializeConfiguration(response);
            }catch(Exception e) {
                UnityEngine.Debug.LogException(e);
                success = false;
            }
            callback(success, result);
        });
    }
    public static IEnumerator GetRealtimeInfo(Action<bool, SerializedTransform> callback) {
        yield return main.GetRequest<string>($"GetRealtimeInfo", delegate (bool success, string response) {
            SerializedTransform result = null;
            try {
                result = ConfigurationUtillity.DeserializeConfiguration(response);
            } catch (Exception e) {
                UnityEngine.Debug.LogException(e);
                success = false;
            }
            callback(success, result);
        });
    }

    public static IEnumerator GetEnvironmentChanges(long lastStateTime, Action<bool, EnvironmentChanges> callback) {
        yield return main.GetRequest<string>($"GetEnvironmentChanges?lastStateTime="+lastStateTime, delegate (bool success, string response) {
            EnvironmentChanges result = null;
            try {
                result = EnvironmentChanges.Deserialize(response);
            } catch (Exception e) {
                UnityEngine.Debug.LogException(e);
                success = false;
            }
            callback(success, result);
        });
    }


    public class EnvironmentObjectCreateRequest {
        public string name;
        public string typeName;
        public string parentId;
        public Vector3 position;
        public Quaternion rotation;
        public EnvironmentObjectCreateRequest() { }
        public EnvironmentObjectCreateRequest(string name, Type type, EnvironmentObject parent, Vector3 position, Quaternion rotation) {
            this.name = name;
            this.typeName = type.FullName;
            this.parentId = parent.id;
            this.position = position;
            this.rotation = rotation;
        }
    }
    public static IEnumerator CreateEnvironmentObject(string name, Type type, EnvironmentObject parent, Vector3 position, Quaternion rotation, Action<bool, EnvironmentObject> callback) {
        var createRequest = new AgvClient.EnvironmentObjectCreateRequest(name, type, parent, position, rotation);
        yield return main.GetRequest($"CreateEnvironmentObject?parameters=" + HttpUtility.UrlEncode(JsonUtility.ToJson(createRequest)), delegate (bool success, string response) {
            EnvironmentObject result = null;
            try {
                result = (EnvironmentObject)ConfigurationUtillity.DeserializeConfiguration(response).Instantiate(parent.transform).GetComponent(type);
            } catch (Exception e) {
                Debug.LogException(e);
                success = false;
            }
            callback?.Invoke(success, result);
        });
    }

    #region Programs

    public IEnumerator GetProgram(string name, Action<bool, string> c) {
        yield return GetRequest($"GetProgram?name={name}", c);
    }
    public IEnumerator SaveSerializedProgram(string name, string serializedProgram, Action<bool> c) {
        yield return PostRequest($"SaveSerializedProgram?name={name}", serializedProgram, c);
    }
    public IEnumerator DeleteProgram(string name, Action<bool, bool> c) {
        yield return GetRequest($"DeleteProgram?name={name}", c);
    }
  
    #endregion


    IEnumerator InitializeAndUpdateRealtimeInfo() {
        while (agvInfo == null || string.IsNullOrEmpty(agvInfo.id)) {
            yield return GetAgvInfo(delegate (bool success, AgvInfo agvInfo) {
                if (success) {
                    this.agvInfo = agvInfo;
                }
            });
        }
        yield return AgvClient.main.GetPositions("", delegate (bool success, List<MapPosition> mapPositions) {
            this.mapPositions = mapPositions;
        });
        yield return AgvClient.main.GetMarkers("", delegate (bool success, List<MapMarker> mapMarkers) {
            this.mapMarkers = mapMarkers;
        });
        yield return AgvClient.main.GetPaths("", delegate (bool success, List<MapPath> mapPaths) {
            this.mapPaths = mapPaths;
        });
        yield return AgvClient.main.GetAreas("", delegate (bool success, List<MapArea> areas) {
            this.mapAreas = areas;
        });
        yield return AgvClient.main.GetVariables(delegate (bool success, List<Variable> variables) {
            this.variables = variables;
        });
        yield return AgvClient.main.GetMapInfos(delegate (bool success, List<MapInfo> mapInfos) {
            this.maps = mapInfos;
        });
        yield return GetMissionsList(delegate (bool success, List<string> misionNames) {
            this.missionNames = misionNames;
        });
        while (true) {
            yield return GetRealtimeInfo(delegate (bool success, AgvRealtimeInfo result) {
                if (success) {
                    initialized = true;
                    realtimeInfo = result;
                }
            });
            yield return new WaitForSecondsRealtime(0.3f);
        }
    }


    IEnumerator GetAgvInfo(Action<bool, AgvInfo> callback) {
        yield return GetRequest("GetAgvInfo", callback);
    }
    IEnumerator GetRealtimeInfo(Action<bool, AgvRealtimeInfo> callback) {
        yield return GetRequest("GetRealtimeInfo", callback);
    }



    IEnumerator GetModuleRealtimeInfos(Action<bool, List<ModuleRealtimeInfo>> callback) {
        yield return GetRequest("GetModuleRealtimeInfos", delegate (bool success, string result) {
            List<ModuleRealtimeInfo> _result = null;
            if (success) {
                _result = ModuleRealtimeInfo.Deserialize(result);
            }
            callback(success, _result);
        });
        
    }
    public IEnumerator ModuleRealtimeControll(long datetimeOffset, List<ModuleRealtimeControll> realtimeControlls, Action<bool, long> c) {
        string realtimeCmd = (DateTime.Now.Ticks + datetimeOffset).ToString() + "\n" + string.Join("\n", realtimeControlls.Select(val => val.GetType().Name + ":" + JsonUtility.ToJson(val)));
        Debug.Log(realtimeCmd);
        return GetRequest($"ModuleRealtimeControll?cmds={System.Web.HttpUtility.UrlEncode(realtimeCmd)}", c);
    }



    public IEnumerator ManualMove(ManualMoveCommand cmd, Action<bool, long> c) {
        return GetRequest($"ManualMove?moveCmd={System.Web.HttpUtility.UrlEncode(JsonUtility.ToJson(cmd))}", c);
    }

    public IEnumerator SetLocalizationSeed(Vector2 translation, float rotation, Action<bool, bool> c) {
        yield return GetRequest($"SetLocalizationSeed?x={translation.x}&y={translation.y}&rotation={rotation}", c);

    }


    #region Order

    public IEnumerator Pause(Action<bool, bool> callback) {
        yield return GetRequest($"Pause", callback);
    }

    public IEnumerator Continue(Action<bool, bool> callback) {
        yield return GetRequest($"Continue", callback);
    }
    public IEnumerator AddOrder(string missionName, Action<bool, bool> callback) {
        yield return GetRequest($"AddOrder?missionName={HttpUtility.UrlEncode((missionName))}&orderGuid={Guid.NewGuid().ToString()}", callback);
    }
    public IEnumerator AddCustomOrder(Mission customMission, Action<bool, bool> callback) {
        yield return GetRequest($"AddCustomOrder?missionserialized={HttpUtility.UrlEncode(customMission.Serialize())}&orderGuid={Guid.NewGuid().ToString()}", callback);
    }
    public IEnumerator CancelOrder(string orderGuid, Action<bool, bool> callback) {
        yield return GetRequest($"CancelOrder?orderGuid={orderGuid}", callback);
    }
    public IEnumerator CancelAllOrders(Action<bool, bool> callback) {
        yield return GetRequest($"CancelAllOrders", callback);
    }
    public void _CancelAllOrders() {
        StartCoroutine(GetRequest<bool>($"CancelAllOrders", null));
    }
    public IEnumerator GetOrder(string guid, Action<bool, MissionEntry> callback) {
        yield return GetRequest($"GetOrder?guid={guid}", callback);
    }
    public IEnumerator GetOrders(Action<bool, List<MissionEntry>> callback) {
        yield return GetRequest($"GetOrders", callback);
    }
    public IEnumerator ResetMissionError(string orderGuid, Action<bool, bool> callback) {
        yield return GetRequest($"ResetMissionError?guid={orderGuid}", callback);
    }


    #endregion

    #region Missions


    public IEnumerator GetMissionsList(Action<bool, List<string>> callback) {
        yield return GetRequest("GetMissionsList", callback);
    }
    public IEnumerator SaveMission(Mission mission, Action<bool, bool> callback) {
        string missionSerialized = HttpUtility.UrlEncode(mission.Serialize());
        yield return GetRequest($"SaveMission?missionSerialized={System.Web.HttpUtility.UrlEncode(missionSerialized)}", callback);
    }
    public IEnumerator GetMission(string missionName, Action<bool, Mission> callback) {
        yield return GetRequest($"GetMission?missionName={System.Web.HttpUtility.UrlEncode(missionName)}", delegate(bool success, string missionSerialized) {
            try {
                Mission mission = Mission.Deserialize(missionSerialized);
                callback(success, mission);
            }catch(Exception e) {
                callback(false, null);
            }
        });
        

    }
    public IEnumerator DeleteMission(string missionName, Action<bool, AgvRealtimeInfo> callback) {
        yield return GetRequest($"DeleteMission?missionName={HttpUtility.UrlEncode(missionName)}", callback);
    }

    public IEnumerator GetVariables( Action<bool, List<Variable>> c) {
        yield return (GetRequest($"GetVariables", c));
    }
    public IEnumerator SetVariable(string name, string value, Action<bool, bool> c) {
        Variable match = null;
        for (int i = 0; i < variables.Count; i++) {
            if (variables[i].name == name) {
                match = variables[i];
                break;
            }
        }
        if (match == null) {
            match = new Variable(name, value);
            variables.Add(match);
        } else {
            match.value = value;
        }
            yield return (GetRequest($"SetVariable?name={HttpUtility.UrlEncode(name)}&value={HttpUtility.UrlEncode(value)}", c));
    }
    public IEnumerator DeleteVariable(string name, Action<bool, bool> c) {
        for (int i = 0; i < variables.Count; i++) {
            if (variables[i].name == name) {
                variables.RemoveAt(i);
                break;
            }
        }
        yield return (GetRequest($"DeleteVariable?name={HttpUtility.UrlEncode(name)}", c));
    }
    #endregion

    #region MapObjects
    public IEnumerator GetPositions(string mapId, Action<bool, List<MapPosition>> c) {
        yield return GetRequest($"GetPositions?mapId={mapId}",c );
    }
    public IEnumerator GetMarkers(string mapId, Action<bool, List<MapMarker>> c) {
         yield return (GetRequest($"GetMarkers?mapId={mapId}", c));
    }
    public IEnumerator GetPaths(string mapId, Action<bool, List<MapPath>> c) {
         yield return (GetRequest($"GetPaths?mapId={mapId}", c));
    }
    public IEnumerator GetAreas(string mapId, Action<bool, List<MapArea>> c) {
         yield return (GetRequest($"GetAreas?mapId={mapId}", c));
    }

    public IEnumerator SavePosition(MapPosition position,  Action<bool, bool> c) {
         yield return (GetRequest($"SavePosition?positionserialized={System.Web.HttpUtility.UrlEncode(JsonUtility.ToJson(position))}", c));
    }
    public IEnumerator SaveMarker(MapMarker marker,  Action<bool, bool> c) {
         yield return (GetRequest($"SaveMarker?markerserialized={System.Web.HttpUtility.UrlEncode(JsonUtility.ToJson(marker))}", c));
    }
    public IEnumerator SavePath(MapPath path,  Action<bool, bool> c) {
         yield return (GetRequest($"SavePath?pathserialized={System.Web.HttpUtility.UrlEncode(JsonUtility.ToJson(path))}", c));
    }
    public IEnumerator SaveArea(MapArea area,  Action<bool, bool> c) {
         yield return (GetRequest($"SaveArea?areaserialized={System.Web.HttpUtility.UrlEncode(JsonUtility.ToJson(area))}", c));
    }

    public IEnumerator DeletePosition(MapPosition position,  Action<bool, bool> c) {
         yield return (GetRequest($"DeletePosition?positionGuid={position.guid}", c));
    }
    public IEnumerator DeleteMarker(MapMarker marker,  Action<bool, bool> c) {
         yield return (GetRequest($"DeleteMarker?markerGuid={marker.guid}", c));
    }
    public IEnumerator DeletePath(MapPath path,  Action<bool, bool> c) {
         yield return (GetRequest($"DeletePath?pathGuid={path.guid}", c));
    }
    public IEnumerator DeleteArea(MapArea area,  Action<bool, bool> c) {
         yield return (GetRequest($"DeleteArea?areaGuid={area.id}", c));

    }




    #endregion

    #region Mapping
    public IEnumerator StartMapRecording(string mapId, string mapname, Action<bool, bool> c) {
        yield return GetRequest($"StartMapRecording?mapId={mapId}&mapname={mapname}", c);
    }
    public IEnumerator StopMapRecording(Action<bool, bool> c) {
        yield return GetRequest($"StopMapRecording", c);
    }
    public IEnumerator CancelMapRecording(Action<bool, bool> c) {
        yield return GetRequest($"CancelMapRecording", c);
    }
    public IEnumerator GetRecordingMapId(Action<bool, string> c) {
        yield return GetRequest($"GetRecordingMapId", c);
    }
    public IEnumerator GetMap(string id, Action<bool, Map> c) {
        yield return GetRequest($"GetMap?mapid={id}", c);
    }
    public IEnumerator SaveMap(Map map, Action<bool> c) {
        string serialized = JsonUtility.ToJson(map);

        yield return PostRequest($"SaveMap", serialized, c);
    }
    public IEnumerator GetMapInfos(Action<bool, List<MapInfo>> c) {
        yield return GetRequest($"GetMapInfos", c);
    }


    #endregion

}
