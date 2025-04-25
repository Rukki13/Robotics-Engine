using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class EmergencyStopDevice : RobotDevice {
    public IEmergencyStopDriver emergencyStopDriver { get { return driver as IEmergencyStopDriver; } }

    public bool emergencyActive;
    [Configurable]
    public bool needsReset;

    public List<LightDevice> resetLights = new List<LightDevice>();
    public List<StatusLightDevice> statusLights = new List<StatusLightDevice>();
    [Configurable]
    public bool autoFindStatusLights;

    private void Update() {
        if (autoFindStatusLights) {
            statusLights = FindObjectsByType<StatusLightDevice>(FindObjectsSortMode.None).ToList();
        }

        if (emergencyActive) {
            for (int i = 0; i < statusLights.Count; i++) {
                statusLights[i].SetStatus("EmergencyStop", 999);
            }
        } else {
            for (int i = 0; i < statusLights.Count; i++) {
                statusLights[i].RemoveStatus("EmergencyStop", 999);
            }
        }
    }

}
public interface IEmergencyStopDriver : IDriver {
    
}

