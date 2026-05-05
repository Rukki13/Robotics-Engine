using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using TruOS.Shared;
using UnityEngine;
[Serializable]
public class AMRPosition {
    public Vector2 position;
    public float rotation;
}
[Serializable]
public class AMRFootprint {
    public Vector2 size;
    public Vector2 offset;
}



public class AMRController : RobotController
{
    [Configurable]
    public BatteryDevice battery;
    [Configurable]
    public List<LidarDevice> lidars;
    [Configurable]
    public DriveController drive;
    [Configurable]
    public RobotBoundsController footprint;
    [Configurable]
    public LocalizationComponent localization;
   


    
    [ExportFunction("Charging", order = 1)]
    [RobotTooltip("Speed Multiplier", "Set the max speed of the AMR")]
    public void Charging(EnvironmentChargingStation chargingStation, [ExportParameter("Stop Charging at Battery Percentage", ExportParameter.DisplayType.Range, defaultValue = 80.0f)]float min, [ExportParameter("timeout", defaultValue = 1000.0f)]float timeout) {

        while (!battery.batteryCharge.charging) {
            robotTransform.FindComponentInChildren<NavigationDevice>().DockTo(chargingStation.marker, timeout);
            Thread.Sleep(10000);

            while (battery.batteryCharge.charging) {
                Thread.Sleep(1);

                if(battery.batteryCharge.percentage >= min) {
                    return;
                }
            }
        }
        


    }





}
