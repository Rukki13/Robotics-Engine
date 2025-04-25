using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PositionPreview : MonoBehaviour
{
    public Transform agvRect;
    public Material agvIcon;
    public string agvId;
    public string stationName;
    public TMPro.TMP_Text stationNameText;
    // Start is called before the first frame update
    void Start()
    {
        StartCoroutine(UpdatePos());
        string parameters = Application.absoluteURL.Substring(Application.absoluteURL.IndexOf("?") + 1);
        string[] p = parameters.Split(new char[] { '&', '=' });
        for (int i = 0; i < p.Length; i++) {
            if (p[i] == "Station") {
                stationName = p[i + 1];
            }
        }
        stationNameText.text = "Station" + stationName;
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void TriggerChangeCart() {
        FleetClient.main.SetVariable("ChangeCart" + stationName, "true", delegate (bool success) {
            if (success) {
                GeneralPopup.main.Show($"Ok", $"Wagen wird bei der nächsten Gelegenheit ausgetauscht!", 4);
            } else {
                GeneralPopup.main.Show($"Fehler", $"Verbindung fehlgeschlagen.", 4);
            }
        });
    }

    IEnumerator UpdatePos() {
        while(true) {

            AgvRealtimeInfo realtimeInfo = null;
            yield return FleetClient.main.GetAgvRealtimeInfoAsync(agvId, delegate (AgvRealtimeInfo rInfo) {
                realtimeInfo = rInfo;
            });
            if (realtimeInfo == null || realtimeInfo.state == AgvState.Offline) {
                agvIcon.color = new Color(0.5f, 0.5f, 0.5f, 1);
            } else {
                Debug.Log(JsonUtility.ToJson(realtimeInfo));

                agvIcon.color = Color.red;



                agvRect.localPosition = realtimeInfo.mapPosition;
                agvRect.localRotation = Quaternion.Euler(new Vector3(0, 0, realtimeInfo.mapRotation));
            }
            yield return new WaitForSecondsRealtime(1);
        }
    }
}
