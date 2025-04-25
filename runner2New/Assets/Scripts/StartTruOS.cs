using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Linq;
public class StartTruOS : MonoBehaviour
{
    public TruOSInformation truOSInformation = new TruOSInformation();

    public bool onlyBeXmlRpcServer = false;

    public Texture2D mapimage;
    public byte[] lowResbmapimage { private set; get; }
    private float widthMap = 5.5f; // in  meter
    private float heightMap = 4; // in meter
    private Vector2 originPos = new Vector2(0, 0);

    public bool IsServerMode = true;

    [HideInInspector]
    public bool mapIsLoaded = false;
    public bool testing = false;

    public ParametersTruOS parametersTruOS;

    public string configFileName { private set; get; } = "ParametersTruOS.txt";
    public string configPath { get {
           //if (DockerManager.main.runsInDocker) {
            //    return DockerManager.main.sharedFolderName + "/" + configFileName;
            //} else {
                return Application.dataPath + "/" + configFileName;
           // }
        } 
    }
    private string text_lastMapImageName = "text_lastMapImageName";

    public static StartTruOS main;

    public bool navigationMode { private set; get; } = true;
    public bool localizationMode { private set; get; } = true;

    private void Awake()
    {
        main = this;
    }

    // Start is called before the first frame update
    void Start()
    {
        if (IsServerMode) {
            StartCoroutine(LoadParamtersFromJson());
        } else {
            //UIManager.main.LoadData();
        }
    }

    

   //public void LoadMap(string t_json, Vector2 t_realSizeMap, Vector2 t_imageSize, Vector2 t_offsetMap)
   //{
   //    LogManager.main.PublicLogManager(t_json, 0);
   //    StartCoroutine(IELoadMap());
   //    float t_mapScale = t_imageSize.x / t_realSizeMap.x;
   //    FollowUnityPath.main.UpdateMapFromTexture(new Vector2Int((int)t_imageSize.x, (int)t_imageSize.y), t_realSizeMap, t_mapScale, null, t_offsetMap, true, t_json);
   //}

    //private IEnumerator IELoadMap()
    //{
    //    mapIsLoaded = false;
    //    var log = "Please wait, Map is loading.";
    //    LogManager.main.PublicLogManager(log, 0);
    //    yield return new WaitUntil(() => mapIsLoaded);
    //    log = "Map is loaded.";
    //    LogManager.main.PublicLogManager(log, 0);
    //}

    public IEnumerator LoadParamtersFromJson()
    {
        truOSInformation.aGVMode = TruOSMode.LoadingMap;
        yield return new WaitForEndOfFrame();

        //string jsonFilePath = Application.dataPath + "/" + configFileName;
       

        if (File.Exists(configPath))
        {
            //Read the text from directly from the test.txt file
           // StreamReader reader = new StreamReader(configPath);
            string json = File.ReadAllText(configPath);// reader.ReadToEnd();
           // reader.Close();

            

            try
            {
                var t_parametersTruOS = JsonUtility.FromJson<ParametersTruOS>(json);
                Debug.Log($"configPath: '{configPath}' \nJson: '{json}' \nparametersTruOS '{t_parametersTruOS}'");
                StartCoroutine(LoadData(t_parametersTruOS, false));
            }
            catch (System.Exception e)
            {
                string log = "Somthing in Wrong in Config File:" + configPath + "\nError: " + e;
                Debug.LogException(e);
                LogManager.main.PublicLogManager(log, 2);
                Application.Quit();
            }
        }
        else
        {
            //string log = "the path of " + configFileName + " is invalid. Please put the file in this directory: " + Application.dataPath;
            string log;
            //if (DockerManager.main.runsInDocker)
            //{
            //    log = "the path of " + configPath + " is invalid. Please put the file in the shared Docker directory.";
            //}
            //else
            //{
                log = "the path of " + configPath + " is invalid. Please put the file in this directory: " + Application.dataPath;
            //}
            LogManager.main.PublicLogManager(log, 2);
            Debug.LogError(log);
            Application.Quit();
        }
    }



