using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Web;
using UnityEngine;
using UnityEngine.Networking;

public class FleetClient : MonoBehaviour
{
#if UNITY_WEBGL
    [DllImport("__Internal")]
    private static extern string GetURLFromPage();
#endif
    public static FleetClient main;
    //public GeneralInfo generalInfo;
    public string serverUrl;
    public delegate void Callback<T>(T result);

   // public List<AgvRealtimeInfo> agvRealtimeInfos;
    
    private void Awake() {

      
        main = this;
#if UNITY_WEBGL && !UNITY_EDITOR
        var url = new Uri(GetURLFromPage());
        serverUrl = "http://" + url.Host + ":13579";
        Debug.Log(serverUrl);

        WebGLInput.captureAllKeyboardInput = true;
#endif
    }

    public Material mapMaterial;
    public Color[] asdf;

    private void Start() {
        Application.targetFrameRate = 30;
        var cols = System.Enum.GetValues(typeof(MapAreaType)).OfType<MapAreaType>().Select(val => MapArea.colorCodes[val]).ToList();
        cols.AddRange(new Color[8 - cols.Count]);
        asdf = cols.ToArray();
        mapMaterial.SetVectorArray("_AreaColors", cols.Select(val => (Vector4)val).ToArray());
       //GetGeneralInfo();
       //StartCoroutine(UpdateAgvRealtimeInfo());
    }

    public IEnumerator AddOrderAsync(string missionName, int priority, Callback<string> c) {
        yield return HandleButtonRequest($"AddOrder?missionName={missionName}&priority={priority}", delegate (string r) { c.Invoke(r); });
    }
    public void AddOrder(string missionName, int priority) {
        StartCoroutine(HandleButtonRequest($"AddOrder?missionName={missionName}&priority={priority}", delegate (string r) { Debug.Log("Added order with guid  " + r); }));
    }
    public void AddOrderCustom(Mission mission, int priority) {
        var missionSerialized = mission.Serialize();
        StartCoroutine(HandleButtonRequest($"AddOrderCustom?missionSerialized={System.Web.HttpUtility.UrlEncode(missionSerialized)}&priority={priority}", delegate (string r) { Debug.Log("Added order with guid  " + r); }));
    }
    public void AddOrderToAGVCustom(Mission mission, int priority, string agvGuid) {
        var missionSerialized = mission.Serialize();
        StartCoroutine(HandleButtonRequest($"AddOrderToAGVCustom?missionSerialized={System.Web.HttpUtility.UrlEncode(missionSerialized)}&priority={priority}&agvguid={agvGuid}", delegate (string r) { Debug.Log("Added order with guid  " + r); }));
    }

    public void AddOrderToAGV(string missionName, string agvGuid) {
        StartCoroutine(HandleButtonRequest($"AddOrderToAGV?missionName={missionName}&agvguid={agvGuid}", delegate (string r) { if (string.IsNullOrWhiteSpace(r)) { Debug.Log("Assigned order to guid  " + r); } }));
    }
    public void CancelOrder(string orderGuid) {
        StartCoroutine(HandleButtonRequest($"CancelOrder?orderGuid={orderGuid}", delegate (bool r) { Debug.Log("Removed order " + r); }));
    }
   
    public void CancelAllOrders() {
        StartCoroutine(HandleButtonRequest($"CancelAllOrders", delegate (bool r) { Debug.Log("Canceled all orders" + r); }));
    }
    public void AddAgv(string name, string ip) {
        StartCoroutine(HandleButtonRequest($"SaveAgv?id={System.Guid.NewGuid().ToString()}&name={name}&ip={ip}&autoMission={false}", delegate(bool r) { Debug.Log("Callback received  " + r); }));
    }
    public void SaveAgv(AgvInfo info) {
        StartCoroutine(HandleButtonRequest($"SaveAgv?id={info.id}&name={info.name}&ip={info.ip}&autoMission={info.autoMissions}", delegate (bool r) { Debug.Log("Callback received  " + r); }));
    }
    //public void GetGeneralInfo() {
    //    StartCoroutine(HandleButtonRequest($"GetGeneralInfo", delegate (GeneralInfo r) { Debug.Log("Callback received  " + r); generalInfo = r; }));
    //}

