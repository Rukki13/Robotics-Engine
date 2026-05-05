using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Threading;
using TruOS.Shared;
using UnityEngine;
using static UnityEngine.Audio.ProcessorInstance;

public class BoschRockitDriver : Driver, ILocalizationDriver, ILidarDriver
{
    public enum LocalizationState
    {
        None,
        NotLocalized,
        Localized,
        Mapping
    }

    public enum JsonRpcReceiver { Server, Client }

    [Configurable]
    public List<LidarDevice> lidarComponents2;
    [Configurable]
    public LocalizationComponent localizationComponent;
    [Configurable]
    public string boschIp;
    [Configurable]
    public string boschServerIp;

    public LocalizationState localizationState;
#if ROBOT
    public ClientLocalizationPoseDatagram CurrentPose { get; private set; } = ClientLocalizationPoseDatagram.InvalidPose();
    public ClientLocalizationVisualizationDatagram CurrentScan { get; private set; } = ClientLocalizationVisualizationDatagram.InvalidData();
    public ClientMapDatagram CurrentMap { get; private set; } = ClientMapDatagram.InvalidData();
    public Action<ClientLocalizationPoseDatagram> NewPose;
    public Action<ClientLocalizationVisualizationDatagram> NewScan;
    public Action<ClientMapDatagram> NewMap;
    public Action<ClientMapVisualizationDatagram> NewScanMap;
    public Action<ClientMapVisualizationDatagram> ProcessingNewScanMap;
    public string MapNameOnBosch { private set; get; } = "";
    public string boschVersion { private set; get; } = "1.5";
    public static float boschVersionF = 1.5f;
#endif

    private bool stopMapping;

#if ROBOT
    private Thread recordingThread;

    private readonly int jsonPortClientUnsecured = 8080;
    private readonly int jsonPortServerUnsecured = 8082;
    private readonly int localizationPosePortUnsecured = 9011;
    private readonly int localizationVisualizationPortUnsecured = 9010;
    private readonly int MapDatagramPortUnsecured = 9007;
    private readonly int MapVisualizationPortUnsecured = 9008;
    private readonly int ClientMapVisualizationPortUnsecured = 9006;
    private Thread odometryThread = null;
    private Thread poseThread = null;
    private Thread visualizationThread = null;
    private Thread MapThread = null;
    private Thread MapVisualizationThread = null;
    private Thread MapProcessingVisualizationThread = null;
    private string sessionIdServer = "";
    private string sessionIdClient = "";
    private bool continueReadingPose = false;
    private bool continueOdometry = false;
    private bool continueReadingVisualization = false;
    private bool continueReadingMap = false;
    private bool continueReadingMapVisualization = false;
    private string ErrorString = "Error";
    uint currOdo = 0;
#endif

    private void Start()
    {
        if (string.IsNullOrEmpty(boschIp))
        {
            Debug.LogError($"No Bosch Client IP set!");
        }

        if (string.IsNullOrEmpty(boschServerIp))
        {
            Debug.LogError($"No Bosch Server IP set!");
        }
    }

    protected override void OnApplicationQuit()
    {
        base.OnApplicationQuit();
#if ROBOT
        operationThread?.Abort();
#endif
    }

    void ILocalizationDriver.StartMapping(EnvironmentMap map)
    {
#if ROBOT
        if (recordingThread == null)
        {
            recordingThread = new Thread(() => RecordingThread(map));
            recordingThread.Start();
        }
#endif
    }

    void ILocalizationDriver.StopMapping()
    {
        stopMapping = true;
    }

    void ILocalizationDriver.SetSeedPosition(Transformation seedTransformation)
    {
#if ROBOT
        Matrix4x4 w2l = robotTransform.FindComponentInParents<EnvironmentMap>().robotTransform.worldToLocalMatrix;
        Matrix4x4 local = w2l * Matrix4x4.TRS(seedTransformation.translation, Quaternion.Euler(seedTransformation.rotation), Vector3.one);
        seedTransformation = new Transformation(local.GetPosition(), local.rotation.eulerAngles);
        SetLocalizationSeed(new Pose2D() { x = seedTransformation.translation.x, y = seedTransformation.translation.z, a = ConvertUnityAngleToBoschAngle(seedTransformation.rotation.y) }, true);
#endif
    }

    public override void Initialize()
    {
        base.Initialize();
#if ROBOT
        NewPose += PrintPose;
        NewScan += PrintScan;
        NewScanMap += PrintRecordingPose;
        ProcessingNewScanMap += PrintProcessingPose;
        operationThread = new Thread(OperationThread);
        operationThread.Start();
#endif
    }

#if ROBOT
    void RecordingThread(EnvironmentMap map)
    {
        try
        {
            List<string> mspListClients = GetMapListCleint();
            stopMapping = false;
            string currentNameRecording = "testrecordingMap" + DateTime.Now.ToString("yyyy-MM-dd-HH-mm");
            Debug.Log("bosch recording " + currentNameRecording);
            bool res = true;
            // turn on recording
            //if (DriveConnection.main.localizationType == DriveConnection.LocalizationType.Bosch) {
            TurnOffRecordingMap();
            Thread.Sleep(500);
            TurnOffLocalization();
            Thread.Sleep(500);

            res = TurnOnRecordingMap(currentNameRecording);
            if (res)
            {
                StartMapVisualization();
            }
            else
            {
                TurnOnLocalization();
            }

            while (!stopMapping)
            {
                Thread.Sleep(100);
            }

            while (!TurnOffRecordingMap())
            {
                Debug.Log("Cant turn off Map Recording. Retring...");
                Thread.Sleep(1000);
            }

            StopReadingMapVisualization();
            Thread.Sleep(1000);
            long recordingStart = DateTime.Now.Ticks;
            string boschMapName = map.name + recordingStart;
            Debug.Log("boschMapName " + boschMapName);
            bool success = SaveMapFromRecording(currentNameRecording, boschMapName);
            Debug.Log("MAPPING _ 7");
            if (success)
            {
                Debug.Log("MAPPING _ 8");
                System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
                bool savedMap = false;
                List<string> maplist = new();
                while (sw.Elapsed.TotalSeconds < 50000)
                {
                    try
                    {
                        maplist = GetMapListCleint();
                        Debug.Log("maplist: " + maplist.Count);
                        if (maplist.Contains(boschMapName))
                        {
                            savedMap = true;
                            break;
                        }

                    }

                    catch (Exception e)
                    {
                        Debug.LogException(e);
                    }

                    Thread.Sleep(3000);
                }

                Debug.Log("MAPPING _ 9");
                if (savedMap)
                {
                    Debug.Log("MAPPING _ 10");
                    DeleteRecordingFile(currentNameRecording);
                    SendMapToServer(boschMapName);
                    sw.Restart();
                    savedMap = false;
                    maplist = new List<string>();
                    while (sw.Elapsed.TotalSeconds < 50000)
                    {
                        maplist = GetMapList();
                        if (maplist.Contains(boschMapName))
                        {
                            savedMap = true;
                            break;
                        }

                        string s = "";
                        foreach (string ss in maplist)
                        {
                            s += ss + "; ";
                        }

                        Thread.Sleep(1000);
                    }

                    Debug.Log("MAPPING _ 12");
                    if (savedMap)
                    {
                        Debug.Log("MAPPING _ 13");
                        MapImage mapImage = GetMapImage(boschMapName, 1, 1);
                        Vector2Int resolution = new(Mathf.CeilToInt((float)mapImage.cartesianWidth / 0.05f), Mathf.CeilToInt((float)mapImage.cartesianHeight / 0.05f));
                        mapImage = GetMapImage(boschMapName, (ulong)resolution.x, (ulong)resolution.y);
                        PlayerLoopActionManager.main.AddPlayerLoopAction(delegate ()
                        {
                            map.lastRecordingTime = recordingStart;
                            map.size = new Vector2((float)mapImage.cartesianWidth, (float)mapImage.cartesianHeight);
                            map.mapOrigin = new Vector2(-(float)mapImage.mapImageOrigin.x, -(float)mapImage.mapImageOrigin.y);
                            Texture2D tex = new(1, 1);
                            tex.LoadImage(mapImage.imageData);
                            //tex.SetPixels(tex.GetPixels().Select(val => new Color(1 - val.r, 0, 0, 1)).ToArray());
                            tex.Apply();
                            map.mapTexture = tex;
                            map.SetDirty();
                        }).WaitOne(10_000);
                        ChangeActiveMap(boschMapName);
                        success = true;
                        Debug.Log("MAPPING _ 14");
                    }
                    else
                    {
                        success = false;
                        Debug.Log("Failed to save map");
                    }

                }
                else
                {
                    string s = "";
                    foreach (string ss in maplist)
                    {
                        s += ss + "; ";
                    }

                    Debug.LogError("there is not a map with that name: " + s);
                    success = false;
                }

            }

            TurnOnLocalization();
        }

        catch (Exception e)
        {
            Debug.LogException(e);
            recordingThread = null;
        }

    }

    Thread operationThread;
    public void StartLocalization()
    {
        operationState = OperationState.Initializing;
        // boschIp = ROSConfig.main.MasterIP;  // assumes that ROS master runs on on same machine as localization docker containers
        //boschIp = localizationIP;  // assumes that ROS master runs on on same machine as localization docker containers
        Debug.Log("start localization");
        sessionIdServer = LoginServerSession();
        if (sessionIdServer != "")
        {
            sessionIdClient = LoginClientSession();
        }
        else
        {
            // throw new Exception("Please Check Bosch Software. Could not send RPC request to localization server");
            Debug.LogError("Please Check Bosch Software. Could not send RPC request to localization server");
        }

        //TestRequest();
        StartReadingPose();
        StartOdometryThread();
        StartReadingVisualization();
        //StartMapDatagram();
        TurnOnLocalization();
    }

