using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

public class AxisController : MonoBehaviour
{
#if ROBOT

    public static AxisController main;
    public CanBusInterface canBus;


    public float targetPosition;

    public ushort nodeId;

    public Status status;
    public DeviceError error;
    #region Types
    public enum DEVMode : byte {
        MODE_OFF = 0,
        MODE_Current = 2,
        MODE_Vel = 3,
        MODE_SVel = 5,
        MODE_Pos = 7,
    }

    public enum VelocitySource : ushort {
        AnalogueInput0 = 0x100,
        AnalogueInput1 = 0x101,
        Param_Vel_DesiredValue = 0x300,
    }
    [Flags]
    public enum Status : uint {
        STAT_Enabled = 1 << 0,//Controller and power stage areenabled. 
        STAT_Error = 1 << 1,//An error has occurred. You canfind the error code in DEV_ErrorReg. 
        STAT_Warning = 1 << 2,//Not used at the moment 
        STAT_Moving = 1 << 3,//Moving is active 
        STAT_Reached = 1 << 4,//Target value was reached.
        STAT_Limit = 1 << 5,//Target value was limited.
        STAT_FollowingError = 1 << 6,//Following error was exceeded. 
        STAT_HomingDone = 1 << 7,//Homing was successful. 
        STAT_Toggle = 1 << 8,//The bit is toggled, when command(POS_Mova or POS_Movr)  was accepted. Combined withbit STAT_Reached it is possible to recognize if the newposition was reached (also when positioning tocurrent location has happend). (Available starting withthe firmware version 1.77.00.44).  
        STAT_CmdToggle = 1 << 9,//The bit is toggled, when devicecommand (DEV_Cmd_ExecOnChange) was recognized. With theaid of STAT_CmdError (Bit 10) it is possible to recognizeif the new command was accepted. (Available starting withthe firmware version 1.85.00.82).  
        STAT_CmdError = 1 << 10,//Device command(DEV_Cmd_ExecOnChange) was not accepted, see alsoSTAT_CmdToggle (Bit 9). (Available starting with thefirmware version 1.85.00.82).  
        STAT_StopOrHalt = 1 << 11,//Stop or Halt was executed (see DEV_Cmd). 
        STAT_LimitCurrent = 1 << 12,//Current was limited (see: CURR_LimitMaxPos, CURR_LimitMaxNeg). 
        STAT_LimitVel = 1 << 13,//Velocity waslimited (see: VEL_LimitMaxPos, VEL_LimitMaxNeg). 
        STAT_LimitPos = 1 << 14,//Position was limited (see: POS_PositionLimitMin, POS_PositionLimitMax). 
        STAT_LimitSVel = 1 << 15,//SVelocity was limited. 
    }
    [Flags]
    public enum DeviceCommand : byte {
        CMD_Nop = 0,// - No operation 
        CMD_ClearError = 1,// ClearError() Potential errors are cleared.If the drivewas enabled before an error occurred, the drive will beenabled(Only if the problem is solved and no more errorsexist) .
        CMD_QuickStop = 2,// QuickStop() Executes a QuickStop.The motor stops usingthe QuickStop-Deceleration(VEL_Dec_QuickStop_dV / VEL_Dec_QuickStop_dT). 
        CMD_Halt = 3,// Halt() Executes a Halt.The motor stops using thegeneral deceleration (VEL_Dec_dV / VEL_Dec_dT). 
        CMD_Continue = 4,// Continue() Continues the movement after QuickStop orHalt. Attention: You must run this command after QuickStop or Halt, if youwant to continue the movement. Otherwise, the MCU will notaccept new set values -> The motor remains in theStop-Mode. 
        CMD_Update = 5,// Update() Updates set values. This command is needed e.g. in thefollowing case: Within the position mode there was a relative movementselected. Before reaching the target position, a newvelocity is desired. This can be done with the followingcommands:Vel(1000)  # new velocityUpdate()   # update target position # and set newparameters for the movement (Vel, Acc, Dec) 
        CMD_StoreParam = 128,// StoreParam() Stores actual parameters of the 3000 rangein the internal EEPROM (non-volatile memory). 
        CMD_RestoreParam = 129,//RestoreParam() Restores and activates the parameters fromthe EEPROM. Also, this is done automatically during theinitialisation of the device. The restoring is verified bya checksum (CRC32). If the checksum is not correct,default values are used and the device shows an error. 
        CMD_DefaultParam = 130,//DefaultParam() All parameters are set to default values.(They are notstored in the EEPROM). 
        CMD_ClearParam = 131,//ClearParam() Runs the commands CMD_DefaultParam andCMD_StoreParam successively. 
    }