    public IEnumerator LoadMap(Map mapToLoad)
    {
        truOSInformation.aGVMode = TruOSMode.LoadingMap;


        mapIsLoaded = false;
        yield return new WaitForEndOfFrame();

        StartTruOS.main.ChangeMapOnParameterTruOS(mapToLoad);
        PlayerPrefs.SetString(text_lastMapImageName, "");

        widthMap = mapToLoad.info.size.x;
        heightMap = mapToLoad.info.size.y;
        originPos = mapToLoad.info.offset;

        //var low_resTex = ScaleTexture(mapimage, (int)((float)mapimage.width / 2), (int)((float)mapimage.height / 2));
        //lowResbmapimage = low_resTex.EncodeToPNG();

        string log = "Please wait, Map is loading.";
        LogManager.main.PublicLogManager(log, 0);
        yield return new WaitForEndOfFrame();

        //if (DriveConnection.main.localizationType == DriveConnection.LocalizationType.Bosch) {
        bool changeMapDone = false;
            try {
                LocalizationModule.main.ChangeMap(mapToLoad, delegate (bool succes) {
                    changeMapDone = true;
                    Debug.Log("Map loaded " + mapToLoad.info.id);
                });
            }catch(System.Exception e) {
                Debug.LogException(e);
                LogManager.main.PublicLogManager("Error loading map. " + e, 2);

            }

        while (!changeMapDone) {
            yield return new WaitForEndOfFrame();
        }
            //yield return GeneratingMap.main.TurnOnOffLocalization();
        //}

        yield return new WaitForEndOfFrame();
        Navigation.NavigationMap.main?.GenerateNavigationMap(mapToLoad.GetMapTexture(), mapToLoad.info.offset, mapToLoad.info.size);// (Vector2)mapResolution / t_mapScale);
        yield return new WaitForEndOfFrame();

        PlayerPrefs.SetString(text_lastMapImageName, mapToLoad.info.id);
       // StartCoroutine(FollowUnityPath.main.TakeScreenShotNavMesh());
        truOSInformation.mapNameTruOS = mapToLoad.info.name;
        truOSInformation.mapNameBosch = mapToLoad.info.id;

        mapIsLoaded = true;
        LogManager.main.PublicLogManager("Map is loaded.", 0);
        //parametersTruOS.realSizeMap = t_realSizeMap;
        //parametersTruOS.OffsetMap = t_offset;
        //parametersTruOS.pathMapImage = t_path;
        truOSInformation.aGVMode = TruOSMode.Ready;
    }