    private void OperationThread()
    {
        while (true)
        {
            try
            {
                StartLocalization();
                EnvironmentMap map = robotTransform.FindComponentInParents<EnvironmentMap>();
                ChangeActiveMap(map.name + map.lastRecordingTime);
                while (true)
                {
                    try
                    {
                        MapNameOnBosch = GetNameActiveMap();
                        operationState = OperationState.Ready;
                    }

                    catch (Exception e)
                    {
                        Debug.LogException(e);
                    }

                    Thread.Sleep(5000);
                }

            }

            catch (ThreadAbortException e)
            {
                EndLocalization();
                operationState = OperationState.Off;
                return;
            }

            catch (Exception e)
            {
                operationState = OperationState.Fault;
                Debug.LogException(e);
            }

            Thread.Sleep(1000);
        }

    }

    public void EndLocalization()
    {
        Debug.Log("Ending Localization...");
        StopReadingPose();
        StopOdometry();
        StopReadingVisualization();
        StopReadingMap();
        StopReadingMapVisualization();
        LogoutServerSession();
        LogoutClientSession();
    }

    private Vector3 lastPos = Vector3.zero;
    private float lastYaw = 0;
    private Vector3 RealrobotPos = Vector3.zero;
    private float rotationRealRobot = 0;
    public void UpdateRealRobotPos(Vector3 t_pos, float t_rot)
    {
        RealrobotPos = t_pos;
        rotationRealRobot = ConvertBoschAngleToUnityAngle(t_rot);
        localizationComponent.position = new Vector3(RealrobotPos.x, 0, RealrobotPos.z);
        localizationComponent.rotation = Quaternion.Euler(new Vector3(0, rotationRealRobot, 0));
        //LocalizationBosch.main.pos = new Vector3(RealrobotPos.x, 0, RealrobotPos.z);
        //LocalizationBosch.main.rot = Quaternion.Euler(new Vector3(0, 270 + rotationRealRobot, 0));
    }

    private float ConvertBoschAngleToUnityAngle(float t_zAngle)
    {
        return 270 - (t_zAngle * Mathf.Rad2Deg) - 180;
    }

    private float ConvertUnityAngleToBoschAngle(float unityAngle)
    {
        return -(unityAngle * Mathf.Deg2Rad - 270 + 180);
    }

    private void PrintPose(ClientLocalizationPoseDatagram newPose)
    {
        if (localizationState != LocalizationState.Mapping)
        {
            if (newPose.LocState <= -2)
            {
                localizationState = LocalizationState.None;
            }
            else if (newPose.LocState <= -1)
            {
                localizationState = LocalizationState.NotLocalized;
            }
            else
            {
                localizationState = LocalizationState.Localized;
            }

            if (!float.IsNaN((float)newPose.X) && !float.IsNaN((float)newPose.Y) && !float.IsNaN((float)newPose.Yaw)
            && !float.IsInfinity((float)newPose.X) && !float.IsInfinity((float)newPose.Y) && !float.IsInfinity((float)newPose.Yaw))
            {
                lastPos = new Vector3((float)newPose.X, 0, (float)newPose.Y);
                lastYaw = (float)newPose.Yaw;
                UpdateRealRobotPos(lastPos, lastYaw);
            }

        }

    }

    private void PrintScan(ClientLocalizationVisualizationDatagram newScan)
    {
        if (localizationState != LocalizationState.Mapping)
        {
            //Debug.Log("new Scan: " + newScan.ScanLength + " data = " + newScan.ScanPose[0] + "; " + newScan.ScanPose[1]) ;
            // ToDO: we have to test statePublisher
            //statePublisher.PublishMessage(newScan.LocState);
            if (boschVersionF >= 1.5f - 0.05f)
            {
                if (newScan.sensorOffsetsElements.Count == 2)
                {
                    if ((int)newScan.sensorOffsetsElements[1] < newScan.ScanPose.Count)
                    {
                        lidarComponents2[0].SetWorldPoints(newScan.ScanPose.GetRange(0, (int)newScan.sensorOffsetsElements[1]));
                        lidarComponents2[1].SetWorldPoints(newScan.ScanPose.GetRange((int)newScan.sensorOffsetsElements[1], newScan.ScanPose.Count - (int)newScan.sensorOffsetsElements[1]));
                    }

                }

            }
            else
            {
                lidarComponents2[0].SetWorldPoints(newScan.ScanPose);
            }

            if (newScan.Delay > 0.9f)
            {
                Debug.Log(string.Format("Bosch: delay of Bosch: {0}, The relative delay within the system" +
                " when processing laser scans. 0 : no delay; 1.0 : delay causes scans to drop." +
                " For more information, check page 86 in LaserLocalizationSoftware-APIDocumentation", newScan.Delay));
            }

        }

    }

    private int frameoutLaserDataToMap = 30;
    private int countLaserDataToMap = 0;
    private void PrintRecordingPose(ClientMapVisualizationDatagram newPose)
    {
        if (!float.IsNaN((float)newPose.X) && !float.IsNaN((float)newPose.Y) && !float.IsNaN((float)newPose.Yaw)
        && !float.IsInfinity((float)newPose.X) && !float.IsInfinity((float)newPose.Y) && !float.IsInfinity((float)newPose.Yaw))
        {
            lastPos = new Vector3((float)newPose.X, 0, (float)newPose.Y);
            lastYaw = (float)newPose.Yaw;
            UpdateRealRobotPos(lastPos, lastYaw);
            //FollowUnityPath.main.UpdateSensorDataFromBosch(newPose.ScanPose);
            lidarComponents2[0].SetWorldPoints(newPose.ScanPose);
            countLaserDataToMap++;
            if (countLaserDataToMap > frameoutLaserDataToMap)
            {
                //Debug.Log("newPose.ScanPose: " + newPose.ScanPose.Count);
                //Debug.Log("newPose.ScanLength: " + newPose.ScanLength);
                //GeneratingMap.main.PrintMap(newPose.ScanPose);
                countLaserDataToMap = 0;
            }

        }

    }

    private void PrintProcessingPose(ClientMapVisualizationDatagram newPose)
    {
        Debug.Log("newPose.Progress" + newPose.Progress);
    }
    public void SetOdometry(Vector2 pos, float rot, Vector2 linearVel, float angularVel)
    {
        clientSensorOdometryDatagrams.Enqueue(new ClientSensorOdometryDatagram()
        {
            timestamp = (DateTime.Now - DateTime.MinValue).TotalMilliseconds,
            odoNumber = currOdo++,
            epoch = 0,
            x = pos.x,
            y = pos.y,
            yaw = rot,
            v_x = linearVel.x,
            v_y = linearVel.y,
            omega = angularVel,
            velocitySet = true
        });
    }

    public ConcurrentQueue<ClientSensorOdometryDatagram> clientSensorOdometryDatagrams = new();
    private void OdometryThread()
    {
        Debug.Log("ODO start");
        //TcpListener listener = new TcpListener(1111);
        //try {
        //    listener.Start();
        //
        //    while (continueOdometry) {
        //
        //        try {
        //            var client = listener.AcceptTcpClient();
        //            Debug.Log("ODO cleint connected");
        //            while (continueOdometry) {
        //                while(clientSensorOdometryDatagrams.TryDequeue(out var datagram)) {
        //                    Debug.Log("ODO cleint send");
        //                    client.Client.Send(datagram.GetBytes());
        //                }

        //                Thread.Sleep(1);
        //            }

        //            client.Close();
        //        } catch (System.Exception e) {
        //            Debug.LogException(e);
        //        }

        //        Thread.Sleep(1);
        //    }

        //    listener.Stop();
        //} catch (System.Exception e) {
        //    Debug.LogException(e);
        //}

    }

    #region Read Pose Thread
    private void StartReadingPose()
    {
        continueReadingPose = true;
        poseThread = new Thread(new ThreadStart(GetPoseThread));
        poseThread.Name = "GetPoseThread";
        poseThread.Start();
    }

    private void StartOdometryThread()
    {
        continueOdometry = true;
        odometryThread = new Thread(new ThreadStart(OdometryThread));
        odometryThread.Name = "OdometryThread";
        odometryThread.Start();
    }

    public void StartMapDatagram()
    {
        continueReadingMap = true;
        MapThread = new Thread(new ThreadStart(GetMapThread));
        MapThread.Name = "GetMapThread";
        MapThread.Start();
    }

    public void StartMapVisualization()
    {
        continueReadingMapVisualization = true;
        MapVisualizationThread = new Thread(new ThreadStart(GetMapVisualizationThread));
        MapVisualizationThread.Name = "GetMapVisualizationThread";
        MapVisualizationThread.Start();
    }

    public void StartMapProcessingVisualization()
    {
        MapProcessingVisualizationThread = new Thread(new ThreadStart(GetMapProcessingThread));
        MapProcessingVisualizationThread.Name = "GetMapProcessingThread";
        MapProcessingVisualizationThread.Start();
    }

    private void StartReadingVisualization()
    {
        continueReadingVisualization = true;
        visualizationThread = new Thread(new ThreadStart(GetVisualizationThread));
        visualizationThread.Name = "GetVisualizationThread";
        visualizationThread.Start();
    }

    private void StopReadingPose()
    {
        continueReadingPose = false;
        if (poseThread != null)
        {
            poseThread.Join(500);  // wait 500 ms for the pose thread to terminate normally
            if (poseThread.IsAlive)
            {
                poseThread.Abort();
            }

            poseThread = null;
        }

    }

    private void StopOdometry()
    {
        continueOdometry = false;
        if (odometryThread != null)
        {
            odometryThread.Join(500);  // wait 500 ms for the pose thread to terminate normally
            if (odometryThread.IsAlive)
            {
                odometryThread.Abort();
            }

            odometryThread = null;
        }

    }

    private void StopReadingVisualization()
    {
        continueReadingVisualization = false;
        if (visualizationThread != null)
        {
            visualizationThread.Join(500);  // wait 500 ms for the pose thread to terminate normally
            if (visualizationThread.IsAlive)
            {
                visualizationThread.Abort();
            }

        }

    }

