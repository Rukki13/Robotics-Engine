using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

public class AgvInterface : MonoBehaviour {
    private static AgvInterface _main;
    public static AgvInterface main {
        get {
            if (_main == null) {
                _main = FindObjectOfType<AgvInterface>();
            }
            return _main;
        }
    }

    public DifferentialDrive differentialDrive;

    public List<IOPinInterface> ios = new List<IOPinInterface>();
    public StatusLedStrip mainLeds;
    public List<StatusLedStrip> additionalStatusLeds;
    public SafetyField safetyFront;
    public SafetyField safetyBack;

    public Battery battery;

    public LidarSensor sensorFront;
    public LidarSensor sensorBack;
    public float warningLightVelocity = 3;

    protected Color[] t_color = new Color[] {
        Color.white, // LoadingMap = 0,
        Color.green, // Ready = 1,
        Color.blue, // ManualMovement = 2,
        Color.cyan, // Navigation = 3,
        Color.red, // EmergencyStop = 4,
        Color.magenta , // RecordingMap = 5,
        new Color32(255 , 105, 180, 255), // Collision = 6,
        Color.yellow, // Charging = 7,
        Color.white,// Standby = 8,
        Color.red,// Failed = 9,
        new Color(0.5f, 0, 1),// NoPathFound = 10
        Color.white,
        Color.white,
        Color.white,
        Color.white,
    };
    bool setEmergencyStop;

    public SafetyState safetyState;

    TruOSMode preEmergencyStopMode;
    public bool emergencyStop { get { return _emergencyStop > 10; } }
    private int _emergencyStop;
    //public bool emergencyStop { get { return !ios[0].pinsIn[3] || !ios[0].pinsIn[4]; } }
    public bool collision { get { return ios.Count > 0 && !ios[0].pinsIn[6]; } }

    public List<WarningLight> warningLights = new List<WarningLight>();
    private bool warningLightsEnabled;
    public void Start() {
        StartCoroutine(ResetLightRoutine());
        //StartCoroutine(PreventOvercharge());
        //StartCoroutine(CheckCharging());
    }
    public int chargingMissionPercentage = 20;

    private void Awake() {
        _main = this;
    }

    public void SetStatusColor(Color color) {
        if(mainLeds != null) {
            mainLeds.statusColor0 = color;
        }
        for (int i = 0; i < additionalStatusLeds.Count; i++) {
            additionalStatusLeds[i].statusColor0 = color;
        }
    }

     List<object> warningLightTriggers = new List<object>();
    public void AddWarningLightTrigger(object trigger) {
        if (!warningLightTriggers.Contains(trigger)) {
            warningLightTriggers.Add(trigger);
        }

    }
    public void RemoveWarningLightTrigger(object trigger) {
        warningLightTriggers.Remove(trigger);
    }