    public enum DeviceError : short {
        ERR_Cmd_UnknownCmd = (short)-250,
        ERR_Cmd_UnexpectedCmd = (short)-251,
        ERR_Cmd_SyntaxError = (short)-252,
        ERR_Cmd_BadArgument = (short)-253,
        ERR_Cmd_BadArgumentsCount = (short)-260,
        ERR_Cmd_IndexOutOfRange = (short)-261,
        ERR_Cmd_SubindexOutOfRange = (short)-262,
        //Parameter Errors                             (short)             ,
        ERR_Par_GenericError = (short)-300,
        ERR_Par_StoreFailed = (short)-301,
        ERR_Par_RestoreFailed = (short)-302,
        ERR_Par_HasNotWritePermission = (short)-306,
        ERR_Par_HasNotReadPermission = (short)-307,
        ERR_Par_ValueOutOfRange = (short)-308,
        ERR_Par_PermanentData_SSI_BadCRC = (short)-315,
        ERR_Par_BadVersion = (short)-316,
        ERR_Par_BadCRC = (short)-318,
        ERR_Par_CannotSet = (short)-322,
        ERR_Par_CannotSet_PosModeIsNotEnabled = (short)-325,
        ERR_Par_CannotSet_DeviceIsNotEnabled = (short)-326,
        ERR_Par_CannotSet_DeviceIsEnabled = (short)-327,
        ERR_Par_CannotSet_HwLimitIsActive = (short)-340,
        ERR_Par_CannotSet_StopOrHaltIsActive = (short)-343,
        ERR_Par_CannotSet_AxIsInHomingMode = (short)-344,
        ERR_Par_CannotSet_HomingRequired = (short)-345,
        ERR_Par_IndexDoesNotExist = (short)-350,
        ERR_Par_SubIndexDoesNotExist = (short)-351,
        //Communication Devices Errors                 (short)             ,
        ERR_Com_CommunicationError = (short)-501,
        ERR_Com_MasterGuardTimeExceeded = (short)-511,
        ERR_Com_MasterHeartBeatTimeExceeded = (short)-512,
        ERR_Com_SlaveLeavedOperationalState = (short)-516,
        ERR_Com_SlaveLeavedDataExchange = (short)-521,
        ERR_Com_CanBusOff = (short)-601,
        ERR_Com_CanOtherError = (short)-609,
        //QAENC (QuasiAbsolut Encoder) Errors          (short)             ,
        ERR_QuasiAbsEncoder_InvalidPosition = (short)-710,
        ERR_QuasiAbsEncoder_StoredPositionIsInvalid = (short)-711,
        ERR_QuasiAbsEncoder_BadCRC = (short)-715,
        ERR_QuasiAbsEncoder_SavingError = (short)-716,
        ERR_CommutationNotReferenced = (short)-730,
        //Device Errors                                (short)             ,
        ERR_FieldUnderVoltage = (short)-1000,
        ERR_FieldOverVoltage = (short)-1001,
        ERR_MainsUnderVoltage = (short)-1002,
        ERR_MainsOverVoltage = (short)-1003,
        ERR_DeviceOverTemperature = (short)-1020,
        ERR_HeatSinkOverTemperature = (short)-1021,
        ERR_MotShortCircuit = (short)-1060,
        ERR_EmergencyUpOverVoltage = (short)-1062,
        ERR_Enc_Failed = (short)-1078,
        //Regv Errors                                  (short)             ,
        ERR_Blockage = (short)-3010,
        //Regp Errors                                 (short)              ,
        ERR_Regp_FollowingError = (short)-4000,
        ERR_Regp_FollowingErrorDyn = (short)-4001,
        ERR_Regp_ReachedTimeout = (short)-4005,
        //Homing Errors                                (short)             ,
        ERR_Home_UnknownMethod = (short)-4200,
        ERR_Home_IndexNotFound = (short)-4201,
        ERR_Home_HwLimitPosReached = (short)-4202,
        ERR_Home_HwLimitNegReached = (short)-4203,
        //I/O Errors                                   (short)             ,
        ERR_Io_EndSwitchActive = (short)-5100,
        //MPU Errors                                   (short)             ,
        ERR_MPU_BadCode = (short)-6000,
        ERR_MPU_ProgramCounterOutOfRange = (short)-6001,
        ERR_MPU_JmpOutOfRange = (short)-6002,
        ERR_MPU_Div0 = (short)-6003,
        ERR_MPU_RdErrArg0 = (short)-6020,
        ERR_MPU_RdErrArg1 = (short)-6021,
        ERR_MPU_WrErrArg0 = (short)-6030,
        ERR_MPU_WrErrArg1 = (short)-6031,
        ERR_MPU_CallStackOverflow = (short)-6040,
        ERR_MPU_CallStackUnderflow = (short)-6041,
        ERR_MPU_PrgBadMpuVersion = (short)-6050,
        ERR_MPU_PrgBadMpuCode = (short)-6051,
        ERR_MPU_PrgStoreFailed = (short)-6052,
        ERR_MPU_PrgRestoreFailed = (short)-6053,
        ERR_MPU_PrgBadCrc = (short)-6054,
        //Fatal Errors                                 (short)             ,
        ERR_Fatal = (short)-30000,
        ERR_BadCodeCRC = (short)-30001,
        ERR_StackOverflow = (short)-30002,
        ERR_StackUnderflow = (short)-30003,
        ERR_SelftestFailed = (short)-30010,
        ERR_ImCalibrationFailed = (short)-30030,
        ERR_UmCalibrationFailed = (short)-30031,

    }


