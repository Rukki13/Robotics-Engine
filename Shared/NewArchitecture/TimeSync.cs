using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TimeSync : MonoBehaviour
{
    public SignalBar signalBar;
    public float timeOffsetDebug;
    public float minPingDebug;
    public DateTime lastSuccessfulPing;

    public float currentPing;
    private void Awake() {
        StartCoroutine(SyncClock());
        lastSuccessfulPing = DateTime.Now;
    }
    private void Update() {

        timeOffsetDebug = (float)TimeSpan.FromTicks(syncTimeOffset).TotalSeconds;
        minPingDebug = (float)TimeSpan.FromTicks(minPingTime).TotalSeconds;
        signalBar.currentSignal = 1 - Mathf.Log(currentPing + 1,2);

    }


    public static long syncTimeOffset = 0;
    public long minPingTime = long.MaxValue;

    IEnumerator SyncClock() {
        while (true) {
            yield return new WaitForSeconds(0.1f);
            long startSendTime = DateTime.Now.Ticks;
            yield return AgvClient.main.GetClock(delegate (bool success, long remoteTicks) {
                if (success) {
                    long pingTime = (DateTime.Now.Ticks - startSendTime);
                    currentPing = (float)TimeSpan.FromTicks(pingTime).TotalSeconds;
                    if (pingTime < minPingTime) {
                        minPingTime = pingTime;
                        syncTimeOffset = remoteTicks - (pingTime / 2L + startSendTime);
                    }
                    lastSuccessfulPing = DateTime.Now;
                } else {
                    currentPing = (float)(DateTime.Now - lastSuccessfulPing).TotalSeconds;
                }
            });
        }
    }

}
