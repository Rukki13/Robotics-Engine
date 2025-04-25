using Newtonsoft.Json.Serialization;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;
using static CanSdoRequest;

public class BatteryVarta : Battery {
    public CanBusInterface canBus;
    public ushort nodeId;
    [LogParameter]
    public override bool isCharging { get { return statusRegister.charger.HasFlag(VartaStatusRegister.ChargerRegister.supply_conditions_ready); } }

    static readonly SDO<byte, Void> RemainingCapacity = new SDO<byte, Void>(0x2800, 0x04);
    //static readonly SDO<byte, Void> ChargerStatus = new SDO<byte, Void>(0x6080, 0x00);
    [LogParameter]
    public VartaStatusRegister statusRegister = new VartaStatusRegister();

    [Serializable]
    public class VartaStatusRegister : IPDOMapping {
        public InfoRegister info;
        public WarningRegister warning;
        public ErrorRegister error;
        public ChargerRegister charger;

        [Flags]
        public enum InfoRegister : ushort {
            Module_Empty = 1 << 0,
            Module_Almost_Empty = 1 << 1,
            Module_CHG_FET_Closed = 1 << 2,
            Module_DSG_FET_Closed = 1 << 3,
            Bypass_FET_On = 1 << 4,

            Module_Fully_Charged = 1 << 6,
        }

        [Flags]
        public enum WarningRegister : ushort {
            Low_Voltage = 1 << 0,
            Low_SOC = 1 << 1,
            Reserve_SOC = 1 << 2,
            Over_Undertemperature_Discharge = 1 << 3,
            Over_Undertemperature_Charge = 1 << 4,
            Max_Charge_Condition_Recuperation = 1 << 7,
            Can_Network_Failed = 1 << 11,
            Set_Deactivation_Enable = 1 << 12,
            Set_Node_ID_Process_Enable = 1 << 14,
            unknown = 1 << 15,
        }
        [Flags]
        public enum ErrorRegister : ushort {
            Lock_Flag_Discharge = 1 << 0,
            Lock_Flag_Charge = 1 << 1,
            Overcharge_Condition_Recuperation = 1 << 2,
            Shortcircuit_Charge_Alarm = 1 << 3,
            Shortcircuit_Discharge_Alarm = 1 << 4,
            Max_Voltage_Alarm = 1 << 5,
            Discharge_FET_Error = 1 << 6,
            Charge_FET_Error = 1 << 7,
            Max_Charge_Current_Alarm = 1 << 8,
            Max_Discharge_Current_Alarm = 1 << 9,
            Undercharge_Alarm = 1 << 10,
            Overcharge_Alarm = 1 << 11,
            Over_Undertemperature_Charge = 1 << 12,
            Over_Undertemperature_Discharge = 1 << 13,
            Module_Defect = 1 << 14,
            unknown = 1 << 15,
        }
        [Flags]
        public enum ChargerRegister : ushort {
            voltage_enable = 1 << 0,
            voltage_keep_power = 1 << 1,
            current_enable = 1 << 4,
            current_keep_power = 1 << 5,
            current_low_temp_range = 1 << 6,
            current_normal_temp_range = 1 << 7,
            current_high_temp_range = 1 << 8,
            max_charge_current_request = 1 << 10,
            max_charge_cell_voltage_request = 1 << 11,
            Master_set_charger_output_off = 1 << 12,
            FET_disable_temp_range_cells = 1 << 13,
            Master_charger_control_charging_ready = 1 << 14,
            supply_conditions_ready = 1 << 15,
        }



        public void SetData(byte[] data) {
            if (data.Length >= 8) {
                info = (InfoRegister)BitConverter.ToUInt16(data, 0);
                warning = (WarningRegister)BitConverter.ToUInt16(data, 2);
                error = (ErrorRegister)BitConverter.ToUInt16(data, 4);
                charger = (ChargerRegister)BitConverter.ToUInt16(data, 6);
            }
        }

