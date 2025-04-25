using System;
using UnityEngine;

public class BatteryUI : MonoBehaviour
{
    public TMPro.TMP_Text bateryPercentage;
    public UnityEngine.UI.Image batteryImage;
    public UnityEngine.UI.Image chargingImage;

    void Update() {
        if (AgvClient.main.realtimeInfo.state == AgvState.Offline) {
            batteryImage.fillAmount = 0;
            bateryPercentage.text = "?";
        } else {
            bateryPercentage.text = AgvClient.main.realtimeInfo.batteryPercentage + "%";
            batteryImage.color = AgvClient.main.realtimeInfo.batteryPercentage > 50 ? Color.green : AgvClient.main.realtimeInfo.batteryPercentage > 20 ? Color.yellow : Color.red;
            batteryImage.fillAmount = Mathf.Max(0.2f, AgvClient.main.realtimeInfo.batteryPercentage * 0.01f);
            chargingImage.enabled = AgvClient.main.realtimeInfo.charging;
            if (AgvClient.main.realtimeInfo.charging) {
                batteryImage.fillAmount = Mathf.Lerp(batteryImage.fillAmount - 0.1f, 1, (Time.time % 2) / 2);
            }
        }
    }
}
