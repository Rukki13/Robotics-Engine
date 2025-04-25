using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ArmDevice : RobotDevice {

    public IArmDriver armDriver { get { return driver as IArmDriver; } }


    private void Update() {
    }

    [Configurable]
    public BatteryDevice battery;
    [Configurable]
    public List<LidarDevice> lidars;
    [Configurable]
    public DriveController drive;
    [Configurable]
    [Persistent]
    public Rect footprint;
    [Configurable]
    public LocalizationComponent localization;
    [Configurable]
    public InputPinAddress asdfasdf;


    [ExportFunction("MoveTo")]
    public IEnumerator MoveTo([ExportParameter("Position")] MapPosition position) {
        yield return null;
    }
    [ExportFunction("SetFootprint")]
    public IEnumerator SetFootprint([ExportParameter("Footprint")] AMRFootprint footprint) {
        yield return null;
    }

    [ExportFunction("JointMove")]
    public IEnumerator MoveJoints(float speed, float blend, [ExportParameter("")] List<ProgramFunction> jointPositions) {

        yield return null;
    }
}


public interface IArmDriver : IDriver {

}