        public override string ToString() {
            return info.ToString() + warning.ToString() + error.ToString() + charger.ToString();
        }
    }

    //public void LogBytesOfWriteMsg<R, W>(string msgname, ushort nodeId, SDO<R, W> sdo, W data, int timeout = 1000) {
    //    var debugRequest = new CanSdoRequest(nodeId, sdo.index, sdo.subIndex, CanSdoRequest.Access.Write, Conversion.GetBytes(data), timeout);
    //    Debug.Log("Debug Can-Message '" + msgname + "' (" + debugRequest.bytes.Length + ") : " + string.Join(" ", debugRequest.ToBytes().Select(val => val.ToString("X2"))));
    //}
    //public void LogBytesOfReadMsg<R, W>(string msgname, ushort nodeId, SDO<R, W> sdo, int timeout = 1000) {
    //    var debugRequest = new CanSdoRequest(nodeId, sdo.index, sdo.subIndex, CanSdoRequest.Access.Read, null, timeout);
    //    Debug.Log("Debug Can-Message '" + msgname + "' (" + debugRequest.bytes.Length + ") : " + string.Join(" ", debugRequest.ToBytes().Select(val => val.ToString("X2"))));
    //}
    //// Start is called before the first frame update
    void Start() {
        //LogWriteSDO(codeNumber, CodeNumber.EnableWritePermission);
        //LogWriteSDO(shutdownTimer, 60u);
        //LogWriteSDO(shutdownTimer, 600u);
        //LogWriteSDO(codeNumber, CodeNumber.SaveParameterPermanent);
        //LogReadSDO(shutdownTimer);
        canBus.RegisterPdoMapping(27, 3, statusRegister);
        //setConfigurationValues = true;
        //LogBytesOfWriteMsg("enable write", nodeId, codeNumber, CodeNumber.EnableWritePermission);
        //LogBytesOfWriteMsg("shutdown timer", nodeId, shutdownTimer, (uint)TimeSpan.FromDays(365).TotalSeconds);
        //LogBytesOfReadMsg("shutdowncurrent read", nodeId, shutdownCurrent);
        //LogBytesOfWriteMsg("save write", nodeId, codeNumber, CodeNumber.SaveParameterPermanent);
        
    }

    //// Update is called once per frame
    //void Update()
    //{
    //    
    //}
    public bool shutdown = false;
    public void Shutdown() {
        shutdown = true;
    }
    public readonly SDO<CodeNumber, CodeNumber> codeNumber = new SDO<CodeNumber, CodeNumber>(0x2010, 0x01);
    public readonly SDO<uint, uint> shutdownTimer = new SDO<uint, uint>(0x3f00, 0x04);
    public readonly SDO<uint, uint> keepPowerTimer = new SDO<uint, uint>(0x3d00, 0x0c);
    public readonly SDO<int, int> shutdownCurrent = new SDO<int, int>(0x3f00, 0x05);
    public readonly SDO<DeepSleepDeviceCommand, DeepSleepDeviceCommand> setDeepSleeDevice = new SDO<DeepSleepDeviceCommand, DeepSleepDeviceCommand>(0x2010, 0x09);
    public readonly SDO<uint, uint> chargerStandbytoOFFDelay = new SDO<uint, uint>(0x3f00, 0x09);
    
    //If you want to switch off a single battery you have to send the command 0x03F3 to object 0x2010 sub. 9
    public enum CodeNumber : ushort{
        EnableWritePermissionShutdownTimer = 0x0717,
        EnableWritePermissionKeepPowerTimer = 0x032f,
        SaveParameterPermanent = 0x1c2b,
    }
    public enum DeepSleepDeviceCommand : ushort {
        Shutdown = 0x03F3,
    }

    public bool setConfigurationValues;

    public int truPhysicsZero = 20;


    public bool DEBUGSetShutdownTimer = false;
    public int DEBUGTestShutdownTimerasdf = -1;
    public int realCapacity;

