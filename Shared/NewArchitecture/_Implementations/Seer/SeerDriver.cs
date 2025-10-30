//#define MAP_TESTING

using System;
using System.Linq;
using System.Threading;
using SeerApi;
using SeerApi.SeerMessages;
using UnityEngine;
using System.IO;


#if !MAP_TESTING
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
#endif

public class SeerDriver : Driver, ILocalizationDriver, IBatteryDriver
{
    private SeerAgvApi _api;

    [Configurable]
    public string ip;

    [Configurable]
    public LocalizationComponent localizationComponent;

    [RealtimeControll("Move", ValueDisplayType.Joystick, delayCutoff = 0.3f)]
    public Vector2 manualMove;

    [RealtimeControll("Export Positions", ValueDisplayType.Default)]
    public Action exportPositions = null;

    [RealtimeControll("Start Export Positions", ValueDisplayType.None)]
    public bool StartExportPositions { set => _startExportPositions = value; }
    private bool _exportPositions = false;
    private bool _startExportPositions = false;

    private int batteryPercentage = 0;
    private bool batteryCharging;

    private bool mapping;
    private Thread recordingThread;
    private bool cancel;

    public readonly float angleCorrection = 90f;

    private string importExportId = string.Empty;
    [RealtimeControll("Start Import", ValueDisplayType.None)]
    public bool StartImport { set { _startImport = value; } }
    [RealtimeControll("Import Map", ValueDisplayType.Default)]
    public Action importMap = null;
    private bool _startImport = false;
    private bool _importMap = false;

    protected override void OnApplicationQuit()
    {
        _api?.Disconnect();
        base.OnApplicationQuit();
        recordingThread?.Abort();
    }

    protected override void Update()
    {
        base.Update();

        // Point export begin
        if (_exportPositions)
        {
            _exportPositions = false;
            if (ownership == Ownership.Remote)
            {
                AgvClient.main.StartCoroutine(AgvClient.main.RealtimeCommand(new RealtimeControllCommand<bool>(id, nameof(StartExportPositions), true)));
            }
            else
            {
                _startExportPositions = true;
            }
        }

        if (_startExportPositions)
        {
            _startExportPositions = false;
            ExportPathsAndPositions();
        }
        // Map import begin
        if (_importMap) {
            _importMap = false;
            if (ownership == Ownership.Remote) {
                AgvClient.main.StartCoroutine(AgvClient.main.RealtimeCommand(new RealtimeControllCommand<bool>(id, nameof(StartImport), true)));
            } else {
                _startImport = true;
            }
        }

        if (_startImport) {
            _startImport = false;
            ImportMap(FindAnyObjectByType<EnvironmentMap>());
        }
        // Point export done
    }

    public override void Initialize()
    {
        base.Initialize();
        if (ownership == Ownership.Local)
        {
            importMap = () => { _importMap = true; };

            _api = new SeerAgvApi(ip);
#if !MAP_TESTING
            _api.Connect();
            AgvInformation info = _api.GetAgvInformation();
            if (!CheckApiResponse(info, "GetAgvInformation"))
            {
                Debug.LogError($"Could not get SEER Information.");
                return;
            }
            importExportId = $"SEER {info.VehicleId}{info.Id}{info.Model}";
#else
            importExportIdString = "SEER AMB-0107107644SOF-300EU";
            Debug.Log("SEER: Map test mode. Loads map from file, cannot do anything else!");
#endif

            manualMove = new Vector2(float.NaN, float.NaN);
            StartAsyncRoutine(100, ControllThread);
        }
        else
        {
            exportPositions = () => { _exportPositions = true; };
        }
    }

