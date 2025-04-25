using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class AgvManualMove : MonoBehaviour
{
    public Joystick joystick;
    public float timeout = 5;
    public Toggle safetyToggle;
    public Toggle lifterToggle;
    public float timeOffsetDebug;
    public float minPingDebug;
    // Start is called before the first frame update
    public void StartManualMove()
    {
        gameObject.SetActive(true);
       
    }
    public long receiverDateTimeOffset = 0;
    public long minPingTime = long.MaxValue;
    private void OnEnable() {
        sw.Restart();
        Debug.Log("DATETIME " + DateTime.Now.ToString());

        safetyToggle.isOn = true;
        lifterToggle.isOn = false;
        receiverDateTimeOffset = 0;
        minPingTime = long.MaxValue;

    }
    System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
    private void Update() {
        
        if(joystick.inputValue != Vector2.zero) {
            sw.Restart();
        }

        StartCoroutine(SendManualMove());
        if (timeout > 0 && sw.ElapsedMilliseconds > (timeout * 1000)) {
            StopManualMove();
        }

        timeOffsetDebug = (float)TimeSpan.FromTicks(receiverDateTimeOffset).TotalSeconds;
        minPingDebug = (float)TimeSpan.FromTicks(minPingTime).TotalSeconds;
    }

    IEnumerator SendManualMove() {
        var manualMoveCmd = new ManualMoveCommand(receiverDateTimeOffset, new Vector2(Mathf.Sign(joystick.inputValue.y) * Mathf.Abs(Mathf.Pow(joystick.inputValue.y, 1)), -Mathf.Sign(joystick.inputValue.x) * Mathf.Abs(Mathf.Pow(joystick.inputValue.x, 1))), safetyToggle.isOn, lifterToggle.isOn );
        var startSendTime = DateTime.Now.Ticks;

        //yield return FleetClient.main.ManualMove(currentAgv, manualMoveCmd, out var webRequest);
        yield return AgvClient.main.ManualMove(manualMoveCmd, delegate(bool success, long remoteTicks) {
            if (success) {
                long pingTime = (DateTime.Now.Ticks - startSendTime);
                if (pingTime < minPingTime) {
                    minPingTime = pingTime;
                    receiverDateTimeOffset = remoteTicks - (pingTime / 2L + startSendTime);
                }//JsonUtility.FromJson<HttpResponse<long>>(webRequest.downloadHandler.text).result
                new DateTime();
            }
        });
    }

    //public IEnumerator SyncTime() {
    //    UnityWebRequest webRequest = UnityWebRequest.Get("http://" + agvInfo.ip + $"/ManualMove?moveCmd={System.Web.HttpUtility.UrlEncode(JsonUtility.ToJson(cmd))}");
    //    Debug.Log("http://" + currentAgv.ip + $"/ManualMove?moveCmd={System.Web.HttpUtility.UrlEncode(JsonUtility.ToJson(cmd))}");
    //    yield return webRequest.SendWebRequest();
    //}


    public void StopManualMove() {
        AgvClient.main.StartCoroutine(AgvClient.main.ManualMove(new ManualMoveCommand(receiverDateTimeOffset, Vector2.zero, safetyToggle.isOn,  lifterToggle.isOn ), null));
        gameObject.SetActive(false);
    }

    private void OnDisable() {
        StopManualMove();
    }
}
