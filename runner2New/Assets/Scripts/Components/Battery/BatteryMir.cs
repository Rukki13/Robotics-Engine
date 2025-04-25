using System.Collections;
using System.Collections.Generic;
using TruMirManager;
using UnityEngine;

public class BatteryMir : Battery
{
    protected override void UpdateValues() {
        batteryPercentage = Mathf.RoundToInt(MIRManager.main.battery_percentage);
    }

}