    void ControllThread()
    {
#if MAP_TESTING
        // Without this, localizationComponent.root is sometimes not initialized. Race condition?
        Thread.Sleep(1);
#endif

        try
        {
            if (cancel)
            {
                cancel = false;
#if !MAP_TESTING
                _api.CancelNavigation();
#endif
            }

            if (!float.IsNaN(manualMove.x) && !float.IsNaN(manualMove.y))
            {
                Debug.Log("Manual Move " + manualMove);
#if !MAP_TESTING
                _api.OpenLoopMotion(manualMove.x, manualMove.y, 100);
#endif
                manualMove = new Vector2(float.NaN, float.NaN);
            }

#if !MAP_TESTING
            RobotBatteryStatus b = _api.GetRobotBatteryStatus();
            batteryPercentage = Mathf.RoundToInt((float)b.BatteryLevel * 100);
            batteryCharging = b.Charging;

            RobotLocation l = _api.GetAgvLocation();
            float angle = -(float)(l.Angle * Mathf.Rad2Deg);
            angle += angleCorrection;

            localizationComponent.position = new Vector3((float)l.X, 0, (float)l.Y);
            localizationComponent.rotation = Quaternion.Euler(new Vector3(0, angle, 0));
            localizationComponent.root.robotTransform.localPosition = localizationComponent.position;
            localizationComponent.root.robotTransform.localRotation = localizationComponent.rotation;
#else
            batteryPercentage = 69;
            batteryCharging = false;

            localizationComponent.position = new Vector3(-6.0f, 0, 5.0f);
            localizationComponent.rotation = Quaternion.Euler(new Vector3(0, 1.7f * Mathf.Rad2Deg, 0));
            localizationComponent.root.robotTransform.localPosition = localizationComponent.position;
            localizationComponent.root.robotTransform.localRotation = localizationComponent.rotation;
#endif
        }
        catch (Exception ex)
        {
            Debug.LogError($"RUST_screaming.mp3 {ex}");
        }
    }

    [ExportFunction("PlayProgram")]
    public void PlayProgram(string name)
    {
#if !MAP_TESTING
        _api.ExecuteTaskChain(name);
        TaskChainInfo info;
        do
        {
            Thread.Sleep(1000);
            info = _api.GetTaskChainInfo(name);
        } while (info.TasklistStatus.TaskListStatus < 4);

        if (info.TasklistStatus.TaskListStatus == 5)
        {
            throw new Exception("Task Failed");
        }
        if (info.TasklistStatus.TaskListStatus == 7)
        {
            throw new Exception("Task Overtime");
        }
#endif
    }

    public override void StopExecution()
    {
        base.StopExecution();
        cancel = true;
    }

    void ILocalizationDriver.StartMapping(EnvironmentMap map)
    {
        if (recordingThread == null)
        {
            mapping = true;
            recordingThread = new Thread(() => RecordingThread(map));
            recordingThread.Start();
        }
    }

    void ILocalizationDriver.StopMapping()
    {
        mapping = false;
    }

