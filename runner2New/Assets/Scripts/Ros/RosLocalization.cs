using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Robotics.ROSTCPConnector;
using UnityEngine;
using Unity.Robotics.ROSTCPConnector.ROSGeometry;
using System;
using RosMessageTypes.Std;
using System.IO;
using Renci.SshNet;



public class RosLocalization : LocalizationModule {
#if ROBOT

    ROSConnection ros;

    public Texture2D map;


    public bool testSaveMappedMap;

    public string mapRemotePath;
    public string mapLocalPath;
    public bool testSavePMG;
    public bool testReadMeta;
    // Start is called before the first frame update
    void Start()
    {
        ros = ROSConnection.GetOrCreateInstance();
        ros.Subscribe<RosMessageTypes.Geometry.PoseWithCovarianceStampedMsg>("/robot_pose", OnPose);
        ros.Subscribe<RosMessageTypes.Nav.OccupancyGridMsg>("/map", OnMapChange);
        ros.RegisterPublisher<RosMessageTypes.Geometry.PoseWithCovarianceStampedMsg>("/initialpose");
        ros.RegisterRosService<RosMessageTypes.tru_os_interface.SwtichModeMsg, RosMessageTypes.Std.BoolMsg>("/switch_mode");
        ros.RegisterRosService<RosMessageTypes.tru_os_interface.SaveMapMsg, RosMessageTypes.Std.BoolMsg>("/save_map");
#if UNITY_EDITOR

#else
        mapLocalPath = mapRemotePath;
    
#endif
    }

    public void StartMapping(Action<bool> callback = null) {
        var switchModeServiceRequest = new RosMessageTypes.tru_os_interface.SwtichModeMsg(RosMessageTypes.tru_os_interface.SwtichModeMsg.MAPPING, "trulab/floor_0");

        Debug.Log("Starting mapping.. ");
        // Send message to ROS and return the response
        ros.SendServiceMessage<RosMessageTypes.Std.BoolMsg>("/switch_mode", switchModeServiceRequest, delegate(RosMessageTypes.Std.BoolMsg success) {
            Debug.Log("Success " + success.data);
            callback?.Invoke(success.data);
        });

    }
    public void StartLocalization() {
        var positionServiceRequest = new RosMessageTypes.tru_os_interface.SwtichModeMsg(RosMessageTypes.tru_os_interface.SwtichModeMsg.LOCALIZATION, "trulab/floor_0");
        Debug.Log("Starting localization.. ");
        // Send message to ROS and return the response
        ros.SendServiceMessage<RosMessageTypes.Std.BoolMsg>("/switch_mode", positionServiceRequest, delegate (RosMessageTypes.Std.BoolMsg success) {
            Debug.Log("Success " + success);
        });

    }

    public void SaveRosMap() {
        var positionServiceRequest = new RosMessageTypes.tru_os_interface.SaveMapMsg("trulab", "floor_0");
        Debug.Log("Starting localization.. ");
        // Send message to ROS and return the response
        ros.SendServiceMessage<RosMessageTypes.Std.BoolMsg>("/save_map", positionServiceRequest, delegate (RosMessageTypes.Std.BoolMsg success) {
            Debug.Log("Success " + success);
        });

    }
    public bool testStartMapping;
    public bool testStartLocalization;

    private void Update() {

        if(localizationState == LocalizationState.None || localizationState == LocalizationState.NotLocalized) {
            localizationState = LocalizationState.Localized;
        }
        if (testReadMeta) {
            testReadMeta = false;
            var mapMetaLines = File.ReadAllText(mapLocalPath + "yaml").Split("\n");
            for (int i = 0; i < mapMetaLines.Length; i++) {
                var line = mapMetaLines[i];
                if (line.StartsWith("origin")) {
                    line = line.Substring("origin: ".Length);
                    line = line.Replace("]", "").Replace("[", "").Replace(" ", "");
                    var floats = line.Split(",").Select(val => float.Parse(val)).ToArray();
                    Vector2 offset = new Vector2(floats[0], floats[1]);
                }
            }
        }
        if (testSaveMappedMap) {
            testSaveMappedMap = false;
            SaveRosMap();
        }
        if (testStartMapping) {
            testStartMapping = false;
            StartMapping();
        }
        if (testStartLocalization) {
            testStartLocalization = false;
            StartLocalization();
        }
        base.Update();
        
        if (testSavePMG) {
            testSavePMG = false;
            PGMHandler.WritePGM(map, mapLocalPath + "pgm");
            
            using (ScpClient scpclient = new ScpClient("192.168.12.40", "truuser", "Csgsrpz09")) {
                scpclient.Connect();

                //if (Directory.Exists(t_path)) {
                //    Directory.Delete(t_path, true);
                //}
                //var directory = Directory.CreateDirectory(t_path);
                try {

                    using (Stream dlFile = System.IO.File.OpenRead(mapLocalPath + "pgm")) {
                        scpclient.Upload(dlFile, mapRemotePath + "pgm");

                    }
                } catch (Exception e) {
                    Debug.LogException(e);
                }

                scpclient.Disconnect();
            }

        }

    }


