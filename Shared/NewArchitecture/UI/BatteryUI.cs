using System;
using UnityEngine;

public class BatteryUI : MonoBehaviour
{
    public TMPro.TMP_Text bateryPercentage;
    public UnityEngine.UI.Image batteryImage;
    public UnityEngine.UI.Image chargingImage;


    public BatteryDevice batDev;
    void Update() {


        if (batDev == null) {
            batDev = FindAnyObjectByType<BatteryDevice>();
            batteryImage.fillAmount = 0;
            bateryPercentage.text = "?";
        } else {
            bateryPercentage.text = batDev.batteryCharge.percentage + "%";
            batteryImage.color = batDev.batteryCharge.percentage  > 50 ? Color.green : batDev.batteryCharge.percentage > 20 ? Color.yellow : Color.red;
            batteryImage.fillAmount = Mathf.Max(0.2f, batDev.batteryCharge.percentage * 0.01f);
            chargingImage.enabled = batDev.batteryCharge.charging;
            if (batDev.batteryCharge.charging) {
                batteryImage.fillAmount = Mathf.Lerp(batteryImage.fillAmount - 0.1f, 1, (Time.time % 2) / 2);
            }
        }
    }
}