    #endregion
    #region Dictionary
    public static readonly SDO<bool, bool> DEV_Enable = new SDO<bool, bool>(0x3004);
    public static readonly SDO<DEVMode, DEVMode> DEV_Mode = new SDO<DEVMode, DEVMode>(0x3003);
    public static readonly SDO<int, int> VEL_DesiredValue = new SDO<int, int>(0x3300);
    public static readonly SDO<VelocitySource, VelocitySource> VEL_DesiredValue_Source = new SDO<VelocitySource, VelocitySource>(0x3304, 0x00);
    public static readonly SDO<int, Void> MEASUREMENT_Vel_rpm = new SDO<int, Void>(0x3A04, 0x01);
    public static readonly SDO<byte, Void> IO_DIN_P0 = new SDO<byte, Void>(0x3120, 0x00);
    public static readonly SDO<byte, Void> IO_DIN_P1 = new SDO<byte, Void>(0x3120, 0x01);
    public static readonly SDO<byte, byte> IO_DOUT_P0 = new SDO<byte, byte>(0x3150, 0x00);
    public static readonly SDO<Void, bool> MOTOR_ENC_Diag_Status = new SDO<Void, bool>(0x3964, 0x01);
    public static readonly SDO<bool, bool> VEL_BlockageGuarding_ConfigFlags = new SDO<bool, bool>(0x33C0);
    public static readonly SDO<int, int> VEL_BlockageGuarding_VelLow = new SDO<int, int>(0x33C0, 0x01);
    public static readonly SDO<int, int> VEL_BlockageGuarding_VelHigh = new SDO<int, int>(0x33C0, 0x02);
    public static readonly SDO<ushort, ushort> VEL_BlockageGuarding_Time = new SDO<ushort, ushort>(0x33C0, 0x03);
    public static readonly SDO<int, int> VEL_Acc_dV = new SDO<int, int>(0x3340);
    public static readonly SDO<int, int> VEL_Acc_dT = new SDO<int, int>(0x3341);
    public static readonly SDO<int, int> VEL_Dec_dV = new SDO<int, int>(0x3342);
    public static readonly SDO<int, int> VEL_Dec_dT = new SDO<int, int>(0x3343);
    public static readonly SDO<int, Void> VEL_ActualVel = new SDO<int, Void>(0x3362);
    public static readonly SDOArray<uint, uint> TxPDO1 = new SDOArray<uint, uint>(0x1A00);
    public static readonly SDOArray<uint, uint> RxPDO1 = new SDOArray<uint, uint>(0x1600);
    public static readonly SDOArray<uint, uint> TxPDO1CommunicationParameters = new SDOArray<uint, uint>(0x1800);
    public static readonly SDO<Status, Void> DEV_Status = new SDO<Status, Void>(0x3002);
    public static readonly SDO<DeviceCommand, DeviceCommand> DEV_Cmd = new SDO<DeviceCommand, DeviceCommand>(0x3000);
    public static readonly SDO<DeviceError, Void> DEV_ErrorReg = new SDO<DeviceError, Void>(0x3001);
    //4310.01h
    public static readonly SDO<int, int> VEL_Kp_4000 = new SDO<int, int>(0x4310, 0x01);
    public static readonly SDO<int, int> VEL_Ki_4000 = new SDO<int, int>(0x4311, 0x01);
    public static readonly SDO<int, int> VEL_Kd_4000 = new SDO<int, int>(0x4312, 0x01);
    public static readonly SDO<ushort, ushort> VEL_ILimit_4000 = new SDO<ushort, ushort>(0x4313, 0x01);
    public static readonly SDO<ushort, ushort> VEL_Kvff_4000 = new SDO<ushort, ushort>(0x4314, 0x01);
    public static readonly SDO<uint, uint> VEL_Kaff_4000 = new SDO<uint, uint>(0x4315, 0x01);
    public static readonly SDO<ushort, ushort> VEL_KIxR_4000 = new SDO<ushort, ushort>(0x4317, 0x01);