    public void GetAgvInfos(Callback<List<AgvInfo>> c) {
        StartCoroutine(HandleButtonRequest($"GetAgvInfos", delegate (List<AgvInfo> r) { Debug.Log("Callback received  " + r); c.Invoke(r); }));
    }
    
    public void GetMapInfos(Callback<List<MapInfo>> c) {
        StartCoroutine(HandleButtonRequest($"GetMapInfos", delegate (List<MapInfo> r) { Debug.Log("Callback received  " + r); c.Invoke(r); }));
    }
    public void GetMapPreviews(Callback<List<MapPreview>> c) {
        StartCoroutine(HandleButtonRequest($"GetMapPreviews", delegate (List<MapPreview> r) { Debug.Log("Callback received  " + r); c.Invoke(r); }));
    }

    public void GetMapFullInfo(string id, Callback<Map> c) {
        StartCoroutine(HandleButtonRequest($"GetMapFullInfo?id={id}", delegate (Map r) { Debug.Log("Callback received  " + r); c.Invoke(r); }));
    }
    public void GetAutoMissionConfig(string id, Callback<AutoMissionConfig> c) {
        StartCoroutine(HandleButtonRequest($"GetAutoMissionConfig?id={id}", delegate (AutoMissionConfig r) { Debug.Log("Callback received  " + r); c.Invoke(r); }));
    }
    public void SaveAutoMissionConfig(AutoMissionConfig config, Callback<bool> c) {
        string serialized = System.Web.HttpUtility.UrlEncode(JsonUtility.ToJson(config));
        StartCoroutine(HandleButtonRequest($"SaveAutoMissionConfig?autoMissionConfigSerialized={serialized}", delegate (bool r) {  c.Invoke(r); }));
    }

        //public IEnumerator GetRecordedMapAsync(string agvId, Callback<AgvRealtimeInfo> c) {
        //    yield return HandleButtonRequest($"/GetRecordedMap?id=" + agvId, c);
        //}


    public void SaveMap(Map map) {
        string serialized = JsonUtility.ToJson(map);
        Debug.Log(serialized);

       
        StartCoroutine(PostRequest($"SaveMap?id={map.info.id}", serialized, delegate (bool success) {
            if (success) {
                GeneralPopup.main.Show($"Saved", $"Saved map '{map.info.name}' successfully");
            } else {
                GeneralPopup.main.Show($"Error", $"Failed to save map '{map.info.name}'");
            }
        }));

    }


    public IEnumerator GetAgvRealtimeInfoAsync(string agvId, Callback<AgvRealtimeInfo> c) {
        yield return HandleButtonRequest($"GetAgvRealtimeInfo?id=" + agvId, c);
    }
    public void GetAgvRealtimeInfo(string agvId, Callback<AgvRealtimeInfo> c) {
        StartCoroutine( HandleButtonRequest($"GetAgvRealtimeInfo?id="+ agvId, c));
    }
    public IEnumerator GetAgvRealtimeInfosAsync(Callback<List<AgvRealtimeInfo>> c) {
        yield return HandleButtonRequest($"GetAgvRealtimeInfos", c);
    }
    public void SaveMission(Mission mission, bool showPopup = true) {
        string serialized = mission.Serialize();
        Debug.Log(serialized);
        StartCoroutine(HandleButtonRequest($"SaveMission?name={mission.name}&missionserialized={System.Web.HttpUtility.UrlEncode(serialized)}", delegate(bool success) {
            if (showPopup) {
                if (success) {
                    GeneralPopup.main.Show($"Saved", $"Saved mission '{mission.name}' successfully");
                } else {
                    GeneralPopup.main.Show($"Error", $"Failed to save mission '{mission.name}'");
                }
            }
            
        }));

    }


