using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using UnityEngine;
using UnityEngine.Networking;

public class RealtimeControllUIManager : MonoBehaviour
{
    public static RealtimeControllUIManager main;
    public List<RealtimeControllUI> realtimeControlls = new List<RealtimeControllUI>();

    public List<ModuleRealtimeControll> cmds = new List<ModuleRealtimeControll>();

    public float timeOffsetDebug;
    public float minPingDebug;
    // Start is called before the first frame update
    
    public long receiverDateTimeOffset = 0;
    public long minPingTime = long.MaxValue;
    private void Awake() {
        main = this;
    }
    private void OnEnable() {
        cmds.Clear();
         receiverDateTimeOffset = 0;
        minPingTime = long.MaxValue;
    }
    private void Update() {
        if(cmds.Count > 0) {
            StartCoroutine(SendRealtimeControll(cmds.ToList()));
            cmds.Clear();
        }
        timeOffsetDebug = (float)TimeSpan.FromTicks(receiverDateTimeOffset).TotalSeconds;
        minPingDebug = (float)TimeSpan.FromTicks(minPingTime).TotalSeconds;
    }
    public void AddCommand(ModuleRealtimeControll cmd) {
        cmds.Add(cmd);
    }
    IEnumerator SendRealtimeControll(List<ModuleRealtimeControll> cmds) {
        var startSendTime = DateTime.Now.Ticks;
        yield return AgvClient.main.ModuleRealtimeControll(receiverDateTimeOffset, cmds, delegate(bool success, long remoteTicks) {
            if (success) {
                long pingTime = (DateTime.Now.Ticks - startSendTime);
                if (pingTime < minPingTime) {
                    minPingTime = pingTime;
                    receiverDateTimeOffset = remoteTicks - (pingTime / 2L + startSendTime);
                }
                new DateTime();
            }
        });

    }

  
}