    bool logTimers = true;
    protected override void UpdateValues() {
        if (!canBus.ready) {
            return;
        }
        //if (DEBUGSetShutdownTimer) {
        //    _SetShutdownTimer(TimeSpan.FromMinutes(DEBUGTestShutdownTimerasdf));
        //}
        if (logTimers) {
            logTimers = false;
            Debug.Log("Shutdowntimer is: " + TimeSpan.FromSeconds(canBus.ReadSdo(nodeId, shutdownTimer)).ToString());
            Debug.Log("keeppowertimer is: " + TimeSpan.FromSeconds(canBus.ReadSdo(nodeId, new SDO<uint, uint>(0x3d00, 0x0c))).ToString());
        }

        realCapacity = canBus.ReadSdo(nodeId, RemainingCapacity);
        batteryPercentage = Mathf.Max(Mathf.RoundToInt((realCapacity - truPhysicsZero) / (float)((100.0f - truPhysicsZero) / 100.0f)), 1);
        //Keep power timer
        if (setConfigurationValues) {
            bool success = true;

            


            System.Threading.Thread.Sleep(1000);


            success &= canBus.WriteSdo(nodeId, codeNumber, CodeNumber.EnableWritePermissionKeepPowerTimer);
            success &= canBus.WriteSdo(nodeId, keepPowerTimer, (uint)TimeSpan.FromDays(31).TotalSeconds);
            success &= canBus.WriteSdo(nodeId, codeNumber, CodeNumber.SaveParameterPermanent);
            //success &= _SetShutdownTimer(TimeSpan.FromDays(365));


            //read read out keep power timer 



            //success &= canBus.WriteSdo(nodeId, codeNumber, CodeNumber.EnableWritePermission);
            //Debug.Log("Varta EnableWritePermission " + (success ? "success" : "failed"));
            //success &= canBus.WriteSdo(nodeId, chargerStandbytoOFFDelay, (uint)TimeSpan.FromDays(365).TotalSeconds);
            //Debug.Log("Varta chargerStandbytoOFFDelay " + (success ? "success" : "failed"));
            //success &= canBus.WriteSdo(nodeId, codeNumber, CodeNumber.SaveParameterPermanent);
            //Debug.Log("Varta SaveParameterPermanent " + (success ? "success" : "failed"));
            //canBus.WriteSdo(nodeId, new SDO<uint, uint>(0x3F00, 0x09), (uint)0xffff);



            //canBus.WriteSdo(nodeId, new SDO<uint, uint>(0x3F00, 0x09), (uint)0xffff);
            //System.Threading.Thread.Sleep(1000);
            //canBus.WriteSdo(nodeId, new SDO<uint, uint>(0x3d00, 0x0c), (uint)0xffff);

            //System.Threading.Thread.Sleep(1000);
            //canBus.WriteSdo(nodeId, new SDO<ushort, ushort>(0x2010, 0x01), (ushort)0x1c2b);


            //System.Threading.Thread.Sleep(1000);
            //canBus.WriteSdo(nodeId, new SDO<ushort, ushort>(0x2010, 0x01), (ushort)0x0717);
            //System.Threading.Thread.Sleep(1000);
            //canBus.WriteSdo(nodeId, new SDO<uint, uint>(0x3F00, 0x04), (uint)604800);
            //System.Threading.Thread.Sleep(1000);
            //canBus.WriteSdo(nodeId, new SDO<ushort, ushort>(0x2010, 0x01), (ushort)0x1c2b);


            if (success) {
                setConfigurationValues = false;
            }
        }
        if (shutdown) {
            canBus.WriteSdo(nodeId, setDeepSleeDevice, DeepSleepDeviceCommand.Shutdown);
        } 
        //if(newShutdownTimer != TimeSpan.Zero) {
        //    var s = newShutdownTimer;
        //    newShutdownTimer = TimeSpan.Zero;
        //    _SetShutdownTimer(s);
        //}
        //var chargi = canBus.ReadSdo(nodeId, ChargerStatus); ;
        //
        /// 0 255 0 0 255 0 on
        //Debug.Log("Charger Response " 
        //      + canBus.ReadSdo(nodeId, new SDO<byte, Void>(0x6001, 0x00)) + " "
        //      + canBus.ReadSdo(nodeId, new SDO<ushort, Void>(0x6070, 0x00)) + " "
        //      + canBus.ReadSdo(nodeId, new SDO<byte, Void>(0x6080, 0x00)) + " "
        //      + canBus.ReadSdo(nodeId, new SDO<byte, Void>(0x6081, 0x00)) + " "
        //      + canBus.ReadSdo(nodeId, new SDO<byte, Void>(0x6800, 0x00)) + " "
        //      + canBus.ReadSdo(nodeId, new SDO<byte, Void>(0x6801, 0x00)) + " "
        //      + canBus.ReadSdo(nodeId, new SDO<uint, Void>(0x6060, 0x00)) + " "
        //      + canBus.ReadSdo(nodeId, new SDO<byte, Void>(0x6880, 0x00)) + " "
        //      + canBus.ReadSdo(nodeId, new SDO<byte, Void>(0x6881, 0x00)) + " "
        //      
        //       );
        //isCharging = chargi != 0;
        //for (byte history = 1; history < 17; history++) {
        //    byte[] answer = canBus.CanOpenSdoRead(nodeId, new SDO<).Result;
        //    h += $"Error 0x{history:X2}: {(Error)answer[0]} \n";
        //}
    }

