using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;
using UnityEngine.Networking;

[System.Serializable]
public class Agv
{
    public AgvInfo info;
    public AgvRealtimeInfo realtimeInfo;
   

    
    public Agv() {

    }

    public Agv(AgvInfo info) {
        this.info = info;
        realtimeInfo = new AgvRealtimeInfo() { id = info.id };
    }



#if FLEET_SERVER
    public Coroutine realtimeUpdateCoroutine;
    public bool assigning;
    private MissionOrder assigningOrder;

    private MissionOrder assignedOrder;

    public bool orderAssigned;
    public IEnumerator UpdateRealtimeInfo() {
        //TODO serverstuff

        System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
        while (true) {
            if(sw.ElapsedMilliseconds < 1000) {
                continue;
            } else {
                sw.Restart();
            }

            if (assigning) {
                bool successfullyAssigned = false;
                if (string.IsNullOrEmpty(assigningOrder.missionSerialized)) {
                    try {
                        assigningOrder.missionSerialized = FleetManager.main.missions.First(val => val.name == assigningOrder.missionName).Serialize();
                    } catch (Exception e) {
                        Debug.LogException(e);
                        assigningOrder.status = MissionStatus.Error;
                    }
                }
               
                if(assigningOrder.missionSerialized != null) {

                    using (UnityWebRequest webRequest = UnityWebRequest.Get("http://" + info.ip + "/TryExecuteFleetMissionNow?missionserialized=" + System.Web.HttpUtility.UrlEncode(assigningOrder.missionSerialized) + "&orderGuid=" + assigningOrder.guid)) {
                        yield return webRequest.SendWebRequest();


                        switch (webRequest.result) {
                            case UnityWebRequest.Result.ConnectionError:
                            case UnityWebRequest.Result.DataProcessingError:
                                Debug.LogError(":\nError: " + webRequest.error);
                                break;
                            case UnityWebRequest.Result.ProtocolError:
                                Debug.LogError(":\nHTTP Error: " + webRequest.error);
                                break;
                            case UnityWebRequest.Result.Success:
                                successfullyAssigned = JsonUtility.FromJson<HttpResponse<bool>>(webRequest.downloadHandler.text).result;
                                break;
                        }
                    }



                    if (successfullyAssigned) {
                        assigningOrder.status =MissionStatus.Executing;
                        realtimeInfo.state = AgvState.Busy;
                        assignedOrder = assigningOrder;
                        orderAssigned = true;
                        yield return new WaitForSeconds(1);
                    } else {
                        assigningOrder.status = MissionStatus.Queued;
                        assigningOrder.executingAgv = null;
                    }
                }
                assigningOrder.assigning = false;
                assigningOrder = null;
                assigning = false;
            }

            if(orderAssigned) {
                using (UnityWebRequest webRequest = UnityWebRequest.Get("http://" + info.ip + "/GetMissionStatus?guid=" + assignedOrder.guid)) {
                    yield return webRequest.SendWebRequest();
                    switch (webRequest.result) {
                        case UnityWebRequest.Result.ConnectionError:
                        case UnityWebRequest.Result.DataProcessingError:
                        case UnityWebRequest.Result.ProtocolError:
                            assignedOrder.status = MissionStatus.Unknown;
                            break;
                        case UnityWebRequest.Result.Success:
                            try {
                                var result = JsonUtility.FromJson<HttpResponse<string>>(webRequest.downloadHandler.text).result;
                                int seperatorIndex = result.IndexOf(":");
                                
                                assignedOrder.status = Enum.Parse<MissionStatus>(result.Substring(0, seperatorIndex));
                                assignedOrder.statusText = result.Substring(seperatorIndex + 1, result.Length - seperatorIndex -1);
                                if(assignedOrder.status > MissionStatus._________THRESHOLD_ISDONE_________) {
                                    orderAssigned = false;
                                }
                            } catch (Exception e) {
                                Debug.LogException(e);
                                assignedOrder.status = MissionStatus.Unknown;
                            }
                            break;
                    }
                }

                if(assignedOrder.status == MissionStatus.Error) {
                    using (UnityWebRequest webRequest = UnityWebRequest.Get("http://" + info.ip + "/GetMissionError?guid=" + assignedOrder.guid)) {
                        yield return webRequest.SendWebRequest();
                        switch (webRequest.result) {
                            case UnityWebRequest.Result.ConnectionError:
                            case UnityWebRequest.Result.DataProcessingError:
                            case UnityWebRequest.Result.ProtocolError:
                                assignedOrder.status = MissionStatus.Unknown;
                                break;
                            case UnityWebRequest.Result.Success:
                                var result = JsonUtility.FromJson<HttpResponse<MissionError>>(webRequest.downloadHandler.text).result;
                                assignedOrder.error = result;
                                break;
                        }
                    }
                } else {
                    assignedOrder.error = null;
                }
            }

            using (UnityWebRequest webRequest = UnityWebRequest.Get("http://"+ info.ip + "/GetRealtimeInfo?agvGuid="+info.id)) {
                yield return webRequest.SendWebRequest();
                switch (webRequest.result) {
                    case UnityWebRequest.Result.ConnectionError:
                    case UnityWebRequest.Result.DataProcessingError:
                    case UnityWebRequest.Result.ProtocolError:
                        realtimeInfo.state = AgvState.Offline;
                        break;
                    case UnityWebRequest.Result.Success:
                        try {
                            var result = JsonUtility.FromJson<HttpResponse<AgvRealtimeInfo>>(webRequest.downloadHandler.text).result;
                            result.id = info.id;
                            realtimeInfo = result; 



                        }catch(Exception e) {
                            Debug.LogException(e);
                            realtimeInfo.state = AgvState.Offline;
                        }
                        break;
                }
            }
            yield return new WaitForSecondsRealtime(1);
        }
    }
    public bool TryAssignMission(MissionOrder order) {

        if (assigning) {
            return false;
        }

        try {
            if (string.IsNullOrEmpty(order.missionSerialized)) { 
                var requiredModules = FleetManager.main.missions.First(val => val.name == order.missionName).modules;
                for (int i = 0; i < requiredModules.Count; i++) {
                    if (!realtimeInfo.modules.Contains(requiredModules[i])) {
                        return false;
                    }
                }
            } else {
                var requiredModules = JsonUtility.FromJson<Mission>(order.missionSerialized).modules;
                for (int i = 0; i < requiredModules.Count; i++) {
                    if (!realtimeInfo.modules.Contains(requiredModules[i])) {
                        return false;
                    }
                }
            }
        } catch (Exception e) {
            Debug.LogError(e);
            return false;
        }
     

        assigning = true;
        assigningOrder = order;
        assigningOrder.assigning = true;
        assigningOrder.status = MissionStatus.Assigning;
        assigningOrder.executingAgv = info;
        return true;
    }

#endif
}

[System.Serializable]
public class AgvRealtimeInfo {
    public string id;
    public string mapId;
    public string statusText;
    public Rect footprintRect;
    public Vector2 mapPosition;
    public float mapRotation;
    public AgvState state;
    public NavigationStatus navStatus;
    public MappingStatus mappingStatus;
    public bool emergencyStop;
    public int batteryPercentage;
    public bool hasStation;
    public float trailerAngle;
    public List<Vector2> laserData;
    public List<Vector2> navigationPath;
    public bool charging;
    public string[] modules;

    //TODO create Realtimeinfo for each module
    public float lifterPosition;

    public List<float> armJoints;
    public Vector3 armPos;
    public Vector3 armRot;
}
public enum AgvState {
    Offline,
    Busy,
    Ready,
    Error,
}

public enum MappingStatus {
    None,
    Starting,
    Recording,
    Processing,
    Done,
    Failed,
}
