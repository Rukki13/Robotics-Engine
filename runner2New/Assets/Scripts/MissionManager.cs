using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using System;
using UnityEngine.Networking;
using System.IO;
using System.Web;
using TruMachineServerMessages;

public partial class MissionManager : ILogable
{
    public static MissionManager _main;
    public static MissionManager main { get { if (_main == null) { _main = GameObject.FindObjectOfType<MissionManager>(); } return _main; } set { _main = value; } }

    public bool play;
    public bool pause;
    public string missionsPath;
    public string variablesPath;


    public List<Variable> variables = new List<Variable>();
    public List<Mission> missions = new List<Mission>();


    public MissionEntry DEBUG_currentMission;
    public MissionEntry currentMission { get { return _currentMission; } }
    MissionEntry _currentMission = null;
    public List<MissionEntry> queuedMissions = new List<MissionEntry>();
    public List<MissionEntry> completedMissions = new List<MissionEntry>();
    

    private object queueLock = new object();

  
    public IEnumerator  Initialize() {
        _currentMission = null;
        missionsPath = Application.persistentDataPath + "/Data/Missions/";
        variablesPath = Application.persistentDataPath + "/Data/Variables/";
        if (!Directory.Exists(missionsPath)) {
            Directory.CreateDirectory(missionsPath);
        }
        if (!Directory.Exists(variablesPath)) {
            Directory.CreateDirectory(variablesPath);
        }
        var missionPaths = Directory.GetFiles(missionsPath, "*.mission");
        missions = new List<Mission>();
        lock (missions) {
            for (int i = 0; i < missionPaths.Length; i++) {
                try {
                    var missionPath = missionPaths[i];
                    var missionString = File.ReadAllText(missionPath);
                    var mission = Mission.Deserialize(missionString);
                    if (mission.name != Path.GetFileNameWithoutExtension(missionPath)) {
                        throw new Exception($"Mission name does not match file name ({mission.name} != {Path.GetFileNameWithoutExtension(missionPath)})");
                    }
                    missions.Add(mission);
                } catch (Exception e) {
                    Debug.LogException(e);
                }
            }
        }
        yield return null;
        variables = new List<Variable>();
        lock (variables) {
            var variablesPaths = Directory.GetFiles(variablesPath, "*.variable");
            for (int i = 0; i < variablesPaths.Length; i++) {
                try {
                    var variablePath = variablesPaths[i];
                    var variableString = File.ReadAllText(variablePath);
                    var variable = JsonUtility.FromJson<Variable>(variableString);
                    if (variable.name != Path.GetFileNameWithoutExtension(variablePath)) {
                        throw new Exception($"Mission name does not match file name ({variable.name} != {Path.GetFileNameWithoutExtension(variablePath)})");
                    }
                    variables.Add(variable);
                } catch (Exception e) {
                    Debug.LogException(e);
                }
            }
        }
    }

    

    public List<string> GetMissionNames() {
        lock (missions) {
            return missions.Select(val => val.name).ToList();
        }
    }

    public List<Variable> GetVariables() {
        lock (variables) {
            return variables.ToList();
        }
    }
    public Variable GetVariable(string variableName) {
        lock (variables) {
            return variables.FirstOrDefault(val => val.name == variableName);
        }
    }
    public void SetVariable(string variableName, string variableValue) {
        lock (variables) {
            Variable match = null;
            for (int i = 0; i < variables.Count; i++) {
                if (variables[i].name == variableName) {
                    match = variables[i];
                    break;
                }
            }
            
            if (match == null) {
                match = new Variable(variableName, variableValue);
                variables.Add(match);
            } else {
                match.value = variableValue;
            }
                File.WriteAllText(variablesPath + variableName + ".variable", JsonUtility.ToJson(match));
        }
    }
    public void DeleteVariable(string variableName) {
        lock (variables) {
            for (int i = 0; i < variables.Count; i++) {
                if(variables[i].name == variableName) {
                    variables.RemoveAt(i);
                    break;
                }
            }

            if (File.Exists(variablesPath + variableName + ".variable")) {
                File.Delete(variablesPath + variableName + ".variable");
            }
        }
    }
    
  

