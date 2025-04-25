using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

//public class GeneratingMap : MonoBehaviour {
//
//
//    private string mapFolder = "maps";
//    private string pathMapFolder = "";
//    private string editMapName = "_truos_editmap";
//    private string wallMapName = "_truos_wallmap";
//    private string infoWallMapName = "_truos_wallmap.txt";
//    private string fileNameInfoMaps = "mapInfo.txt";
//    public string pathInfoMaps = "mapInfo.txt";
//
//
//    private bool requestRecordNewMap = false;
//
//
//    private List<Vector2> mapPointPose = new List<Vector2>();
//
//
//    public SpriteRenderer spriteRenderer;
//
//
//    public string messageMapping = "";
//
//    public static GeneratingMap main;
//
//
//    public List<Map> maps = new List<Map>();
//
//    private void Awake()
//    {
//        main = this;
//        //if (!Directory.Exists(Application.persistentDataPath + "/Maps/")) {
//        //    Directory.CreateDirectory(Application.persistentDataPath + "/Maps/");
//        //}
//        //var mapPaths = Directory.GetFiles(Application.persistentDataPath + "/Maps/", "*.map");
//        //for (int i = 0; i < mapPaths.Length; i++) {
//        //    try {
//        //        var mapPath = mapPaths[i];
//        //        var mapString = File.ReadAllText(mapPath);
//        //        var map = JsonUtility.FromJson<Map>(mapString);
//        //        if (map.info.name != Path.GetFileNameWithoutExtension(mapPath)) {
//        //            throw new Exception("Map name does not match file name " + mapPath);
//        //        }
//        //        //map.mapGrid = new Texture2D(1, 1);
//        //        //map.mapGrid.LoadImage(System.Convert.FromBase64String(map.base64Map));
//        //        maps.Add(map);
//        //    } catch (Exception e) {
//        //        Debug.LogException(e);
//        //    }
//        //}
//    }
//
//    // Start is called before the first frame update
//    void Start()
//    {
//
//        
//
//
//        pathMapFolder = Application.persistentDataPath + "/" + mapFolder;
//        pathInfoMaps = Application.persistentDataPath + "/" + pathInfoMaps;
//        if (!Directory.Exists(pathMapFolder))
//        {
//            Directory.CreateDirectory(pathMapFolder);
//        }
//
//        if (StartTruOS.main.localizationMode)
//        {
//            //DriveConnection.main.AddActionToConfigDone(UpdateMapNamesOnBosch);
//            LocalizationBosch.main.NewMap += PrintMap;
//        }
//        tex = new Texture2D(sizeMapImage[1] * 2, sizeMapImage[3] * 2);
//        colorWightMap = tex.GetPixels32();
//        for (int jj = 0; jj < colorWightMap.Length; jj++)
//        {
//            colorWightMap[jj] = whitecolor;
//        }
//    }
//    
//    public void RequestRecordingMap(string t_mapid, string t_mapName)
//    {
//        mapName = t_mapName;
//        mapId = t_mapid;
//        requestRecordNewMap = true;
//
//    }
//
//    
//
//    private string currentNameRecording = "";
//    public string mapName = "testmap12";
//    public string mapId = "";
//    private bool stopRecording;
//    private bool cancelRecording;
//
//    private float timeoutSavingMap = 5000;
//
//    public MappingStatus mappingStatus;
//    public IEnumerator RecordingMap() {
//
//
//
//        mappingStatus = MappingStatus.Starting;
//        //DriveConnection.main.PublishStatusMessage(120);
//        StartTruOS.main.truOSInformation.aGVMode = TruOSMode.RecordingMap;
//        StartTruOS.main.truOSInformation.truOSRecordingMapStatus = TruOSRecordingMapStatus.Recording;
//        StartTruOS.main.truOSInformation.recordingMapName = mapId;
//        Debug.Log("MAPPING _ 1");
//
//        bool sucessStartRecording = false;
//        yield return Localization.main.OnStartRecordMap(mapId, delegate(bool _success) {
//            sucessStartRecording = _success;
//        });
//        if (sucessStartRecording) {
//            mappingStatus = MappingStatus.Recording;
//
//            yield return new WaitUntil(() => stopRecording || cancelRecording);
//            mappingStatus = MappingStatus.Processing;
//
//            bool successCreateMap = false;
//            yield return Localization.main.OnStopRecordingMap(mapName, mapId, delegate (Map newMap, bool _success) {
//                successCreateMap = _success;
//                if (successCreateMap) {
//                    this.newMap = newMap;
//                    MapManager.main.SaveMap(newMap);
//                }
//            });
//
//            if (successCreateMap) {
//                mappingStatus = MappingStatus.Done;
//                StartTruOS.main.truOSInformation.truOSRecordingMapStatus = TruOSRecordingMapStatus.Complete;
//            } else {
//                mappingStatus = MappingStatus.Failed;
//                StartTruOS.main.truOSInformation.truOSRecordingMapStatus = TruOSRecordingMapStatus.Error;
//            }
//
//
//        } else {
//            mappingStatus = MappingStatus.Failed;
//            StartTruOS.main.truOSInformation.truOSRecordingMapStatus = TruOSRecordingMapStatus.Error;
//        }
//
//
//
//        spriteRenderer.gameObject.SetActive(false);
//
//
//
//
//        StartTruOS.main.truOSInformation.aGVMode = TruOSMode.Ready;
//
//        if (mappingStatus != MappingStatus.Done &&
//            mappingStatus != MappingStatus.Failed) {
//            mappingStatus = MappingStatus.None;
//        }
//
//
//
//        yield break;
//
//
//       //{
//       //
//       //    mappingStatus = MappingStatus.Starting;
//       //    //DriveConnection.main.PublishStatusMessage(120);
//       //    StartTruOS.main.truOSInformation.aGVMode = TruOSMode.RecordingMap;
//       //    StartTruOS.main.truOSInformation.truOSRecordingMapStatus = TruOSRecordingMapStatus.Recording;
//       //    StartTruOS.main.truOSInformation.recordingMapName = mapId;
//       //    Debug.Log("MAPPING _ 1");
//       //
//       //    maketex = true;
//       //    cancelRecording = false;
//       //    bool recordedMap = false;
//       //    currentNameRecording = "testrecordingMap" + System.DateTime.Now.ToString("yyyy-MM-dd-HH-mm");
//       //
//       //    //if (DriveConnection.main.localizationType == DriveConnection.LocalizationType.Bosch) {
//       //    spriteRenderer.gameObject.SetActive(true);
//       //    //}
//       //
//       //
//       //    Debug.Log("MAPPING _ 2");
//       //
//       //
//       //    bool res = true;
//       //    // turn on recording
//       //    //if (DriveConnection.main.localizationType == DriveConnection.LocalizationType.Bosch) {
//       //    LocalizationManager.main.TurnOffRecordingMap();
//       //    yield return new WaitForSeconds(0.5f);
//       //    LocalizationManager.main.TurnOffLocalization();
//       //    yield return new WaitForSeconds(0.5f);
//       //    res = LocalizationManager.main.TurnOnRecordingMap(currentNameRecording);
//       //    //}
//       //
//       //    Debug.Log("MAPPING _ 3");
//       //
//       //    if (res) {
//       //        // if (DriveConnection.main.localizationType == DriveConnection.LocalizationType.Bosch) {
//       //        LocalizationManager.main.StartMapVisualization();
//       //        //}
//       //
//       //        Debug.Log("MAPPING _ 4");
//       //
//       //        mappingStatus = MappingStatus.Recording;
//       //
//       //        stopRecording = false;
//       //        yield return new WaitUntil(() => stopRecording || cancelRecording);
//       //
//       //        mappingStatus = MappingStatus.Processing;
//       //        Debug.Log("MAPPING _ 5");
//       //
//       //        //if (DriveConnection.main.localizationType == DriveConnection.LocalizationType.Bosch) {
//       //        while (!LocalizationManager.main.TurnOffRecordingMap()) {
//       //            LogManager.main.PublicLogManager("Cant turn off Map Recording. Retring...", 2);
//       //            yield return new WaitForSeconds(3);
//       //        }
//       //        LocalizationManager.main.StopReadingMapVisualization();
//       //        //LocalizationManager.main.StartMapProcessingVisualization();
//       //        //}
//       //        Debug.Log("MAPPING _ 6");
//       //
//       //
//       //
//       //        if (!cancelRecording) {
//       //            yield return new WaitForSeconds(1);
//       //            //if (DriveConnection.main.localizationType == DriveConnection.LocalizationType.Bosch)
//       //            res = LocalizationManager.main.SaveMapFromRecording(currentNameRecording, mapId);
//       //
//       //            Debug.Log("MAPPING _ 7");
//       //
//       //            if (res) {
//       //                Debug.Log("MAPPING _ 8");
//       //
//       //                float t_time = Time.time;
//       //                bool savedMap = false;
//       //                List<string> maplist = new List<string>();
//       //                while (Time.time - t_time < timeoutSavingMap) {
//       //                    //if (DriveConnection.main.localizationType == DriveConnection.LocalizationType.Bosch)
//       //                    maplist = LocalizationManager.main.GetMapListCleint();
//       //
//       //
//       //                    Debug.Log("maplist: " + maplist.Count);
//       //                    if (maplist.Contains(mapId)) {
//       //                        savedMap = true;
//       //                        break;
//       //                    }
//       //                    string s = "";
//       //                    foreach (var ss in maplist) {
//       //                        s += ss + "; ";
//       //                    }
//       //                    yield return new WaitForSeconds(3);
//       //                }
//       //                Debug.Log("MAPPING _ 9");
//       //
//       //
//       //                if (savedMap) {
//       //                    Debug.Log("MAPPING _ 10");
//       //
//       //                    //if (DriveConnection.main.localizationType == DriveConnection.LocalizationType.Bosch) {
//       //                    Debug.Log("MAPPING _ 11");
//       //
//       //                    LocalizationManager.main.DeleteRecordingFile(currentNameRecording);
//       //                    LocalizationManager.main.SendMapToServer(mapId);
//       //                    t_time = Time.time;
//       //                    savedMap = false;
//       //                    maplist = new List<string>();
//       //                    while (Time.time - t_time < timeoutSavingMap) {
//       //                        maplist = LocalizationManager.main.GetMapList();
//       //                        if (maplist.Contains(mapId)) {
//       //                            savedMap = true;
//       //                            break;
//       //                        }
//       //
//       //                        string s = "";
//       //                        foreach (var ss in maplist) {
//       //                            s += ss + "; ";
//       //                        }
//       //                        yield return new WaitForSeconds(3);
//       //                    }
//       //                    //}
//       //                    Debug.Log("MAPPING _ 12");
//       //
//       //                    if (savedMap) {
//       //                        Debug.Log("MAPPING _ 13");
//       //
//       //                        newMap = new Map();
//       //                        newMap.mapVersion = 2;
//       //                        newMap.info.id = mapId;
//       //                        newMap.info.name = mapName;
//       //
//       //                        var mapImage = LocalizationManager.main.GetMapImage(newMap.info.id, 1, 1);
//       //
//       //                        newMap.info.size = new Vector2((float)mapImage.cartesianWidth, (float)mapImage.cartesianHeight);
//       //                        newMap.info.offset = new Vector2((float)mapImage.mapImageOrigin.x, (float)mapImage.mapImageOrigin.y);
//       //                        newMap.info.resolution = new Vector2Int(Mathf.CeilToInt(newMap.info.size.x / 0.05f), Mathf.CeilToInt(newMap.info.size.y / 0.05f));
//       //                        mapImage = LocalizationManager.main.GetMapImage(newMap.info.id, (ulong)newMap.info.resolution.x, (ulong)newMap.info.resolution.y);
//       //                        Texture2D tex = new Texture2D(1, 1);
//       //                        tex.LoadImage(mapImage.imageData);
//       //                        tex.SetPixels(tex.GetPixels().Select(val => new Color(1 - val.r, 0, 0, 1)).ToArray());
//       //                        tex.Apply();
//       //
//       //                        newMap.SetMapTexture(tex);
//       //                        SaveMap(newMap);
//       //                        mappingStatus = MappingStatus.Done;
//       //
//       //
//       //                        //AgvServer.main.SendMapToServer(newMap);
//       //                        recordedMap = true;
//       //                        Debug.Log("MAPPING _ 14");
//       //
//       //
//       //                        //
//       //                        //if (DriveConnection.main.localizationType == DriveConnection.LocalizationType.Bosch) {
//       //                        //    res = LocalizationManager.main.ChangeActiveMap(mapName);
//       //                        //}
//       //                        //
//       //                        //
//       //                        //if (res)
//       //                        //{
//       //                        //    SaveBoschMapLocally(mapName, true);
//       //                        //
//       //                        //
//       //                        //}
//       //                    } else {
//       //                        mappingStatus = MappingStatus.Failed;
//       //                        LogManager.main.PublicLogManager("Failed to save map", 2);
//       //
//       //                    }
//       //                } else {
//       //                    string s = "";
//       //                    foreach (var ss in maplist) {
//       //                        s += ss + "; ";
//       //                    }
//       //                    messageMapping = "there is not a map with that name: " + s;
//       //                    LogManager.main.PublicLogManager(messageMapping, 2);
//       //                    mappingStatus = MappingStatus.Failed;
//       //                }
//       //            }
//       //
//       //            //if (DriveConnection.main.localizationType == DriveConnection.LocalizationType.Bosch) {
//       //            //    //LocalizationManager.main.StopMapProcessingVisualization();
//       //            //}
//       //        } else {
//       //            mappingStatus = MappingStatus.None;
//       //        }
//       //
//       //    } else {
//       //        mappingStatus = MappingStatus.Failed;
//       //        messageMapping = "Bosch could not start recording map!";
//       //        LogManager.main.PublicLogManager(messageMapping, 2);
//       //    }
//       //
//       //
//       //    if (recordedMap) {
//       //        StartTruOS.main.truOSInformation.truOSRecordingMapStatus = TruOSRecordingMapStatus.Complete;
//       //    } else {
//       //        StartTruOS.main.truOSInformation.truOSRecordingMapStatus = TruOSRecordingMapStatus.Error;
//       //    }
//       //    //DriveConnection.main.PublishStatusMessage(120);
//       //
//       //
//       //
//       //
//       //
//       //    //if (DriveConnection.main.localizationType == DriveConnection.LocalizationType.Bosch) {
//       //    spriteRenderer.gameObject.SetActive(false);
//       //    //}
//       //
//       //
//       //
//       //    //if (DriveConnection.main.localizationType == DriveConnection.LocalizationType.Bosch)
//       //    LocalizationManager.main.TurnOnLocalization();
//       //
//       //
//       //    StartTruOS.main.truOSInformation.aGVMode = TruOSMode.Ready;
//       //
//       //    if (mappingStatus != MappingStatus.Done &&
//       //        mappingStatus != MappingStatus.Failed) {
//       //        mappingStatus = MappingStatus.None;
//       //    }
//       //}
//    }
//    public Map newMap;
//
//    public Map GetRecordedMap() {
//        mappingStatus = MappingStatus.None;
//        return newMap;
//    }
//
//  
//
//    public void StopandSaveMap() 
//    {
//        stopRecording = true;
//    }
//
//    public void CancelRecording()
//    {
//        cancelRecording = true;
//        mappingStatus = MappingStatus.None;
//    }
//
//    public Texture2D tex;
//    private bool newMapData = false;
//
//    private IEnumerator GenerateMap()
//    {
//        float scale = 40;
//        int i = 0;
//        int j = 0;
//        int max_i = -1000;
//        int max_j = -1000;
//        int min_i = 1000;
//        int min_j = 1000;
//        List<int[]> points = new List<int[]>();
//        int[] indexPoint = new int[2] { 0, 0 };
//        Color b = Color.black;
//        foreach (var m in mapPointPose)
//        {
//            i = (int)(m.x * scale);
//            j = (int)(m.y * scale);
//            indexPoint = new int[2] { i, j };
//
//            if (i > max_i)
//                max_i = i;
//            else if (i < min_i)
//                min_i = i;
//
//            if (j > max_j)
//                max_j = j;
//            else if (j < min_j)
//                min_j = j;
//
//            //if (!points.Contains(indexPoint))
//            points.Add(indexPoint);
//        }
//        yield return new WaitForSeconds(1);
//        tex = new Texture2D(Mathf.Abs(max_i - min_i) + 1, Mathf.Abs(max_j - min_j) + 1);
//        foreach (var n in points)
//        {
//            tex.SetPixel(n[0] - min_i, n[1] - min_j, b);
//        }
//        tex.Apply();
//
//
//        Vector2 t_size = new Vector2(tex.width, tex.height) / scale;
//        Vector2 t_offset = new Vector2((float)min_i / scale, (float)min_j / scale);
//        var mapImage = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0, 0));
//        Vector3 t_center = new Vector3(t_size.x / 2 + t_offset.x, 0, t_size.y / 2 + t_offset.y);
//        spriteRenderer.transform.localScale = new Vector3(1, 1, 1);
//        spriteRenderer.sprite = mapImage;
//        Vector3 t_scaleImage = spriteRenderer.bounds.extents * 2;
//        spriteRenderer.transform.localScale = new Vector3(t_size.x / t_scaleImage.x,
//            t_size.y / t_scaleImage.z, 1);
//        spriteRenderer.transform.position = new Vector3(t_center.x - spriteRenderer.bounds.extents.x, -1,
//            t_center.z - spriteRenderer.bounds.extents.z);
//    }
//
//
//    bool maketex = true;
//    private float scaleMap = 10;
//    Color32 blackcolor = Color.black;
//    Color32 graycolor = new Color32(250, 250, 250, 255);
//    Color32 whitecolor = Color.white;
//    private float[] limitvaluesMap = new float[4] { 10000, 10000, -10000, -10000 };
//    private int countUpdateImageforApp = 0;
//    private Color32[] colorMap;
//    private Color32[] colorWightMap;
//    private int[] sizeMapImage = new int[4] { -1000, 1000, -1000, 1000 };
//    private IEnumerator GenerateMapV2()
//    {
//       
//        if (maketex)
//        {
//            tex = new Texture2D(sizeMapImage[1] * 2, sizeMapImage[3] * 2);
//            maketex = false;
//
//            tex.SetPixels32(colorWightMap);
//            colorMap = tex.GetPixels32();
//            yield return new WaitForSeconds(1);
//
//            Vector2 t_size = new Vector2(tex.width, tex.height) / scaleMap;
//            Vector2 t_offset = new Vector2((float)sizeMapImage[0] / scaleMap, (float)sizeMapImage[2] / scaleMap);
//            var mapImage = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0, 0));
//            Vector3 t_center = new Vector3(t_size.x / 2 + t_offset.x, 0, t_size.y / 2 + t_offset.y);
//            spriteRenderer.transform.localScale = new Vector3(1, 1, 1);
//            spriteRenderer.sprite = mapImage;
//            Vector3 t_scaleImage = spriteRenderer.bounds.extents * 2;
//            spriteRenderer.transform.localScale = new Vector3(t_size.x / t_scaleImage.x,
//                t_size.y / t_scaleImage.z, 1);
//            spriteRenderer.transform.position = new Vector3(t_center.x - spriteRenderer.bounds.extents.x, -1,
//                t_center.z - spriteRenderer.bounds.extents.z);
//        }
//
//        int indexi = 0;
//        int indexj = 0;
//
//        foreach (var m in mapPointPose)
//        {
//            indexi = (int)(m.x * scaleMap) - sizeMapImage[0];
//            indexj = (int)(m.y * scaleMap) - sizeMapImage[2];
//            if (indexi > 0 && indexj > 0 && indexi < sizeMapImage[1] * 2 && indexj < sizeMapImage[3] * 2)
//            {
//                if (colorMap[indexj * tex.width + indexi].r < 252)
//                {
//                    colorMap[indexj * tex.width + indexi] = blackcolor;
//                }
//                else
//                {
//                    colorMap[indexj * tex.width + indexi] = graycolor;
//                }
//            }
//                //tex.SetPixel(indexi, indexj, blackcolor);
//
//            if (indexi > limitvaluesMap[2])
//                limitvaluesMap[2] = indexi;
//            else if (indexi < limitvaluesMap[0])
//                limitvaluesMap[0] = indexi;
//
//            if (indexj > limitvaluesMap[3])
//                limitvaluesMap[3] = indexj;
//            else if (indexj < limitvaluesMap[1])
//                limitvaluesMap[1] = indexj;
//
//        }
//        yield return new WaitForSeconds(0.5f);
//        tex.SetPixels32(colorMap);
//        tex.Apply();
//
//        countUpdateImageforApp++;
//        if (countUpdateImageforApp < 100)
//        {
//            countUpdateImageforApp = 0;
//            yield return new WaitForSeconds(0.3f);
//            UpdateCurrentMap();
//        }
//
//    }
//
//    private Texture2D currentMap;
//    private MapData currentImage = new MapData();
//    private void UpdateCurrentMap()
//    {
//        currentMap = new Texture2D((int)Mathf.Abs(limitvaluesMap[2] - limitvaluesMap[0]) + 1, (int)Mathf.Abs(limitvaluesMap[3] - limitvaluesMap[1]) + 1);
//        var t_pi = tex.GetPixels((int)limitvaluesMap[0], (int)limitvaluesMap[1], currentMap.width, currentMap.height);
//        currentMap.SetPixels(t_pi);
//
//        currentImage.imageData = System.Convert.ToBase64String(currentMap.EncodeToPNG());
//        currentImage.realSizeMap = new Vector2(currentMap.width, currentMap.height) / scaleMap;
//        currentImage.offset = new Vector2((float)(limitvaluesMap[0] - 1000) / scaleMap, (float)(limitvaluesMap[1] - 1000) / scaleMap);
//
//    }
//
//    public void UpdateCurrentMap(byte[] t_img, Vector2 t_realSizeMap, Vector2 t_offset)
//    {
//        currentImage.imageData = System.Convert.ToBase64String(t_img);
//        currentImage.realSizeMap = t_realSizeMap;
//        currentImage.offset = t_offset;
//    }
//
//    public string GetCurrentMap()
//    {
//        return JsonUtility.ToJson(currentImage);
//    }
//
//    public void PrintMap(List<Vector2> t_scanPoints)
//    {
//        mapPointPose.Clear();
//        mapPointPose.AddRange(t_scanPoints);
//        newMapData = true;
//
//    }
//
//    public void PrintMap(ClientMapDatagram t_scanPoints)
//    {
//        mapPointPose.Clear();
//        mapPointPose.AddRange(t_scanPoints.MapPointPose);
//        newMapData = true;
//    }
//
//
//   
//
//    public void SaveWallMap(string t_mapNameBosch, byte[] mapData)
//    {
//        string pathwallMap = pathMapFolder + "/" + t_mapNameBosch + wallMapName + ".png";
//        if (File.Exists(pathwallMap))
//        {
//            File.Delete(pathwallMap);
//        }
//        File.WriteAllBytes(pathwallMap, mapData);
//    }
//
//    public void SaveInfoWallMap(string t_mapNameBosch, string infoData)
//    {
//        string pathinfowallMap = pathMapFolder + "/" + t_mapNameBosch + infoWallMapName;
//        if (File.Exists(pathinfowallMap))
//        {
//            File.Delete(pathinfowallMap);
//        }
//        File.WriteAllText(pathinfowallMap, infoData);
//    }
//
//    public string GetWallMap(string t_mapNameBosch)
//    {
//        //string pathwallMap = pathMapFolder + "/" + t_mapNameBosch + wallMapName + ".png";
//        //if (File.Exists(pathwallMap))
//        //{
//        //    var img = File.ReadAllBytes(pathwallMap);
//        //    return System.Convert.ToBase64String(img);
//        //}
//        string pathwallMap = pathMapFolder + "/" + t_mapNameBosch + wallMapName + ".png";
//        if (StartTruOS.main.parametersTruOS.map.info.id == t_mapNameBosch) {
//            return StartTruOS.main.parametersTruOS.map.base64Map;
//        } else {
//            var map = maps.Find(val => val.info.id == t_mapNameBosch);
//            if (map != null) {
//                return map.base64Map;
//            }
//        }
//        return "";
//    }
//
//    public string GetInfoWallMap(string t_mapNameBosch)
//    {
//        string pathwallMap = pathMapFolder + "/" + t_mapNameBosch + infoWallMapName;
//        if (File.Exists(pathwallMap))
//        {
//            var st = File.ReadAllText(pathwallMap);
//            return st;
//        }
//        return "";
//    }
//
//    public void UploadEditMap(string t_mapNameBosch, byte[] mapData)
//    {
//        UpdateMapNamesOnBosch();
//        if (MapNamesOnBosch.Contains(t_mapNameBosch))
//        {
//
//
//            string pathEditMap = pathMapFolder + "/" + t_mapNameBosch + editMapName + ".png";
//            if (File.Exists(pathEditMap))
//            {
//                File.Delete(pathEditMap);
//            }
//            File.WriteAllBytes(pathEditMap, mapData);
//
//            string pathBoschMap = pathMapFolder + "/" + t_mapNameBosch + ".png";
//            if (!File.Exists(pathBoschMap))
//            {
//                //SaveBoschMapLocally(t_mapNameBosch);
//            }
//        }
//        ChangeMap(t_mapNameBosch);
//    }
//    public void DeleteMap() {
//
//    }
//
//
//    //public string GetImageMap(string t_mapNameBosch, bool isEditmap)
//    //{
//    //    string pathEditMap = pathMapFolder + "/" + t_mapNameBosch + editMapName + ".png";
//    //    string pathBoschMap = pathMapFolder + "/" + t_mapNameBosch + ".png";
//    //    byte[] res = new byte[0];
//    //
//    //    if (isEditmap)
//    //    {
//    //        if (File.Exists(pathEditMap))
//    //        {
//    //            res = File.ReadAllBytes(pathEditMap);
//    //        }
//    //        else
//    //        {
//    //            isEditmap = false;
//    //            //string log = "there is not a edit map in TruOS.please use original one and edit it. mapName: " + t_mapNameBosch;
//    //            //LogManager.main.PublicLogManager(log, 1);
//    //        }
//    //    }
//    //    
//    //    if (!isEditmap)
//    //    {
//    //        if (File.Exists(pathBoschMap))
//    //        {
//    //            res = File.ReadAllBytes(pathBoschMap);
//    //        }
//    //        else
//    //        {
//    //            // save locally and send
//    //            SaveBoschMapLocally(t_mapNameBosch);
//    //            if (File.Exists(pathBoschMap))
//    //            {
//    //                res = File.ReadAllBytes(pathBoschMap);
//    //            }
//    //        }
//    //    }
//    //
//    //    StreamReader readermap = new StreamReader(pathInfoMaps);
//    //    string jsoninfoMap = readermap.ReadToEnd();
//    //    readermap.Close();
//    //    var infoMap = JsonUtility.FromJson<ListInfoMap>(jsoninfoMap);
//    //    int index = infoMap.infoMaps.FindIndex(x => x.mapName == t_mapNameBosch);
//    //    MapData t_mapData = new MapData();
//    //    t_mapData.imageData = System.Convert.ToBase64String(res);
//    //
//    //
//    //    if (index >= 0)
//    //    {
//    //        t_mapData.offset = infoMap.infoMaps[index].offset;
//    //        t_mapData.realSizeMap = infoMap.infoMaps[index].realSizeMap;
//    //    }
//    //    string json = JsonUtility.ToJson(t_mapData);
//    //
//    //    return json;
//    //
//    //}
//
//    public void SaveMap(Map map) {
//        lock (maps) {
//            int mapIndex = maps.FindIndex(val => val.info.id == map.info.id);
//            if (mapIndex != -1) {
//                maps[mapIndex] = map;
//            } else {
//                maps.Add(map);
//            }
//        }
//
//        if (!Directory.Exists(Application.persistentDataPath + "/Maps/")) {
//            Directory.CreateDirectory(Application.persistentDataPath + "/Maps/");
//        }
//        Debug.Log("Saving Map " + (Application.persistentDataPath + "/Maps/" + map.info.name + ".map"));
//
//        File.WriteAllText(Application.persistentDataPath + "/Maps/" + map.info.name + ".map", JsonUtility.ToJson(map));
//        File.WriteAllBytes(Application.persistentDataPath + "/Maps/" + map.info.name + ".png", System.Convert.FromBase64String(map.base64Map));
//
//    }
//
//    //public void SaveBoschMapLocally(string t_mapNameBosch, bool simpleClean = false)
//    //{
//    //    string pathImage = pathMapFolder + "/" + t_mapNameBosch + ".png";
//    //    if (File.Exists(pathImage))
//    //    {
//    //        File.Delete(pathImage);
//    //    }
//    //
//    //    if (DriveConnection.main.localizationType == DriveConnection.LocalizationType.Bosch)
//    //    {
//    //        var info = LocalizationManager.main.GetMapImage(t_mapNameBosch, 3000, 3000);
//    //
//    //        File.WriteAllBytes(pathImage, info.imageData);
//    //        AddNewMapintoMapInfo(t_mapNameBosch, new Vector2((float)info.mapImageOrigin.x, (float)info.mapImageOrigin.y),
//    //            new Vector2((float)info.cartesianWidth, (float)info.cartesianHeight));
//    //
//    //        string log = string.Format("map saved on the path: {0}, OffsetMap: ({1}, {2}), realSizeMap: ({3}, {4})",
//    //            pathImage, info.mapImageOrigin.x, info.mapImageOrigin.y, info.cartesianWidth, info.cartesianHeight);
//    //        LogManager.main.PublicLogManager(log, 3);
//    //
//    //        if (simpleClean)
//    //        {
//    //            SimpleCleaningMap(info.imageData, t_mapNameBosch);
//    //        }
//    //    }
//    //    else
//    //    {
//    //        ROSConfig.main.rosMapService.SetMapInfo(t_mapNameBosch, callback =>
//    //        {
//    //            imageDataFromROS = callback;
//    //            requestedImageFromROS = true;
//    //            simplecleanFromROS = simpleClean;
//    //            imageNameFromROS = t_mapNameBosch;
//    //        });
//    //    }
//    //}
//
//    private MapImage imageDataFromROS;
//    private string imageNameFromROS;
//    private bool simplecleanFromROS;
//    private bool requestedImageFromROS = false;
//    
//   //private void SaveImageFromROS()
//   //{
//   //    string pathImage = pathMapFolder + "/" + imageNameFromROS + ".png";
//   //
//   //    Texture2D t_txt = new Texture2D((int)imageDataFromROS.Width, (int)imageDataFromROS.Height);
//   //    var t_c = t_txt.GetPixels32();
//   //
//   //    for(int i =0; i < imageDataFromROS.imageData_s.Length; i++)
//   //    {
//   //        if (imageDataFromROS.imageData_s[i] > 0)
//   //        {
//   //            t_c[i] = Color.black;    
//   //        }
//   //        else
//   //            t_c[i] = Color.white;
//   //    }
//   //    t_txt.SetPixels32(t_c);
//   //    byte[] t_img = t_txt.EncodeToPNG();
//   //    File.WriteAllBytes(pathImage, t_img);
//   //
//   //    AddNewMapintoMapInfo(imageNameFromROS, new Vector2((float)imageDataFromROS.mapImageOrigin.x, (float)imageDataFromROS.mapImageOrigin.y),
//   //        new Vector2((float)imageDataFromROS.cartesianWidth, (float)imageDataFromROS.cartesianHeight));
//   //
//   //    string log = string.Format("map saved on the path: {0}, OffsetMap: ({1}, {2}), realSizeMap: ({3}, {4})",
//   //        pathImage, imageDataFromROS.mapImageOrigin.x, imageDataFromROS.mapImageOrigin.y, imageDataFromROS.cartesianWidth, imageDataFromROS.cartesianHeight);
//   //    LogManager.main.PublicLogManager(log, 3);
//   //
//   //    if (simplecleanFromROS)
//   //    {
//   //        SimpleCleaningMap(t_img, imageNameFromROS);
//   //    }
//   //}    
//
//
//    public void SimpleCleaningMap(byte[] t_img, string t_mapNameBosch)
//    {
//        Texture2D t_tex = new Texture2D(1, 1);
//        t_tex.LoadImage(t_img);
//        Color[] co = t_tex.GetPixels();
//
//        for (int i = 0; i < t_tex.height; i++)
//        {
//            for (int j = 0; j < t_tex.width; j++)
//            {
//
//                int index = j + i * t_tex.width;
//                if (co[index].b < 0.2 && co[index].g < 0.2 && co[index].r < 0.2 && co[index].a > 0.9f)
//                {
//                    t_tex.SetPixel(j, i, Color.black);
//                }
//                else
//                    t_tex.SetPixel(j, i, Color.white);
//
//            }
//        }
//        byte[] t_newimg = t_tex.EncodeToPNG();
//        string pathEditMap = pathMapFolder + "/" + t_mapNameBosch + editMapName + ".png";
//        File.WriteAllBytes(pathEditMap, t_newimg);
//
//    }
//
//    private bool requestingChangeMap = false;
//
//    private string requestingChangeMap_MapName = "";
//
//    private string requestingUploadMap_MapName = "";
//    private byte[] requestingUploadMapData;
//    public void RequestChangeMap(string t_mapNameBosch)
//    {
//        requestingChangeMap_MapName = t_mapNameBosch;
//        requestingChangeMap = true;
//    }
//
//    public IEnumerator ChangeMap(string t_mapNameBosch)
//    {
//        StartTruOS.main.truOSInformation.aGVMode = TruOSMode.LoadingMap;
//
//        Map map = maps.FirstOrDefault(val => val.info.id == t_mapNameBosch);
//
//        if(map != null) {
//            yield return StartTruOS.main.LoadMap(map);
//        } else {
//            LogManager.main.PublicLogManager("there is not information for this map in infoMap!", 2);
//        }
//
//        StartTruOS.main.truOSInformation.aGVMode = TruOSMode.Ready;
//
//
//
//        //string pathEditMap = pathMapFolder + "/" + t_mapNameBosch + editMapName + ".png";
//        //string pathBoschMap = pathMapFolder + "/" + t_mapNameBosch + ".png";
//        //string pathMap = pathEditMap;
//        //
//        //
//        //UpdateMapNamesOnBosch();
//        //bool haserror = true;
//        //if (MapNamesOnBosch.Contains(t_mapNameBosch))
//        //{
//        //    if (!File.Exists(pathEditMap))
//        //    {
//        //        pathMap = pathBoschMap;
//        //        if (!File.Exists(pathMap))
//        //        {
//        //            //SaveBoschMapLocally(t_mapNameBosch);
//        //        }
//        //    }
//        //    StreamReader readermap = new StreamReader(pathInfoMaps);
//        //    string jsoninfoMap = readermap.ReadToEnd();
//        //    readermap.Close();
//        //   // var infoMap = JsonUtility.FromJson<ListInfoMap>(jsoninfoMap);
//        //    int index = maps.FindIndex(x => x.info.id == t_mapNameBosch);
//        //    if (index >= 0) {
//        //        var map = maps[index];
//        //        if (DriveConnection.main.localizationType == DriveConnection.LocalizationType.Bosch)
//        //            LocalizationManager.main.ChangeActiveMap(map.info.id);
//        //
//        //
//        //        StartCoroutine(StartTruOS.main.LoadMap(map));
//        //        haserror = false;
//        //        // change the parameters truOS and restart
//        //        //StartTruOS.main.RestartTruOS("Load new map");
//        //        StartCoroutine(TurnOnOffLocalization());
//        //    } else {
//        //        string log = "there is not information for this map in infoMap!";
//        //        LogManager.main.PublicLogManager("there is not information for this map in infoMap!", 2);
//        //    }
//        //}
//        //else
//        //{
//        //    string log = "there is not map name on Bosch. map name:" + t_mapNameBosch;
//        //    LogManager.main.PublicLogManager(log, 2);
//        //
//        //}
//        //
//        //if (haserror)
//        //{
//        //    StartTruOS.main.truOSInformation.aGVMode = TruOSMode.Ready;
//        //}
//
//    }
//
//    //public IEnumerator TurnOnOffLocalization()
//    //{
//    //    //if (DriveConnection.main.localizationType == DriveConnection.LocalizationType.Bosch)
//    //    //{
//    //        try
//    //        {
//    //            LocalizationManager.main.TurnOffLocalization();
//    //        }
//    //        catch
//    //        {
//    //
//    //        }
//    //        yield return new WaitForSeconds(1);
//    //        try
//    //        {
//    //            LocalizationManager.main.TurnOnLocalization();
//    //        }
//    //        catch
//    //        {
//    //
//    //        }
//    //    //}
//    //
//    //}
//
//    //private IEnumerator ChangeMapROS(string t_name_map)
//    //{
//    //    ROSConfig.main.rosMapService.SwitchMapping(false);
//    //    yield return new WaitForSeconds(1);
//    //    ROSConfig.main.rosMapService.SwitchMap(t_name_map);
//    //}
//
//    public List<string> MapNamesOnBosch = new List<string>();
//
//    public void UpdateMapNamesOnBosch()
//    {
//        MapNamesOnBosch.Clear();
//        //if (DriveConnection.main.localizationType == DriveConnection.LocalizationType.Bosch)
//        //{
//            MapNamesOnBosch.AddRange(LocalizationBosch.main.GetMapList());
//            StartTruOS.main.truOSInformation.mapNameBosch = LocalizationBosch.main.GetNameActiveMap();
//        //}
//      
//
//    }
//
//   //private IEnumerator IEUpdateMapNamesOnBosch()
//   //{
//   //    if (!ROSConfig.main.rosIsConnected)
//   //    {
//   //        yield return new WaitForSeconds(5);
//   //    }
//   //
//   //    if (ROSConfig.main.rosIsConnected)
//   //    {
//   //        MapNamesOnBosch.AddRange(ROSConfig.main.rosMapService.ListMaps());
//   //        StartTruOS.main.truOSInformation.mapNameBosch = ROSConfig.main.rosMapService.CurrentMap();
//   //    }
//   //
//   //}
//
//
//
//    //public void AddNewMapintoMapInfo(string t_mapNameBosch, Vector2 t_offset, Vector2 t_realSizeMap)
//    //{
//    //    ListInfoMap infoMap = new ListInfoMap();
//    //    if (File.Exists(pathInfoMaps)) 
//    //    {
//    //        StreamReader readermap = new StreamReader(pathInfoMaps);
//    //        string jsoninfoMap = readermap.ReadToEnd();
//    //        readermap.Close();
//    //        infoMap = JsonUtility.FromJson<ListInfoMap>(jsoninfoMap);
//    //    }
//    //    infoMap.AddNewMap(t_mapNameBosch, t_offset, t_realSizeMap);
//    //
//    //    string json = JsonUtility.ToJson(infoMap);
//    //    if (File.Exists(pathInfoMaps))
//    //    {
//    //        File.Delete(pathInfoMaps);
//    //    }
//    //    StreamWriter writer = new StreamWriter(pathInfoMaps, true);
//    //    writer.WriteLine(json);
//    //    writer.Close();
//    //}
//
//
//    private void Update()
//    {
//        if (newMapData)
//        {
//            StartCoroutine(GenerateMapV2());
//            newMapData = false;
//        }
//
//        if (requestRecordNewMap)
//        {
//            StartCoroutine(RecordingMap());
//            requestRecordNewMap = false;
//        }
//
//        if (requestingChangeMap)
//        {
//            StartCoroutine(ChangeMap(requestingChangeMap_MapName));
//            requestingChangeMap = false;
//        }
//
//        //if (requestingUploadMap)
//        //{
//        //    UploadEditMap(requestingUploadMap_MapName, requestingUploadMapData);
//        //    requestingUploadMap = false;
//        //}
//
//       //if (requestedImageFromROS)
//       //{
//       //    requestedImageFromROS = false;
//       //    SaveImageFromROS();
//       //}
//
//        //if (dotest)
//        //{
//        //    SaveBoschMapLocally("most_of_basement");
//        //    //UpdateMapNamesOnBosch();
//        //    dotest = false;
//        //}
//
//    }
//
//   
//    public bool dotest;
//
//   // [System.Serializable]
//   // public class ListInfoMap
//   // {
//   //     public List<InfoMap> infoMaps;
//   //
//   //     public ListInfoMap()
//   //     {
//   //         infoMaps = new List<InfoMap>();
//   //     }
//   //
//   //     public void AddNewMap(string t_mapName, Vector2 t_offset, Vector2 t_realSizeMap)
//   //     {
//   //         int index = infoMaps.FindIndex(x => x.mapName == t_mapName);
//   //         if (index >= 0)
//   //         {
//   //             infoMaps[index].offset = t_offset;
//   //             infoMaps[index].realSizeMap = t_realSizeMap;
//   //         }
//   //         else
//   //         {
//   //             infoMaps.Add(new InfoMap()
//   //             {
//   //                 mapName = t_mapName,
//   //                 offset = t_offset,
//   //                 realSizeMap = t_realSizeMap
//   //             });
//   //         }
//   //     }
//   // }
//
//   //[System.Serializable]
//   //public class InfoMap
//   //{
//   //    public string mapName;
//   //    public Vector2 offset;
//   //    public Vector2 realSizeMap;     
//   //}
//
//
//    [System.Serializable]
//    public class MapData
//    {
//        public string imageData ="";
//        public Vector2 offset;
//        public Vector2 realSizeMap;
//    }
//
//   
//}