    public static readonly SDO<int, int> SVEL_Kp_4000 = new SDO<int, int>(0x4510, 0x01);
    public static readonly SDO<int, int> SVEL_Ki_4000 = new SDO<int, int>(0x4511, 0x01);

    public static readonly SDO<int, int> CURR_Kp_4000 = new SDO<int, int>(0x4210, 0x01);
    public static readonly SDO<int, int> CURR_Ki_4000 = new SDO<int, int>(0x4211, 0x01);

    public static readonly SDO<uint, uint> COP_StoreParameters_All = new SDO<uint, uint>(0x1010, 0x01);
    public enum MPU_CMD : short {
        ClearError = 0x01, //ClearError() Clears an potential error.
        Start = 0x02, //Start() Starts the MPU program in the device.
        Break = 0x03, //Break() Breaks the MPU program in the device. 
        Continue = 0x04, //Continue() Continues the MPU program in the device, after it has been broken.
        Store = 0x80, //Store() Saves the MPU program in non-volatilememory.
        Restore = 0x81, //Restore() Loads the MPU program from the non-volatilememory.
        Default = 0x82, //Default() Deletes the MPU program from RAM (theprogram remains in the non-volatile memory). 
        Clear = 0x83, //Clear() Deletes the MPU program from the device.
    }
    public static readonly SDO<Void, MPU_CMD> MPU_Cmd = new SDO<Void, MPU_CMD>(0x5000, 0x00);
    public static readonly SDO<bool, bool> MPU_Autostart = new SDO<bool, bool>(0x5000, 0x01);
    #endregion

    public void SetTargetPosition(float targetPosition) {
        this.targetPosition = targetPosition;
    }


    public float updateInterval;
    private void Awake() {
        main = this;
    }
    private void OnEnable() {
        
        if (updateThread == null) {
            updateThread = new Thread(UpdateLoop);
            updateThread.Start();
        }
    }

    private void OnDisable() {
        updateThread?.Abort();
        updateThread = null;
    }

    public void OnApplicationQuit() {
        updateThread?.Abort();
        updateThread = null;

    }
    private Thread updateThread;

    private void UpdateLoop() {
        while (true) {
            try {
                UpdateValues();
            } catch (Exception e) {
                Debug.LogException(e);
            }
            Thread.Sleep(Mathf.RoundToInt(updateInterval * 1000));
        }
    }

    protected  void UpdateValues() {
        if (!canBus.ready) {
            return;
        }


        Debug.Log("InitializeMotor");
        while (true) {
            try {
                bool success = true;
              
                //success &= canBus.WriteSdo(nodeId, MPU_Autostart, true);

                success &= canBus.WriteSdo(nodeId, DEV_Enable, false);
                success &= canBus.WriteSdo(nodeId, DEV_Mode, DEVMode.MODE_Pos);
                
               // success &= canBus.WriteSdo(nodeId, VEL_DesiredValue_Source, VelocitySource.Param_Vel_DesiredValue);
                //success &= canBus.WriteSdo(nodeId, MOTOR_ENC_Diag_Status, true);
               //success &= canBus.WriteSdo(nodeId, VEL_BlockageGuarding_ConfigFlags, false);
               //success &= canBus.WriteSdo(nodeId, VEL_BlockageGuarding_VelLow, 100);
               //success &= canBus.WriteSdo(nodeId, VEL_BlockageGuarding_VelHigh, 200);
               //success &= canBus.WriteSdo(nodeId, VEL_BlockageGuarding_Time, (ushort)10);
                success &= canBus.WriteSdo(nodeId, DEV_Enable, true);
                break;
                
            } catch (Exception e) {
                Thread.Sleep(100);
                Debug.LogException(e);
            }
        }

    }
#endif
}