    public void StopReadingMap()
    {
        continueReadingMap = false;
        if (MapThread != null)
        {
            MapThread.Join(500);  // wait 500 ms for the pose thread to terminate normally
            if (MapThread.IsAlive)
            {
                MapThread.Abort();
            }

        }

        MapThread = null;
    }

    public void StopReadingMapVisualization()
    {
        continueReadingMapVisualization = false;
        if (MapVisualizationThread != null)
        {
            MapVisualizationThread.Join(500);  // wait 500 ms for the pose thread to terminate normally
            if (MapVisualizationThread.IsAlive)
            {
                MapVisualizationThread.Abort();
            }

        }

        MapVisualizationThread = null;
    }

    public void StopMapProcessingVisualization()
    {
        if (MapProcessingVisualizationThread != null)
        {
            MapProcessingVisualizationThread.Join(500);  // wait 500 ms for the pose thread to terminate normally
            if (MapProcessingVisualizationThread.IsAlive)
            {
                MapProcessingVisualizationThread.Abort();
            }

        }

        MapProcessingVisualizationThread = null;
    }

    private void GetPoseThread()
    {
        TcpClient client = ConnectToBoschForPose();
        try
        {
            int numberbyte = 0;
            if (Mathf.Abs(boschVersionF - 1.1f) < 0.05f)
            {
                numberbyte = 124;
            }
            else
            {
                numberbyte = 172;
            }

            byte[] response = new byte[numberbyte];
            bool gotPose;
            Debug.Log("Bosch Starting to read pose.");
            while (continueReadingPose)
            {
                try
                {
                    client.Client.Receive(response);
                    gotPose = true;
                }

                catch (SocketException)
                {
                    //Debug.Log("No pose received");
                    gotPose = false;
                }

                if (gotPose)
                {
                    CurrentPose = new ClientLocalizationPoseDatagram(response);
                    NewPose(CurrentPose);
                }

                //Debug.Log(CurrentPose.GetXYString());
                Thread.Sleep(1);
            }

            Debug.Log("Ended reading pose.");
            TryToClose(client);
        }

        catch (ThreadAbortException)
        {
            TryToClose(client);
            Debug.Log("Pose thread aborted (did not terminate fast enough).");
        }

    }

    private void GetVisualizationThread()
    {
        TcpClient client = ConnectToBoschForVisualization();
        try
        {
            byte[] response = new byte[131072];
            bool getScan;
            Debug.Log("Bosch Starting to read visualization.");
            while (continueReadingVisualization)
            {
                try
                {
                    //byte[] responseReadBuffer = new byte[16384];
                    //int responseWritten = 0;
                    //int readBytes = 1;
                    //while (readBytes > 0)
                    {
                        //readBytes = client.Client.Receive(response);
                        response = new byte[131072];
                        client.Client.Receive(response);
                        //Debug.Log(string.Format("responseReadBuffer {0}, {1}, response {2}, responseWritten {3}, readBytes {4}", responseReadBuffer, 0, response, responseWritten, readBytes));
                        //System.Array.Copy(
                        //    responseReadBuffer, 0,
                        //    response, responseWritten,
                        //    readBytes);
                        //responseWritten += readBytes;
                    }

                    //client.Client.Receive(response);
                    getScan = true;
                }

                catch (SocketException)
                {
                    //Debug.Log("No pose received");
                    getScan = false;
                }

                if (getScan)
                {
                    ClientLocalizationVisualizationDatagram CurrentData = new(response);
                    // sometimes it returns a bad data
                    if (CurrentData.ScanLength < 3500)
                    {
                        NewScan?.Invoke(CurrentData);
                    }

                    //else
                    //{
                    //    Debug.Log("CurrentData.ScanLength: " + CurrentData.ScanLength + " CurrentData.x: " + CurrentData.X);
                    //
                    //}

                }

                //Debug.Log(CurrentPose.GetXYString());
                Thread.Sleep(50);
            }

            Debug.Log("Ended reading visualization.");
            TryToClose(client);
        }

        catch (ThreadAbortException)
        {
            TryToClose(client);
            Debug.Log("Visualization thread aborted (did not terminate fast enough).");
        }

    }

    private void GetMapThread()
    {
        TcpClient client = null;
        try
        {
            int numberbyte = 0;
            numberbyte = 1 * 8;
            byte[] response = new byte[numberbyte];
            bool gotMap;
            Debug.Log("Starting to read Map.");
            while (continueReadingMap)
            {
                client = ConnectToBoschForMapDatagram();
                if (CurrentMap.MapLength > 10 && CurrentMap.MapLength < 5000)
                    response = new byte[CurrentMap.MapLength * 8 + 4];
                try
                {
                    //Debug.Log("wait for new message");
                    client.Client.Receive(response);
                    gotMap = true;
                }

                catch (SocketException)
                {
                    //Debug.Log("No map received");
                    gotMap = false;
                }

                if (gotMap)
                {
                    CurrentMap = new ClientMapDatagram(response);
                    NewMap(CurrentMap);
                    //NewPose(CurrentPose);
                }

                TryToClose(client);
                Thread.Sleep(5000);
            }

        }

        catch (ThreadAbortException)
        {
            TryToClose(client);
            Debug.Log("Map thread aborted (did not terminate fast enough).");
        }

    }

    private void GetMapVisualizationThread()
    {
        Thread.Sleep(2000);
        TcpClient client = ConnectToBoschForMapVisualization();
        try
        {
            byte[] response = new byte[131072];
            bool getdata;
            //if (FollowUnityPath.main.showDebugMessage)
            Debug.Log("Starting to read visualization.");
            while (continueReadingVisualization)
            {
                try
                {
                    //byte[] responseReadBuffer = new byte[16384];
                    //int responseWritten = 0;
                    //int readBytes = 1;
                    //while (readBytes > 0)
                    {
                        //readBytes = client.Client.Receive(response);
                        //Debug.Log("GetMapVisualizationThread new message");
                        response = new byte[131072];
                        client.Client.Receive(response);
                        //Debug.Log(string.Format("responseReadBuffer {0}, {1}, response {2}, responseWritten {3}, readBytes {4}", responseReadBuffer, 0, response, responseWritten, readBytes));
                        //System.Array.Copy(
                        //    responseReadBuffer, 0,
                        //    response, responseWritten,
                        //    readBytes);
                        //responseWritten += readBytes;
                    }

                    //client.Client.Receive(response);
                    getdata = true;
                }

                catch (SocketException)
                {
                    Debug.Log("GetMapVisualizationThread error!");
                    getdata = false;
                }

                if (getdata)
                {
                    ClientMapVisualizationDatagram CurrentData = new(response);
                    // sometimes it returns a bad data
                    if (CurrentData.ScanLength < 3500)
                    {
                        //Debug.Log("CurrentData: " + CurrentData.ToString());
                        NewScanMap(CurrentData);
                    }

                }

                //Debug.Log(CurrentPose.GetXYString());
                Thread.Sleep(50);
            }

            Debug.Log("Ended reading visualization.");
            TryToClose(client);
        }

        catch (ThreadAbortException)
        {
            TryToClose(client);
            Debug.Log("Visualization thread aborted (did not terminate fast enough).");
        }

    }

    private void GetMapProcessingThread()
    {
        //Thread.Sleep(2000);
        TcpClient client = ConnectToBoschForClientMapVisualization();
        try
        {
            byte[] response = new byte[131072];
            bool getdata;
            //if (FollowUnityPath.main.showDebugMessage)
            Debug.Log("Starting to read Processing visualization.");
            while (true)
            {
                try
                {
                    //byte[] responseReadBuffer = new byte[16384];
                    //int responseWritten = 0;
                    //int readBytes = 1;
                    //while (readBytes > 0)
                    {
                        //readBytes = client.Client.Receive(response);
                        //Debug.Log("GetMapVisualizationThread new message");
                        response = new byte[131072];
                        client.Client.Receive(response);
                        //Debug.Log(string.Format("responseReadBuffer {0}, {1}, response {2}, responseWritten {3}, readBytes {4}", responseReadBuffer, 0, response, responseWritten, readBytes));
                        //System.Array.Copy(
                        //    responseReadBuffer, 0,
                        //    response, responseWritten,
                        //    readBytes);
                        //responseWritten += readBytes;
                    }

                    //client.Client.Receive(response);
                    getdata = true;
                }

                catch (SocketException)
                {
                    Debug.Log("GetMapClientVisualizationThread error!");
                    getdata = false;
                }

                if (getdata)
                {
                    ClientMapVisualizationDatagram CurrentData = new(response);
                    if (CurrentData.ScanLength < 3500)
                    {
                        CurrentData.ScanPose = null;
                        Debug.Log("CurrentData: " + CurrentData.ToString());
                        ProcessingNewScanMap(CurrentData);
                    }
                    else
                    {
                        Debug.LogError("Bad Data" + CurrentData.ToString());
                    }

                    // sometimes it returns a bad data
                }

                //Debug.Log(CurrentPose.GetXYString());
                Thread.Sleep(20);
            }

            Debug.Log("Ended reading Processingvisualization.");
            TryToClose(client);
        }

        catch (ThreadAbortException)
        {
            TryToClose(client);
            Debug.Log("ProcessingVisualization thread aborted (did not terminate fast enough).");
        }

    }

    private TcpClient ConnectToBoschForPose()
    {
        Debug.Log(string.Format("ConnectToBoschForPose Connecting to {0}:{1}", boschIp, localizationPosePortUnsecured));
        TcpClient client = new();
        client.Client.ReceiveTimeout = 200;  // will wait for this many ms for a new message
        client.Connect(boschIp, localizationPosePortUnsecured);
        Debug.Log(string.Format("ConnectToBoschForPose Connected to {0}:{1}", boschIp, localizationPosePortUnsecured));
        return client;
    }