    public IEnumerator LoadData(ParametersTruOS t_parametersTruOS, bool t_loadNewMap)
    {
        parametersTruOS = t_parametersTruOS;

        if(FindObjectOfType<HookModule>() == null) {
            parametersTruOS.dockedStation = null;
        }
        if (FindObjectOfType<TrailerHookModule>() == null) {
            parametersTruOS.dockedTrailer = null;
        }

        if (parametersTruOS.dockedToCharger || parametersTruOS.hasStation || parametersTruOS.hasTrailer) {
            AgvInterface.main.setSafetyState(SafetyState.Narrow);
        }

        AgvServer.main.fleetIp = parametersTruOS.fleetIp;

        if (!onlyBeXmlRpcServer)
        {
            if (navigationMode)
            {
                //if (string.IsNullOrEmpty(parametersTruOS.pathMapImage))
                //{
                //    LogManager.main.PublicLogManager("No map set.", 1);
                //}
                //else
                //{
                   
                    truOSInformation.mapNameTruOS = Path.GetFileName(parametersTruOS.map.info.name);

                    // map config
                    widthMap = parametersTruOS.map.info.size.x;
                    heightMap = parametersTruOS.map.info.size.y;
                    originPos = parametersTruOS.map.info.offset;
                    // load map
                    if (PlayerPrefs.GetString(text_lastMapImageName, "") != parametersTruOS.map.info.id)
                    {
                        t_loadNewMap = true;
                    }
                    mapimage = t_parametersTruOS.map.GetMapTexture();
                    bool isLoaded = true;
                    mapIsLoaded = false;

                    string log = "";
                    if (isLoaded)
                    {
                        log = "Please wait, Map is loading.";
                        LogManager.main.PublicLogManager(log, 0);
                        Debug.Log("TODO Implement Navmesh saving and replace Json ");
                    //if (File.Exists(jsonMapDataFilePath) && !t_loadNewMap)
                    //{
                    //    log = "Map is loading form database, if you want load again the map, please delete this file: " + jsonMapDataFilePath;
                    //    LogManager.main.PublicLogManager(log, 0);
                    //
                    //    StreamReader readermap = new StreamReader(jsonMapDataFilePath);
                    //    string jsonMap = readermap.ReadToEnd();
                    //    readermap.Close();
                    //    LoadMap(true, jsonMap);
                    //}
                    //else
                    //{
                    //yield return new WaitForEndOfFrame();
                    //LocalizationManager.main.StartLocalization();
                        yield return LoadMap(parametersTruOS.map);
                        //}
                        //FollowUnityPath.main.LoadingMapPanel.SetActive(false);

                        log = "Map is loaded.";
                        LogManager.main.PublicLogManager(log, 0);

                        // check max velocity
                        if (parametersTruOS.maxVelocity < 0.1f)
                        {
                            log = "the maxVelocity is very low or not correct, it sets to 0.1 m/s";
                            LogManager.main.PublicLogManager(log, 1);
                            parametersTruOS.maxVelocity = 0.1f;
                        }
                        else if (parametersTruOS.maxVelocity > 3f)
                        {
                            log = "the maxVelocity is very high. it sets to 3 m/s";
                            LogManager.main.PublicLogManager(log, 1);
                            parametersTruOS.maxVelocity = 3f;
                        }

                        if (parametersTruOS.maxAngularVelocity < 0.05f)
                        {
                            log = "the maxAngularVelocity is very low or not correct, it sets to 0.05 rad/s";
                            LogManager.main.PublicLogManager(log, 1);
                            parametersTruOS.maxAngularVelocity = 0.05f;
                        }
                        else if (parametersTruOS.maxAngularVelocity > 2f)
                        {
                            log = "the maxAngularVelocity is very high. it sets to 2 rad/s";
                            LogManager.main.PublicLogManager(log, 1);
                            parametersTruOS.maxAngularVelocity = 2f;
                        }

                        if (parametersTruOS.distanceThreshold < 0.001f)
                        {
                            log = "the distanceThreshold is very low or not correct, it sets to 0.05 m";
                            LogManager.main.PublicLogManager(log, 1);

                            parametersTruOS.distanceThreshold = 0.001f;
                        }

                        if (parametersTruOS.rotationThreshold < 1f)
                        {
                            log = "the rotationThreshold is very low or not correct, it sets to 1 deg";
                            LogManager.main.PublicLogManager(log, 1);
                            parametersTruOS.rotationThreshold = 1f;
                        }

                        if (parametersTruOS.acceleration < 0.05f)
                        {
                            log = "the acceleration is very low or not correct, it sets to 0.05 m/s^2";
                            LogManager.main.PublicLogManager(log, 1);

                            parametersTruOS.acceleration = 0.05f;
                        }

                        if (parametersTruOS.angularAcceleration < 0.05f)
                        {
                            log = "the angularAcceleration is very low or not correct, it sets to 0.05 m/s^2";
                            LogManager.main.PublicLogManager(log, 1);

                            parametersTruOS.angularAcceleration = 0.05f;
                        }
                        // check offset of angles
                        if (Mathf.Abs(parametersTruOS.angleOffsetLaser - parametersTruOS.angleOffsetLaserBackward) > 30f)
                        {
                            log = string.Format("angleOffsetLaser and angleOffsetLaserBackward have a high different, please check it " +
                                "angleOffsetLaser: {0}, angleOffsetLaserBackward: {1}", parametersTruOS.angleOffsetLaser, parametersTruOS.angleOffsetLaserBackward);
                            LogManager.main.PublicLogManager(log, 1);
                        }

                        if (parametersTruOS.testing == true)
                        {
                            log = string.Format("Testing is set to :{0}", parametersTruOS.testing);
                            LogManager.main.PublicLogManager(log, 1);
                            testing = parametersTruOS.testing;
                            parametersTruOS.ipTruOS = "127.0.0.1";
                        }

                        LogManager.main.PublicLogManager(parametersTruOS.ToString(), 0);
                    FollowUnityPath.main.SetParamters(parametersTruOS.footPrintRobot, parametersTruOS.sizeRobot);

                    //
                    //   FollowUnityPath.main.SetParamters(parametersTruOS.maxVelocity, parametersTruOS.footPrintRobot, parametersTruOS.sizeRobot,
                    //       parametersTruOS.offsetLaser, parametersTruOS.angleOffsetLaser, parametersTruOS.angleOffsetLaserBackward,
                    //       parametersTruOS.checkCollision, parametersTruOS.distanceThreshold,
                    //       parametersTruOS.rotationThreshold, parametersTruOS.acceleration, parametersTruOS.isInverted, parametersTruOS.coefficientBraking,
                    //           parametersTruOS.offsetSecondLaser, parametersTruOS.angleOffsetSecondLaser, parametersTruOS.secondLaser, parametersTruOS.smoothnessfactor,
                    //           parametersTruOS.maxAngularVelocity, parametersTruOS.angularAcceleration,
                    //           parametersTruOS.TruOSOdometryMode, parametersTruOS.maxOdometryVelocity, parametersTruOS.TruOSOdometryTimeout,
                    //           parametersTruOS.getNewGoalDistance, parametersTruOS.maxNoCollisionFrame,
                    //           parametersTruOS.safeMaxVelocity, parametersTruOS.safeAcceleration, parametersTruOS.rotationCorrectionThreshold,
                    //           parametersTruOS.ultrasonicSensorThreshold, parametersTruOS.dynamicCollisionAvoidance,
                    //           parametersTruOS.offsetDrivingAxis);

                    //   UpdatePathWithObstacle.main.minStandstillTime = parametersTruOS.minStandstillTimeObstacle;

                    //}
                    //else
                    //{
                    //    log = "Error: The image of the map did not load! Please check the size of the image. It is greater than 10000*10000 pixels, please reduce the image size.";
                    //    LogManager.main.PublicLogManager(log, 2);
                    //}

                }
            }

            var t_log = "Trying to launch XML server with ip: " + parametersTruOS.ipTruOS;
            LogManager.main.PublicLogManager(t_log, 0);
            //XmlRpcServerManager.main.SetupServer(parametersTruOS.ipTruOS);
            //RpcServerManager.main.StartRpc(parametersTruOS.ipTruOS);
            truOSInformation.aGVMode = TruOSMode.Ready;

            //set ip bosch 
            //if (LocalizationManager.main)
            //    LocalizationManager.main.SetBoschIP(parametersTruOS.ipBosch, parametersTruOS.ipBoschServer);

            //LocalizationManager.main.StartLocalization();
            //DriveConnection.main.InitializeTheConfig(parametersTruOS.ipTruOS, parametersTruOS.iPRosMaster);
            // run Drive
            if (!testing)
            {
                //DriveConnection.main.ConnectToDriveRobot();
            }
        }
        else
        {
            //DriveConnection.main.InitializeTheConfig(parametersTruOS.ipTruOS, parametersTruOS.iPRosMaster);
            //XmlRpcServerManager.main.SetupServer(parametersTruOS.ipTruOS);
            //RpcServerManager.main.StartRpc(parametersTruOS.ipTruOS);
        }
    }

