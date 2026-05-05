using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UnityEngine;
using RosSharp.RosBridgeClient.MessageTypes;
using TruOS.Shared;

public static class FLU {
    public static RosSharp.RosBridgeClient.MessageTypes.Geometry.Point ToRos(this Vector3 v) => new RosSharp.RosBridgeClient.MessageTypes.Geometry.Point(v.x, v.z, v.y);
    public static Vector3 ToUnity(this RosSharp.RosBridgeClient.MessageTypes.Geometry.Point v) => new Vector3((float)v.x, (float)v.z, (float)v.y);
    public static RosSharp.RosBridgeClient.MessageTypes.Geometry.Quaternion ToRos(this Quaternion q) => new RosSharp.RosBridgeClient.MessageTypes.Geometry.Quaternion(q.z, -q.x, q.y, -q.w);
    public static Quaternion ToUnity(this RosSharp.RosBridgeClient.MessageTypes.Geometry.Quaternion q) => new Quaternion((float)-q.y, (float)q.z, (float)q.x, (float)-q.w);




    
    //public static Vector3 ConvertAngularVelocityFromRUF(Vector3 angularVelocity) => -FLU.ConvertFromRUF(angularVelocity);
    //public static Vector3 ConvertAngularVelocityToRUF(Vector3 angularVelocity) => -FLU.ConvertToRUF(angularVelocity);

}
public class RosSlamDriver : Driver, ILocalizationDriver
{

    [Configurable]
    public RosDevice ros;
    [Configurable]
    public LocalizationComponent localizationComponent;
    [Configurable]

    public DifferentialDriveControler odometry;

    public Texture2D debugMap;

   
    TruPublisher<RosSharp.RosBridgeClient.MessageTypes.Geometry.Pose2D> seedPublish;
    public override void Initialize() {
        base.Initialize();
        if (ownership != Ownership.Local) { return; }


        ros.Subscribe<RosSharp.RosBridgeClient.MessageTypes.Geometry.Pose2D>("/robot_pose_2d", OnPose);
       // seedPublish = ros.GetPublisher<RosSharp.RosBridgeClient.MessageTypes.Geometry.PoseWithCovarianceStamped>("/initialpose");
        seedPublish = ros.GetPublisher<RosSharp.RosBridgeClient.MessageTypes.Geometry.Pose2D>("/initialpose_2d");
        ros.Subscribe<RosSharp.RosBridgeClient.MessageTypes.Nav.OccupancyGrid>("/map", OnReceiveMap);
        mapversion = robotTransform.FindComponentInParents<EnvironmentMap>().lastRecordingTime;
        mapversionChange = robotTransform.FindComponentInParents<EnvironmentMap>().lastChange;
        //ros.CallService<RosSharp.RosBridgeClient.MessageTypes.RunnerRosMessages.SwitchMode, RosSharp.RosBridgeClient.MessageTypes.Std.Bool>
        //   ("/switch_mode", new RosSharp.RosBridgeClient.MessageTypes.RunnerRosMessages.SwitchMode(RosSharp.RosBridgeClient.MessageTypes.RunnerRosMessages.SwitchMode.LOCALIZATION, "trulab/floor_0"),
        //   delegate (RosSharp.RosBridgeClient.MessageTypes.Std.Bool success) {
        //
        //   });
        //ros.Subscribe<RosMessageTypes.Nav.OccupancyGridMsg>("/map", OnMapChange);

    }