    private TcpClient ConnectToBoschForVisualization()
    {
        Debug.Log(string.Format("ConnectToBoschForPose Connecting to {0}:{1}", boschIp, localizationVisualizationPortUnsecured));
        TcpClient client = new();
        client.Client.ReceiveTimeout = 200;  // will wait for this many ms for a new message
        client.Connect(boschIp, localizationVisualizationPortUnsecured);
        Debug.Log(string.Format("ConnectToBoschForPose Connected to {0}:{1}", boschIp, localizationVisualizationPortUnsecured));
        return client;
    }

    private TcpClient ConnectToBoschForMapDatagram()
    {
        Debug.Log(string.Format("Connecting to {0}:{1}", boschIp, MapDatagramPortUnsecured));
        TcpClient client = new();
        client.Client.ReceiveTimeout = 200;  // will wait for this many ms for a new message
        client.Connect(boschIp, MapDatagramPortUnsecured);
        Debug.Log(string.Format("Connected to {0}:{1}", boschIp, MapDatagramPortUnsecured));
        return client;
    }

    private TcpClient ConnectToBoschForMapVisualization()
    {
        Debug.Log(string.Format("Connecting to {0}:{1}", boschIp, MapVisualizationPortUnsecured));
        TcpClient client = new();
        client.Client.ReceiveTimeout = 200;  // will wait for this many ms for a new message
        client.Connect(boschIp, MapVisualizationPortUnsecured);
        Debug.Log(string.Format("Connected to {0}:{1}", boschIp, MapVisualizationPortUnsecured));
        return client;
    }

    private TcpClient ConnectToBoschForClientMapVisualization()
    {
        Debug.Log(string.Format("Connecting to {0}:{1}", boschIp, ClientMapVisualizationPortUnsecured));
        TcpClient client = new();
        client.Client.ReceiveTimeout = 200;  // will wait for this many ms for a new message
        client.Connect(boschIp, ClientMapVisualizationPortUnsecured);
        Debug.Log(string.Format("Connected to {0}:{1}", boschIp, ClientMapVisualizationPortUnsecured));
        return client;
    }

    private void TryToClose(TcpClient client)
    {
        try
        {
            client.Close();
        }

        catch (Exception)  // Let's just not care
        { }

    }

    #endregion
    #region Session Management
    private string LoginServerSession()
    {
        SessionLoginMessage loginMessage = new();
        loginMessage.userName = "admin";
        loginMessage.password = "bbZGs3wFsB35";
        loginMessage.timeout.valid = false;
        loginMessage.timeout.time = 1;
        loginMessage.timeout.resolution = 1000;
        JsonRpcMethod jsonRpcMethod = new(GenerateID(), "sessionLogin", loginMessage);
        string answer = SendJsonRPCRequest(jsonRpcMethod, JsonRpcReceiver.Server);
        if (answer != "Error")
        {
            JsonRpcResponse<SessionLoginResponseMessage> response = new(answer);
            if (response.Response.responseCode != 0)
            {
                Debug.LogError("Could not login to server. Response code is: " + response.Response.responseCode);
            }

            Debug.Log("Bosch: Logged in server session with session ID: " + response.Response.sessionId);
            return response.Response.sessionId;
        }
        else
        {
            return "";
        }

    }

    private void LogoutServerSession()
    {
        if (sessionIdServer == "")
        {
            //Debug.LogWarning("Server: Cannot log out when you're not logged in.");
            return;
        }

        SessionQueryMessage logoutMessage = new();
        logoutMessage.sessionId = sessionIdServer;
        JsonRpcMethod jsonRpcMethod = new(GenerateID(), "sessionLogout", logoutMessage);
        //Debug.Log(jsonRpcMethod.ToJson());
        string answer = SendJsonRPCRequest(jsonRpcMethod, JsonRpcReceiver.Server);
    }

    private string LoginClientSession()
    {
        SessionLoginMessage loginMessage = new();
        loginMessage.userName = "admin";
        loginMessage.password = "bbZGs3wFsB35";
        loginMessage.timeout.valid = false;
        loginMessage.timeout.time = 1;
        loginMessage.timeout.resolution = 1000;
        JsonRpcMethod jsonRpcMethod = new(GenerateID(), "sessionLogin", loginMessage);
        string answer = SendJsonRPCRequest(jsonRpcMethod, JsonRpcReceiver.Client);
        JsonRpcResponse<SessionLoginResponseMessage> response = new(answer);
        if (response.Response.responseCode != 0)
        {
            Debug.LogError("Could not login to client. Response code is: " + response.Response.responseCode);
        }

        Debug.Log("Bosch: Logged in client session with session ID: " + response.Response.sessionId);
        return response.Response.sessionId;
    }

    private void LogoutClientSession()
    {
        if (sessionIdClient == "")
        {
            //Debug.LogWarning("Client: Cannot log out when you're not logged in.");
            return;
        }

        SessionQueryMessage logoutMessage = new();
        logoutMessage.sessionId = sessionIdClient;
        JsonRpcMethod jsonRpcMethod = new(GenerateID(), "sessionLogout", logoutMessage);
        //Debug.Log(jsonRpcMethod.ToJson());
        string answer = SendJsonRPCRequest(jsonRpcMethod, JsonRpcReceiver.Client);
        //Debug.Log("Logout client: " + answer);
    }

    #endregion
    #region Map Management
    public List<string> GetMapList()
    {
        ServerMapQueryMessage msg = new();
        msg.sessionId = sessionIdServer;
        JsonRpcMethod jsonRpcMethod = new(GenerateID(), "serverMapList", msg);
        string answer = SendJsonRPCRequest(jsonRpcMethod, JsonRpcReceiver.Server);
        JsonRpcResponse<ServerMapListResponseMessage> response = new(answer);
        if (response.Response.responseCode == 0)
        {
            return response.Response.serverMapNames;
        }
        else
        {
            Debug.LogError("Could not get map names. Response Code: " + response.Response.responseCode);
            return new List<string>();
        }

    }

    public List<string> GetMapListCleint()
    {
        ClientMapQueryMessage msg = new();
        msg.sessionId = sessionIdClient;
        JsonRpcMethod jsonRpcMethod = new(GenerateID(), "clientMapList", msg);
        string answer = SendJsonRPCRequest(jsonRpcMethod, JsonRpcReceiver.Client);
        Debug.Log(answer);
        JsonRpcResponse<ClientMapListResponseMessage> response = new(answer);
        if (response.Response.responseCode == 0)
        {
            Debug.Log("Got list of all maps on client.");
            return response.Response.clientMapNames;
        }
        else
        {
            Debug.LogError("Could not get map names. Response Code: " + response.Response.responseCode);
            return new List<string>();
        }

    }

    public MapImage GetMapImage(string mapName, ulong pixelWidth, ulong pixelHeight)
    {
        ServerMapImageSizeMessage msg = new();
        msg.sessionId = sessionIdServer;
        msg.serverMapName = mapName;
        msg.level = 0;  // unused parameter, still needs to be set to something
        msg.width = pixelWidth;
        msg.height = pixelHeight;
        JsonRpcMethod jsonRpcMethod = new(GenerateID(), "serverMapGetImage", msg);
        string answer = SendJsonRPCRequest(jsonRpcMethod, JsonRpcReceiver.Server);
        JsonRpcResponse<ServerMapPngImageResponseMessage> response = new(answer);
        if (response.Response.responseCode == 0)
        {
            //Debug.Log("Retrieved map: " + mapName);
            MapImage map = new();
            map.mapImageOrigin = response.Response.MAPimageOrigin;
            map.cartesianHeight = response.Response.height;
            map.cartesianWidth = response.Response.width;
            map.imageData = Convert.FromBase64String(response.Response.image.content);
            return map;
        }
        else
        {
            Debug.LogError("Could not get the map " + mapName + ". Response Code: " + response.Response.responseCode);
            return default;
        }

    }

    public bool DeleteMap(string mapName)
    {
        if (mapName != GetNameActiveMap())
        {
            ServerMapNameMessage msg = new();
            msg.sessionId = sessionIdServer;
            msg.serverMapName = mapName;
            JsonRpcMethod jsonRpcMethod = new(GenerateID(), "serverMapDelete", msg);
            string answer = SendJsonRPCRequest(jsonRpcMethod, JsonRpcReceiver.Server);
            JsonRpcResponse<ServerMapListResponseMessage> response = new(answer);
            if (response.Response.responseCode == 0)
            {
                Debug.Log("Deleted map: " + mapName);
                return true;
            }
            else
            {
                Debug.LogError("Could not get the map '" + mapName + "'. Response Code: " + response.Response.responseCode);
            }

        }
        else
        {
            Debug.LogError("Could not delte the map '" + mapName + "' because it is active.");
        }

        return false;
    }

    public string GetNameActiveMap()
    {
        string nameMap = "";
        ConfigQueryMessage msg = new();
        msg.sessionId = sessionIdClient;
        /*ConfigEntryString entry = new ConfigEntryString();
        entry.key = "application.localization.activeMapName";
        entry.value = newMapName;
        msg.configEntries = new List<ConfigEntryString>();
        msg.configEntries.Add(entry);*/
        JsonRpcMethod jsonRpcMethod = new(GenerateID(), "configList", msg);
        string answer = SendJsonRPCRequest(jsonRpcMethod, JsonRpcReceiver.Client);
        JsonRpcResponse<ConfigEntryArrayResponseMessage<ConfigEntryString>> response = new(answer);
        //Debug.Log("answer:" + answer);
        if (response.Response.responseCode == 0)
        {
            string t_key = "ClientLocalization.activeMapName";
            if (Mathf.Abs(boschVersionF - 1.1f) < 0.05f)
            {
                t_key = "application.localization.activeMapName";
            }

            ConfigEntryString ce = response.Response.configEntries.Find(x => x.key == t_key);
            if (ce != null)
                nameMap = ce.value;
            return nameMap;
        }
        else
        {
            Debug.LogError("Could not get active map on client to " + ". Response Code: " + response.Response.responseCode);
            return nameMap;
        }
    }

