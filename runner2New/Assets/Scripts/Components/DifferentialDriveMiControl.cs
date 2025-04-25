using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

[Serializable]
public class MiControllPID {
    [Header("Vel/Pos PID")]
    public int kp;
    public int ki;
    public int kd;

    public ushort iLimit;
    public ushort kvff;
    public uint kaff;

    public ushort kixr;

    [Header("SVel PI")]
    public int skp;
    public int ski;
    public ushort skixr;

    [Header("Current PI")]
    public int ckp;
    public int cki;
}
public class DifferentialDriveMiControl : DifferentialDrive {
    public MiControl miControlRight;
    public MiControl miControlLeft;
    public MiControllPID pid;

    protected override void OnEnable() {
        base.OnEnable();
        


    }
    public bool debugSpin = false;
   
    public Vector2 debugSpinInput;

    IEnumerator DebugSpin() {
        SetTargetVelocity(debugSpinInput.x, debugSpinInput.y);
        yield return new WaitForSecondsRealtime(0.3f);
        SetTargetVelocity(0, 0);
    }
    public void Update() {
        if (debugSpin) {
            debugSpin = false;
            StartCoroutine(DebugSpin());
        }
        //RpmToVelocity(debugRpms.x, debugRpms.y, out linearCurrent, out angularCurrrent);
        //base.Update();
        if (setPidValues) {
            setPidValues = false;
            miControlLeft.SetPID(pid);
            miControlRight.SetPID(pid);
           
        }
        if (readPidValues) {
            readPidValues = false;
            miControlLeft.ReadPID();
            miControlRight.ReadPID();

        }
    }

    public bool DEBUG_TOGGLE;
    public bool setPidValues;
    public bool readPidValues;

    bool _initialized = false;

    public Vector2 debugRpms = new Vector2();
    public Vector2 debugSpeeds = new Vector2();
    public float debugReadSpeedTime = 0;
    public float debugReadSpeedMaxTime = 0;
    public int debugRequestDur;
    public AudioClip otherClip;


 
    CanSdoRequest<int> velR;
    CanSdoRequest<int> velL;

    System.Diagnostics.Stopwatch swR = System.Diagnostics.Stopwatch.StartNew();
    System.Diagnostics.Stopwatch swL = System.Diagnostics.Stopwatch.StartNew();