    void OnMapChange(RosMessageTypes.Nav.OccupancyGridMsg occGrid) {
        Debug.Log("received map: " + occGrid.ToString());
       
        map = new Texture2D((int)occGrid.info.width, (int)occGrid.info.height);
        map.filterMode = FilterMode.Point;
        map.SetPixels(occGrid.data.Select(val => val > 0 ? Color.black : Color.white).ToArray());
        map.Apply();
    }
    void OnPose(RosMessageTypes.Geometry.PoseWithCovarianceStampedMsg pose) {
        var point = pose.pose.pose.position;
        pos = new Vector3(point.From<FLU>().z,0, -point.From<FLU>().x);
        rot = pose.pose.pose.orientation.From<FLU>();
    }

    protected override IEnumerator OnStartRecordMap(string mapname, Action<bool> callback) {
        bool done = false;
        StartMapping(delegate (bool success) {
            done = true;
            callback(success);
        });


        while (!done) {
            yield return new WaitForSecondsRealtime(1);
        }

        //
//#if UNITY_EDITOR
//
//        using (ScpClient scpclient = new ScpClient("192.168.12.40", "truuser", "Csgsrpz09")) {
//            scpclient.Connect();
//
//            //if (Directory.Exists(t_path)) {
//            //    Directory.Delete(t_path, true);
//            //}
//            //var directory = Directory.CreateDirectory(t_path);
//            try {
//
//                using (Stream dlFile = System.IO.File.OpenWrite(mapLocalPath)) {
//                    scpclient.Download(mapRemotePath, dlFile);
//                }
//            }catch(Exception e) {
//                Debug.LogException(e);
//            }
//
//            scpclient.Disconnect();
//        }
//        map = PGMHandler.ReadPGM(mapLocalPath);
//#else
//        map = PGMHandler.ReadPGM(mapRemotePath);
//
//#endif

        yield return null;

    }
  
    public override void SetSeed(Vector2 seedPos, float seedRot) {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        int unixSeconds = (int)now.ToUnixTimeSeconds();
        uint nanoseconds = (uint)((now.Millisecond * 1_000_000) + ((now.Ticks % TimeSpan.TicksPerMillisecond) * 100));
        var msg = new RosMessageTypes.Geometry.PoseWithCovarianceStampedMsg(new RosMessageTypes.Std.HeaderMsg(new RosMessageTypes.BuiltinInterfaces.TimeMsg(unixSeconds, nanoseconds), "map"),
            new RosMessageTypes.Geometry.PoseWithCovarianceMsg(
                new RosMessageTypes.Geometry.PoseMsg(
                seedPos.AsVector3().To<FLU>(),
                Quaternion.Euler(0, seedRot, 0).To<FLU>()),
                new double[36]
                ));
        Debug.Log("asdfasdf " + msg);
        ros.Publish("/initialpose", msg);
    }

    public override void ChangeMap(Map map, Action<bool> callback) {
        //throw new NotImplementedException();
        //throw new NotImplementedException();
        callback(true);
    }

    public override Map GetActiveMap() {
        throw new NotImplementedException();
    }

    protected override IEnumerator OnStopRecordingMap(string mapName, string mapid, Action<Map, bool> resultMap) {
        SaveRosMap();
        yield return new WaitForSecondsRealtime(10);
#if UNITY_EDITOR
        using (ScpClient scpclient = new ScpClient("192.168.12.40", "truuser", "Csgsrpz09")) {
            scpclient.Connect();

            //if (Directory.Exists(t_path)) {
            //    Directory.Delete(t_path, true);
            //}
            //var directory = Directory.CreateDirectory(t_path);
            try {

                using (Stream dlFile = System.IO.File.OpenWrite(mapLocalPath + "pgm")) {
                    scpclient.Download(mapRemotePath + "pgm", dlFile);
                }
                using (Stream dlFile = System.IO.File.OpenWrite(mapLocalPath + "yaml")) {
                    scpclient.Download(mapRemotePath + "yaml", dlFile);
                }
            } catch (Exception e) {
                Debug.LogException(e);
            }

            scpclient.Disconnect();
        }
#endif
        var newMap = new Map();
        newMap.mapVersion = 2;
        newMap.info.id = mapid;
        newMap.info.name = mapName;

        map = PGMHandler.ReadPGM(mapLocalPath + "pgm");
        map.SetPixels(map.GetPixels().Select(val => val.r > 0 ? Color.black : Color.white).ToArray());
        map.Apply();

        var mapMetaLines = File.ReadAllText(mapLocalPath + "yaml").Split("\n");
        for (int i = 0; i < mapMetaLines.Length; i++) {
            var line = mapMetaLines[i];
            if (line.StartsWith("origin")) {
                line = line.Substring("origin: ".Length);
                line = line.Replace("]", "").Replace("[", "").Replace(" ", "");
                var floats = line.Split(",").Select(val => float.Parse(val)).ToArray();
                newMap.info.offset = new Vector2(floats[0], floats[1]);
            }
        }

        newMap.info.size = new Vector2((float)map.width * 0.05f, (float)map.height * 0.05f);
        newMap.info.resolution = new Vector2Int(Mathf.CeilToInt(newMap.info.size.x / 0.05f), Mathf.CeilToInt(newMap.info.size.y / 0.05f));
        newMap.SetMapTexture(map);


       
        resultMap?.Invoke(newMap, true);
        StartLocalization();
    }
#endif
}