    public void ChangeActiveMap(string newMapName)
    {
        try
        {
            ConfigEntryArrayQueryMessage<ConfigEntryString> msg = new();
            msg.sessionId = sessionIdClient;
            ConfigEntryString entry = new();
            if (Mathf.Abs(boschVersionF - 1.1f) < 0.05f)
            {
                entry.key = "application.localization.activeMapName";
            }
            else
            {
                entry.key = "ClientLocalization.activeMapName";
            }

            entry.value = newMapName;
            msg.configEntries = new List<ConfigEntryString>();
            msg.configEntries.Add(entry);
            JsonRpcMethod jsonRpcMethod = new(GenerateID(), "configSet", msg);
            string answer = SendJsonRPCRequest(jsonRpcMethod, JsonRpcReceiver.Client);
            JsonRpcResponse<ConfigResponseMessage> response = new(answer);
            TurnOffLocalization();
            Thread.Sleep(1000);
            TurnOnLocalization();
            if (response.Response.responseCode == 0)
            {
                Debug.Log("Set active map on client to " + newMapName);
                //return true;
            }
            else
            {
                Debug.LogError("Could not set active map on client to " + newMapName + ". Response Code: " + response.Response.responseCode);
                //return false;
            }

        }

        catch (Exception e)
        {
            Debug.LogException(e);
        }

    }

    public bool SaveMapFromRecording(string t_recordingName, string t_mapName)
    {
        ClientMapMappingMessage msg = new();
        msg.sessionId = sessionIdClient;
        msg.recordingName = t_recordingName;
        msg.clientMapName = t_mapName;
        JsonRpcMethod jsonRpcMethod = new(GenerateID(), "clientMapStart", msg);
        string answer = SendJsonRPCRequest(jsonRpcMethod, JsonRpcReceiver.Client);
        JsonRpcResponse<ClientMapResponseMessage> response = new(answer);
        if (response.Response.responseCode == 0)
        {
            Debug.Log("Saved map.");
            return true;
        }
        else
        {
            Debug.LogError("Could not save the map. Response Code: " + response.Response.responseCode);
            return false;
        }

    }

    public bool DeleteRecordingFile(string t_recordingName)
    {
        ClientRecordingNameMessage msg = new();
        msg.sessionId = sessionIdClient;
        msg.recordingName = t_recordingName;
        JsonRpcMethod jsonRpcMethod = new(GenerateID(), "clientRecordingDelete", msg);
        string answer = SendJsonRPCRequest(jsonRpcMethod, JsonRpcReceiver.Client);
        JsonRpcResponse<ClientMapResponseMessage> response = new(answer);
        if (response.Response.responseCode == 0)
        {
            Debug.Log("Saved map.");
            return true;
        }
        else
        {
            Debug.LogError("Could not save the map. Response Code: " + response.Response.responseCode);
            return false;
        }

    }

    public bool SendMapToServer(string t_mapName)
    {
        ClientMapNameMessage msg = new();
        msg.sessionId = sessionIdClient;
        msg.clientMapName = t_mapName;
        JsonRpcMethod jsonRpcMethod = new(GenerateID(), "clientMapSend", msg);
        string answer = SendJsonRPCRequest(jsonRpcMethod, JsonRpcReceiver.Client);
        JsonRpcResponse<ClientMapResponseMessage> response = new(answer);
        if (response.Response.responseCode == 0)
        {
            Debug.Log("Send map to server.");
            return true;
        }
        else
        {
            Debug.LogError("Could not send the map to server. Response Code: " + response.Response.responseCode);
            return false;
        }

    }

    #endregion

    #region Localization Management
    public bool TurnOnLocalization()
    {
        ClientLocalizationQueryMessage msg = new();
        msg.sessionId = sessionIdClient;
        JsonRpcMethod jsonRpcMethod = new(GenerateID(), "clientLocalizationStart", msg);
        string answer = SendJsonRPCRequest(jsonRpcMethod, JsonRpcReceiver.Client);
        JsonRpcResponse<ClientLocalizationResponseMessage> response = new(answer);
        if (response.Response.responseCode == 0)
        {
            Debug.Log("Bosch Turned on localization.");
            return true;
        }
        else
        {
            Debug.LogError("Could not turn on localization. Response Code: " + response.Response.responseCode);
            return false;
        }

    }

    public bool TurnOffLocalization()
    {
        ClientLocalizationQueryMessage msg = new();
        msg.sessionId = sessionIdClient;
        JsonRpcMethod jsonRpcMethod = new(GenerateID(), "clientLocalizationStop", msg);
        string answer = SendJsonRPCRequest(jsonRpcMethod, JsonRpcReceiver.Client);
        JsonRpcResponse<ClientLocalizationResponseMessage> response = new(answer);
        if (response.Response.responseCode == 0)
        {
            Debug.Log("Turned off localization.");
            return true;
        }
        else
        {
            Debug.LogError("Could not turn off localization. Response Code: " + response.Response.responseCode);
            return false;
        }

    }

    public bool SetLocalizationSeed(Pose2D seed, bool enforceSeed)
    {
        ClientLocalizationSeedMessage msg = new();
        msg.sessionId = sessionIdClient;
        msg.enforceSeed = enforceSeed;
        msg.seedPose = seed;
        JsonRpcMethod jsonRpcMethod = new(GenerateID(), "clientLocalizationSetSeed", msg);
        string answer = SendJsonRPCRequest(jsonRpcMethod, JsonRpcReceiver.Client);
        JsonRpcResponse<ClientLocalizationResponseMessage> response = new(answer);
        if (response.Response.responseCode == 0)
        {
            Debug.Log("Set localization seed to " + seed);
            return true;
        }
        else
        {
            Debug.LogError("Could not set localization seed to " + seed + ". Response Code: " + response.Response.responseCode);
            return false;
        }

    }

    #endregion
    #region Recording Map
    public bool TurnOnRecordingMap(string t_recordingName)
    {
        ClientRecordingNameMessage msg = new();
        msg.sessionId = sessionIdClient;
        msg.recordingName = t_recordingName;
        JsonRpcMethod jsonRpcMethod = new(GenerateID(), "clientRecordingStartVisualRecording", msg);
        string answer = SendJsonRPCRequest(jsonRpcMethod, JsonRpcReceiver.Client);
        JsonRpcResponse<ClientRecordingResponseMessage> response = new(answer);
        if (response.Response.responseCode == 0)
        {
            Debug.Log("Turned on recording.");
            return true;
        }
        else
        {
            Debug.LogError("Could not turn on recording. Response Code: " + response.Response.responseCode);
            return false;
        }

    }

    public bool TurnOffRecordingMap()
    {
        TurnOffLocalization();
        ClientRecordingQueryMessage msg = new();
        msg.sessionId = sessionIdClient;
        JsonRpcMethod jsonRpcMethod = new(GenerateID(), "clientRecordingStopVisualRecording", msg);
        string answer = SendJsonRPCRequest(jsonRpcMethod, JsonRpcReceiver.Client);
        JsonRpcResponse<ClientRecordingResponseMessage> response = new(answer);
        if (response.Response.responseCode == 0)
        {
            Debug.Log("Turned off recording.");
            return true;
        }
        else
        {
            Debug.LogError("Could not turn off recording. Response Code: " + response.Response.responseCode);
            return false;
        }

    }

    public List<string> GetRecordingList()
    {
        ClientRecordingQueryMessage msg = new();
        msg.sessionId = sessionIdServer;
        JsonRpcMethod jsonRpcMethod = new(GenerateID(), "clientRecordingList", msg);
        string answer = SendJsonRPCRequest(jsonRpcMethod, JsonRpcReceiver.Server);
        JsonRpcResponse<ClientRecordingListResponseMessage> response = new(answer);
        if (response.Response.responseCode == 0)
        {
            Debug.Log("Got list of all maps on server.");
            for (int i = 0; i < response.Response.recordingNames.Count; i++)
            {
                Debug.Log("rec: " + response.Response.recordingNames[i]);
            }

            return response.Response.recordingNames;
        }
        else
        {
            Debug.LogError("Could not get map names. Response Code: " + response.Response.responseCode);
            return new List<string>();
        }

    }

    #endregion
    private string SendJsonRPCRequest(JsonRpcMethod rpcMethod, JsonRpcReceiver receiver)
    {
        while (true)
        {
            byte[] requestContent = System.Text.Encoding.UTF8.GetBytes(rpcMethod.ToJson());
            System.Net.HttpWebRequest request;

            //switch (receiver)
            //{
            //    case JsonRpcReceiver.Client:
            //        request = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(string.Format("http://{0}:{1}", boschIp, jsonPortClientUnsecured));
            //        break;
            //    case JsonRpcReceiver.Server:
            //        request = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(string.Format("http://{0}:{1}", boschServerIp, jsonPortServerUnsecured));
            //        break;
            //    default:
            //        Debug.LogError("Unknown receiver: " + receiver.ToString());
            //        throw new ArgumentException("Unknown receiver: " + receiver.ToString());
            //}

            Uri uri;
            switch (receiver)
            {
                case JsonRpcReceiver.Client:
                    uri = new($"http://{boschIp}:{jsonPortClientUnsecured}");
                    break;
                case JsonRpcReceiver.Server:
                    uri = new($"http://{boschServerIp}:{jsonPortServerUnsecured}");
                    break;
                default:
                    Debug.LogError("Unknown receiver: " + receiver.ToString());
                    throw new ArgumentException("Unknown receiver: " + receiver.ToString());
            }

            try
            {
                request = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(uri);
            }
            catch (NotSupportedException nse)
            {
                Debug.LogError($"You got the \"The URI prefix is not recognized.\" error, for your URI {uri}. If:\n" +
                $"  - the URI prefix is either \"http\" or \"https\"\n" +
                $"  - this is running in Linux\n" +
                $"  - this is a Unity build\n" +
                $"Look in the WebRequestWorkaround folder, in the trubase repository." +
                $"");
                throw nse;
            }

            request.Method = "POST";
            request.ContentType = "application/json";
            request.ContentLength = requestContent.Length;
            request.ServicePoint.Expect100Continue = false;  // Needs to be set to false or we get a 417 error.
                                                             //request.KeepAlive = true;
            try
            {
                System.IO.Stream requestDataStream = request.GetRequestStream();
                requestDataStream.Write(requestContent, 0, requestContent.Length);
                requestDataStream.Close();
                System.Net.HttpWebResponse response = (System.Net.HttpWebResponse)request.GetResponse();
                // Debug.Log(string.Format("Response status: {0}/{1}", response.StatusDescription, response.StatusCode));
                if (response.ContentLength > 0)
                {
                    byte[] responseContent = new byte[response.ContentLength];
                    System.IO.Stream responseDataStream = response.GetResponseStream();
                    // We have to read the response stream into a buffer.
                    // Smaller buffers will cause the read to take longer - but don't make
                    // the buffer too big, or parts of big responses will not get written into the buffer.
                    byte[] responseReadBuffer = new byte[4096];
                    int responseWritten = 0;
                    int readBytes = 1;
                    while (readBytes > 0)
                    {
                        readBytes = responseDataStream.Read(responseReadBuffer, 0, responseReadBuffer.Length);
                        int writeBytes = Math.Min(responseReadBuffer.Length, readBytes);
                        Array.Copy(
                        responseReadBuffer, 0,
                        responseContent, responseWritten,
                        writeBytes);
                        responseWritten += writeBytes;
                    }

                    responseDataStream.Close();
                    response.Close();  // I think it is sufficient to close the data stream, but just to be safe we close the response too.
                    return System.Text.Encoding.UTF8.GetString(responseContent);
                }
            }
            catch (System.Net.WebException ex)
            {
                string log = string.Format("Please Check Bosch Software. TruOS Could not send RPC request to localization {0}.\n{1}", receiver, ex.Message);
                Debug.Log(log);
                //return ErrorString;
            }

            Thread.Sleep(200);
        }

        return "";
    }

