#define MAP_TESTING

using System;
using System.IO;
using System.Linq;
using System.Threading;
using SeerApi;
using SeerApi.SeerMessages;
using UnityEngine;

#if !MAP_TESTING
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
#endif

public class SeerDriver : Driver, ILocalizationDriver, IBatteryDriver
{
    public SeerAgvApi api;
    [Configurable]
    public string ip;
    [Configurable]
    public LocalizationComponent localizationComponent;

    [RealtimeControll("Move", ValueDisplayType.Joystick, delayCutoff = 0.3f)]
    public Vector2 manualMove;

    private int batteryPercentage = 0;
    private bool batteryCharging;

    private bool mapping;
    private Thread recordingThread;
    private bool cancel;

    protected override void OnApplicationQuit()
    {
        api?.Disconnect();
        base.OnApplicationQuit();
        recordingThread?.Abort();
    }

    public override void Initialize()
    {
        base.Initialize();
        if (ownership == Ownership.Local)
        {
            api = new SeerAgvApi(ip);
#if !MAP_TESTING
            api.Connect();
#else
            Debug.Log("SEER: Map test mode. Loads map from file, cannot do anything else!");
#endif

            manualMove = new Vector2(float.NaN, float.NaN);
            StartAsyncRoutine(100, ControllThread);
        }
    }

    void ControllThread()
    {
#if MAP_TESTING
        // Without this, localizationComponent.root is sometimes to initialized. Race condition?
        Thread.Sleep(1);
#endif

        try
        {
            if (cancel)
            {
                cancel = false;
#if !MAP_TESTING
                api.CancelNavigation();
#endif
            }

            if (!float.IsNaN(manualMove.x) && !float.IsNaN(manualMove.y))
            {
                Debug.Log("Manual Move " + manualMove);
#if !MAP_TESTING
                api.OpenLoopMotion(manualMove.x, manualMove.y, 100);
#endif
                manualMove = new Vector2(float.NaN, float.NaN);
            }

#if !MAP_TESTING
            RobotBatteryStatus b = api.GetRobotBatteryStatus();
            batteryPercentage = Mathf.RoundToInt((float)b.BatteryLevel * 100);
            batteryCharging = b.Charging;

            RobotLocation l = api.GetAgvLocation();
            localizationComponent.position = new Vector3((float)l.X, 0, (float)l.Y);
            localizationComponent.rotation = Quaternion.Euler(new Vector3(0, -(float)l.Angle * Mathf.Rad2Deg, 0));
            localizationComponent.root.robotTransform.localPosition = localizationComponent.position;
            localizationComponent.root.robotTransform.localRotation = localizationComponent.rotation;
#else
            batteryPercentage = 69;
            batteryCharging = false;

            localizationComponent.position = new Vector3(6.0f, 0, -5.0f);
            localizationComponent.rotation = Quaternion.Euler(new Vector3(0, -1.7f * Mathf.Rad2Deg, 0));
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
        api.ExecuteTaskChain(name);
        TaskChainInfo info;
        do
        {
            Thread.Sleep(1000);
            info = api.GetTaskChainInfo(name);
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

    private void ImportMap(EnvironmentMap map, long recordingStart = 0)
    {
        Debug.Log("Import Map " + map.name);

#if !MAP_TESTING
        AgvInformation seerInfo = api.GetAgvInformation();
        SeerMap seeerMap = api.GetMap(seerInfo.CurrentMap);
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
            tex.SetPixels(Enumerable.Repeat(Color.white, bitmapSize.x * bitmapSize.y).ToArray());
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

            // TODO: Extract Positions from SeerMap and add to Environment as EnvironmentPositions

            EnvironmentObject[] eos = FindObjectsByType<EnvironmentImportedPosition>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var imported in eos)
            {
                EnvironmentManager.main.activeEnvironment.DeleteEnvironmentObject(imported);
            }

            foreach (AdvancedPoint point in seeerMap.AdvancedPointList)
            {
                Quaternion rot;
                if (point.Dir != null)
                {
                    rot = Quaternion.Euler(new(0, (float)point.Dir * Mathf.Rad2Deg, 0));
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
                                Debug.Log($"Could not imported point {point.InstanceName}");
                            }
                        });
            }

        }).WaitOne(10_000);
    }

    // from NavigationController.cs
    //[ExportFunction("MoveTo")]
    //public void MoveTo([ExportParameter("Target Position")] EnvironmentPosition environmentPosition/*, [ExportParameter("timeout", ExportParameter.DisplayType.Default, detail = true)] float timeout*/)
    //{
    //    MoveToCustom(new Transformation(environmentPosition.robotTransform.position, environmentPosition.robotTransform.rotation.eulerAngles)/*, timeout*/);
    //}

    [ExportFunction("Test")]
    public void MoveTo([ExportParameter("Target Position")] EnvironmentPosition environmentPosition/*, [ExportParameter("timeout", ExportParameter.DisplayType.Default, detail = true)] float timeout*/)
    {
        Debug.Log($"Hello {environmentPosition}");
    }

    void ILocalizationDriver.SetSeedPosition(Transformation seedTransformation)
    {
        Debug.Log($"HELLO {seedTransformation}");
        //throw new System.NotImplementedException();
    }

    BatteryChargeInfo IBatteryDriver.GetBatteryChargeInfo()
    {
        return new BatteryChargeInfo(batteryPercentage, batteryCharging);
    }