    public void ReloadMap(AgvRealtimeInfo realtimeInfo) {
        var mission = new Mission() { name = "ReloadMap", modules = new List<string>() {typeof(AgvModule).GetCustomAttribute<ModuleName>().name }, commiands = new List<MissionCommand> { new AgvModule.ChangeMapCommand() { mapId = realtimeInfo.mapId } } };
        string serialized = mission.Serialize();
        Debug.Log(serialized);
        AddOrderToAGVCustom(mission, 0, realtimeInfo.id);

        //StartCoroutine(HandleButtonRequest($"SaveMission?name={mission.name}&missionserialized={System.Web.HttpUtility.UrlEncode(serialized)}", delegate (bool success) {
        //    if (success) {
        //        AddOrderToAGV("ReloadMap", realtimeInfo.id);
        //    } else {
        //        GeneralPopup.main.Show($"Error", $"Failed to post mission '{mission.name}'");
        //    }
        //
        //}));

    }
    public void ChangeMap(AgvRealtimeInfo realtimeInfo, string mapId) {
        var mission = new Mission() { name = "ChangeMap", modules = new List<string>() { typeof(AgvModule).GetCustomAttribute<ModuleName>().name }, commiands = new List<MissionCommand> { new AgvModule.ChangeMapCommand() { mapId = mapId } } };
        string serialized = mission.Serialize();
        Debug.Log(serialized);
        AddOrderToAGVCustom(mission, 0, realtimeInfo.id);
        //StartCoroutine(HandleButtonRequest($"SaveMission?name={mission.name}&missionserialized={System.Web.HttpUtility.UrlEncode(serialized)}", delegate (bool success) {
        //    if (success) {
        //        AddOrderToAGV("ChangeMap", realtimeInfo.id);
        //    } else {
        //        GeneralPopup.main.Show($"Error", $"Failed to post mission '{mission.name}'");
        //    }
        //
        //}));

    }

    public void DeleteMission(string missionName) {
        
        StartCoroutine(HandleButtonRequest($"DeleteMission?missionName={missionName}", delegate (bool success) {
            if (success) {
                GeneralPopup.main.Show($"Deleted", $"Deleted mission '{missionName}' successfully");
            } else {
                GeneralPopup.main.Show($"Error", $"Failed to delete mission '{missionName}'");
            }
        }));

    }
    public void GetPositions(string mapId, Callback<List<MapPosition>> c) {
        StartCoroutine(HandleButtonRequest($"GetPositions?mapId={mapId}", delegate (List<MapPosition> success) { c.Invoke(success); }));
    }
    public void GetMarkers(string mapId, Callback<List<MapMarker>> c) {
        StartCoroutine(HandleButtonRequest($"GetMarkers?mapId={mapId}", delegate (List<MapMarker> success) { c.Invoke(success); }));
    }
    public void GetPaths(string mapId, Callback<List<MapPath>> c) {
        StartCoroutine(HandleButtonRequest($"GetPaths?mapId={mapId}", delegate (List<MapPath> success) { c.Invoke(success); }));
    }
    public void GetAreas(string mapId, Callback<List<MapArea>> c) {
        StartCoroutine(HandleButtonRequest($"GetAreas?mapId={mapId}", delegate (List<MapArea> success) { c.Invoke(success); }));
    }

    public void SavePosition(MapPosition position, Callback<bool> c) {
        StartCoroutine(HandleButtonRequest($"SavePosition?positionserialized={System.Web.HttpUtility.UrlEncode(JsonUtility.ToJson(position))}", delegate (bool success) { c.Invoke(success); }));
    }

    public void SavePath(MapPath path, Callback<bool> c) {
        StartCoroutine(HandleButtonRequest($"SavePath?pathserialized={System.Web.HttpUtility.UrlEncode(JsonUtility.ToJson(path))}", delegate (bool success) { c.Invoke(success); }));
    }

    public void SaveArea(MapArea area, Callback<bool> c) {
        StartCoroutine(HandleButtonRequest($"SaveArea?areaserialized={System.Web.HttpUtility.UrlEncode(JsonUtility.ToJson(area))}", delegate (bool success) { c.Invoke(success); }));
    }
    public void DeleteArea(MapArea area, Callback<bool> c) {
        StartCoroutine(HandleButtonRequest($"DeleteArea?id={area.id}", delegate (bool success) { c?.Invoke(success); }));

    }
    public void SaveMarker(MapMarker marker, Callback<bool> c) {
        StartCoroutine(HandleButtonRequest($"SaveMarker?markerserialized={System.Web.HttpUtility.UrlEncode(JsonUtility.ToJson(marker))}", delegate (bool success) { c?.Invoke(success); }));
    }

