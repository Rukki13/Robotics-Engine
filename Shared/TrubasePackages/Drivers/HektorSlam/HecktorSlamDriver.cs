using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using BaseSLAM;
using HectorSLAM.Main;
using HectorSLAM.Map;
using HectorSLAM.Matcher;
using TruOS.Shared;
using UnityEngine;
public class HecktorSlamDriver : Driver, ILocalizationDriver
{

    [Configurable]
    public List<LidarDevice> lidarComponents;

    [Configurable]
    public LocalizationComponent localizationComponent;
    [Configurable]

    public DifferentialDriveControler odometry;

    public Texture2D debugMap;
    public override void Initialize()
    {
        base.Initialize();
        if (ownership != Ownership.Local) { return; }
        //((ILocalizationDriver)this).StartMapping(null);
        localizationThread = new Thread(LocalizationJob);
        localizationThread.Start();
    }

    bool seedPos = false;
    Transformation? seed;
    void ILocalizationDriver.SetSeedPosition(Transformation seedTransformation)
    {
        var w2l = robotTransform.FindComponentInParents<EnvironmentMap>().robotTransform.worldToLocalMatrix;
        var local = w2l * Matrix4x4.TRS(seedTransformation.translation, Quaternion.Euler(seedTransformation.rotation), Vector3.one);

        seed = new Transformation(local.GetPosition(), local.rotation.eulerAngles);
        //SetLocalizationSeed(new Pose2D() { x = seedTransformation.translation.x, y = seedTransformation.translation.z, a = ConvertUnityAngleToBoschAngle(seedTransformation.rotation.y) }, true);

    }

    public int debugSIze = 4096;

    public float delta;

    protected override void Update()
    {
        base.Update();
        if (mapping && bitmapSize.magnitude > 0)
        {
            if (bitmapSize.x != debugMap.width || bitmapSize.y != debugMap.height)
            {
                debugMap.Reinitialize(bitmapSize.x, bitmapSize.y);
            }


            debugMap.SetPixels32(bitmapData.Select(val => new Color32(val, val, val, 255)).ToArray());
            debugMap.Apply();
        }
    }


    protected override void OnApplicationQuit()
    {
        base.OnApplicationQuit();
        mapping = false;
        localizationThread?.Abort();
    }
    byte[] bitmapData;
    public Vector2Int bitmapSize;

    Thread mappingThread;
    Thread localizationThread;

    void ILocalizationDriver.StartMapping(EnvironmentMap map)
    {
        if (ownership != Ownership.Local) { return; }
        debugMap = new Texture2D(debugSIze, debugSIze, UnityEngine.Experimental.Rendering.DefaultFormat.LDR, UnityEngine.Experimental.Rendering.TextureCreationFlags.None);
        if (mappingThread == null)
        {
            mappingThread = new Thread(() => MappingJob(map));
            mappingThread.Start();
        }
    }
    bool mapping;
    void ILocalizationDriver.StopMapping()
    {
        mapping = false;
    }

    System.Numerics.Vector3 currPos = new();
    OccGridMap fackenGridtest = null;

