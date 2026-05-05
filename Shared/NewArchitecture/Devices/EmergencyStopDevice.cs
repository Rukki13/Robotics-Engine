using System.Collections.Generic;
using TruOS.Shared;
using UnityEngine;

public class EmergencyStopDevice : RobotDevice
{
    public IEmergencyStopDriver emergencyStopDriver { get { return driver as IEmergencyStopDriver; } }

    [Realtime(Realtime.RealtimeLevel.Always)]
    public bool emergencyActive;  // TODO: Put this in UI
    public bool emergencyButtonPressed;
    public bool needsReset;
    [Configurable]
    public List<LightDevice> resetLights = new List<LightDevice>();


    //public List<StatusLightDevice> statusLights = new List<StatusLightDevice>();
    //[Configurable]
    //public bool autoFindStatusLights;

    System.Diagnostics.Stopwatch blinkStopwatch = new System.Diagnostics.Stopwatch();
    public override void Initialize()
    {
        base.Initialize();
        needsReset = true;
        operationState = OperationState.Ready;
    }
    protected override void Update()
    {
        base.Update();

        if (emergencyButtonPressed)
        {
            needsReset = true;
        }
        if (!emergencyActive)
        {
            needsReset = false;
        }
        if (needsReset)
        {
            //blink reset button
            if (!blinkStopwatch.IsRunning)
            {
                blinkStopwatch.Restart();
            }
            for (int i = 0; i < resetLights.Count; i++)
            {
                int s = Mathf.RoundToInt((blinkStopwatch.ElapsedMilliseconds / 1000.0f) * 2);
                resetLights[i].SetColor((s % 2 == 0) ? Color.white : Color.black);
            }
        }
        else
        {
            blinkStopwatch.Stop();
            for (int i = 0; i < resetLights.Count; i++)
            {
                resetLights[i].SetColor(Color.black);
            }
        }

        //if (autoFindStatusLights) {
        //    statusLights = FindObjectsByType<StatusLightDevice>(FindObjectsSortMode.None).ToList();
        //}
        //
        //if (emergencyActive) {
        //    for (int i = 0; i < statusLights.Count; i++) {
        //        statusLights[i].SetStatus("EmergencyStop", 999);
        //    }
        //} else {
        //    for (int i = 0; i < statusLights.Count; i++) {
        //        statusLights[i].RemoveStatus("EmergencyStop", 999);
        //    }
        //}


    }

}
public interface IEmergencyStopDriver : IDriver
{

}