    bool seedPos = false;
    Transformation? seed;
    void ILocalizationDriver.SetSeedPosition(Transformation seedTransformation) {
#if ROBOT
        Debug.Log("Set seed " + seedTransformation);
        var w2l = robotTransform.FindComponentInParents<EnvironmentMap>().robotTransform.worldToLocalMatrix;
        var local = w2l * Matrix4x4.TRS(seedTransformation.translation, Quaternion.Euler(seedTransformation.rotation), Vector3.one);
        Vector3 pos = local.GetPosition();
        float rot = local.rotation.eulerAngles.y * Mathf.Deg2Rad;
        seed = new Transformation(local.GetPosition(), local.rotation.eulerAngles);
        //SetLocalizationSeed(new Pose2D() { x = seedTransformation.translation.x, y = seedTransformation.translation.z, a = ConvertUnityAngleToBoschAngle(seedTransformation.rotation.y) }, true);
        DateTimeOffset now = DateTimeOffset.UtcNow;
        int unixSeconds = (int)now.ToUnixTimeSeconds();
        uint nanoseconds = (uint)((now.Millisecond * 1_000_000) + ((now.Ticks % TimeSpan.TicksPerMillisecond) * 100));
        var r = local.rotation.ToRos();
        //seedPublish.Publish(new RosSharp.RosBridgeClient.MessageTypes.Geometry.PoseWithCovarianceStamped(new RosSharp.RosBridgeClient.MessageTypes.Std.Header(new RosSharp.RosBridgeClient.MessageTypes.BuiltinInterfaces.Time(unixSeconds, nanoseconds), "map"),
        //    new RosSharp.RosBridgeClient.MessageTypes.Geometry.PoseWithCovariance(new RosSharp.RosBridgeClient.MessageTypes.Geometry.Pose(
        //        pos.ToRos(),
        //        r), 
        //    new double[36])));
        seedPublish.Publish(new RosSharp.RosBridgeClient.MessageTypes.Geometry.Pose2D(
                pos.ToRos().x,
                pos.ToRos().y,
                -local.rotation.eulerAngles.y * Mathf.Deg2Rad + 90));
#endif
    }
    void OnPose(RosSharp.RosBridgeClient.MessageTypes.Geometry.Pose2D pose) {
        //Debug.Log("POse" + pose.pose.pose.orientation.ToUnity());
        //var point = pose.pose.pose.position.ToUnity();
        //var rot = pose.pose.pose.orientation.ToUnity();
        //localizationComponent.position = point;
        //localizationComponent.rotation = rot;
        //localizationComponent.root.robotTransform.localPosition = localizationComponent.position;
        //localizationComponent.root.robotTransform.localRotation = localizationComponent.rotation;
        var point = new RosSharp.RosBridgeClient.MessageTypes.Geometry.Point((float)pose.x, (float)pose.y,0).ToUnity();
        var rot = Quaternion.Euler(0, -(float)pose.theta * Mathf.Rad2Deg + 90, 0);
        localizationComponent.position = point;
        localizationComponent.rotation = rot;
        localizationComponent.root.robotTransform.localPosition = localizationComponent.position;
        localizationComponent.root.robotTransform.localRotation = localizationComponent.rotation;
    }
    public int debugSIze = 4096;

    public float delta;


    long mapversion;
    long mapversionChange;
    protected override void Update() {
        base.Update();
#if ROBOT
        var pmap = robotTransform.FindComponentInParents<EnvironmentMap>();
        if(mapversion != pmap.lastRecordingTime || mapversionChange != pmap.lastChange) {
            Debug.Log("Map save  " + pmap.lastRecordingTime);

            mapversion = pmap.lastRecordingTime;
            mapversionChange = pmap.lastChange;
            DateTimeOffset now = DateTimeOffset.UtcNow;
            int unixSeconds = (int)now.ToUnixTimeSeconds();
            uint nanoseconds = (uint)((now.Millisecond * 1_000_000) + ((now.Ticks % TimeSpan.TicksPerMillisecond) * 100));
            ros.CallService<RosSharp.RosBridgeClient.MessageTypes.TruOsInterface.SaveMapRequest, RosSharp.RosBridgeClient.MessageTypes.Std.Bool>("/save_map", 
                new RosSharp.RosBridgeClient.MessageTypes.TruOsInterface.SaveMapRequest("trulab", "floor_0", new RosSharp.RosBridgeClient.MessageTypes.Nav.OccupancyGrid(new RosSharp.RosBridgeClient.MessageTypes.Std.Header(new RosSharp.RosBridgeClient.MessageTypes.BuiltinInterfaces.Time(unixSeconds, nanoseconds), "map"),
                new RosSharp.RosBridgeClient.MessageTypes.Nav.MapMetaData(
                    new RosSharp.RosBridgeClient.MessageTypes.BuiltinInterfaces.Time(),
                    0.05f, (uint)pmap.mapTexture.width, (uint)pmap.mapTexture.height,
                new RosSharp.RosBridgeClient.MessageTypes.Geometry.Pose((-pmap.mapOrigin).AsVector3().ToRos(), new RosSharp.RosBridgeClient.MessageTypes.Geometry.Quaternion(0,0,0,1))),
                pmap.mapTexture.GetPixels().Select(val => (sbyte)((val.r > 0.25f && val.r < 0.75f) ? -1 : (val.r > 0 ? 0 : 100))).ToArray())), delegate (RosSharp.RosBridgeClient.MessageTypes.Std.Bool success) {
                    Debug.Log("Map save  " + success.data);
                });
        }

#endif
    }


