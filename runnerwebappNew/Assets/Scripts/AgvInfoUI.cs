using System.Collections.Generic;
using System.Linq;
using System;
using UnityEngine;
using UnityEngine.UI;

public class AgvInfoUI : MonoBehaviour
{
    public TMPro.TMP_Text nametext;
    public TMPro.TMP_Text status;
    public Image statusImg;
    public TMPro.TMP_Text map;
    public AgvInfo info;

    
    
    void Update() {
        nametext.text = AgvClient.main.agvInfo.name;

        if (statusImg != null) {
            switch (AgvClient.main.realtimeInfo.state) {
                case AgvState.Offline:
                    status.color = Color.gray;
                    statusImg.color = Color.gray;
                    break;
                case AgvState.Busy:
                case AgvState.Ready:
                    status.color = Color.green;
                    statusImg.color = Color.green;

                    break;
                case AgvState.Error:
                    status.color = Color.red;
                    statusImg.color = Color.red;
                    break;
                default:
                    break;
            }
        }

        status.text = AgvClient.main.realtimeInfo.state.ToString();

        if (map != null) {
            var mapId = AgvClient.main.realtimeInfo.mapId;
            try {
                map.text = mapId.Substring(0, mapId.Length - "825e274c404847ee85f6353d9b4de77b".Length);

            } catch (Exception e) {
                map.text = mapId;
                Debug.LogException(e);
            }
        }
    }
}