    private string GenerateID()
    {
        //return (UnityEngine.Time.time + 1).ToString().Replace(".", "");
        return DateTime.UtcNow.Ticks.ToString();
    }

    #region Json Query Serialization
    [Serializable]
    public class JsonRpcMethod
    {
        public string id;
        public string jsonrpc = "2.0";  // this never changes
        public string method;
        public JsonRpcParams tmpParams;  // Can't use "params" directly, because that is a keyword in C#
        public JsonRpcMethod(string id, string methodName, JsonRpcQuery query)
        {
            this.id = id;
            method = methodName;
            tmpParams = new JsonRpcParams(query);
        }

        public string ToJson()
        {
            // This whole function is a workaround to deal with Unity's shitty json serialization
            // (see also the JsonRpcQuery.ToJson() method)
            const string openCurvedParenMarker = "ASDFG";
            const string closeCurvedParenMarker = "QWERT";
            JsonRpcMethodTmp copy = new(this);
            if (tmpParams.query != null)
            {
                // This gets us a serialized version of the query message. However, we still need to serialize the rest of the JsonRpcMethod object and
                // now the tmpParams.query member is no longer a JsonRpcQuery but a string, which makes the rest of the code here necessary.
                string serializedQuery = tmpParams.query.ToJson();
                // We remove the opening and closing curved parentheses of the serialized tmpParams.query and replace them with placeholder strings that
                // hopefully do not appear in the rest of our rpc request.
                serializedQuery = serializedQuery.Remove(0, 1);
                serializedQuery = serializedQuery.Remove(serializedQuery.Length - 1, 1);
                serializedQuery = openCurvedParenMarker + serializedQuery + closeCurvedParenMarker;
                copy.tmpParams.query = serializedQuery;
            }
            else
            {
                copy.tmpParams.query = openCurvedParenMarker + closeCurvedParenMarker;
            }

            string json = JsonUtility.ToJson(copy, false);
            // Finally, we need to bring the resulting string into a form that can be understood as a properly formatted json.
            json = json.Replace("tmpParams", "params");  // tmpParams -> params
            json = json.Replace("\"" + openCurvedParenMarker, "{");  //   "<openCurvedParenMarker> -> {    (note the quotation mark)
            json = json.Replace(closeCurvedParenMarker + "\"", "}");  // <closeCurvedParenMarker>" -> }    (note the quotation mark)
            json = json.Replace("\\\"", "\"");  // \" -> "
                                                // ... and after all this, we finally get a json that we can send to the localization server.
                                                //Debug.Log(json);
            return json;
        }

        // Class only used for ToJson()
        [Serializable]
        private class JsonRpcMethodTmp
        {
            public string id;
            public string jsonrpc = "2.0";
            public string method;
            public JsonRpcParamsTmp tmpParams;
            public JsonRpcMethodTmp(JsonRpcMethod other)
            {
                id = other.id;
                method = other.method;
                tmpParams = new JsonRpcParamsTmp();
            }

        }

        // Class only used for ToJson()
        [Serializable]
        private class JsonRpcParamsTmp
        {
            public string query;
        }

    }

    [Serializable]
    public class JsonRpcParams
    {
        public JsonRpcQuery query;
        public JsonRpcParams(JsonRpcQuery query)
        {
            this.query = query;
        }

    }

    [Serializable]
    public class JsonRpcQuery
    {
        // This here is the reason the workaround in JsonRpcMethod.ToJson() is needed. Unity's JsonUtility.ToJson() cannot deal with inheritance, so
        // if there is inheritance, every derived class gets serialized as the base class. In this case this means that the "query" part of our
        // RPC request is always empty, because JsonRpcQuery contains not member variables.
        //
        // The only soultion to this I found (apart from writing our own serializer) was to explicitly serialize the derived class like this and then
        // deal with the fact that it later gets serialized again as a string.
        public string ToJson()
        {
            return JsonUtility.ToJson(this);
        }

    }

    #endregion
    #region Json Query Messages
    [Serializable]
    public class SessionLoginMessage : JsonRpcQuery
    {
        public TimeInterval timeout = new();
        public string userName;
        public string password;
    }

    [Serializable]
    public class ServerMapImageSizeMessage : JsonRpcQuery
    {
        public string sessionId;
        public ulong width;
        public ulong height;
        public long level;  // level of the map -- currently unused parameter, according to API manual
        public string serverMapName;
    }

    [Serializable]
    public class ServerMapNameMessage : JsonRpcQuery
    {
        public string sessionId;
        public string serverMapName;
    }

    [Serializable]
    public class ServerMapImageResolutionMessage : JsonRpcQuery
    {
        public string sessionId;
        public double resolution;  // pixel per meter
        public string serverMapName;
    }

    [Serializable]
    public class SessionQueryMessage : JsonRpcQuery
    {
        public string sessionId;
    }

    [Serializable]
    public class ServerMapQueryMessage : JsonRpcQuery
    {
        public string sessionId;
    }

    [Serializable]
    public class ClientLocalizationQueryMessage : JsonRpcQuery
    {
        public string sessionId;
    }

    [Serializable]
    public class ClientLocalizationSeedMessage : JsonRpcQuery
    {
        public string sessionId;
        public bool enforceSeed;
        public Pose2D seedPose;
    }

    [Serializable]
    public class ClientRecordingQueryMessage : JsonRpcQuery
    {
        public string sessionId;
    }

    [Serializable]
    public class ClientRecordingNameMessage : JsonRpcQuery
    {
        public string sessionId;
        public string recordingName;
    }

    [Serializable]
    public class ClientRecordingRenameMessage : JsonRpcQuery
    {
        public string sessionId;
        public string currentRecordingName;
        public string desiredRecordingName;
    }

    [Serializable]
    public class ClientMapMappingMessage : JsonRpcQuery
    {
        public string sessionId;
        public string recordingName;
        public string clientMapName;
    }

    [Serializable]
    public class ClientMapQueryMessage : JsonRpcQuery
    {
        public string sessionId;
    }

    [Serializable]
    public class ClientMapNameMessage : JsonRpcQuery
    {
        public string sessionId;
        public string clientMapName;
    }

    [Serializable]
    public class ClientMapRenameMessage : JsonRpcQuery
    {
        public string sessionId;
        public string currentClientMapName;
        public string desiredClientMapName;
    }

    [Serializable]
    public class ConfigEntryArrayQueryMessage<ConfigType> : JsonRpcQuery
    {
        public string sessionId;
        public List<ConfigType> configEntries;
    }

    [Serializable]
    public class ConfigQueryMessage : JsonRpcQuery
    {
        public string sessionId;
    }

    #endregion
    #region Json Query Responses
    public class JsonRpcResponse<ResponseMessageType>
    {
        public string Id { get; private set; }

        public ResponseMessageType Response { get; private set; }

        // We don't deserialize the entire answer, because that would be a huge headache for almost no gain.
        // Instead we extract the part that contains the actual information and deserialize only that.
        public JsonRpcResponse(string jsonFromServer)
        {
            try
            {

                const string idString = "id";
                const string responseString = "response";
                string unprocessedJson = jsonFromServer;
                int tmpInd;
                // Determine response ID
                int idInd = jsonFromServer.IndexOf(idString);
                unprocessedJson = unprocessedJson.Substring(idInd + idString.Length + 1);
                tmpInd = unprocessedJson.IndexOf("\"");
                unprocessedJson = unprocessedJson.Substring(tmpInd + 1);
                tmpInd = unprocessedJson.IndexOf("\"");
                Id = unprocessedJson.Substring(0, tmpInd);
                // Determine response Json
                int responseInd = jsonFromServer.IndexOf(responseString);
                unprocessedJson = unprocessedJson.Substring(responseInd);
                tmpInd = unprocessedJson.IndexOf("{");
                unprocessedJson = unprocessedJson.Substring(tmpInd);
                int responseEndIndex = 0;
                int parenthesisCounter = 0;
                bool escape = false;
                foreach (char c in unprocessedJson)
                {
                    responseEndIndex++;
                    if (c == '{' && !escape)
                    {
                        parenthesisCounter++;
                    }
                    else if (c == '}' && !escape)
                    {
                        parenthesisCounter--;
                    }

                    // When we encounter an escape character, we disregard any directly following parenthesis
                    escape = (c == '\\');
                    if (parenthesisCounter == 0)
                    {
                        break;
                    }

                }

                if (parenthesisCounter != 0)
                {
                    Debug.LogError("Could not parse response json: " + jsonFromServer);
                    Id = "Invalid";
                    Response = default;
                    return;
                }

                string responseJson = unprocessedJson.Substring(0, responseEndIndex);
                Response = (ResponseMessageType)JsonUtility.FromJson(responseJson, typeof(ResponseMessageType));
            }
            catch (Exception e)
            {
                Debug.LogError("Bosch Proplem with message " + jsonFromServer);
                throw e;
            }
        }

    }

