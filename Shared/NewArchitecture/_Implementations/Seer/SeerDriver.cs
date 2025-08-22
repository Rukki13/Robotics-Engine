using System.Collections.Generic;
using UnityEngine;
using SeerApi;
using System.Threading;
using System;
using System.Linq;
using System.IO;
using Newtonsoft.Json;

public class SeerDriver : Driver, ILocalizationDriver {

    public SeerAgvApi api;
    [Configurable]
    public string ip;


    public override void Initialize() {
        base.Initialize();
#if !UNITY_EDITOR
        api = new SeerAgvApi(ip);
        api.Connect();
#endif
        StartAsyncRoutine(100, ControllThread);

    }
    void ControllThread() {
        if (!float.IsNaN(manualMove.x) && !float.IsNaN(manualMove.y)) {
            Debug.Log("Manual Move " + manualMove);
#if !UNITY_EDITOR

            api.OpenLoopMotion(manualMove.x, manualMove.y, 100);
#endif
        } 
    }
    

    [RealtimeControll("Move", ValueDisplayType.Joystick, delayCutoff = 0.3f)]
    public Vector2 manualMove;

    [ExportFunction("PlayProgram")]
    public void PlayProgram(string name) {
#if !UNITY_EDITOR
        api.ExecuteTaskChain(name);
#endif
    }
    Thread recordingThread;
    void ILocalizationDriver.StartMapping(EnvironmentMap map) {
        if (recordingThread == null) {
            mapping = true;
            recordingThread = new Thread(() => RecordingThread(map));
            recordingThread.Start();
        }
    }
    bool mapping;
    void ILocalizationDriver.StopMapping() {
        mapping = false;
    }

    public void RecordingThread(EnvironmentMap map) {
        try {
            Debug.Log("Start Mapping");
            long recordingStart = DateTime.Now.Ticks;

            while (mapping) {
                Thread.Sleep(100);
            }

            Debug.Log("Import Map " + map.name);
#if !UNITY_EDITOR

            var seeerMap = api.GetMap(map.name);
#else
            var seeerMap = JsonConvert.DeserializeObject<SeerApi.SeerMessages.SeerMap>(File.ReadAllText("C:/Users/baeum/Downloads/AI_xpress_map.json"));
#endif


            PlayerLoopActionManager.main.AddPlayerLoopAction(delegate () {
                var min = new Vector2(Mathf.FloorToInt((float)seeerMap.Header.MinPos.X / 0.05f), Mathf.FloorToInt((float)seeerMap.Header.MinPos.Y / 0.05f)) * 0.05f;
                var max = new Vector2(Mathf.CeilToInt((float)seeerMap.Header.MaxPos.X / 0.05f), Mathf.CeilToInt((float)seeerMap.Header.MaxPos.Y / 0.05f)) * 0.05f;
                var size = max - min;
                var bitmapSize = Vector2Int.RoundToInt(size / 0.05f);
                var tex = new Texture2D(bitmapSize.x, bitmapSize.y);
                tex.SetPixels(Enumerable.Repeat(Color.white, bitmapSize.x * bitmapSize.y).ToArray());
                Vector2Int[] mapPoints = seeerMap.NormalPosList.Select(val => new Vector2((float)val.X, (float)val.Y) - min).Select(val => Vector2Int.RoundToInt(val / 0.05f)).ToArray();
                for (int i = 0; i < mapPoints.Length; i++) {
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

        } catch(Exception e) {
            Debug.LogException(e);
        } finally {
            recordingThread = null;
        }

    }

    void ILocalizationDriver.SetSeedPosition(Transformation seedTransformation) {
        //throw new System.NotImplementedException();
    }

    protected override void OnApplicationQuit() {
        base.OnApplicationQuit();
        recordingThread?.Abort();
    }



}