    public bool SaveMission(string missionSerialized) {
        try {
            Mission mission = Mission.Deserialize(HttpUtility.UrlDecode(missionSerialized));
            return SaveMission(mission);
        } catch (Exception e) {
            Debug.LogException(e);
            return false;
        }
    }
    public bool SaveMission(Mission mission) {
        try {
            lock (missions) {
                if (!Directory.Exists(missionsPath)) {
                    Directory.CreateDirectory(missionsPath);
                }
                string missionSerialized = mission.Serialize();
                Debug.Log("Saving mission " + (missionsPath + mission.name + ".mission"));
                File.WriteAllText(missionsPath + mission.name + ".mission", missionSerialized);

                int missionIndex = missions.FindIndex(val => val.name == mission.name);
                if (missionIndex != -1) {
                    missions[missionIndex] = mission;
                } else {
                    missions.Add(mission);
                }
            }
            return true;
        }catch(Exception e) {
            Debug.LogException(e);
            return false;
        }
    }
    public bool DeleteMission(string missionName) {
        try {

            lock (missions) {
                int missionIndex = missions.FindIndex(val => val.name == missionName);
                if (missionIndex != -1) {
                    missions.RemoveAt(missionIndex);
                }
            }

            if (!Directory.Exists(missionsPath)) {
                Directory.CreateDirectory(missionsPath);
            }
            if (File.Exists(missionsPath + missionName + ".mission")) {
                File.Delete(missionsPath + missionName + ".mission");
            }

            return true;
        } catch (Exception e) {
            Debug.LogException(e);
            return false;
        }
    }
    public Mission GetMissionByName(string missionName) {
        lock (missions) {
            var mission = missions.FirstOrDefault(val => val.name == missionName);
            return mission;
        }
    }

    

    public MissionEntry lastCompletedMission {
        get {
            lock (queueLock) {
                return completedMissions.Count > 0 ? completedMissions[completedMissions.Count - 1] : null;
            }
        }
    }

    public void Play() {
        requestPlay = true;
    }
    public void Pause() {
        requestPause = true;

    }
    
    
    public void Cancel(string orderGuid) {
        lock (cancelGuids) {
            cancelGuids.Add(orderGuid);
            requestCancel = true;
        }
    }
    public void CancelAll() {
        requestCancelAll = true;
    }

    bool requestPlay;
    bool requestPause;
    bool requestCancel;
    bool requestCancelAll;
    List<string> cancelGuids = new List<string>();
    
    public bool AddOrder(string missionName, string orderGuid) {
        lock (queueLock) {
            try {
                Mission mission = Mission.Deserialize((GetMissionByName(missionName).Serialize()));
                if (!GetOrders().Any(val => val != null && val.guid == orderGuid)) {
                    queuedMissions.Add(new MissionEntry(mission, orderGuid, MissionStatus.Assigned));
                    return true;
                }
            }catch(Exception e) {
                Debug.LogException(e);
            }
            return false;
        }
    }
    public bool AddOrder(Mission mission, string orderGuid) {
        lock (queueLock) {
            if (!GetOrders().Any(val => val != null && val.guid == orderGuid)) {
                queuedMissions.Add(new MissionEntry(mission, orderGuid, MissionStatus.Assigned)); 
                return true;
            }
            return false;
        }
    }
    public bool RemoveMission(string guidStr) {
        lock (queueLock) {
            var entry = queuedMissions.FirstOrDefault(val => val != null && val.guid == guidStr);
            if(entry != null) {
                entry.status = MissionStatus.Aborted;
                queuedMissions.Remove(entry);
                completedMissions.Add(entry);
                return true;
            }
            return false;
        }
    }


    public void ClearMissions() {
        lock (queueLock) {
            for (int i = 0; i < queuedMissions.Count; i++) {
                var entry = queuedMissions[i];
                entry.status = MissionStatus.Aborted;
                completedMissions.Add(entry);
            }
        }
    }

