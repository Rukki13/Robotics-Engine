using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEditor.PackageManager;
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
    [ExportVariable("Speed", read = true, write = false, order = 10)]
    public float speed;
    [Configurable]
    public LocalizationComponent localization;
    [Configurable]
    public InputPinAddress asdfasdf;


    [ExportFunction("MoveTo", order = 100)]
    public void MoveTo([ExportParameter("Position")] EnvironmentPosition position,
        [ExportParameter("Custom Position")] AMRPosition customPosition, 
        [ExportParameter("Define Custom Position", detail = true)] bool defineCustom) {
    }
    
    [ExportFunction("MoveTo2", order = 100)]
    public void MoveTo2([ExportParameter("Position")] EnvironmentPosition position) {
    }
   
    [ExportFunction("SetSeedPosition", order = 90)]
    public void SetSeedPosition([ExportParameter("Position")]AMRPosition position) {

    }
    [ExportFunction("SetMaxSpeed", order = 90)]
    [RobotTooltip("Max Speed", "Set the max speed of the AMR")]
    public void SetMaxSpeed([ExportParameter("Speed")] float speed) {
    }
    [ExportFunction("SetSpeedMultiplier", order = 90)]
    [RobotTooltip("Speed Multiplier", "Set the max speed of the AMR")]
    public void SetSpeedMultiplier([ExportParameter("Multiplier", ExportParameter.DisplayType.Range)] float multiplier) {

    }





}