    //private void LoadMapWithNameFromBoschSoftware(string t_mapName)
    //{
    //    var t_map = LocalizationManager.main.GetMapImage(t_mapName, 1000, 1000);
    //    System.IO.File.WriteAllBytes(Application.dataPath + "/" + t_mapName + ".png", t_map.imageData);
    //
    //    widthMap = (float)t_map.cartesianWidth;
    //    heightMap = (float)t_map.cartesianHeight;
    //    originPos = new Vector2((float)t_map.mapImageOrigin.x, (float)t_map.mapImageOrigin.x);
    //}


    public void ChangeMapOnParameterTruOS(Map newMap)
    {

        //StreamReader reader = new StreamReader(configPath);
        //string json = reader.ReadToEnd();
        //reader.Close();
        //
        //var t_parametersTruOS = JsonUtility.FromJson<ParametersTruOS>(json);
        //t_parametersTruOS.pathMapImage = t_path;
        // t_parametersTruOS.OffsetMap = t_offset;
        // t_parametersTruOS.realSizeMap = t_realSizeMap;
        parametersTruOS.map = newMap;
        //File.Delete(configPath);
        //string json = JsonUtility.ToJson(parametersTruOS, true);
        //StreamWriter writer = new StreamWriter(configPath);
        //writer.WriteLine(json);
        //writer.Close();
        SaveParametersTruOS();
    }

