using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class IOEmergencyStopDriver : Driver, IEmergencyStopDriver
{
    [Configurable]
    public EmergencyStopDevice emergencyStopDevice;

    [Configurable]
    public InputPinAddress emergencyActive;

    [Configurable]
    public InputPinAddress emergencyStopButton;


    void Update() {
        emergencyStopDevice.emergencyActive = emergencyActive.value;
        emergencyStopDevice.emergencyButtonPressed = emergencyStopButton.value;
        //var errors = pins.Where(val => val.IsTriggered).Select(val => new RobotDevice.ComponentError("", val.message)).ToList();
        //if(errors.Count > 0) {
        //    emergencyStopDevice.state = RobotDevice.DeviceState.SwitchOnDisabled;
        //} else {
        //    emergencyStopDevice.state = RobotDevice.DeviceState.SwitchedOn;
        //}
        //emergencyStopDevice.errors = errors;
    }
}
