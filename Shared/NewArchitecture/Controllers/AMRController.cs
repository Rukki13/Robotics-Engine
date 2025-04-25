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
    [Configurable] [Persistent] [ExportVariable("Footprint", read = true, write = false, order = 100)]
    public AMRFootprint footprint;
    [ExportVariable("Speed", read = true, write = false, order = 10)]
    public float speed;
    [Configurable]
    public LocalizationComponent localization;
    [Configurable]
    public InputPinAddress asdfasdf;


    [ExportFunction("MoveTo", order = 100)]
    public IEnumerator MoveTo([ExportParameter("Position")] EnvironmentPosition position,
        [ExportParameter("Custom Position")] AMRPosition customPosition, 
        [ExportParameter("Define Custom Position", detail = true)] bool defineCustom) {
        yield return null;
    }
    
    [ExportFunction("MoveTo2", order = 100)]
    public IEnumerator MoveTo2([ExportParameter("Position")] EnvironmentPosition position) {
        yield return null;
    }
    [ExportFunction("SetFootprint", order = 20)]
    public IEnumerator SetFootprint([ExportParameter("Footprint")] AMRFootprint footprint) {
        yield return null;
    }

    [ExportFunction("SetSeedPosition", order = 90)]
    public IEnumerator SetSeedPosition([ExportParameter("Position")]AMRPosition position) {

        yield return null;
    }
    [ExportFunction("SetMaxSpeed", order = 90)]
    [RobotTooltip("Max Speed", "Set the max speed of the AMR")]
    public IEnumerator SetMaxSpeed([ExportParameter("Speed")] float speed) {

        yield return null;
    }
    [ExportFunction("SetSpeedMultiplier", order = 90)]
    [RobotTooltip("Speed Multiplier", "Set the max speed of the AMR")]
    public IEnumerator SetSpeedMultiplier([ExportParameter("Multiplier", ExportParameter.DisplayType.Range)] float multiplier) {

        yield return null;
    }


}