    public void DeletePosition(MapPosition position, Callback<bool> c) {
        StartCoroutine(HandleButtonRequest($"DeletePosition?positionGuid={position.guid}", delegate (bool success) { c.Invoke(success); }));
    }
    public void DeleteMarker(MapMarker marker, Callback<bool> c) {
        StartCoroutine(HandleButtonRequest($"DeleteMarker?markerGuid={marker.guid}", delegate (bool success) { c.Invoke(success); }));
    }
    public void DeletePath(MapPath path, Callback<bool> c) {
        StartCoroutine(HandleButtonRequest($"DeletePath?pathGuid={path.guid}", delegate (bool success) { c.Invoke(success); }));
    }
    public void GetOrderQueue(Callback<List<MissionOrder>> c) {
        StartCoroutine(HandleButtonRequest($"GetOrderQueue", c));
    }
    public IEnumerator GetOrderQueueAsync(Callback<List<MissionOrder>> c) {
        yield return HandleButtonRequest($"GetOrderQueue", c);
    }
    public void GetMissionsList(Callback<List<string>> c) {
        StartCoroutine(HandleButtonRequest($"GetMissionsList", c));

    }
    public void GetMission(string name, Callback<string> c) {
        StartCoroutine(HandleButtonRequest($"GetMission?missionname={name}", c));

    }
    public void SetLocalizationSeed(string agvId, Vector2 translation, float rotation, Callback<bool> c) {
        StartCoroutine(HandleButtonRequest($"SetLocalizationSeed?agvId={agvId}&x={translation.x}&y={translation.y}&rotation={rotation}", c));

    }
    public void ResetMissionError(string agvId, string guid) {
        StartCoroutine(HandleButtonRequest<bool>($"ResetMissionError?agvId={agvId}&guid={guid}"));
    }
    public IEnumerator CheckPassword(string password, Callback<bool> callback = null) {
        yield return HandleButtonRequest<bool>($"CheckPassword?password={HttpUtility.UrlEncode(password)}", callback);
    }

    public UnityWebRequestAsyncOperation ManualMove(AgvInfo agvInfo, ManualMoveCommand cmd, out UnityWebRequest webRequest) {
        
        webRequest = UnityWebRequest.Get("http://" + agvInfo.ip + $"/ManualMove?moveCmd={System.Web.HttpUtility.UrlEncode(JsonUtility.ToJson(cmd))}");
        Debug.Log("http://" + agvInfo.ip + $"/ManualMove?moveCmd={System.Web.HttpUtility.UrlEncode(JsonUtility.ToJson(cmd))}");

        return webRequest.SendWebRequest(); 
    }
    public UnityWebRequestAsyncOperation ModuleRealtimeControll(AgvInfo agvInfo, long datetimeOffset, List<ModuleRealtimeControll> realtimeControlls, out UnityWebRequest webRequest) {
        string realtimeCmd = (DateTime.Now.Ticks + datetimeOffset).ToString() + "\n" + string.Join("\n", realtimeControlls.Select(val => val.GetType().Name + ":" + JsonUtility.ToJson(val)));
        Debug.Log(realtimeCmd);
        webRequest = UnityWebRequest.Get("http://" + agvInfo.ip + $"/ModuleRealtimeControll?cmds={System.Web.HttpUtility.UrlEncode(realtimeCmd)}");
        return webRequest.SendWebRequest();
    }


    [Serializable]
    public class ModuleRealtimeControllWrapper {
        public long datetime = DateTime.Now.Ticks;
        public List<ModuleRealtimeControll> realtimeControlls = new List<ModuleRealtimeControll>();
        public ModuleRealtimeControllWrapper(long datetimeOffset, List<ModuleRealtimeControll> realtimeControlls) {
            datetime = DateTime.Now.Ticks + datetimeOffset;
            this.realtimeControlls = realtimeControlls;
        }





    }


    //public void GetGeneralInfo(Callback<GeneralInfo> c) {
    //    StartCoroutine(HandleButtonRequest($"GetGeneralInfo", delegate (GeneralInfo r) { Debug.Log("Callback received  " + r); generalInfo = r; c.Invoke(r); }));
    //}