    public void SetDockedMarker(MapMarker marker) {
        parametersTruOS.dockedMarker = marker;
        SaveParametersTruOS();
    }
    public MapMarker GetDockedMarker() {
        return parametersTruOS.dockedMarker;
    }
    public void SetDockedStation(MapMarker marker) {
        parametersTruOS.dockedStation = marker;
        SaveParametersTruOS();
    }
    public void SetDockedTrailer(MapMarker marker) {
        parametersTruOS.dockedTrailer = marker;
        SaveParametersTruOS();
    }
    public static void SaveParametersTruOS() {
        File.WriteAllText(main.configPath, JsonUtility.ToJson(main.parametersTruOS, true));
    }
    //public void RestartTruOS(string DetailError)
    //{
    //    StartCoroutine(IERestartTruOS(DetailError));
    //}
    //
    //private IEnumerator IERestartTruOS(string DetailError)
    //{
    //    var logError = "TruOS will be restarted after 5 seconds.\n"
    //        + "Detail: " + DetailError;
    //    DriveConnection.main.RestartConnections();
    //    LogManager.main.PublicLogManager(logError, 2);
    //
    //    yield return new WaitForSeconds(5);
    //    SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    //}


    private void SaveTestJson()
    {
        var a = new ParametersTruOS();
        string json = JsonUtility.ToJson(a);
        Debug.Log("ParametersTruOS = " + json);

        //File.WriteAllText("D:\\stuff\\ParamtersTruOS.txt", json);
    }

    public Texture2D ScaleTexture(Texture2D source, int targetWidth, int targetHeight)
    {
        Texture2D result = new Texture2D(targetWidth, targetHeight, source.format, true);
        Color[] rpixels = result.GetPixels(0);
        float incX = ((float)1 / (float)source.width) * ((float)source.width / (float)targetWidth);
        float incY = ((float)1 / (float)source.height) * ((float)source.height / (float)targetHeight);
        for (int px = 0; px < rpixels.Length; px++)
        {
            rpixels[px] = source.GetPixelBilinear(incX * ((float)px % (float)targetWidth),
                              incY * ((float)Mathf.Floor((float)px / (float)targetWidth)));
        }
        result.SetPixels(rpixels, 0);
        result.Apply();
        return result;
    }

    [System.Serializable]
    public class ParametersTruOS
    {
       
        // public string pathMapImage;
        public bool testing;
        public Vector2 realSizeMap;
        public Vector2 OffsetMap;
        public float maxVelocity;
        public string iPRosMaster;
        public string ipTruOS;
        public string ipBosch;
        public string ipBoschServer;
        public string fleetIp;

        public Vector4 footPrintRobot;
        public Vector2 sizeRobot;
        public Vector2 offsetLaser;
        public float angleOffsetLaser;
        public float angleOffsetLaserBackward;
        public int checkCollision;
        public float distanceThreshold;
        public float rotationThreshold;
        public float acceleration;
        public bool isInverted;
        public float coefficientBraking;

        public bool secondLaser;
        public Vector2 offsetSecondLaser;
        public float angleOffsetSecondLaser;

        public int smoothnessfactor;
        public float maxAngularVelocity;
        public float angularAcceleration;

        public float TruOSOdometryTimeout;
        public float maxOdometryVelocity;
        public bool TruOSOdometryMode;

        public float getNewGoalDistance;
        public int maxNoCollisionFrame;

        public float safeMaxVelocity;
        public float safeAcceleration;
        public float rotationCorrectionThreshold;

        public float ultrasonicSensorThreshold;
        public float minStandstillTimeObstacle;

        public bool dynamicCollisionAvoidance = false;
        public Vector2 offsetDrivingAxis;
        public MapMarker dockedMarker;
        public MapMarker dockedStation;
        public MapMarker dockedTrailer;
        public Map map;
        

