using System;
using System.Threading;
using TruOS.Shared;
using UnityEngine;

public class VartaEasybladeDriver : Driver, IBatteryDriver
{
    [Configurable]
    public BatteryDevice battery;
    [Configurable]
    public ushort nodeId;

    BatteryChargeInfo IBatteryDriver.GetBatteryChargeInfo() {
#if ROBOT
        return new BatteryChargeInfo(Mathf.Max(Mathf.RoundToInt((realCapacity - truPhysicsZero) / (float)((100.0f - truPhysicsZero) / 100.0f)), 1), statusRegister.charger.HasFlag(VartaStatusRegister.ChargerRegister.supply_conditions_ready));
#else
        return new BatteryChargeInfo();
#endif
    }



#if ROBOT
    [Configurable]
    public CanMasterDevice canBus;
    [LogParameter]

    static readonly SDO<byte, Void> RemainingCapacity = new SDO<byte, Void>(0x2800, 0x04);
    //static readonly SDO<byte, Void> ChargerStatus = new SDO<byte, Void>(0x6080, 0x00);


    static readonly SDO<uint, uint> BatteryChargeMaxCurrent = new SDO<uint, uint>(0x3F00, 0x06);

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


    public override void Initialize() {
        base.Initialize();
        canBus.RegisterPdoMapping(27, 3, statusRegister);
        StartAsyncRoutine(100, UpdateValues);
    }

    protected override void OnDestroy() {
        base.OnDestroy();
        canBus?.RemovePdoMapping(27, 3);
        StopAsyncRoutine();
    }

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
    public readonly SDO<int, int> batteryDischargeCurrent = new SDO<int, int>(0x3f00, 0x05);

    //If you want to switch off a single battery you have to send the command 0x03F3 to object 0x2010 sub. 9
    public enum CodeNumber : ushort {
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


    bool configChecked = false;


    static uint configChargeMaxCurrent = 30000;


     void UpdateValues() {
        try {
            while(canBus.OperationState != OperationState.Ready) {
                OperationState = OperationState.Connecting;
                Thread.Sleep(10);
            }

            if (!configChecked) {
               if(canBus.ReadSdo(nodeId, BatteryChargeMaxCurrent) != configChargeMaxCurrent) {
                    setConfigurationValues = true;
                    Debug.Log("Varta needs Configuration...");
                } else {
                    Debug.Log("Varta Configured already");
                }
                    configChecked = true;
            }


            //Keep power timer
            if (setConfigurationValues) {
                bool success = true;

                try {
                    Debug.Log("Starting Varta Configuration...");


                    Thread.Sleep(1000);
                    


                    canBus.WriteSdo(nodeId, codeNumber, CodeNumber.EnableWritePermissionKeepPowerTimer);
                    canBus.WriteSdo(nodeId, keepPowerTimer, (uint)TimeSpan.FromDays(31).TotalSeconds);
                    canBus.WriteSdo(nodeId, codeNumber, CodeNumber.SaveParameterPermanent);
                    Debug.Log("Varta Config keepPowerTimer: " + canBus.ReadSdo(nodeId, keepPowerTimer));


                    canBus.WriteSdo(nodeId, codeNumber, CodeNumber.EnableWritePermissionShutdownTimer);
                    canBus.WriteSdo(nodeId, batteryDischargeCurrent, -2147483648);
                    canBus.WriteSdo(nodeId, codeNumber, CodeNumber.SaveParameterPermanent);
                    Debug.Log("Varta Config batteryDischargeCurrent: " + canBus.ReadSdo(nodeId, batteryDischargeCurrent));


                    
                    canBus.WriteSdo(nodeId, codeNumber, CodeNumber.EnableWritePermissionShutdownTimer);
                    canBus.WriteSdo(nodeId, shutdownTimer, (uint)TimeSpan.FromDays(31).TotalSeconds);
                    //canBus.WriteSdo(nodeId, shutdownTimer, (uint)120);
                    canBus.WriteSdo(nodeId, codeNumber, CodeNumber.SaveParameterPermanent);
                    Debug.Log("Varta Config shutdownTimer: " + canBus.ReadSdo(nodeId, shutdownTimer));


                    
                    //canBus.WriteSdo(nodeId, codeNumber, CodeNumber.EnableWritePermissionShutdownTimer);
                    //canBus.WriteSdo(nodeId, shutdownCurrent, -2147483648);
                    //canBus.WriteSdo(nodeId, codeNumber, CodeNumber.SaveParameterPermanent);
                    //Debug.Log("Varta Config shutdownCurrent: " + canBus.ReadSdo(nodeId, shutdownCurrent));

                    canBus.WriteSdo(nodeId, codeNumber, CodeNumber.EnableWritePermissionShutdownTimer);
                    canBus.WriteSdo(nodeId, BatteryChargeMaxCurrent, configChargeMaxCurrent);
                    canBus.WriteSdo(nodeId, codeNumber, CodeNumber.SaveParameterPermanent);
                    Debug.Log("Varta Config BatteryChargeMaxCurrent: " + canBus.ReadSdo(nodeId, BatteryChargeMaxCurrent));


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
                    Debug.Log("Varta Config Success " );

                    setConfigurationValues = false;
                } catch (Exception ex) {
                    Debug.LogException(ex);
                }
            }
            //Debug.Log("BatteryChargeMaxCurrent: " + canBus.ReadSdo(nodeId, BatteryChargeMaxCurrent));

            //Set Max charging current for charger
            //canBus.WriteSdo(nodeId, codeNumber, CodeNumber.EnableWritePermissionShutdownTimer);
            //canBus.WriteSdo(nodeId, BatteryChargeMaxCurrent, (uint)30000);
            //canBus.WriteSdo(nodeId, codeNumber, CodeNumber.SaveParameterPermanent);

            if (logTimers) {
                logTimers = false;
                Debug.Log("Shutdowntimer is: " + TimeSpan.FromSeconds(canBus.ReadSdo(nodeId, shutdownTimer)).ToString());
                Debug.Log("keeppowertimer is: " + TimeSpan.FromSeconds(canBus.ReadSdo(nodeId, keepPowerTimer)).ToString());
            }

            realCapacity = canBus.ReadSdo(nodeId, RemainingCapacity);
            if (realCapacity <= truPhysicsZero) {
                if (!shutdownStopwatch.IsRunning) {
                    shutdownStopwatch.Restart();
                }
            }
            bool isCharging = statusRegister.charger.HasFlag(VartaStatusRegister.ChargerRegister.supply_conditions_ready);
            if (isCharging) {
                shutdownStopwatch.Stop();
            }

            shutdown |= shutdownStopwatch.ElapsedMilliseconds > 5 * 60 * 1000;
            if (shutdown) {
                canBus.WriteSdo(nodeId, setDeepSleeDevice, DeepSleepDeviceCommand.Shutdown);
            }
            OperationState = OperationState.Ready;
        }catch(Exception e) {
            OperationState = OperationState.Fault;
            Debug.LogException(e);
        }
    }

    System.Diagnostics.Stopwatch shutdownStopwatch = new System.Diagnostics.Stopwatch();
    
   

#endif
}