    [Serializable]
    public class AboutApiModulesResponseMessage
    {
        public int responseCode;
        public List<AboutApiModule> modules;
        public override string ToString()
        {
            string msgString = "";
            msgString += "Response Code: " + responseCode + " -- Modules: ";
            foreach (AboutApiModule module in modules)
            {
                msgString += module + " -- ";
            }

            return msgString;
        }

    }

    [Serializable]
    public class ServerMapPngImageResponseMessage
    {
        public int responseCode;
        public Pose2D MAPimageOrigin;  // pose of the image origin within the map
        public double width;  // IEEE754Double, greater than or equal to 0; width of the map in the Cartesian coordinates system(m).
        public double height;  // IEEE754Double, greater than or equal to 0; height of the map in the Cartesian coordinates system(m).
        public Container image;  // Container of media type image/png
        public override string ToString()
        {
            return string.Format("response code: {0}, " +
            "map origin: {1}, " +
            "width: {2}, " +
            "height: {3}, " +
            "image container {4}",
            responseCode, MAPimageOrigin, width, height, image);
        }

    }

    [Serializable]
    public class ConfigResponseMessage
    {
        public int responseCode;
    }

    [Serializable]
    public class ConfigEntryArrayResponseMessage<ConfigType>
    {
        public int responseCode;
        public List<ConfigType> configEntries;
    }

    [Serializable]
    public class SessionLoginResponseMessage
    {
        public int responseCode;
        public string sessionId;
    }

    [Serializable]
    public class ServerMapListResponseMessage
    {
        public int responseCode;
        public List<string> serverMapNames;
    }

    [Serializable]
    public class ClientLocalizationResponseMessage : JsonRpcQuery
    {
        public int responseCode;
    }

    [Serializable]
    public class ClientRecordingListResponseMessage
    {
        public int responseCode;
        public List<string> recordingNames;
    }

    [Serializable]
    public class ClientRecordingResponseMessage
    {
        public int responseCode;
    }

    [Serializable]
    public class ClientMapResponseMessage
    {
        public int responseCode;
    }

    [Serializable]
    public class ClientMapListResponseMessage
    {
        public int responseCode;
        public List<string> clientMapNames;
    }

    [Serializable]
    public class ConfigEntryString
    {
        public string key;
        public string value;
    }

    [Serializable]
    public class ConfigEntryBoolean
    {
        public string key;
        public bool value;
    }

    [Serializable]
    public class ConfigEntryDouble
    {
        public string key;
        public double value;
    }

    #endregion
    #region Json Data Types
    [Serializable]
    public class Pose2D
    {
        public double x;
        public double y;
        public double a;  // 2D orientation
        public override string ToString()
        {
            return string.Format("x: {0}, y: {1}, a: {2}", x, y, a);
        }

    }

    /*
    From the Bosch API documentation:
    The RPC interfaces use containers to transmit binary data via JSON. The data is
    encoded in RFC4648-compliant base64 and stored within the �content� string (see
    FAQ for example). �contentMediaType� is a non-empty string that describes the type
    of media which the binary data encodes, e.g., �image/png� for a PNG image.
    */
    [Serializable]
    public class Container
    {
        public string contentEncoding;  // base64
        public string contentMediaType;
        public string content;  // AsciiCharacterString containing only those base64 encoding characters specified in RFC 4648
        public override string ToString()
        {
            return string.Format("encoding: {0}, media type: {1}, encoded length: {2}", contentEncoding, contentMediaType, content.Length);
        }

    }

    [Serializable]
    public class TimeInterval
    {
        public bool valid;  // sets if this time interval has any meaning (very philosophical). In the case of a session login, when valid is False, the session has no timelimit.
        public int time;  //# how many ticks is the session long
        public int resolution;  // how many ticks does a second take (careful only some values valid here, see documentation)
    }

    [Serializable]
    public class AboutApiModule
    {
        public string name;  // name of the module, as specified in the API module overview.
        public int majorVersion;  // the module�s major version number.
        public int minorVersion;  // the module�s minor version number
        public override string ToString()
        {
            return string.Format("Name: {0}, v{1}.{2}", name, majorVersion, minorVersion);
        }

    }

    #endregion
    #region Binary Interface Classes
    public class ClientLocalizationPoseDatagram
    {
        // datagram length: 124 bytes
        public readonly double Age;
        public readonly double Timestamp;
        public readonly System.UInt64 UniqueId;
        public readonly System.Int32 LocState;
        public readonly double X;
        public readonly double Y;
        public readonly double Yaw;
        // version 1.2
        public readonly double Covariance_11;
        public readonly double Covariance_12;
        public readonly double Covariance_13;
        public readonly double Covariance_22;
        public readonly double Covariance_23;
        public readonly double Covariance_33;
        //
        public readonly double Z;
        public readonly double Qw;
        public readonly double Qx;
        public readonly double Qy;
        public readonly double Qz;
        public readonly System.UInt64 Epoch;
        public readonly double X_odo;
        public readonly double Y_odo;
        public readonly double Yaw_odo;
        public static ClientLocalizationPoseDatagram InvalidPose()
        {
            return new ClientLocalizationPoseDatagram
            (
            -1.0,//Age
            -1.0,//Timestamp
            0,//UniqueId
            0,//LocState
            0.0,//X
            0.0,//Y
            0.0,//Yaw
                // version 1.2
            0.0,//covariance_11
            0.0,//covariance_12
            0.0,//covariance_13
            0.0,//covariance_22
            0.0,//covariance_23
            0.0,//covariance_33
                // version 1.2
            0.0,//Z
            0.0,//Qw
            0.0,//Qx
            0.0,//Qy
            0.0,//Qz
            0,//Epoch
            0.0,//X_odo
            0.0,//Y_odo
            0.0//Yaw_odo
            );
        }

        public ClientLocalizationPoseDatagram(byte[] clpDatagramMsg)
        {
            int ind = 0;
            // Careful, the order is important!
            Age = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
            Timestamp = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
            UniqueId = BitConverter.ToUInt64(clpDatagramMsg, ind); ind += 8;
            LocState = BitConverter.ToInt32(clpDatagramMsg, ind); ind += 4;  // the only variable that is only four bytes long
            X = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
            Y = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
            Yaw = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
            if (boschVersionF > 1.2 - 0.05f)
            {
                Covariance_11 = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
                Covariance_12 = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
                Covariance_13 = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
                Covariance_22 = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
                Covariance_23 = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
                Covariance_33 = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
            }

            Z = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
            Qw = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
            Qx = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
            Qy = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
            Qz = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
            Epoch = BitConverter.ToUInt64(clpDatagramMsg, ind); ind += 8;
            X_odo = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
            Y_odo = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
            Yaw_odo = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
        }

        // Regularly, the datagram class should only be instantiated from a byte array, but
        // for creating special datagrams, a manual constructor is needed
        private ClientLocalizationPoseDatagram(
        double age, double timestamp, ulong uniqueId,
        int locState, double x, double y,
        double yaw, double covariance_11,
        double covariance_12, double covariance_13, double covariance_22,
        double covariance_23, double covariance_33,
        double z, double qw,
        double qx, double qy, double qz,
        ulong epoch, double x_odo,
        double y_odo, double yaw_odo)
        {
            Age = age;
            Timestamp = timestamp;
            UniqueId = uniqueId;
            LocState = locState;
            X = x;
            Y = y;
            Yaw = yaw;
            // version 1.2
            Covariance_11 = covariance_11;
            Covariance_12 = covariance_12;
            Covariance_13 = covariance_13;
            Covariance_22 = covariance_22;
            Covariance_23 = covariance_23;
            Covariance_33 = covariance_33;
            //
            Z = z;
            Qw = qw;
            Qx = qx;
            Qy = qy;
            Qz = qz;
            Epoch = epoch;
            X_odo = x_odo;
            Y_odo = y_odo;
            Yaw_odo = yaw_odo;
        }

        public override string ToString()
        {
            return string.Format("" +
            "Age = {0} " +
            "Timestamp = {1} " +
            "UniqueId = {2} " +
            "LocState = {3} " +
            "X = {4} " +
            "Y = {5} " +
            "Yaw = {6} " +
            // version 1.2
            "Covariance_11 = {7} " +
            "Covariance_12 = {8} " +
            "Covariance_13 = {9} " +
            "Covariance_22 = {10} " +
            "Covariance_23 = {11} " +
            "Covariance_33 = {12} " +
            //
            "Z = {13} " +
            "Qw = {14} " +
            "Qx = {15} " +
            "Qy = {16} " +
            "Qz = {17} " +
            "Epoch = {18} " +
            "X_odo = {19} " +
            "Y_odo = {20} " +
            "Yaw_odo = {21}",
            Age, Timestamp, UniqueId, LocState, X, Y,
            Yaw, Z, Qw, Qx, Qy, Qz, Epoch, X_odo, Y_odo, Yaw_odo);
        }

        public string GetXYString()
        {
            return string.Format("" +
            "X = {0} " +
            "Y = {1} " + "Yaw = {2}",
            X, Y, Yaw * 180 / 3.14f);
        }

    }