    public IEnumerator HandleButtonRequest<T>(string path, Callback<T> callback = null) {
        path = serverUrl + "/" + path;
        Debug.Log(path);
        
            using (UnityWebRequest webRequest = UnityWebRequest.Get(path)) {

                yield return webRequest.SendWebRequest();


                switch (webRequest.result) {
                    case UnityWebRequest.Result.ConnectionError:
                    case UnityWebRequest.Result.DataProcessingError:
                        Debug.Log("TODO Make popup");
                        Debug.LogError(path + ":\nError: " + webRequest.error);

                        callback(default(T));
                        break;
                    case UnityWebRequest.Result.ProtocolError:
                        Debug.LogError(path + ":\nHTTP Error: " + webRequest.error);
                        callback(default(T));
                      
                        break;
                    case UnityWebRequest.Result.Success:
                        Debug.Log(path + ":\nReceived: " + webRequest.downloadHandler.text);
                        callback?.Invoke(JsonUtility.FromJson<HttpResponse<T>>(webRequest.downloadHandler.text).result);
                        break;
                }
            }
        
    }

    IEnumerator PostRequest(string path, string data = null, Callback<bool> callback = null, string contentType = "application/json") {
        path = serverUrl + "/" + path;
        Debug.Log(path);
        using (UnityWebRequest webRequest = UnityWebRequest.PostWwwForm(path, data)) {
            webRequest.SetRequestHeader("content-type", contentType);
            yield return webRequest.SendWebRequest();


            switch (webRequest.result) {
                case UnityWebRequest.Result.ConnectionError:
                case UnityWebRequest.Result.DataProcessingError:
                case UnityWebRequest.Result.ProtocolError:
                    Debug.Log("TODO Make popup");
                    Debug.LogError(path + ":\nHTTP Error: " + webRequest.error);
                    callback(false);
                    break;
                case UnityWebRequest.Result.Success:
                    callback(true);
                    break;
            }
        }
    }

    public void GetVariables(Callback<List<Variable>> c) {
        StartCoroutine(HandleButtonRequest($"GetVariables", delegate (List<Variable> success) { c.Invoke(success); }));
    }
    public void SetVariable(string varName, string val) {
        StartCoroutine(HandleButtonRequest($"SetVariable?name={varName}&value={System.Web.HttpUtility.UrlEncode(val)}", delegate (bool success) { }));
    }
    public void SetVariable(string varName, string val, Callback<bool> isSuccess) {
        StartCoroutine(HandleButtonRequest($"SetVariable?name={varName}&value={System.Web.HttpUtility.UrlEncode(val)}", isSuccess));
    }
    public IEnumerator GetVariable(string varName, Callback<Variable> c) {
        yield return HandleButtonRequest($"GetVariable?name={varName}", delegate (Variable success) { c.Invoke(success); });
    }
    public void GetVariableAsync(string varName, Callback<Variable> c) {
        StartCoroutine(HandleButtonRequest($"GetVariable?name={varName}", delegate (Variable success) { c.Invoke(success); }));
    }

    public void DeleteVariable(string varName) {
        StartCoroutine(HandleButtonRequest($"DeleteVariable?name={varName}", delegate (bool success) { }));
    }



    
    public void CreateBackup(string backupname, Callback<bool> c) {
        StartCoroutine(HandleButtonRequest($"CreateBackup?backupname=" + backupname, delegate (bool success) {
            if (success) {
                GeneralPopup.main.Show($"Created", $"Created backup successfully");
            } else {
                GeneralPopup.main.Show($"Error", $"Failed to create backup");
            }
            c.Invoke(success);
        }));
    }
    public void RestoreBackup(string backupname) {
        StartCoroutine(HandleButtonRequest($"RestoreBackup?backupname="+ backupname, delegate (bool success) {
            if (success) {
                GeneralPopup.main.Show($"Restored", $"Restored backup '{backupname}' successfully");
            } else {
                GeneralPopup.main.Show($"Error", $"Failed to restore backup");
            }
        }));
    }


    public void GetBackupsList(Callback<List<string>> c) {
        StartCoroutine(HandleButtonRequest($"GetBackupsList", delegate (List<string> success) { c.Invoke(success); }));
    }
   






}