        public bool isDocked { get { return dockedMarker != null && !string.IsNullOrWhiteSpace(dockedMarker.guid); } }
        public bool hasStation { get { return  dockedStation != null && !string.IsNullOrWhiteSpace(dockedStation.guid); } }
        public bool hasTrailer { get { return  dockedTrailer != null && !string.IsNullOrWhiteSpace(dockedTrailer.guid); } }
        public bool dockedToCharger { get { return dockedMarker != null && !string.IsNullOrWhiteSpace(dockedMarker.guid) && dockedMarker.markerType == MapMarkerType.Charger; } }
        public ParametersTruOS()
        {
            //pathMapImage = @"E:\mir-ros\MiR Unity Controller\Assets\meeting room 2.png";
            //pathMapImage = @"D:\stuff\TestMap.png";
            maxVelocity = 0.1f;
            //realSizeMap = new Vector2(7.5f, 12f);
           // OffsetMap = new Vector2(-3.75f, -9.61f);
            iPRosMaster = "192.168.12.250";
            ipTruOS = "192.168.12.254";
            ipBosch = "192.168.12.250";
            ipBoschServer = "192.168.12.250";
            footPrintRobot = new Vector4(0, 0, 0, 0);
            sizeRobot = new Vector2(0.89f, 0.58f);
            offsetLaser = new Vector2(-0.445f, 0);
            angleOffsetLaser = 0;
            angleOffsetLaserBackward = 0;
            checkCollision = 0;
            distanceThreshold = 0.5f;
            rotationThreshold = 6;
            acceleration = 0.25f;
            isInverted = false;
            coefficientBraking = 1;

            secondLaser = false;
            offsetSecondLaser = new Vector2(0, 0);
            angleOffsetSecondLaser = 0;

            smoothnessfactor = 2;
            maxAngularVelocity = 0.3f;
            angularAcceleration = 0.25f;

            TruOSOdometryTimeout = 20;
            maxOdometryVelocity = 0.2f;
            TruOSOdometryMode = false;

            getNewGoalDistance = 1.5f;
            maxNoCollisionFrame = 1;

            safeMaxVelocity = 0.5f;
            safeAcceleration = 0.25f;
            rotationCorrectionThreshold = 3;

            ultrasonicSensorThreshold = 0.05f;
            minStandstillTimeObstacle = 1f;
            dynamicCollisionAvoidance = false;
            offsetDrivingAxis = new Vector2();
            map = Map.GetPlaceholder();

        }

        public ParametersTruOS(/*string t_pathMapImage, */Vector2 t_realSizeMap, Vector2 t_OffsetMap, float t_maxVelocity, string t_iPRosMaster, string t_ipTruOS,
            string t_ipBosch, Vector4 t_footPrintRobot,
            Vector2 t_sizeRobot, Vector2 t_offsetLaser, float t_angleOffsetLaser, float t_angleOffsetLaserBackward,
            int t_checkCollision, float t_distanceThreshold, float t_rotationThreshold, float t_acceleration,
            bool t_isInverted, float t_coefficientBraking, Vector2 t_secondOffsetLaser, float t_secondAngleOffsetLaser, bool t_secondLaser, int t_smoothnessfactor,
            float t_maxAngularVelocity, float t_angularAcceleration,
            bool t_TruOSOdometryMode, float t_maxOdometryVelocity, float t_TruOSOdometryTimeout,
            float t_getNewGoalDistance, int t_maxNoCollisionFrame,
            float t_safeMaxVelocity, float t_safeAcceleration, float t_rotationCorrectionThreshold,
            float t_ultrasonicSensorThreshold, float t_minStandstillTimeObstacle, bool t_dynamicCollisionAvoidance,
            Vector2 t_offsetDrivingAxis)
        {
            //pathMapImage = t_pathMapImage;
            maxVelocity = t_maxVelocity;
            //realSizeMap = t_realSizeMap;
            //OffsetMap = t_OffsetMap;
            iPRosMaster = t_iPRosMaster;
            ipTruOS = t_ipTruOS;
            ipBosch = t_ipBosch;
            footPrintRobot = t_footPrintRobot;
            sizeRobot = t_sizeRobot;
            offsetLaser = t_offsetLaser;
            angleOffsetLaser = t_angleOffsetLaser;
            angleOffsetLaserBackward = t_angleOffsetLaserBackward;
            checkCollision = t_checkCollision;
            distanceThreshold = t_distanceThreshold;
            rotationThreshold = t_rotationThreshold;
            acceleration = t_acceleration;
            isInverted = t_isInverted;
            coefficientBraking = t_coefficientBraking;
            secondLaser = t_secondLaser;
            offsetSecondLaser = t_secondOffsetLaser;
            angleOffsetSecondLaser = t_secondAngleOffsetLaser;
            smoothnessfactor = t_smoothnessfactor;
            maxAngularVelocity = t_maxAngularVelocity;
            angularAcceleration = t_angularAcceleration;

            TruOSOdometryTimeout = t_TruOSOdometryTimeout;
            maxOdometryVelocity = t_maxOdometryVelocity;
            TruOSOdometryMode = t_TruOSOdometryMode;

            getNewGoalDistance = t_getNewGoalDistance;
            maxNoCollisionFrame = t_maxNoCollisionFrame;

            safeMaxVelocity = t_safeMaxVelocity;
            safeAcceleration = t_safeAcceleration;
            rotationCorrectionThreshold = t_rotationCorrectionThreshold;

            ultrasonicSensorThreshold = t_ultrasonicSensorThreshold;

            minStandstillTimeObstacle = t_minStandstillTimeObstacle;

            dynamicCollisionAvoidance = t_dynamicCollisionAvoidance;
            offsetDrivingAxis = t_offsetDrivingAxis;
        }

