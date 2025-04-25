using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using static AgvModule;


[Serializable]
public class LocalizationRealtimeInfo : ModuleRealtimeInfo {
    public List<string> values = new List<string>();
}
[Serializable]
public class LocalizationRealtimeControll : ModuleRealtimeControll {

}

[ModuleName("Localization", "#949494")]
public abstract class LocalizationModule : Module<LocalizationRealtimeInfo, LocalizationRealtimeControll> {
#if ROBOT

    static LocalizationModule _main;
    public static LocalizationModule main {
        get {
            if (_main == null) {
                try { _main = FindObjectOfType<LocalizationModule>(); }catch(Exception e) { Debug.LogException(e); }
            }
            return _main;
        }
    }

    public override ModuleRealtimeInfo _realtimeInfo => throw new NotImplementedException();

    public Transform robotRootTransform;

    public Vector3 pos;
    public Quaternion rot;
    [LogParameter]
    public LocalizationState localizationState;
    public enum LocalizationState {
        None,
        NotLocalized,
        Localized,
        Mapping
    }

    public MappingStatus mappingStatus;

    public string recordingMapId;
    public string recordingMapName;


    private bool stopRecording;

    public bool testRecordMap;
    public bool testSetSeed;
    public Vector3 testSeed;
    public void Awake() {
        _main = this;


    }
    IEnumerator StartupSetSeed() {
        yield return new WaitForSecondsRealtime(10);
        yield return new WaitForSecondsRealtime(5);
        if (File.Exists(Application.persistentDataPath + "/lastPose.txt")) {
            try {
                var l = File.ReadAllLines(Application.persistentDataPath + "/lastPose.txt");
                var pose = l.Select(val => float.Parse(val)).ToArray();
                Debug.Log("Loc start SetSeed");
                SetSeed(new Vector2(pose[0], pose[1]), pose[2]);
                Debug.Log("Loc SetSeed");
            } catch (Exception ex) {
                Debug.LogException(ex);
            }
        }

        StartCoroutine(SaveLocalizationPose());
    }
    IEnumerator SaveLocalizationPose() {
        while (true) {
            yield return new WaitForSecondsRealtime(5);
            try {

                File.WriteAllLines(Application.persistentDataPath + "/lastPose.txt", new string[] { pos.x.ToString(), pos.y.ToString(), rot.eulerAngles.y.ToString() });
            } catch (Exception ex) {
                Debug.LogException(ex);
            }
        }
    }

    public void Update() {

        robotRootTransform.position = pos;
        robotRootTransform.rotation = rot;
        if (testSetSeed) {
            testSetSeed = false;
            SetSeed(testSeed, testSeed.z);
        }
        if (testRecordMap) {
            testRecordMap = false;
            StartCoroutine(OnStartRecordMap("test" + Guid.NewGuid(), null));
        }
    }
    protected abstract IEnumerator OnStartRecordMap(string mapname, Action<bool> callback);

    protected abstract IEnumerator OnStopRecordingMap(string mapname, string mapid, Action<Map, bool> resultMap);

    public void StopRecordingAndSaveMap() {
        stopRecording = true;
    }
    public IEnumerator RecordMap(string mapId, string mapName) {



        mappingStatus = MappingStatus.Starting;
        recordingMapId = mapId;
        recordingMapName = mapName;

        //DriveConnection.main.PublishStatusMessage(120);
        StartTruOS.main.truOSInformation.aGVMode = TruOSMode.RecordingMap;
        StartTruOS.main.truOSInformation.truOSRecordingMapStatus = TruOSRecordingMapStatus.Recording;
        StartTruOS.main.truOSInformation.recordingMapName = mapId;
        Debug.Log("MAPPING _ 1");


        bool sucessStartRecording = false;
        yield return LocalizationModule.main.OnStartRecordMap(mapId, delegate (bool _success) {
            sucessStartRecording = _success;
        });
        if (sucessStartRecording) {
            mappingStatus = MappingStatus.Recording;

            yield return new WaitUntil(() => stopRecording);
            mappingStatus = MappingStatus.Processing;

            bool successCreateMap = false;
            yield return OnStopRecordingMap(mapName, mapId, delegate (Map newMap, bool _success) {
                successCreateMap = _success;
                if (successCreateMap) {
                    MapManager.main.SaveMap(newMap);
                }
            });

            if (successCreateMap) {
                mappingStatus = MappingStatus.Done;
                StartTruOS.main.truOSInformation.truOSRecordingMapStatus = TruOSRecordingMapStatus.Complete;
            } else {
                mappingStatus = MappingStatus.Failed;
                StartTruOS.main.truOSInformation.truOSRecordingMapStatus = TruOSRecordingMapStatus.Error;
            }


        } else {
            mappingStatus = MappingStatus.Failed;
            StartTruOS.main.truOSInformation.truOSRecordingMapStatus = TruOSRecordingMapStatus.Error;
        }

        StartTruOS.main.truOSInformation.aGVMode = TruOSMode.Ready;

        if (mappingStatus != MappingStatus.Done &&
            mappingStatus != MappingStatus.Failed) {
            mappingStatus = MappingStatus.None;
        }
        recordingMapId = "";
        recordingMapName = "";

        yield break;
    }
    public abstract void SetSeed(Vector2 seedPos, float seedRot);

    public abstract void ChangeMap(Map map, Action<bool> callback);


    public abstract Map GetActiveMap();
#endif
    #region commands
    [CommandCathegory("Localization")]
    [CommandName("SetPosition")]
    public class SetPositionCommand : MissionCommand {

        [SerializeParameter(0)]
        public string positionGuid;
        public SetPositionCommand() { }

#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {

            MapPosition position = null;
            bool found = false;
            while (!found) {
            
                position = MapManager.main.GetPosition(positionGuid);
                found = position != null;
                if (!found) {
                    yield return context.WaitForErrorResolve("Could not retrieve position with guid " + positionGuid + " from server!");
                }
            }

            Debug.Log("TODO check if mapid matches current map");

            LocalizationModule.main.SetSeed(new Vector2(position.x, position.y), position.r);

            yield return null;

        }
#endif

        protected override void SerializeContent(JsonTextWriter writer) {

        }


        protected override void DeserializeContent(JsonReader reader) {


        }


#if UI
        public TMP_Dropdown markerDropdown;

        public override void Compile() {
            base.Compile();
            try {
                positionGuid = MissionEditor.main.mapPositionsAlphabetic[markerDropdown.value].guid;
            } catch (Exception e) {
                Debug.LogException(e);
            }

        }

        public override void Decompile() {
            base.Decompile();
            try {
                markerDropdown = uiBlock.AddDrowdownField(null, MissionEditor.main.mapPositionsAlphabetic.Select(val => val.name).ToArray(), MissionEditor.main.mapPositionsAlphabetic.FindIndex(val => val.guid == positionGuid));
            } catch (Exception e) {
                Debug.LogException(e);
            }
        }

#endif
    }

    #endregion


}