#if !MAP_TESTING
    /// <summary>
    /// Units are m and rad.
    /// </summary>
    /// <param name="x"></param>
    /// <param name="y"></param>
    /// <param name="angle"></param>
    /// <exception cref="Exception"></exception>
    [ExportFunction("GotoPosition")]
    public void GotoPosition(float x, float y, float angle)
    {
        AgvInformation information = api.GetAgvInformation();
        if (!CheckApiResponse(information, "GetAgvInformation"))
        {
            return;
        }

        RobotLocation location = api.GetAgvLocation();
        if (!CheckApiResponse(location, "GetAgvLocation"))
        {
            return;
        }

        //SeerMap map = api.GetMap(information.CurrentMap);
        //if (!CheckApiResponse(map, "GetMap"))
        //{
        //    return;
        //}
        //File.WriteAllText(@"C:\Users\Bjoern Schenke\tmp\origSeerMap.json", JsonConvert.SerializeObject(map));

        string mapJson = api.GetMapJson(information.CurrentMap);
        File.WriteAllText(@"C:\Users\Bjoern Schenke\tmp\origSeerMap.json", mapJson);

        JObject mapJo = JsonConvert.DeserializeObject<JObject>(mapJson);

        string jsonKey = "advancedPointList";
        if (mapJo != null && mapJo.ContainsKey(jsonKey))
        {
            // Create a temporary point from the goal position
            AdvancedPoint tempPoint = new()
            {
                ClassName = "LocationMark",
                InstanceName = "LM999999",
                Dir = 0,
                IgnoreDir = true,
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

            // Add temp point to current map
            JToken advancedListToken = mapJo[jsonKey];
            List<object> advancedListObjects = advancedListToken.ToObject<List<object>>();
            advancedListObjects.Add(tempPoint);
            mapJo[jsonKey] = JToken.FromObject(advancedListObjects);
            File.WriteAllText(@"C:\Users\Bjoern Schenke\tmp\modifiedSeerMap.json", JsonConvert.SerializeObject(mapJo));

            ApiResponse resp = api.UploadMapToAgv(JsonConvert.SerializeObject(mapJo), true);
            if (!CheckApiResponse(resp, "UploadMapToAgv"))
            {
                return;
            }

            // Start navigation and movement to temp point
            resp = api.PathNavigation(new(location.CurrentStation, tempPoint.InstanceName, angle));
            if (!CheckApiResponse(resp, "PathNavigation"))
            {
                return;
            }

            // Wait for movement to end
            RobotNavigationStatus navigationStatus = null;
            bool end = false;
            while (!end)
            {
                Thread.Sleep(100);
                navigationStatus = api.GetRobotNavigationStatus();
                if (!CheckApiResponse(navigationStatus, "GetRobotNavigationStatus"))
                {
                    break;
                }

                Debug.Log($"navigationStatus.TaskStatus: {navigationStatus.TaskStatus}");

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

            // Upload original map
            resp = api.UploadMapToAgv(mapJson, true);
            if (!CheckApiResponse(resp, "UploadMapToAgv"))
            {
                return;
            }

            switch (navigationStatus.TaskStatus)
            {
                case NavigationTaskStatus.Completed:
                    Debug.Log($"Move to position ({x}m,{y}m) {angle}rad finished");
                    break;
                case NavigationTaskStatus.Failed:
                    Debug.Log($"Move to position ({x}m,{y}m) {angle}rad failed");
                    break;
                case NavigationTaskStatus.Canceled:
                    Debug.Log($"Move to position ({x}m,{y}m) {angle}rad cancelled");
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

    public void ImportCurrentMap(EnvironmentMap map)
    {
        ImportMap(map);
    }
}