    public class ClientLocalizationVisualizationDatagram
    {
        // datagram length: 124 bytes
        public readonly double Timestamp;
        public readonly System.UInt64 UniqueId;
        public readonly System.Int32 LocState;
        public readonly double X;
        public readonly double Y;
        public readonly double Yaw;
        public readonly double Delay;
        public readonly System.UInt32 ScanLength;
        public readonly List<Vector2> ScanPose = new();
        public readonly System.UInt32 sensorOffsetsLength;
        public readonly List<System.UInt64> sensorOffsetsElements = new();
        //public readonly float[] ScanPoseY;
        public static ClientLocalizationVisualizationDatagram InvalidData()
        {
            return new ClientLocalizationVisualizationDatagram
            (
            -1.0,//Timestamp
            0,//UniqueId
            0,//LocState
            0.0,//X
            0.0,//Y
            0.0,//Yaw
            0.0,//Delay
            0,//ScanLength
            new List<Vector2>() //ScanPoseX
                                //new float[] { 0.0f }//ScanPoseY
            );
        }

        public ClientLocalizationVisualizationDatagram(byte[] clpDatagramMsg)
        {
            int ind = 0;
            // Careful, the order is important!
            Timestamp = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
            UniqueId = BitConverter.ToUInt64(clpDatagramMsg, ind); ind += 8;
            LocState = BitConverter.ToInt32(clpDatagramMsg, ind); ind += 4;
            X = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
            Y = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
            Yaw = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
            Delay = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
            ScanLength = BitConverter.ToUInt32(clpDatagramMsg, ind); ind += 4;
            if (ScanLength < 3500)
            {
                for (int i = 0; i < ScanLength; i++)
                {
                    if (ind + 8 > clpDatagramMsg.Length)
                        break;
                    float a = BitConverter.ToSingle(clpDatagramMsg, ind); ind += 4;
                    float b = BitConverter.ToSingle(clpDatagramMsg, ind); ind += 4;
                    ScanPose.Add(new Vector2(a, b));
                }

                //Debug.Log("clpDatagramMsg: " + clpDatagramMsg.Length + " ind: " + ind + " ScanLength: " + ScanLength);
                if (boschVersionF >= 1.5f - 0.05f)
                {
                    sensorOffsetsLength = BitConverter.ToUInt32(clpDatagramMsg, ind); ind += 4;
                    for (int i = 0; i < sensorOffsetsLength; i++)
                    {
                        if (ind + 8 > clpDatagramMsg.Length)
                            break;
                        ulong m = BitConverter.ToUInt64(clpDatagramMsg, ind); ind += 8;
                        sensorOffsetsElements.Add(m);
                    }

                }
                else
                {
                    sensorOffsetsElements = new List<ulong>();
                    sensorOffsetsLength = 0;
                }

            }

        }

        // Regularly, the datagram class should only be instantiated from a byte array, but
        // for creating special datagrams, a manual constructor is needed
        private ClientLocalizationVisualizationDatagram(
        double timestamp, ulong uniqueId,
        int locState, double x, double y,
        double yaw, double delay, ulong scanLength,
        List<Vector2> scanPose)//, float[] scanPoseY)
        {
            Timestamp = timestamp;
            UniqueId = uniqueId;
            LocState = locState;
            X = x;
            Y = y;
            Yaw = yaw;
            delay = Delay;
            scanLength = ScanLength;
            scanPose = ScanPose;
            sensorOffsetsElements = new List<ulong>();
            sensorOffsetsLength = 0;
            //scanPoseY = ScanPoseY;
        }

        public override string ToString()
        {
            return string.Format("" +
            "Timestamp = {0} " +
            "UniqueId = {1} " +
            "LocState = {2} " +
            "X = {3} " +
            "Y = {4} " +
            "Yaw = {5} " +
            "Delay = {6} " +
            "ScanLength = {7} ",
            Timestamp, UniqueId, LocState, X, Y,
            Yaw, Delay, ScanLength);
        }

        public string GetXYString()
        {
            return string.Format("" +
            "X = {0} " +
            "Y = {1} " + "Yaw = {2}",
            X, Y, Yaw * 180 / 3.14f);
        }

    }

    public class ClientMapDatagram
    {
        // datagram length: 124 bytes
        public readonly System.UInt32 MapLength;
        public readonly List<Vector2> MapPointPose = new();
        //public readonly float[] ScanPoseY;
        public static ClientMapDatagram InvalidData()
        {
            return new ClientMapDatagram
            (
            0,//ScanLength
            new List<Vector2>() //ScanPoseX
                                //new float[] { 0.0f }//ScanPoseY
            );
        }

        public ClientMapDatagram(byte[] clpDatagramMsg)
        {
            int ind = 0;
            // Careful, the order is important!
            MapLength = BitConverter.ToUInt32(clpDatagramMsg, ind); ind += 4;
            for (int i = 0; i < MapLength; i++)
            {
                if (ind + 8 > clpDatagramMsg.Length)
                    break;
                float a = BitConverter.ToSingle(clpDatagramMsg, ind); ind += 4;
                float b = BitConverter.ToSingle(clpDatagramMsg, ind); ind += 4;
                MapPointPose.Add(new Vector2(a, b));
            }

        }

        // Regularly, the datagram class should only be instantiated from a byte array, but
        // for creating special datagrams, a manual constructor is needed
        private ClientMapDatagram(ulong mapLength,
        List<Vector2> mapPointPose)//, float[] scanPoseY)
        {
            mapLength = MapLength;
            mapPointPose = MapPointPose;
            //scanPoseY = ScanPoseY;
        }

        public override string ToString()
        {
            return string.Format("" +
            "MapLength = {0} ", MapLength);
        }

    }

    public class ClientMapVisualizationDatagram
    {
        // datagram length: 124 bytes
        public readonly double Timestamp;
        public readonly System.UInt64 UniqueId;
        public readonly System.Int32 LocState;
        public readonly double X;
        public readonly double Y;
        public readonly double Yaw;
        public readonly double Distance;
        public readonly double Delay;
        public readonly double Progress;
        public readonly System.UInt32 ScanLength;
        public List<Vector2> ScanPose = new();
        //public readonly float[] ScanPoseY;
        public static ClientMapVisualizationDatagram InvalidData()
        {
            return new ClientMapVisualizationDatagram
            (
            -1.0,//Timestamp
            0,//UniqueId
            0,//LocState
            0.0,//X
            0.0,//Y
            0.0,//Yaw
            0.0, // Distance
            0.0,//Delay
            0.0,
            0,//ScanLength
            new List<Vector2>() //ScanPoseX
                                //new float[] { 0.0f }//ScanPoseY
            );
        }

        public ClientMapVisualizationDatagram(byte[] clpDatagramMsg)
        {
            int ind = 0;
            // Careful, the order is important!
            Timestamp = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
            UniqueId = BitConverter.ToUInt64(clpDatagramMsg, ind); ind += 8;
            LocState = BitConverter.ToInt32(clpDatagramMsg, ind); ind += 4;
            X = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
            Y = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
            Yaw = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
            Distance = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
            Delay = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
            Progress = BitConverter.ToDouble(clpDatagramMsg, ind); ind += 8;
            ScanLength = BitConverter.ToUInt32(clpDatagramMsg, ind); ind += 4;
            if (ScanLength < 3500)
            {
                for (int i = 0; i < ScanLength; i++)
                {
                    if (ind + 8 > clpDatagramMsg.Length)
                        break;
                    float a = BitConverter.ToSingle(clpDatagramMsg, ind); ind += 4;
                    float b = BitConverter.ToSingle(clpDatagramMsg, ind); ind += 4;
                    ScanPose.Add(new Vector2(a, b));
                }

            }

        }

        // Regularly, the datagram class should only be instantiated from a byte array, but
        // for creating special datagrams, a manual constructor is needed
        private ClientMapVisualizationDatagram(
        double timestamp, ulong uniqueId,
        int locState, double x, double y,
        double yaw, double distance, double delay, double progress, ulong scanLength,
        List<Vector2> scanPose)//, float[] scanPoseY)
        {
            Timestamp = timestamp;
            UniqueId = uniqueId;
            LocState = locState;
            X = x;
            Y = y;
            Yaw = yaw;
            distance = Distance;
            delay = Delay;
            Progress = progress;
            scanLength = ScanLength;
            scanPose = ScanPose;
            //scanPoseY = ScanPoseY;
        }

        public override string ToString()
        {
            return string.Format("" +
            "Timestamp = {0} " +
            "UniqueId = {1} " +
            "LocState = {2} " +
            "X = {3} " +
            "Y = {4} " +
            "Yaw = {5} " +
            "Delay = {6} " +
            "ScanLength = {7} ",
            Timestamp, UniqueId, LocState, X, Y,
            Yaw, Delay, ScanLength);
        }

        public string GetXYString()
        {
            return string.Format("" +
            "X = {0} " +
            "Y = {1} " + "Yaw = {2}",
            X, Y, Yaw * 180 / 3.14f);
        }

    }

    #endregion
    #region Other Types
    public class MapImage
    {
        public Pose2D mapImageOrigin;
        public double cartesianWidth;
        public double cartesianHeight;
        public double Width;
        public double Height;
        public byte[] imageData;
        public sbyte[] imageData_s;
    }

    [Serializable]
    public class ClientSensorOdometryDatagram
    {
        public double timestamp;
        public uint odoNumber;
        public ulong epoch;
        public double x;
        public double y;
        public double yaw;
        public double v_x;
        public double v_y;
        public double omega;
        public bool velocitySet;
        public byte[] GetBytes()
        {
            return new byte[][] {
BitConverter.GetBytes(timestamp),
BitConverter.GetBytes(odoNumber),
BitConverter.GetBytes(epoch),
BitConverter.GetBytes(x),
BitConverter.GetBytes(y),
BitConverter.GetBytes(yaw),
BitConverter.GetBytes(v_x),
BitConverter.GetBytes(v_y),
BitConverter.GetBytes(omega),
BitConverter.GetBytes(velocitySet),
}.SelectMany(val => val).ToArray();
        }

    }

    #endregion
#endif
}