    public List<MissionEntry> GetOrders() {
        lock (queueLock) {
            var allOrders = queuedMissions.Concat(completedMissions.ToArray().Reverse()).ToList();
            if(_currentMission != null && !string.IsNullOrWhiteSpace(_currentMission.guid)) {
                allOrders = allOrders.Prepend(_currentMission).ToList();
            }
            return allOrders;
        }
    }
    public MissionEntry GetOrder(string guid) {
        lock (queueLock) {
            var entry = (queuedMissions.Concat(completedMissions).Append(_currentMission)).FirstOrDefault(val => val != null && val.guid == guid);
            if (entry != null) {
                return entry;
            } else {
                return new MissionEntry(null, guid, MissionStatus.Lost);
            }
        }
    }

  
    public bool hasCurrentMission { get { return _currentMission != null; } }
    public MissionCoroutine missionCoroutine;
    void Update() {
        DEBUG_currentMission = _currentMission;
        lock (queueLock) {
            if (requestPlay) {
                requestPlay = false;
                play = true;
                if (pause) {
                    pause = false;
                    missionCoroutine.enabled = true;
                    Navigation.NavigationAgent.main.Unpause();
                }
            }
            if (requestPause) {
                requestPause = false;
                play = false;
                pause = true;
                missionCoroutine.enabled = false;
                Navigation.NavigationAgent.main.Pause();

            }
            lock (cancelGuids) {

                if (requestCancel) {
                    requestCancel = false;
                    for (int i = 0; i < cancelGuids.Count; i++) {
                        var currentCancelGuid = cancelGuids[i];
                        if(currentMission != null && currentMission.guid == currentCancelGuid) {
                            CancelCurrentMission();
                        } else {
                            var cancelMission = queuedMissions.FirstOrDefault(val => val.guid == currentCancelGuid);
                            if(cancelMission != null) {
                                cancelMission.status = MissionStatus.Aborted;
                                queuedMissions.Remove(cancelMission);
                                completedMissions.Add(cancelMission);
                            }
                        }

                    }
                }

                if (requestCancelAll) {
                    requestCancelAll = false;
                    CancelCurrentMission();

                    for (int i = 0; i < queuedMissions.Count; i++) {
                        var cancelMission = queuedMissions[i];
                        if (cancelMission != null) {
                            cancelMission.status = MissionStatus.Aborted;
                            queuedMissions.Remove(cancelMission);
                            completedMissions.Add(cancelMission);
                        }

                    }
                }
            }



            if (play) {
                if(_currentMission == null) {
                    if (queuedMissions.Count > 0) {
                        _currentMission = queuedMissions[0];
                        queuedMissions.RemoveAt(0);

                        _currentMission.status = MissionStatus.Executing;
                        missionCoroutine.StartCoroutine(_currentMission.mission.Execute());
                    }
                } else { 
                    if (_currentMission.mission.done || _currentMission.status == MissionStatus.Aborted) {
                        completedMissions.Add(_currentMission);
                        if(_currentMission.status != MissionStatus.Aborted) {
                            _currentMission.status = MissionStatus.Success;
                        }
                        AgvServer.main.debugAgvState = AgvState.Ready;
                        _currentMission = null;
                    }
                }
            }

            if (_currentMission != null) {
                if(_currentMission.mission.error != null && !string.IsNullOrEmpty(_currentMission.mission.error.message)) {
                    _currentMission.status = MissionStatus.Error;
                    _currentMission.errorInfo = _currentMission.mission.error.message;
                } else {
                    _currentMission.errorInfo = "";
                }
                _currentMission.statusInfo = string.Join(" > ", _currentMission.mission.status.Reverse());

            }
        }
    }


    public void CancelCurrentMission() {
        if (currentMission != null) {
            missionCoroutine.StopAllCoroutines();
            LogEvent("Stop Current Mission");
            AgvInterface.main?.differentialDrive?.SetTargetVelocity(0, 0);
            Navigation.NavigationAgent.main?.Stop();
            Navigation.NavigationAgent.main?.Unpause();
            _currentMission.status = MissionStatus.Aborted;
            FindObjectsOfType<Module>().ToList().ForEach(module => {
                try {
                    module.OnStop();
                } catch (Exception ex) {
                    Debug.LogException(ex);
                }
            });
            completedMissions.Add(currentMission);
        }
    }


   
    

}