        public override string ToString()
        {
            return string.Format("TruOS Parameters:" +
                "\n     pathMapImage: {0}" +
                "\n     realSizeMap: {1}" +
                "\n     OffsetMap: {2}" +
                "\n     maxVelocity: {3}" +
                "\n     iPRosMaster: {4}" +
                "\n     ipTruOS: {5}" +
                "\n     ipBosch: {6}" +
                "\n     footPrintRobot: {7}" +
                "\n     sizeRobot: {8}" +
                "\n     offsetLaser: {9}" +
                "\n     angleOffsetLaser: {10}" +
                "\n     angleOffsetLaserBackward: {11}" +
                "\n     checkCollision: {12}" +
                "\n     distanceThreshold: {13}" +
                "\n     rotationThreshold: {14}" +
                "\n     acceleration: {15}" +
                "\n     isInverted: {16}" +
                "\n     coefficientBraking: {17}" +
                "\n     secondLaser: {18}" +
                "\n     offsetSecondLaser: {19}" +
                "\n     angleOffsetSecondLaser: {20}" +
                "\n     smoothnessfactor: {21}" +
                "\n     maxAngularVelocity: {22}" +
                "\n     angularAcceleration: {23}" +
                "\n     TruOSOdometryTimeout: {24}" +
                "\n     maxOdometryVelocity: {25}" +
                "\n     TruOSOdometryMode: {26}" +
                "\n     getNewGoalDistance: {27}" +
                "\n     maxNoCollisionFrame: {28}" +
                "\n     safeMaxVelocity: {29}" +
                "\n     safeAcceleration: {30}" +
                "\n     rotationCorrectionThreshold: {31}" +
                "\n     ultrasonicSensorThreshold: {32}" +
                "\n     minStandstillTimeObstacle: {33}" +
                "\n     dynamicCollisionAvoidance: {34}" +
                "\n     offsetDrivingAxis: {35}",
                "",
                map.info.size,
                map.info.offset,
                maxVelocity,
                iPRosMaster,
                ipTruOS,
                ipBosch,
                footPrintRobot,
                sizeRobot,
                offsetLaser,
                angleOffsetLaser,
                angleOffsetLaserBackward,
                checkCollision,
                distanceThreshold,
                rotationThreshold,
                acceleration,
                isInverted,
                coefficientBraking,
                secondLaser,
                offsetSecondLaser,
                angleOffsetSecondLaser,
                smoothnessfactor,
                maxAngularVelocity,
                angularAcceleration,
                TruOSOdometryTimeout,
                maxOdometryVelocity,
                TruOSOdometryMode,
                getNewGoalDistance,
                maxNoCollisionFrame,
                safeMaxVelocity,
                safeAcceleration,
                rotationCorrectionThreshold,
                ultrasonicSensorThreshold.ToString("F3"),
                minStandstillTimeObstacle,
                dynamicCollisionAvoidance,
                offsetDrivingAxis);
        }

    }
}


