using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class IOEmergencyStopDriver : Driver, IEmergencyStopDriver
{
    [Configurable]
    public EmergencyStopDevice emergencyStopDevice;

    public List<EmergencyStopPin> pins = new List<EmergencyStopPin>();

    public class EmergencyStopPin {
        public InputPinAddress pin;
        public string message;
        public IOPinActivation activation;

        public bool IsTriggered { get { return pin.value ? activation == IOPinActivation.NormalyClosed : activation == IOPinActivation.NormalyOpen; } }
    }

    void Update() {
        //var errors = pins.Where(val => val.IsTriggered).Select(val => new RobotDevice.ComponentError("", val.message)).ToList();
        //if(errors.Count > 0) {
        //    emergencyStopDevice.state = RobotDevice.DeviceState.SwitchOnDisabled;
        //} else {
        //    emergencyStopDevice.state = RobotDevice.DeviceState.SwitchedOn;
        //}
        //emergencyStopDevice.errors = errors;
    }
}
