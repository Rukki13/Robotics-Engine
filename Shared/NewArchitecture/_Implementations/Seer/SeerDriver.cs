using System.Collections.Generic;
using UnityEngine;
using SeerApi;
using System.Threading;
using System;
using System.Linq;
using System.IO;
using Newtonsoft.Json;
using SeerApi.SeerMessages;

public class SeerDriver : Driver, ILocalizationDriver, IBatteryDriver
{

    public SeerAgvApi api;
    [Configurable]
    public string ip;
    [Configurable]
    public LocalizationComponent localizationComponent;

    public override void Initialize()
    {
        base.Initialize();
        if (ownership == Ownership.Local)
        {
#if !UNITY_EDITOR
        api = new SeerAgvApi(ip);
        api.Connect();
#endif
            StartAsyncRoutine(100, ControllThread);
        }

    }
    void ControllThread()
    {

        if (cancel)
        {
            cancel = false;
            api.CancelNavigation();
        }
        if (!float.IsNaN(manualMove.x) && !float.IsNaN(manualMove.y))
        {
            Debug.Log("Manual Move " + manualMove);

#if !UNITY_EDITOR

            api.OpenLoopMotion(manualMove.x, manualMove.y, 100);
#endif
            manualMove = new Vector2(float.NaN, float.NaN);
        }
#if !UNITY_EDITOR
        var b = api.GetRobotBatteryStatus();
        batteryPercentage = Mathf.RoundToInt((float)b.BatteryLevel * 100);
        batteryCharging = b.Charging;
#endif
        var l = api.GetAgvLocation();
        localizationComponent.position = new Vector3((float)l.X, 0, (float)l.Y);
        localizationComponent.rotation = Quaternion.Euler(new Vector3(0, -(float)l.Angle * Mathf.Rad2Deg, 0));
        localizationComponent.root.robotTransform.localPosition = localizationComponent.position;
        localizationComponent.root.robotTransform.localRotation = localizationComponent.rotation;


    }


    [RealtimeControll("Move", ValueDisplayType.Joystick, delayCutoff = 0.3f)]
    public Vector2 manualMove;

    [ExportFunction("PlayProgram")]
    public void PlayProgram(string name)
    {
#if !UNITY_EDITOR
        api.ExecuteTaskChain(name);
#endif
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

    }
    bool cancel;
    public override void StopExecution()
    {
        base.StopExecution();
        cancel = true;
    }
    Thread recordingThread;
    void ILocalizationDriver.StartMapping(EnvironmentMap map)
    {
        if (recordingThread == null)
        {
            mapping = true;
            recordingThread = new Thread(() => RecordingThread(map));
            recordingThread.Start();
        }
    }
    bool mapping;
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

            Debug.Log("Import Map " + map.name);
#if !UNITY_EDITOR

            var seeerMap = api.GetMap(map.name);
#else
            var seeerMap = JsonConvert.DeserializeObject<SeerApi.SeerMessages.SeerMap>(File.ReadAllText("C:/Users/baeum/Downloads/AI_xpress_map.json"));
#endif


            PlayerLoopActionManager.main.AddPlayerLoopAction(delegate ()
            {
                var min = new Vector2(Mathf.FloorToInt((float)seeerMap.Header.MinPos.X / 0.05f), Mathf.FloorToInt((float)seeerMap.Header.MinPos.Y / 0.05f)) * 0.05f;
                var max = new Vector2(Mathf.CeilToInt((float)seeerMap.Header.MaxPos.X / 0.05f), Mathf.CeilToInt((float)seeerMap.Header.MaxPos.Y / 0.05f)) * 0.05f;
                var size = max - min;
                var bitmapSize = Vector2Int.RoundToInt(size / 0.05f);
                var tex = new Texture2D(bitmapSize.x, bitmapSize.y);
                tex.SetPixels(Enumerable.Repeat(Color.white, bitmapSize.x * bitmapSize.y).ToArray());
                Vector2Int[] mapPoints = seeerMap.NormalPosList.Select(val => new Vector2((float)val.X, (float)val.Y) - min).Select(val => Vector2Int.RoundToInt(val / 0.05f)).ToArray();
                for (int i = 0; i < mapPoints.Length; i++)
                {
                    var mapPoint = mapPoints[i];
                    tex.SetPixel(mapPoint.x, mapPoint.y, Color.black);
                }
                tex.Apply();
                map.lastRecordingTime = recordingStart;

                map.size = new Vector2((float)tex.width * 0.05f, (float)tex.height * 0.05f);
                map.mapOrigin = -min;

                map.mapTexture = tex;
                map.Initialize();
                map.SetDirty();
            }).WaitOne(10_000);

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

    void ILocalizationDriver.SetSeedPosition(Transformation seedTransformation)
    {
        //throw new System.NotImplementedException();
    }

    protected override void OnApplicationQuit()
    {
        base.OnApplicationQuit();
        recordingThread?.Abort();
    }
    int batteryPercentage = 0;
    bool batteryCharging;
    BatteryChargeInfo IBatteryDriver.GetBatteryChargeInfo()
    {
        return new BatteryChargeInfo(batteryPercentage, batteryCharging);
    }

    /// <summary>
    /// Units are m and rad.
    /// </summary>
    /// <param name="x"></param>
    /// <param name="y"></param>
    /// <param name="angle"></param>
    /// <exception cref="Exception"></exception>
    private void GotoPosition(float x, float y, float angle)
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

        SeerMap map = api.GetMap(information.CurrentMap);
        if (!CheckApiResponse(map, "GetMap"))
        {
            return;
        }

        // Create a temporary point from the goal position
        AdvancedPoint tempPoint = new()
        {
            ClassName = "LocationMark",
            InstanceName = "LMTruTEMP",
            Dir = 0,
            IgnoreDir = true,
            Pos = new()
            {
                X = x,
                Y = y
            }
        };

        // Add temp point to current map
        map.AdvancedPointList.Add(tempPoint);
        ApiResponse resp = api.UploadMapToAgv(map, true);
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

        // Remove temp point again
        map.AdvancedPointList.Remove(tempPoint);
        resp = api.UploadMapToAgv(map, true);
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
}