    protected override void OnApplicationQuit() {
        base.OnApplicationQuit();
        mapping = false;
        localizationThread?.Abort();
    }

    Thread mappingThread;
    Thread localizationThread;

    void ILocalizationDriver.StartMapping(EnvironmentMap map) {
        if (ownership != Ownership.Local) { return; }
        debugMap = new Texture2D(debugSIze, debugSIze, UnityEngine.Experimental.Rendering.DefaultFormat.LDR, UnityEngine.Experimental.Rendering.TextureCreationFlags.None);
        if (mappingThread == null) {
            mappingThread = new Thread(() => MappingJob(map));
            mappingThread.Start();
        }
    }
    bool mapping;
    void ILocalizationDriver.StopMapping() {
        mapping = false;
    }

   

    public float MinDistanceDiffForMapUpdate = 0.3f;
    public float MinAngleDiffForMapUpdate = 20;
    
    public int scanPeriod = 30;
    RosSharp.RosBridgeClient.MessageTypes.Nav.OccupancyGrid mappingMap;

    public Texture2D debugmap;
    void OnReceiveMap(RosSharp.RosBridgeClient.MessageTypes.Nav.OccupancyGrid occGrid) {
        mappingMap = occGrid;
        PlayerLoopActionManager.main.AddPlayerLoopAction(delegate () {

            debugmap = new Texture2D((int)mappingMap.info.width, (int)mappingMap.info.height);
            debugmap.SetPixels(mappingMap.data.Select(val => val > 0 ? Color.black : Color.white).ToArray());
            debugmap.Apply();
           
        }).WaitOne(10_000);
    }
    void MappingJob(EnvironmentMap map) {
        mapping = true;
        long recordingStart = DateTime.Now.Ticks;

        ros.CallService<RosSharp.RosBridgeClient.MessageTypes.RunnerRosMessages.SwitchMode, RosSharp.RosBridgeClient.MessageTypes.Std.Bool>
            ("/switch_mode", new RosSharp.RosBridgeClient.MessageTypes.RunnerRosMessages.SwitchMode(RosSharp.RosBridgeClient.MessageTypes.RunnerRosMessages.SwitchMode.MAPPING, "trulab/floor_0"), 
            delegate(RosSharp.RosBridgeClient.MessageTypes.Std.Bool success) {
                Debug.Log("ROS switch mode " + success.data);
            });


        try {

            RosSharp.RosBridgeClient.MessageTypes.Nav.OccupancyGrid mapros = null;
            while (mapping) {


                mapros = mappingMap;
            }
          
            PlayerLoopActionManager.main.AddPlayerLoopAction(delegate () {
        
        
                var tex = new Texture2D((int)mapros.info.width, (int)mapros.info.height);
                tex.SetPixels(mapros.data.Select(val => val > 0 ? Color.black : (val < 0 ? Color.gray : Color.white)).ToArray());
                tex.Apply();
        
                map.size = new Vector2((float)tex.width * 0.05f, (float)tex.height * 0.05f);
                map.mapOrigin = -mapros.info.origin.position.ToUnity().AsVector2();// new Vector2((float)mapros.info.origin.position.x, (float)mapros.info.origin.position.y);
        
                map.mapTexture = tex;
                map.lastRecordingTime = recordingStart;

                map.Initialize();
                map.SetDirty();
            }).WaitOne(10_000);
        
        } catch (Exception e) {
            Debug.LogException(e);
        }


        Thread.Sleep(1000);
        ros.CallService<RosSharp.RosBridgeClient.MessageTypes.RunnerRosMessages.SwitchMode, RosSharp.RosBridgeClient.MessageTypes.Std.Bool>
            ("/switch_mode", new RosSharp.RosBridgeClient.MessageTypes.RunnerRosMessages.SwitchMode(RosSharp.RosBridgeClient.MessageTypes.RunnerRosMessages.SwitchMode.LOCALIZATION, "trulab/floor_0"),
            delegate (RosSharp.RosBridgeClient.MessageTypes.Std.Bool success) {

            });

        mappingThread = null;

    }

 
}