    public float MinDistanceDiffForMapUpdate = 0.3f;
    public float MinAngleDiffForMapUpdate = 20;
    void LocalizationJob()
    {
        try
        {
            ScanMatcher scanMatcher = new(1);
            var map = robotTransform.FindComponentInParents<EnvironmentMap>();
            PlayerLoopActionManager.main.AddPlayerLoopAction(delegate ()
            {
                fackenGridtest = new OccGridMap(0.05f, new System.Drawing.Point(map.mapTexture.width, map.mapTexture.height), new System.Numerics.Vector2());
                fackenGridtest.Reset();
                fackenGridtest.SetBitmapData(map.mapTexture.GetPixels32().Select(val => val.r).ToArray());
                fackenGridtest.EstimateIterations = 20;
                debugMap = new Texture2D(map.mapTexture.width, map.mapTexture.height);
                debugMap.SetPixels32(fackenGridtest.GetBitmapData().Select(val => new Color32(val, val, val, 255)).ToArray());
                debugMap.Apply();
            }).WaitOne(10000);


            var odoSW = new System.Diagnostics.Stopwatch();

            while (true)
            {
                if (!mapping)
                {// && fakinfack != null

                    if (seed != null)
                    {
                        var acurrPos = new System.Numerics.Vector3(fackenGridtest.Dimensions.X * 0.05f * 0.5f + seed.Value.translation.x, fackenGridtest.Dimensions.Y * 0.05f * 0.5f + seed.Value.translation.z, -seed.Value.rotation.y * Mathf.Deg2Rad);
                        currPos = new System.Numerics.Vector3(acurrPos.X, acurrPos.Y, acurrPos.Z);
                        seed = null;
                    }

                    var sw = System.Diagnostics.Stopwatch.StartNew();

                    ScanCloud scanCloud = new();
                    scanCloud.Pose = new System.Numerics.Vector3(0, 0, 0);
                    scanCloud.Points = lidarComponents.SelectMany(ld => ld._localPoints.Select(val => (ld.robotTransform.localRotation * val.AsVector3()).AsVector2() + ld.robotTransform.localPosition.AsVector2())).Select(val => new System.Numerics.Vector2(val.x, val.y)).ToList();
                    //var nextPos = scanMatcher.MatchData(fakinfack, scanCloud, currPos);
                    //currPos = nextPos;
                    if (odometry != null)
                    {
                        var maptransform = robotTransform.FindComponentInParents<EnvironmentMap>().robotTransform;


                        var localLinVel = Quaternion.Inverse(maptransform.rotation) * odometry.robotTransform.forward * odometry.actualLinearVelocity.x;

                        float deltaTime = Mathf.Min(0.1f, odoSW.ElapsedMilliseconds / 1000.0f);
                        var nextPosit = currPos;
                        nextPosit.X += deltaTime * localLinVel.x;
                        nextPosit.Y += deltaTime * localLinVel.z;
                        nextPosit.Z += deltaTime * odometry.actualAngularVelocity;
                        if (!float.IsNaN(nextPosit.X) && !float.IsNaN(nextPosit.Y) && !float.IsNaN(nextPosit.Z))
                        {
                            currPos = nextPosit;
                        }
                        odoSW.Restart();

                    }
                    var nextPos = scanMatcher.MatchData(fackenGridtest, scanCloud, currPos, out bool success);

                    delta = sw.ElapsedMilliseconds;

                    if (success && !seedPos)
                    {

                        if (System.Numerics.Vector2.DistanceSquared(nextPos.ToVector2(), currPos.ToVector2()) < MinDistanceDiffForMapUpdate.Sqr() ||
                            (MathEx.DegDiff(nextPos.Z * Mathf.Rad2Deg, currPos.Z * Mathf.Rad2Deg) < MinAngleDiffForMapUpdate))
                        {
                            if (!float.IsNaN(nextPos.X) && !float.IsNaN(nextPos.Y) && !float.IsNaN(nextPos.Z))
                            {
                                currPos = nextPos;
                            }
                        }
                        else
                        {
                            Debug.LogError($"Position difference was too big old {currPos} new {nextPos}");
                        }

                    }

                    seedPos = false;

                    localizationComponent.position = new Vector3(currPos.X - fackenGridtest.Dimensions.X * 0.05f * 0.5f, 0, currPos.Y - fackenGridtest.Dimensions.Y * 0.05f * 0.5f);
                    localizationComponent.rotation = Quaternion.Euler(new Vector3(0, -currPos.Z * Mathf.Rad2Deg, 0));
                    localizationComponent.root.robotTransform.localPosition = localizationComponent.position;
                    localizationComponent.root.robotTransform.localRotation = localizationComponent.rotation;
                }
                else
                {
                    while (mapping)
                    {
                        Thread.Sleep(100);

                    }
                    PlayerLoopActionManager.main.AddPlayerLoopAction(delegate ()
                    {

                        fackenGridtest = new OccGridMap(0.05f, new System.Drawing.Point(map.mapTexture.width, map.mapTexture.height), new System.Numerics.Vector2());
                        fackenGridtest.Reset();
                        fackenGridtest.SetBitmapData(map.mapTexture.GetPixels32().Select(val => val.r).ToArray());
                        fackenGridtest.EstimateIterations = 20;
                        debugMap = new Texture2D(map.mapTexture.width, map.mapTexture.height);
                        debugMap.SetPixels32(fackenGridtest.GetBitmapData().Select(val => new Color32(val, val, val, 255)).ToArray());
                        debugMap.Apply();
                    }).WaitOne(10000);
                }

                Thread.Sleep(1);


            }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }

    public int scanPeriod = 30;
    void MappingJob(EnvironmentMap map)
    {
        mapping = true;
        long recordingStart = DateTime.Now.Ticks;
        try
        {
            HectorSLAMProcessor hectorSlam = new(0.05f, new System.Drawing.Point(debugSIze, debugSIze), new System.Numerics.Vector3(), 4, 4)
            {
                MinDistanceDiffForMapUpdate = 0.4f,
                MinAngleDiffForMapUpdate = MathEx.DegToRad(8)
            };
            // Set estimate iteransions counts for each map layer
            hectorSlam.MapRep.Maps[0].EstimateIterations = 7;
            hectorSlam.MapRep.Maps[1].EstimateIterations = 4;
            hectorSlam.MapRep.Maps[2].EstimateIterations = 4;
            hectorSlam.MapRep.Maps[3].EstimateIterations = 4;

            System.Numerics.Vector3 lastPose = new(debugSIze * 0.05f * 0.5f, debugSIze * 0.05f * 0.5f, 0);
            hectorSlam.Reset();

            //bool mwm = true;
            //while (mapping) {
            //    
            //    hectorSlam.Update(scanCloud, lastPose, mwm);
            //    mwm = false;
            //    lastPose = hectorSlam.MatchPose;
            //
            //    bitmapData = hectorSlam.MapRep.Maps[0].GetBitmapData();
            //    hectorSlam.MapRep.Maps[0].GetMapExtends(out int xMax,out int yMax, out int xMin, out int yMin);
            //    bitmapSize = new Vector2Int(xMax - xMin, yMax - yMin);
            //}

            int loops = 0;
            bool hsWrong = false;
            var odoSW = new System.Diagnostics.Stopwatch();

            while (mapping)
            {


                var sw = System.Diagnostics.Stopwatch.StartNew();

                // var snapPose = lidarPose;


                ScanCloud scanCloud = new();
                scanCloud.Pose = new System.Numerics.Vector3(0, 0, 0);
                //scanCloud.Points = lidarComponents._localPoints.Select(val => new System.Numerics.Vector2(val.x + lidarComponents.robotTransform.localPosition.x, val.y + lidarComponents.robotTransform.localPosition.z)).ToList();
                scanCloud.Points = lidarComponents.SelectMany(ld => ld._localPoints.Select(val => (ld.robotTransform.localRotation * val.AsVector3()).AsVector2() + ld.robotTransform.localPosition.AsVector2())).Select(val => new System.Numerics.Vector2(val.x, val.y)).ToList();

                if (odometry != null)
                {
                    var maptransform = robotTransform.FindComponentInParents<EnvironmentMap>().robotTransform;


                    var localLinVel = Quaternion.Inverse(maptransform.rotation) * odometry.robotTransform.forward * odometry.actualLinearVelocity.x;

                    float deltaTime = Mathf.Min(0.1f, odoSW.ElapsedMilliseconds / 1000.0f);
                    var nextPosit = lastPose;
                    nextPosit.X += deltaTime * localLinVel.x;
                    nextPosit.Y += deltaTime * localLinVel.z;
                    nextPosit.Z += deltaTime * odometry.actualAngularVelocity;
                    if (!float.IsNaN(nextPosit.X) && !float.IsNaN(nextPosit.Y) && !float.IsNaN(nextPosit.Z))
                    {
                        lastPose = nextPosit;
                    }
                    odoSW.Restart();

                }
                hectorSlam.Update(scanCloud, lastPose, loops < 10);
                lastPose = hectorSlam.MatchPose;

                localizationComponent.position = new Vector3(lastPose.X - debugSIze * 0.05f * 0.5f, 0, lastPose.Y - debugSIze * 0.05f * 0.5f);
                localizationComponent.rotation = Quaternion.Euler(new Vector3(0, -lastPose.Z * Mathf.Rad2Deg, 0));

                localizationComponent.root.robotTransform.localPosition = localizationComponent.position;
                localizationComponent.root.robotTransform.localRotation = localizationComponent.rotation;
                // Detect first large difference in hector SLAM
                //if (!hsWrong) {
                //    System.Numerics.Vector2 linDiff = hectorSlam.MatchPose.ToVector2() - snapPose.ToVector2();
                //    float distDiff = linDiff.Length();
                //    float angDiff = MathEx.RadToDeg(MathEx.RadDiff(hectorSlam.MatchPose.Z, snapPose.Z));
                //    if ((distDiff > 1.0f) || (Math.Abs(angDiff) > 10.0f)) {
                //        Debug.LogError($"{DateTime.Now:mm:ss:ffff} - HectorSLAM large difference" + $"  Distance {distDiff:f2}m, angular: {angDiff:f2}�, linear: {linDiff.X:f2}x{linDiff.Y:f2}m");
                //        hsWrong = true;
                //    }
                //}


                //bitmapData = hectorSlam.MapRep.Maps[0].GetBitmapData();
                //hectorSlam.MapRep.Maps[0].GetMapExtends(out int xMax,out int yMax, out int xMin, out int yMin);
                //bitmapSize = new Vector2Int(xMax - xMin, yMax - yMin);
                if (loops > 10)
                {

                    int w, h;
                    bitmapData = hectorSlam.MapRep.Maps[0].GetBitmapDataCroped(out w, out h);
                    bitmapSize = new Vector2Int(w, h);
                    delta = sw.ElapsedMilliseconds;
                }
                // Ensure periodicity

                Thread.Sleep((int)Math.Max(0, (long)scanPeriod - sw.ElapsedMilliseconds));

                // Count loops
                loops++;
            }
            //fakinfack = hectorSlam.MapRep;
            //fackenGridtest = hectorSlam.MapRep.Maps[0];
            currPos = new System.Numerics.Vector3(0, 0, 0);// new System.Numerics.Vector3(hectorSlam.MatchPose.X - debugSIze * 0.05f * 0.5f, 0, hectorSlam.MatchPose.Y - debugSIze * 0.05f * 0.5f);
            hectorSlam.Dispose();
            PlayerLoopActionManager.main.AddPlayerLoopAction(delegate ()
            {


                var tex = new Texture2D(bitmapSize.x, bitmapSize.y);
                tex.SetPixels32(bitmapData.Select(val => new Color32(val, val, val, 255)).ToArray());
                tex.Apply();
                map.lastRecordingTime = recordingStart;

                map.size = new Vector2((float)tex.width * 0.05f, (float)tex.height * 0.05f);
                map.mapOrigin = new Vector2(tex.width * 0.05f * 0.5f, tex.height * 0.05f * 0.5f);

                map.mapTexture = tex;
                map.Initialize();
                map.SetDirty();
            }).WaitOne(10_000);

        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }




        mappingThread = null;

    }

}