[System.Serializable]
public class TruOSInformation
{
    public Vector2 robotPose;
    public Quaternion orientation;

    private int numberMessages = 100;
    public List<TruOSLogs> lastmessage;
    public TruOSMode aGVMode;

    public string mapNameBosch;
    public string mapNameTruOS;
    

    public TruOSNavigationStatus truOSNavigationStatus;
    public TruOSRecordingMapStatus truOSRecordingMapStatus;
    public string recordingMapName = "";
    public int sickFieldRegion_FrontLaser = 1;
    public int sickFieldRegion_BackLaser = 1;

    public List<Vector2> routeNavigation = new List<Vector2>();
    public List<Vector2> mapDynamicObstacles = new List<Vector2>();

    public List<Vector2> frontlaserPoints = new List<Vector2>();
    public List<Vector2> backlaserPoints = new List<Vector2>();


    public bool programIsRunning = false;
    public bool programIsPause = false;
    public string nameProgram;
    public string current_position_ID = "";

    public int BatteryValue = -1;

    public float lengthRobot = 1;
    public float widthRobot = 1;

    public float forwardFootPrint = 0;
    public float backwardFootPrint = 0;
    public float leftFootPrint = 0;
    public float rightFootPrint = 0;

    public bool lifterextended = false;
    //public MissionEntry currentMission;
    //public List<MissionEntry> missionQueue = new List<MissionEntry>();
    public bool idleMission = false;


    public TruOSInformation()
    {
        numberMessages = 20;
        lastmessage = new List<TruOSLogs>();
        aGVMode = TruOSMode.LoadingMap;
    }

    public void AddNewMessage(string t_title, string t_message, TruOSTypeMessage t_truOSTypeMessage)
    {
        TruOSLogs truOSLogs = new TruOSLogs(t_title, t_message, t_truOSTypeMessage);
        lastmessage.Insert(0, truOSLogs);
        if (lastmessage.Count > numberMessages)
        {
            lastmessage.RemoveAt(lastmessage.Count - 1);
        }
    }

    public void SetSettingRobot(Vector4 t_footprint, Vector2 t_sizeRobot)
    {
        lengthRobot = t_sizeRobot.x;
        widthRobot = t_sizeRobot.y;

        forwardFootPrint = t_footprint.x;
        backwardFootPrint = t_footprint.y;
        leftFootPrint = t_footprint.z;
        rightFootPrint = t_footprint.w;
    }

}

[System.Serializable]
public class TruOSLogs
{
    public string title = "";
    public string message = "";
    public TruOSTypeMessage truOSTypeMessage = TruOSTypeMessage.Information;
    public uint messageIndex;
    private static uint currentMessageIndex = 0;


    public TruOSLogs(string t_title, string t_message, TruOSTypeMessage t_truOSTypeMessage)
    {
        title = t_title;
        message = t_message;
        truOSTypeMessage = t_truOSTypeMessage;
        messageIndex = currentMessageIndex++;
    }

}

[System.Serializable]
public enum TruOSTypeMessage
{
    Information = 0,
    Warning = 1,
    Error = 2,
    Debug = 3
}

[System.Serializable]
public enum TruOSMode
{
    LoadingMap = 0,
    Ready = 1,
    ManualMovement = 2,
    Navigation = 3,
    EmergencyStop = 4,
    RecordingMap = 5,
    Collision = 6,
    Charging = 7,
    Standby = 8,
    Failed = 9,
    NoPathFound = 10
}

[System.Serializable]
public enum TruOSNavigationStatus
{
    NoOrder = 0,
    NewOrder = 1,
    Complete = 2,
    CancelOrder = 3,
    InvalidTarget = 4
}

public enum TruOSRecordingMapStatus
{
    Off = 0,
    Recording = 1,
    Error = 2,
    Complete = 3
}