    TimeSpan newShutdownTimer = TimeSpan.Zero;
    public void SetShutdownTimer(TimeSpan timer) {
        newShutdownTimer = timer;
    }

    void LogReadSDO<R,W>(SDO<R,W> sdo) {
        Debug.Log("6234 " + BitConverter.ToString(new CanSdoRequest(nodeId, sdo.index, sdo.subIndex, CanSdoRequest.Access.Read, null, 0).ToBytes()).Replace("-", " "));
    }
    void LogWriteSDO<R, W>(SDO<R, W> sdo, W data) {
        Debug.Log("6234 " + BitConverter.ToString(new CanSdoRequest(nodeId, sdo.index, sdo.subIndex, CanSdoRequest.Access.Write, Conversion.GetBytes(data), 0).ToBytes()).Replace("-", " "));
    }
    public bool _SetShutdownTimer(TimeSpan timer) {
        
        // todo
        /*
    
    
        Charger Standby
    
        /TODO
        */
    
        bool success = true;
        Debug.Log("Shutdowntimer is: " + TimeSpan.FromSeconds(canBus.ReadSdo(nodeId, shutdownTimer)).ToString());
        Debug.Log("Varta set shutdown timer " + timer.ToString() + "...");
        try {
            uint totalSeconds = (uint)timer.TotalSeconds;
            totalSeconds = totalSeconds > 267998400u ? 267998400u : totalSeconds;
            totalSeconds = totalSeconds < 60u ? 60u : totalSeconds;
            success &= canBus.WriteSdo(nodeId, codeNumber, CodeNumber.EnableWritePermissionShutdownTimer);
            Debug.Log("Varta EnableWritePermission " + (success ? "success" : "failed"));
            success &= canBus.WriteSdo(nodeId, shutdownTimer, totalSeconds);
            Debug.Log("Varta shutdownTimer " + (success ? "success" : "failed"));
            success &= canBus.WriteSdo(nodeId, codeNumber, CodeNumber.SaveParameterPermanent);
            Debug.Log("Varta SaveParameterPermanent " + (success ? "success" : "failed"));
        }catch (Exception ex) {
            success = false; 
            Debug.LogException(ex);
        }
        LogEvent("Varta set shutdown timer " + timer.ToString() + " " + (success ? "success" : "failed"));
        if(success) {
            var logstring = "Shutdowntimer set to: " + TimeSpan.FromSeconds(canBus.ReadSdo(nodeId, shutdownTimer)).ToString();
            LogEvent(logstring);
        }
       
        return success;
    
    }
}