    public void RecordingThread(EnvironmentMap map)
    {
        try
        {
            Debug.Log("Start Mapping");
            // TODO: mapping
            long recordingStart = DateTime.Now.Ticks;

            while (mapping)
            {
                Thread.Sleep(100);
            }

            ImportMap(map, recordingStart);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
        finally
        {
            recordingThread = null;
        }
    }

    private void ExportPathsAndPositions()
    {
        Debug.Log($"Export Positions and Paths on map to Seer");

        JObject mapJo = GetMapJobject();

        EnvironmentPosition[] epos = FindObjectsByType<EnvironmentPosition>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        EnvironmentPath[] epat = FindObjectsByType<EnvironmentPath>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        //Dictionary<EnvironmentPosition, string> instanceNames = new();
        foreach (EnvironmentPosition pos in epos)
        {
            // Do not export positions that originally were imported.
            // Do not export positions twice.
            if ((pos is EnvironmentImportedPosition ipos && ipos.importSource == importExportId)
                || pos.WasExportedTo(importExportId))
            {
                continue;
            }

            AdvancedPoint ap = CreateAdvancedPoint(mapJo, pos);
            //instanceNames.Add(pos, ap.InstanceName);
            pos.SetExportData(importExportId, ap.InstanceName);
            AddPointToMapJobject(mapJo, ap);
        }

        foreach (EnvironmentPath path in epat)
        {
            if (path is EnvironmentImportedPath)
            {
                // Do not export paths that originally were imported.
                // TODO: Maybe differentiate with importSource.
                continue;
            }

            for (int i = 1; i < path.pathNodes.Count; i++)
            {
                EnvironmentPosition posStart = path.pathNodes[i - 1];
                EnvironmentPosition posEnd = path.pathNodes[i];

                string startName;
                string endName;

                if (posStart is EnvironmentImportedPosition eipStart && eipStart.importSource == importExportId)
                {
                    startName = eipStart.remoteName;
                }
                else
                {
                    //startName = instanceNames[posStart];
                    startName = posStart.exportData[importExportId];
                }

                if (posEnd is EnvironmentImportedPosition eipEnd && eipEnd.importSource == importExportId)
                {
                    endName = eipEnd.remoteName;
                }
                else
                {
                    //endName = instanceNames[posEnd];
                    endName = posEnd.exportData[importExportId];
                }

                AddCurveToMapJobject(mapJo, CreateAdvancedCurve(startName, posStart.position.x, posStart.position.y,
                    endName, posEnd.position.x, posEnd.position.y));
            }
        }

        ApiResponse resp = _api.UploadMapToAgv(JsonConvert.SerializeObject(mapJo), true);
        if (!CheckApiResponse(resp, "UploadMapToAgv"))
        {
            return;
        }
    }

    private void ImportMap(EnvironmentMap map, long recordingStart = 0)
    {
        Debug.Log("Import Map " + map.name);

#if !MAP_TESTING
        AgvInformation seerInfo = _api.GetAgvInformation();
        SeerMap seeerMap = _api.GetMap(seerInfo.CurrentMap);
#else
        string loadedJson = File.ReadAllText(@"D:\Stuff\Seer\maps\downloadedSeerMap.json");
        SeerMap seeerMap = api.DeserializeMap(loadedJson);
#endif

        PlayerLoopActionManager.main.AddPlayerLoopAction(delegate ()
        {
            Vector2 min = new Vector2(Mathf.FloorToInt((float)seeerMap.Header.MinPos.X / 0.05f), Mathf.FloorToInt((float)seeerMap.Header.MinPos.Y / 0.05f)) * 0.05f;
            Vector2 max = new Vector2(Mathf.CeilToInt((float)seeerMap.Header.MaxPos.X / 0.05f), Mathf.CeilToInt((float)seeerMap.Header.MaxPos.Y / 0.05f)) * 0.05f;
            Vector2 size = max - min;
            Vector2Int bitmapSize = Vector2Int.RoundToInt(size / 0.05f);
            Texture2D tex = new Texture2D(bitmapSize.x, bitmapSize.y);
            tex.SetPixels(Enumerable.Repeat(new Color(0.7f, 0.7f, 0.7f, 1), bitmapSize.x * bitmapSize.y).ToArray());
            Vector2Int[] mapPoints = seeerMap.NormalPosList.Select(val => new Vector2((float)val.X, (float)val.Y) - min).Select(val => Vector2Int.RoundToInt(val / 0.05f)).ToArray();
            for (int i = 0; i < mapPoints.Length; i++)
            {
                Vector2Int mapPoint = mapPoints[i];
                tex.SetPixel(mapPoint.x, mapPoint.y, Color.black);
            }
            tex.Apply();
            if (recordingStart != 0)
            {
                map.lastRecordingTime = recordingStart;
            }
            else
            {
                map.lastRecordingTime = seeerMap.CreateOn.DateTime.Ticks;
            }

            map.size = new Vector2((float)tex.width * 0.05f, (float)tex.height * 0.05f);
            map.mapOrigin = -min;

            map.mapTexture = tex;
            map.Initialize();
            map.SetDirty();


            EnvironmentImportedPosition[] eipos = FindObjectsByType<EnvironmentImportedPosition>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            EnvironmentImportedPath[] eipat = FindObjectsByType<EnvironmentImportedPath>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (EnvironmentImportedPosition imported in eipos)
            {
                if (imported.importSource == importExportId)
                {
                    EnvironmentManager.main.activeEnvironment.DeleteEnvironmentObject(imported);
                }
            }
            foreach (EnvironmentImportedPath imported in eipat)
            {
                if (imported.importSource == importExportId)
                {
                    EnvironmentManager.main.activeEnvironment.DeleteEnvironmentObject(imported);
                }
            }

            Dictionary<string, EnvironmentImportedPosition> importedPoints = new();
            foreach (AdvancedPoint point in seeerMap.AdvancedPointList)
            {
                Quaternion rot;
                // point.IgnoreDir defaults to false
                if (point.Dir != null && (point.IgnoreDir == null || !point.IgnoreDir.Value))
                {
                    float angle = -(float)(point.Dir * Mathf.Rad2Deg);
                    angle += angleCorrection;
                    rot = Quaternion.Euler(new(0, angle, 0));
                }
                else
                {
                    rot = Quaternion.identity;
                }

                EnvironmentObject result = EnvironmentManager.main.activeEnvironment.CreateEnvironmentObject(
                    typeof(EnvironmentImportedPosition), point.InstanceName, map,
                    new((float)point.Pos.X, 0, (float)point.Pos.Y), rot,
                    delegate (RobotEnvironment.EnvironmentCommit commit, bool success)
                    {
                        if (success)
                        {
                            Debug.Log($"Imported point {point.InstanceName}");
                        }
                        else
                        {
                            Debug.Log($"Could not import point {point.InstanceName}");
                        }
                    });
                EnvironmentImportedPosition eip = result as EnvironmentImportedPosition;
                eip.importSource = importExportId;
                eip.remoteName = point.InstanceName;
                eip.SetDirty();

                Debug.Log(eip);

                importedPoints.Add(point.InstanceName, eip);
            }

            foreach (AdvancedCurve curve in seeerMap.AdvancedCurveList)
            {
                if (curve.StartPos != null && curve.EndPos != null)
                {
                    if (importedPoints.ContainsKey(curve.StartPos.InstanceName) &&
                    importedPoints.ContainsKey(curve.EndPos.InstanceName))
                    {
                        // TODO: Bezier stuff. Currently curves are reduced to lines.
                        // Not sure how important, since Seer discourages the use of curved paths.

                        EnvironmentObject result = EnvironmentManager.main.activeEnvironment.CreateEnvironmentObject(
                            typeof(EnvironmentImportedPath), curve.InstanceName, map,
                            Vector3.zero, Quaternion.identity,
                            delegate (RobotEnvironment.EnvironmentCommit commit, bool success)
                            {
                                if (success)
                                {
                                    Debug.Log($"Imported curve {curve.InstanceName}");
                                }
                                else
                                {
                                    Debug.Log($"Could not import curve {curve.InstanceName}");
                                }
                            });

                        EnvironmentImportedPath path = result as EnvironmentImportedPath;
                        path.importSource = importExportId;
                        path.LineColorR = 0;
                        path.LineColorG = 190;
                        path.LineColorB = 255;
                        path.AddPathNode(importedPoints[curve.StartPos.InstanceName]);
                        path.AddPathNode(importedPoints[curve.EndPos.InstanceName]);
                    }
                    else
                    {
                        Debug.LogError($"Imported curve has start/end points that were not imported before: {JsonConvert.SerializeObject(curve)}");
                    }
                }
                else
                {
                    Debug.LogError($"Imported curve did not have start/end points: {JsonConvert.SerializeObject(curve)}");
                }
            }

        }).WaitOne(10_000);
    }

    // from NavigationController.cs
    [ExportFunction("MoveTo")]
    public void MoveTo([ExportParameter("Target Position")] EnvironmentPosition environmentPosition,
        [ExportParameter("Check Existence", ExportParameter.DisplayType.Default)] bool checkExistence /*, [ExportParameter("timeout", ExportParameter.DisplayType.Default, detail = true)] float timeout*/)
    {
        string remoteName;
        if (environmentPosition is EnvironmentImportedPosition eip && eip.importSource == importExportId)
        {
            remoteName = eip.remoteName;
        }
        else if (environmentPosition.WasExportedTo(importExportId))
        {
            remoteName = environmentPosition.exportData[importExportId];
        }
        else
        {
            throw new Exception($"Position {environmentPosition.name} not known to Seer.");
        }

        if (checkExistence)
        {
            AgvInformation information = _api.GetAgvInformation();
            if (!CheckApiResponse(information, "GetAgvInformation"))
            {
                return;
            }

            SeerMap map = _api.GetMap(information.CurrentMap);
            if (!CheckApiResponse(map, "GetMap"))
            {
                return;
            }

            if (map.AdvancedPointList.Select(val => val.InstanceName).Contains(remoteName))
            {
                throw new Exception($"Position {environmentPosition.name} not known to Seer.");
            }
        }

        RobotLocation location = _api.GetAgvLocation();
        if (!CheckApiResponse(location, "GetAgvLocation"))
        {
            return;
        }

        Debug.Log($"SEER: Starting navigation");
        ApiResponse resp = _api.PathNavigation(new(location.CurrentStation, environmentPosition.name));
        if (!CheckApiResponse(resp, "PathNavigation"))
        {
            return;
        }

        // Wait for movement to end
        RobotNavigationStatus navigationStatus = null;
        bool end = false;
        Thread.Sleep(150);
        while (!end)
        {
            Thread.Sleep(100);
            navigationStatus = _api.GetRobotNavigationStatus();
            if (!CheckApiResponse(navigationStatus, "GetRobotNavigationStatus"))
            {
                break;
            }

            Debug.Log($"SEER: navigationStatus.TaskStatus: {navigationStatus}");

            switch (navigationStatus.TaskStatus)
            {
                case NavigationTaskStatus.None:
                case NavigationTaskStatus.Waiting:
                case NavigationTaskStatus.Running:
                case NavigationTaskStatus.Suspended:
                    break;
                case NavigationTaskStatus.Completed:
                    end = true;
                    break;
                case NavigationTaskStatus.Failed:
                    end = true;
                    break;
                case NavigationTaskStatus.Canceled:
                    end = true;
                    break;
                default:
                    throw new Exception();
            }
        }

        Thread.Sleep(250);

        switch (navigationStatus.TaskStatus)
        {
            case NavigationTaskStatus.Completed:
                Debug.Log($"Move to position {environmentPosition.name} finished");
                break;
            case NavigationTaskStatus.Failed:
                Debug.Log($"Move to position {environmentPosition.name} failed");
                break;
            case NavigationTaskStatus.Canceled:
                Debug.Log($"Move to position {environmentPosition.name} cancelled");
                break;
        }
    }

    void ILocalizationDriver.SetSeedPosition(Transformation seedTransformation)
    {
        Debug.Log($"Seed position: {seedTransformation}");
        //throw new System.NotImplementedException();
    }

    BatteryChargeInfo IBatteryDriver.GetBatteryChargeInfo()
    {
        return new BatteryChargeInfo(batteryPercentage, batteryCharging);
    }

#if !MAP_TESTING
    private JObject GetMapJobject()
    {
        AgvInformation information = _api.GetAgvInformation();
        if (!CheckApiResponse(information, "GetAgvInformation"))
        {
            return null;
        }

        string mapJson = _api.GetMapJson(information.CurrentMap);
        if (string.IsNullOrEmpty(mapJson))
        {
            Debug.LogError("SEER: Could not get SEER map.");
            return null;
        }

        return JsonConvert.DeserializeObject<JObject>(mapJson);
    }

    // Instance name must be of the form "LM<integer>". I.e. LM5, LM333, LM42069.
    // Instance names must be unique.
    private string GetAvailableInstanceName(JObject mapJobject)
    {
        string jsonKeyPointList = "advancedPointList";
        if (mapJobject != null && mapJobject.ContainsKey(jsonKeyPointList))
        {
            JToken pointListToken = mapJobject[jsonKeyPointList];
            List<AdvancedPoint> pointListObjects = pointListToken.ToObject<List<AdvancedPoint>>();

            List<int> usedNames = new();
            foreach (AdvancedPoint ap in pointListObjects)
            {
                if (ap.InstanceName.StartsWith("LM"))
                {
                    if (int.TryParse(ap.InstanceName[2..], out int n))
                    {
                        usedNames.Add(n);
                    }
                }
            }

            List<int> bigNames = usedNames.FindAll(val => val >= 10000);
            if (bigNames.Count > 0)
            {
                return $"LM{bigNames.Max() + 1}";
            }
            else
            {
                return $"LM10000";
            }
        }
        else
        {
            throw new Exception("Bad map JObject for instance name search");
        }
    }

    private AdvancedPoint CreateAdvancedPoint(JObject mapJobject, EnvironmentPosition pos)
    {
        if (pos is EnvironmentImportedPosition eip)
        {
            return CreateAdvancedPoint(eip.remoteName, pos.position.x, pos.position.y, pos.rotation);
        }
        else
        {
            return CreateAdvancedPoint(mapJobject, pos.position.x, pos.position.y, pos.rotation);
        }
    }

    private AdvancedPoint CreateAdvancedPoint(JObject mapJobject, float x, float y, float angle)
    {
        return CreateAdvancedPoint(GetAvailableInstanceName(mapJobject), x, y, angle);
    }

    // Instance name must be of the form "LM<integer>". I.e. LM5, LM333, LM42069.
    // Instance names must be unique.
    private AdvancedPoint CreateAdvancedPoint(string instanceName, float x, float y, float angle)
    {
        return new()
        {
            ClassName = "LocationMark",
            InstanceName = instanceName,
            Dir = angle * Mathf.Deg2Rad,
            IgnoreDir = false,
            Pos = new()
            {
                X = x,
                Y = y
            },
            Property = new()
                {
                    new()
                    {
                        Key = "spin",
                        Type = "bool",
                        Value = "ZmFsc2U=",
                        BoolValue = false
                    }
                }
        };
    }

    private AdvancedCurve CreateAdvancedCurve(AdvancedPoint start, AdvancedPoint end)
    {
        return CreateAdvancedCurve(start.InstanceName, start.Pos.X, start.Pos.Y, end.InstanceName, end.Pos.X, end.Pos.Y);
    }

    private AdvancedCurve CreateAdvancedCurve(string startInstanceName,
                                              double startX,
                                              double startY,
                                              string endInstanceName,
                                              double endX,
                                              double endY)
    {
        return new()
        {
            ClassName = "StraightPath",
            InstanceName = $"{startInstanceName}-{endInstanceName}",
            StartPos = new()
            {
                InstanceName = startInstanceName,
                Pos = new Pos
                {
                    X = startX,
                    Y = startY
                }
            },
            EndPos = new()
            {
                InstanceName = endInstanceName,
                Pos = new()
                {
                    X = endX,
                    Y = endY
                }
            },
            Property = new(){
                        new()
                        {
                            Key = "direction",
                            Type = "int",
                            Value = "MQ==",
                            Int32Value = 1
                        },
                                    new()
                        {
                            Key = "movestyle",
                            Type = "int",
                            Value = "MA==",
                            Int32Value = 0
                        }
                }
        };
    }

    private void AddPointToMapJobject(JObject mapJobject, AdvancedPoint point)
    {
        string jsonKeyPointList = "advancedPointList";
        if (mapJobject != null && mapJobject.ContainsKey(jsonKeyPointList))
        {
            JToken pointListToken = mapJobject[jsonKeyPointList];
            List<object> pointListObjects = pointListToken.ToObject<List<object>>();
            pointListObjects.Add(point);
            mapJobject[jsonKeyPointList] = JToken.FromObject(pointListObjects);
        }
    }

    private void AddCurveToMapJobject(JObject mapJobject, AdvancedCurve curve)
    {
        string jsonKeyCurveList = "advancedCurveList";
        if (mapJobject != null && mapJobject.ContainsKey(jsonKeyCurveList))
        {
            JToken curveListToken = mapJobject[jsonKeyCurveList];
            List<object> curveListObjects = curveListToken.ToObject<List<object>>();
            curveListObjects.Add(curve);
            mapJobject[jsonKeyCurveList] = JToken.FromObject(curveListObjects);
        }
    }

    /// <summary>
    /// Units are m and rad.
    /// </summary>
    /// <param name="x"></param>
    /// <param name="y"></param>
    /// <param name="angle"></param>
    /// <exception cref="Exception"></exception>
    [ExportFunction("GotoXY")]
    public void GotoXy(float x, float y, float angle)
    {
        RobotLocation location = _api.GetAgvLocation();
        if (!CheckApiResponse(location, "GetAgvLocation"))
        {
            return;
        }

        AgvInformation information = _api.GetAgvInformation();
        if (!CheckApiResponse(information, "GetAgvInformation"))
        {
            return;
        }

        string mapJson = _api.GetMapJson(information.CurrentMap);
        if (string.IsNullOrEmpty(mapJson))
        {
            Debug.LogError("SEER: Could not get SEER map.");
            return;
        }

        JObject mapJo = JsonConvert.DeserializeObject<JObject>(mapJson);
        SeerMap map = _api.DeserializeMap(mapJson);

        System.Random random = new();

        string jsonKeyPointList = "advancedPointList";
        string jsonKeyCurveList = "advancedCurveList";
        if (map != null && mapJo != null && mapJo.ContainsKey(jsonKeyPointList) && mapJo.ContainsKey(jsonKeyCurveList))
        {
            // Create a temporary point from the goal position
            AdvancedPoint tempPoint = CreateAdvancedPoint(mapJo, x, y, angle);

            // find closest existing node
            JToken pointListToken = mapJo[jsonKeyPointList];
            List<object> pointListObjects = pointListToken.ToObject<List<object>>();

            AdvancedPoint closest = null;
            float minDistance = float.MaxValue;
            foreach (object pointObject in pointListObjects)
            {
                AdvancedPoint point = (pointObject as JObject).ToObject<AdvancedPoint>();
                if (point != null)
                {
                    float distance = (new Vector2(x, y) - new Vector2((float)point.Pos.X, (float)point.Pos.Y)).sqrMagnitude;
                    if (distance < minDistance)
                    {
                        minDistance = distance;
                        closest = point;
                    }
                }
            }

            if (closest == null)
            {
                Debug.LogError($"SEER: No closest point found for navigation.");
                return;
            }

            AdvancedCurve tempCurve = CreateAdvancedCurve(closest, tempPoint);

            AddPointToMapJobject(mapJo, tempPoint);
            AddCurveToMapJobject(mapJo, tempCurve);

            ApiResponse resp = _api.UploadMapToAgv(JsonConvert.SerializeObject(mapJo), true);
            if (!CheckApiResponse(resp, "UploadMapToAgv"))
            {
                return;
            }

            // Start navigation and movement to temp point
            Debug.Log($"SEER: Starting navigation");
            resp = _api.PathNavigation(new(location.CurrentStation, tempPoint.InstanceName));
            if (!CheckApiResponse(resp, "PathNavigation"))
            {
                return;
            }

            // Wait for movement to end
            RobotNavigationStatus navigationStatus = null;
            bool end = false;
            Thread.Sleep(150);
            while (!end)
            {
                Thread.Sleep(100);
                navigationStatus = _api.GetRobotNavigationStatus();
                if (!CheckApiResponse(navigationStatus, "GetRobotNavigationStatus"))
                {
                    break;
                }

                Debug.Log($"SEER: navigationStatus.TaskStatus: {navigationStatus}");

                switch (navigationStatus.TaskStatus)
                {
                    case NavigationTaskStatus.None:
                    case NavigationTaskStatus.Waiting:
                    case NavigationTaskStatus.Running:
                    case NavigationTaskStatus.Suspended:
                        break;
                    case NavigationTaskStatus.Completed:
                        end = true;
                        break;
                    case NavigationTaskStatus.Failed:
                        end = true;
                        break;
                    case NavigationTaskStatus.Canceled:
                        end = true;
                        break;
                    default:
                        throw new Exception();
                }
            }

            // Changing the map too quickly after navigation leads to a complaint by the Seer API.
            Thread.Sleep(250);

            // Upload original map
            resp = _api.UploadMapToAgv(mapJson, true);
            if (!CheckApiResponse(resp, "UploadMapToAgv"))
            {
                return;
            }

            switch (navigationStatus.TaskStatus)
            {
                case NavigationTaskStatus.Completed:
                    Debug.Log($"Move to position ({x}m,{y}m) {angle}° finished");
                    break;
                case NavigationTaskStatus.Failed:
                    Debug.Log($"Move to position ({x}m,{y}m) {angle}° failed");
                    break;
                case NavigationTaskStatus.Canceled:
                    Debug.Log($"Move to position ({x}m,{y}m) {angle}° cancelled");
                    break;
            }
        }
    }

    private bool CheckApiResponse(ApiResponse resp, string callerName)
    {
        if (resp.RetCode != 0)
        {
            Debug.LogError($"Seer API problem. {callerName} returned the error:" +
                $" {resp.RetCode}/{resp.ErrMsg}");
            return false;
        }
        else
        {
            return true;
        }
    }
#endif

}