    protected override void SentTargetVelocity() {

        if (!_initialized) {
            _initialized = true;
            miControlLeft.InitializeMotor();
            miControlRight.InitializeMotor();
            
            miControlLeft.SetAcceleration((int)(VelocityToRpm(1)), 1000);
            miControlRight.SetAcceleration((int)(VelocityToRpm(1)), 1000);
            
            //miControlLeft.DisableMotor();
            //miControlRight.DisableMotor();
            //miControlLeft.EnableMotor();
            //miControlRight.EnableMotor();
            //miControlLeft.SetDeviceMode(MiControl.DEVMode.MODE_SVel);
            //miControlRight.SetDeviceMode(MiControl.DEVMode.MODE_SVel);
        }


        // if((DateTime.Now - AgvInterface.main.sensorFront.lastDataUpdate).TotalSeconds > 0.5 ||
        //    (DateTime.Now -  AgvInterface.main.sensorBack.lastDataUpdate).TotalSeconds > 0.5) {
        //     var requestR = miControlRight.SetTargetRpmAsync((int)0);
        //     var requestL = miControlLeft.SetTargetRpmAsync(-(int)0);
        // } else {



        var requestR = miControlRight.SetTargetRpmAsync((int)targetRpmRight);


        var requestL = miControlLeft.SetTargetRpmAsync(-(int)targetRpmLeft);
        //}


        miControlRight.UpdateStatus();
        if (miControlRight.status.HasFlag(MiControl.Status.STAT_Error)) {
            miControlRight.ClearError();
            miControlRight.UpdateErrorRegister();
            Debug.LogError("miControlRight" + miControlRight.error);
        } else {
            miControlRight.error = 0;
        }
        miControlLeft.UpdateStatus();
        if (miControlLeft.status.HasFlag(MiControl.Status.STAT_Error)) {
            miControlLeft.ClearError();
            miControlLeft.UpdateErrorRegister();
            Debug.LogError("miControlLeft" + miControlLeft.error);
        } else {
            miControlLeft.error = 0;
        }

        if (DEBUG_TOGGLE) {

        }

        //while (!requestL.done || !requestR.done) {
        //    System.Threading.Thread.Sleep(1);
        //}

        if(velR == null) {
            swR.Restart();
            velR = miControlRight.GetCurrentVelocity();
        } else if (velR.done) {
            if(velR.response != null) {
                try {
                    //Debug.Log("readvel R took " + swR.ElapsedMilliseconds);
                    actualVelR = velR.responseData;
                } catch (Exception e) {
                    Debug.LogException(e);
                }
            }
            velR = null;
        }
        if (velL == null) {
            swL.Restart();
            velL = miControlLeft.GetCurrentVelocity();
        } else if (velL.done) {
            if (velL.response != null) {
                try {
                    //Debug.Log("readvel L took " + swL.ElapsedMilliseconds);
                    actualVelL = -velL.responseData;
                }catch(Exception e) {
                    Debug.LogException(e);
                }
            }
            velL = null;
        }
        //RpmToVelocity(debugRpms.y, debugRpms.x, out float linear, out _);
        //AudioSource audio = GetComponent<AudioSource>();
        //if(linear > 0.9f) {
        //    if (!audio.isPlaying) {
        //        audio.Play();
        //    }
        //} else {
        //    if (audio.isPlaying) {
        //        audio.Stop();
        //    }
        //}
      
        //var sw = new System.Diagnostics.Stopwatch();
        //sw.Start();
        //var velRequestR = miControlRight.GetCurrentVelocity();
        //var velRequestL = miControlLeft.GetCurrentVelocity();
        //
        //
        //while (!velRequestR.done || !velRequestL.done) {
        //    System.Threading.Thread.Sleep(1);
        //}
        //debugRpms.y = -velRequestL.responseData;
        //debugRpms.x = velRequestR.responseData;
        //debugRequestDur = (int)sw.ElapsedMilliseconds;
        //debugReadSpeedTime = sw.ElapsedMilliseconds;
        //debugReadSpeedMaxTime = Mathf.Max(debugReadSpeedMaxTime, debugReadSpeedTime);






        //
        //Debug.Log("VelUpdate took " + sw.ElapsedMilliseconds + "ms");
        //portConfigured = true;
        //Fault = false;
        //
        ////SavePort(ser.PortName);
        //logger.Info($"Connected to port {ser.PortName}!");
        //
        //logger.Debug("Status after opening the port: ");
        //uint errorL = GpLW(0x3001, 0).DataAs<uint>();
        //uint errorR = GpRW(0x3001, 0).DataAs<uint>();
        //
        //logger.Trace($" Left motor error register: {errorL}");
        //logger.Trace($"Right motor error register: {errorR}");
        //
        //if (errorL != 0x0) {
        //    SendMotorCommand(MotorCommand.CMD_ClearError, Motor.Left);
        //    errorL = GpLW(0x3001, 0).DataAs<uint>();
        //    logger.Info($"Left motor error register after CMD_ClearError: {errorL}");
        //}
        //
        //if (errorR != 0x0) {
        //    SendMotorCommand(MotorCommand.CMD_ClearError, Motor.Right);
        //    errorR = GpRW(0x3001, 0).DataAs<uint>();
        //    logger.Info($"Right motor error register after CMD_ClearError: {errorR}");
        //}
        //
        //MiStatus? statusL = GetStatusBits(Motor.Left);
        //MiStatus? statusR = GetStatusBits(Motor.Right);
        //
        //logger.Trace($"Left motor status register:\n{statusL}");
        //logger.Trace($"Right motor status register:\n{statusR}");
        //
        //SpLW(0x3004, 0, 0, MiDatatype.u8); // disable motor 1
        //SpRW(0x3004, 0, 0, MiDatatype.u8); // disable motor 2
        //
        //SpLW(0x3003, 0x00, 3, MiDatatype.u8); // set device mode to 3 (MODE_Vel, Velocity mode with ramps)
        //SpRW(0x3003, 0x00, 3, MiDatatype.u8); // set device mode to 3 (MODE_Vel, Velocity mode with ramps)
        //
        //SpLW(0x3304, 0, 0x0300); // set source for speed commands to 0x3300
        //SpRW(0x3304, 0, 0x0300); // set source for speed commands to 0x3300
        //
        //SpLW(0x3300, 0, 0); // send motor 1 speed 0
        //SpRW(0x3300, 0, 0); // send motor 2 speed 0
        //
        //// Turn on encoder diagnostics
        //SpLW(0x3964, 0, 1, MiDatatype.u8);
        //SpRW(0x3964, 0, 1, MiDatatype.u8);
        //
        //// Blockage guarding (BG)
        //// BG config flags
        //SpLW(0x33C0, 0, 0, MiDatatype.u8);
        //SpRW(0x33C0, 0, 0, MiDatatype.u8);
        //
        //// BG low velocity
        //SpLW(0x33C0, 1, 100, MiDatatype.i32);
        //SpRW(0x33C0, 1, 100, MiDatatype.i32);
        //
        //// BG high velocity
        //SpLW(0x33C0, 2, 200, MiDatatype.i32);
        //SpRW(0x33C0, 2, 200, MiDatatype.i32);
        //
        //// BG time
        //SpLW(0x33C0, 3, 10, MiDatatype.u16);
        //SpRW(0x33C0, 3, 10, MiDatatype.u16);
        //
        //SpLW(0x3004, 0, 1, MiDatatype.u8); // enable motor 1
        //SpRW(0x3004, 0, 1, MiDatatype.u8); // enable motor 2
        //
        //logger.Info("Initial config done.");
        //
        //logger.Debug("Status after config: ");
        //statusL = GetStatusBits(Motor.Left);
        //statusR = GetStatusBits(Motor.Right);
        //
        //if (statusL != null) {
        //    if (!statusL.Value.Enabled) {
        //        logger.Warn($"Left motor not enabled after config (probably something is too close to a sensor, " +
        //        $"or the reset button has not been pressed since starting the AGV).");
        //        logger.Warn($"Left motor status register:\n{statusL}");
        //    } else {
        //        logger.Debug($"Left motor status register:\n{statusL}");
        //    }
        //} else {
        //    logger.Error($"Left motor no status.");
        //}
        //
        //if (statusR != null) {
        //    if (!statusR.Value.Enabled) {
        //        logger.Warn($"Right motor not enabled after config (probably something is too close to a sensor, " +
        //            $"or the reset button has not been pressed since starting the AGV).");
        //        logger.Warn($"Right motor status register:\n{statusR}");
        //    } else {
        //        logger.Debug($"Right motor status register:\n{statusR}");
        //    }
        //} else {
        //    logger.Error($"Right motor no status.");
        //}
    }
}