    public void Update() {
        lock (manualMoveStopwatch) {
            if (manualMove && manualMoveStopwatch.ElapsedMilliseconds > 300) {
                manualMove = false;
                differentialDrive.SetTargetVelocity(0, 0);
            }
        }

        if (ios.Count > 0 && (!ios[0].pinsIn[3] || !ios[0].pinsIn[4])) {
            _emergencyStop++;
        } else {
            _emergencyStop = 0;
        }

       if(warningLightTriggers.Count > 0 || 
            (warningLightVelocity <= differentialDrive.targetLinear || warningLightVelocity <= differentialDrive.targetAngular) ||
            (safetyState == SafetyState.Narrow && (differentialDrive.targetLinear != 0 || differentialDrive.targetAngular != 0))) {
            if(!warningLightsEnabled) {
                for (int i = 0; i < warningLights.Count; i++) {
                    warningLights[i]?.Activate();
                }
            }
            mainLeds.warningLight = true;
            warningLightsEnabled = true;
        } else {
            if (warningLightsEnabled) {
                for (int i = 0; i < warningLights.Count; i++) {
                    warningLights[i]?.Deactivate();
                }
            }
            mainLeds.warningLight = false;
            warningLightsEnabled = false;
        }

        if (emergencyStop || collision) {
            setEmergencyStop = true;
            if (StartTruOS.main.truOSInformation.aGVMode != TruOSMode.EmergencyStop) {
                preEmergencyStopMode = StartTruOS.main.truOSInformation.aGVMode;
                StartTruOS.main.truOSInformation.aGVMode = TruOSMode.EmergencyStop;
            }

        } else {
            if (setEmergencyStop) {
                setEmergencyStop = false;
                StartTruOS.main.truOSInformation.aGVMode = preEmergencyStopMode;
            }
        }
        if (mainLeds != null) {
            mainLeds.emergencyStop = emergencyStop || collision;
        }
        if ((DateTime.Now - AgvInterface.main.sensorFront.lastDataUpdate).TotalSeconds > 0.5 ||
            (DateTime.Now - AgvInterface.main.sensorBack.lastDataUpdate).TotalSeconds > 0.5) {
            SetStatusColor(Mathf.Floor((float)DateTime.Now.TimeOfDay.TotalSeconds % 2) > 0 ? Color.black : Color.yellow);
        } else {

            if (manualMove) {
                SetStatusColor(Color.blue);
            } else if (Navigation.NavigationAgent.main.state.path != null && Navigation.NavigationAgent.main.state.path.status != NavigationStatus.None) {
                switch (Navigation.NavigationAgent.main.state.path.status) {
                    case NavigationStatus.Planning:
                        SetStatusColor(new Color(1, 0, 1));
                        break;
                    case NavigationStatus.Navigating:
                        SetStatusColor(Color.cyan);
                        break;
                    case NavigationStatus.NoPathFound:
                        SetStatusColor(new Color(1, 0, 1));
                        break;
                    default:
                        SetStatusColor(Color.green);
                        break;
                }
            } else if (battery.isCharging) {
                SetStatusColor(Color.yellow);
            } else {
                SetStatusColor(Color.green);
            }
            if (battery.isCharging && StartTruOS.main.truOSInformation.aGVMode != TruOSMode.EmergencyStop && StartTruOS.main.truOSInformation.aGVMode != TruOSMode.Collision) {
                mainLeds.showChargeProgress = true;
                mainLeds.chargeProgress = battery.batteryPercentage / 100.0f;
            } else {
                mainLeds.showChargeProgress = false;
            }
        }

        mainLeds.charge = battery.batteryPercentage / 100.0f;




        StartTruOS.main.truOSInformation.sickFieldRegion_FrontLaser = safetyState == SafetyState.Wide ? 1 : 0;
        if(ios.Count > 0) {
            ios[0].pinsOut[0] = safetyState == SafetyState.Narrow;
            if (shutdownCoroutine == null) {
                bool shutDownButton =false && ios[1].pinsIn[0];
                bool shutDownBatteryLow = (battery.batteryPercentage != -1 && battery.batteryPercentage <= 1) && !battery.isCharging;
                if (shutDownButton || shutDownBatteryLow) {
                    shutdownCoroutine = StartCoroutine(PowerOff(shutDownButton));
                }
            }
        }
       


       
    }

    Coroutine shutdownCoroutine;
    IEnumerator PowerOff(bool immediate = false) {
        var varta = battery as BatteryVarta;
        Debug.Log("Power Off");

        if (immediate) {
            mainLeds.shutdown = true;
            yield return new WaitForSecondsRealtime(5);
            varta.shutdown = true;
        } else {
            mainLeds.batteryLow = true;

            bool pingPong = false;

            for (int i = 0; i < 120; i++) {
                ios[1].pinsOut[2] = pingPong;
                pingPong = !pingPong;
                yield return new WaitForSecondsRealtime(1);
                if (battery.batteryPercentage > 1 || battery.isCharging == true) {
                    shutdownCoroutine = null;
                    mainLeds.batteryLow = false;
                    yield break;
                }
            }
            varta.shutdown = true;
        }
    }

    private bool startResetButtonNeeded = true;
    IEnumerator ResetLightRoutine() {
        bool pingPong = false;
        while (true) {
            if (emergencyStop || (startResetButtonNeeded && collision)) {
                ios[1].pinsOut[1] = pingPong;
                pingPong = !pingPong;
            } else {
                startResetButtonNeeded = false;
                ios[1].pinsOut[1] = false;
            }
            yield return new WaitForSecondsRealtime(0.5f);
        }
    }

    IEnumerator PreventOvercharge() {
        while (true) {
            yield return new WaitForSecondsRealtime(60);
            if (battery.isCharging && battery.batteryPercentage > 95) {
                 Navigation.NavigationAgent.main.MoveOnPath(new List<Vector2>() { Navigation.NavigationAgent.main.state.position, Navigation.NavigationAgent.main.state.forward * 0.1f + Navigation.NavigationAgent.main.state.position }, false);
            }
        }
    }

    


    public bool safetyTriggered { get { return safetyFront.triggered || safetyBack.triggered; } }


    public void setSafetyState(SafetyState safetyState) {
        this.safetyState = safetyState;
    }

    System.Diagnostics.Stopwatch manualMoveStopwatch = new System.Diagnostics.Stopwatch();
    bool manualMove = false;
    public void ManualMove(ManualMoveCommand cmd) {
        lock (manualMoveStopwatch) {
            manualMoveStopwatch.Restart();
            manualMove = true;
            differentialDrive.SetTargetVelocity(cmd.velocity.x, cmd.velocity.y);
            setSafetyState(cmd.safety ? SafetyState.Wide : SafetyState.Narrow);
            if (FindObjectOfType<HookModule>() != null) {
                 FindObjectOfType<HookModule>().SetHookNow(cmd.lifter);
            }
            //SetLifter(cmd.lifter);
        }
    }


}
