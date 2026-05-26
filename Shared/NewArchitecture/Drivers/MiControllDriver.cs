using System;
using System.Collections.Generic;
using System.Threading;
using TruOS.Shared;
using UnityEngine;

public class MiControllDriver : Driver, IMotorDriver, IDIODriver
{
    [Configurable]
    public bool useTxPdo = true;
    [Configurable]
    public bool useRxPdo = true;

    public List<IODevice> ios { get => throw new System.NotImplementedException(); set => throw new System.NotImplementedException(); }

    bool[] IDIODriver.inputs { get { return inputs; } }

    bool[] IDIODriver.outputs { get { return outputs; } }


    void IDIODriver.SetOutput(int index, bool value)
    {
        outputs[index] = value;
    }

    public bool[] inputs = new bool[16];
    public bool[] outputs = new bool[8];



    [SerializeField]
    float targetRpm;
    void IMotorDriver.SetRPM(float rpm)
    {
        targetRpm = rpm;
#if ROBOT

        rxPdo1.VEL_DesiredValue = (int)targetRpm;
#endif
    }

    float IMotorDriver.GetRPM()
    {
#if ROBOT
        return txPdo1.VEL_ActualVel;
#else 
        return 0;
#endif
    }
    void IMotorDriver.SetAcceleration(float rpms)
    {
        targetAccelleration = Mathf.RoundToInt(rpms);
    }
    [SerializeField]
    int targetAccelleration;
    [SerializeField]
    [ReadOnlyAttribute]
    int currentAccelleration;

    public int actualVelR;

    [Configurable]
    public CanMasterDevice canBus;
    [Configurable]
    public ushort nodeId;



#if ROBOT
    Thread operationThread;
    public override void Initialize()
    {
        base.Initialize();

        operationThread = new Thread(OperationThread);
        operationThread.Start();
    }
    CanSdoRequest<int> velRequest;
    System.Diagnostics.Stopwatch swR = System.Diagnostics.Stopwatch.StartNew();

    void OperationThread()
    {
        int iocounter = 0;
        byte safetyReset = 0;

        while (true)
        {
            try
            {
                InitializeMotor();

                while (true)
                {
                    try
                    {
                        UpdateStatus();


                        //if (!useRxPdo) {
                        //    SetTargetRpmAsync((int)targetRpm);
                        //
                        //}
                        //if (targetAccelleration != currentAccelleration) {
                        //    SetAcceleration(targetAccelleration, 1000);
                        //    currentAccelleration = targetAccelleration;
                        //}


                        if (status.HasFlag(Status.STAT_Error))
                        {
                            ClearError();
                            UpdateErrorRegister();
                            Debug.LogError("miControlRight" + error);
                            OperationState = OperationState.Fault;
                        }
                        else
                        {
                            error = DeviceError.None;
                        }

                        //if (!useRxPdo) {
                        //
                        //    if (velRequest == null) {
                        //        swR.Restart();
                        //        velRequest = GetCurrentVelocity();
                        //    } else if (velRequest.done) {
                        //        if (velRequest.response != null) {
                        //            try {
                        //                //Debug.Log("readvel R took " + swR.ElapsedMilliseconds);
                        //                actualVelR = velRequest.responseData;
                        //            } catch (Exception e) {
                        //                Debug.LogException(e);
                        //            }
                        //        }
                        //        velRequest = null;
                        //    }
                        //}

                        if (iocounter % 10 == 0)
                        {
                            inputs = BytesToBoolArray(ReadInPins());
                        }
                        if (iocounter % 10 == 5)
                        {
                            //dirtyfuckingFix
                            safetyReset += 1;
                            for (int i = 0; i < 4; i++)
                            {
                                outputs[i + 4] = (safetyReset & (1 << i)) > 0;
                            }
                            SetOutPins(BoolArrayToBytes(outputs)[0]);
                        }
                        iocounter++;

                        OperationState = OperationState.Ready;
                    }
                    catch (Exception e)
                    {
                        OperationState = OperationState.Fault;
                        Debug.LogException(e);
                    }


                    Thread.Sleep(10);
                }

            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }
    }


    protected static byte[] BoolArrayToBytes(bool[] bools)
    {
        var bytes = new byte[Mathf.CeilToInt(bools.Length / 8.0f)];
        int k = 0;
        for (int i = 0; i < bytes.Length; i++)
        {
            byte currentByte = 0;
            for (int j = 0; j < 8 && k < bools.Length; j++, k++)
            {
                currentByte += (byte)(bools[k] ? (1 << j) : 0);
            }
            bytes[i] = currentByte;
        }
        return bytes;
    }

    protected static bool[] BytesToBoolArray(byte[] bytes)
    {
        var bools = new bool[bytes.Length * 8];
        int k = 0;
        for (int i = 0; i < bytes.Length; i++)
        {
            byte currentByte = bytes[i];
            for (int j = 0; j < 8 && k < bools.Length; j++, k++)
            {
                bools[k] = (currentByte & (1 << j)) > 0;
            }
        }
        return bools;
    }
    public void InitializeMotor()
    {
        OperationState = OperationState.Connecting;
        while (canBus.OperationState != OperationState.Ready)
        {
            System.Threading.Thread.Sleep(100);
        }
        OperationState = OperationState.Initializing;
        while (true)
        {
            try
            {
                //canBus.WriteSdo(nodeId, MPU_Autostart, true);

                canBus.WriteSdo(nodeId, SdoMi.DEV_Enable, false);
                canBus.WriteSdo(nodeId, SdoMi.DEV_Mode, DEVMode.MODE_Vel);
                canBus.WriteSdo(nodeId, SdoMi.VEL_DesiredValue_Source, VelocitySource.Param_Vel_DesiredValue);
                //canBus.WriteSdo(nodeIdSdo., MOTOR_ENC_Diag_Status, true);
                canBus.WriteSdo(nodeId, SdoMi.VEL_BlockageGuarding_ConfigFlags, false);
                canBus.WriteSdo(nodeId, SdoMi.VEL_BlockageGuarding_VelLow, 100);
                canBus.WriteSdo(nodeId, SdoMi.VEL_BlockageGuarding_VelHigh, 200);
                canBus.WriteSdo(nodeId, SdoMi.VEL_BlockageGuarding_Time, (ushort)10);
                canBus.WriteSdo(nodeId, SdoMi.DEV_Enable, true);
                SetAcceleration(targetAccelleration, 1000);

                break;

            }
            catch (Exception e)
            {
                Thread.Sleep(100);
                Debug.LogError("Could not initialize MiControl");
                Debug.LogException(e);

            }
        }
        if (useTxPdo)
        {
            canBus.RegisterPdoMapping((byte)nodeId, 0, txPdo1);
        }
        if (useRxPdo)
        {
            canBus.AddSyncAction((byte)nodeId, 0, rxPdo1);
        }

        //canBus.WriteSdo(nodeId, TxPDO1.count, (byte)0);//Disable mapping
        //canBus.WriteSdo(nodeId, TxPDO1[0], VEL_ActualVel.pdoReadAddress);

        //canBus.WriteSdo(nodeId, TxPDO1CommunicationParameters[1], (uint)((uint)nodeId + 0x180)); //1 - 240    Cyclic - Synchronous    Send PDO every x SYNC messages, where x can be configured from 1 to 240

        //canBus.WriteSdo(nodeId, TxPDO1CommunicationParameters[2], (uint)1); //1 - 240    Cyclic - Synchronous    Send PDO every x SYNC messages, where x can be configured from 1 to 240

        //canBus.WriteSdo(nodeId, TxPDO1.count, (byte)1);

        //canBus.WriteSdo(nodeId, RxPDO1.count, (byte)0);//Disable mapping
        //canBus.WriteSdo(nodeId, RxPDO1[0], VEL_ActualVel.pdoReadAddress);
        //canBus.WriteSdo(nodeId, RxPDO1.count, (byte)1);

        //try {
        //    var request = canBus.ReadSdoAsync(nodeId, TxPDO1CommunicationParameters[1]);
        //    while (!request.done) {
        //        Thread.Sleep(1);
        //    }
        //    var debug2 = request.response.DataAs<uint>();
        //} catch (Exception e) {
        //    Debug.LogException(e);
        //}
        //try {
        //    var request = canBus.ReadSdoAsync(nodeId, TxPDO1CommunicationParameters[2]);
        //    while (!request.done) {
        //        Thread.Sleep(1);
        //    }
        //    var debug2 = request.response.DataAs<uint>();
        //} catch (Exception e) {
        //    Debug.LogException(e);
        //}

    }


    protected override void OnDestroy()
    {
        base.OnDestroy();
        try
        {
            operationThread?.Abort();
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }



    public Status status;
    public DeviceError error;

    #region Types
    public enum DEVMode : byte
    {
        MODE_OFF = 0,
        MODE_Current = 2,
        MODE_Vel = 3,
        MODE_SVel = 5,
        MODE_Pos = 7,
    }

    public enum VelocitySource : ushort
    {
        AnalogueInput0 = 0x100,
        AnalogueInput1 = 0x101,
        Param_Vel_DesiredValue = 0x300,
    }

    public enum CurrentSource : ushort
    {
        AnalogueInput0 = 0x100,
        AnalogueInput1 = 0x101,
        Param_Curr_DesiredValue = 0x200,
    }

    [Flags]
    public enum Status : uint
    {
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
    public enum DeviceCommand : byte
    {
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

    public enum DeviceError : short
    {
        None = (short)0,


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

    [Flags]
    public enum HomingStatus : byte
    {
        HOME_STAT_Active = 1 << 0, // Homing is running. 
        HOME_STAT_Error = 1 << 1, // There was an error during homing. 
        HOME_STAT_Warning = 1 << 2, // Not uses at the moment 
        HOME_STAT_Break = 1 << 3, // Homing was interrupted (e.g.: POS_HomingCmd = 2) 
        HOME_STAT_Done = 1 << 4, // Homing was successfully done.
        HOME_STAT_IndexFound = 1 << 5, // Index pulse was found.
        HOME_STAT_VelZero = 1 << 6, // // 0 : Velocity for the homing = POS_HomingVelSwitch --- 1 : Velocity for the homing = POS_HomingVelZero 
        HOME_STAT_DirNeg = 1 << 7, // Negative rotation for the homing.
    }

    public enum HomingError : short
    {
        OK = 0, // No error. 
        ERR_Homing_UnknownMethod = -4200, // Unknown method for the homing(Parameter POS_HomingMethod) is not supported.
        ERR_Homing_IndexNotFound = -4201, // Index pulse was not detected. Thiserror can only occur using homing method with index pulse. 
        ERR_Homing_HwLimitPosReached = -4202, // Positive limit switch(driving in positive direction onto the switch) wasreached. 
        ERR_Homing_HwLimitNegReached = -4203, // Negative limit switch(driving in negative direction onto the switch) wasreached. 
        ERR_Homing_CannotStartMove = -4204, // Movement can not be started because thepositioning mode prevents it. 
        ERR_Homing_DeviceIsNotEnabled = -4205, // Device is not enabled. To start a referencemovement, the device must be enabled (see DEV_Status, DEV_Enable). Note: This error is reported since firmware versionV1.85.03.B6. 
        ERR_Homing_DeviceIsNotInPosMode = -4206, // The device is not in the positioning mode(see DEV_Mode). The reference movement is possible only inthe positioning mode. Note: This error is reported since firmware versionV1.85.03.B6. 
        ERR_Homing_NoContinue = -4207, // A previous movement was interrupted with ahalt or quick stop (see DEV_Cmd, DEV_Status). To start ahoming with HOMING_CMD_Start (POS_HomingCmd), aDEV_CMD_Continue must first be executed (see DEV_Cmd). A DEV_CMD_Continue command can be executed automaticallywhen HOMING_CMD_Start is used (see DEV_ContinueMode). Note: This error is reported since firmware versionV1.85.03.B6. 
    }

    public enum LimitSwitchInput : short
    {
        NoHardwareLimitInput = 0,
        DigitalInput_7_LowActive = -311,
        DigitalInput_6_LowActive = -310,
        DigitalInput_5_LowActive = -309,
        DigitalInput_4_LowActive = -308,
        DigitalInput_3_LowActive = -307,
        DigitalInput_2_LowActive = -306,
        DigitalInput_1_LowActive = -305,
        DigitalInput_0_LowActive = -304,
        DigitalInput_0_HiActive = 304,
        DigitalInput_1_HiActive = 305,
        DigitalInput_2_HiActive = 306,
        DigitalInput_3_HiActive = 307,
        DigitalInput_4_HiActive = 308,
        DigitalInput_5_HiActive = 309,
        DigitalInput_6_HiActive = 310,
        DigitalInput_7_HiActive = 311
    }

    public enum ReferenceSwitch { PositiveLimitSwitch, NegativeLimitSwitch }


    #endregion
    #region Dictionary
    public readonly struct SdoMi
    {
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

        public static readonly SDO<int, int> CURR_DesiredValue = new(0x3200);
        public static readonly SDO<CurrentSource, CurrentSource> CURR_DesiredValue_Source = new(0x3304, 0x00);
        public static readonly SDO<int, int> CURR_Acc_dI = new(0x3240);
        public static readonly SDO<int, int> CURR_Acc_dT = new(0x3241);
        public static readonly SDO<int, int> CURR_Dec_dI = new(0x3242);
        public static readonly SDO<int, int> CURR_Dec_dT = new(0x3243);
        public static readonly SDO<int, Void> CURR_ActualCurrent = new(0x3262);
        public static readonly SDO<int, Void> CURR_ActualAvgCurrent = new(0x3262, 0x01);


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

        // Position Mode
        public static readonly SDO<Void, byte> POS_Mode = new(0x3708, 0x00);
        public static readonly SDO<int, int> POS_PositionLimitMin = new(0x3720, 0x00);
        public static readonly SDO<int, int> POS_PositionLimitMax = new(0x3720, 0x01);
        public static readonly SDO<int, int> POS_ActualPosition = new(0x3762, 0x00);
        public static readonly SDO<Void, int> POS_Mova = new(0x3790, 0x00); // Absolute Move
        public static readonly SDO<Void, int> POS_Movr = new(0x3791, 0x00); // Relative Move

        // Position Mode - Homing
        public static readonly SDO<Void, byte> POS_HomingCmd = new(0x37B0, 0x00);
        public static readonly SDO<HomingStatus, Void> POS_HomingStatus = new(0x37B1, 0x00);
        public static readonly SDO<HomingError, Void> POS_HomingError = new(0x37B1, 0x01);
        public static readonly SDO<sbyte, sbyte> POS_HomingMethod = new(0x37B2, 0x00);
        public static readonly SDO<uint, uint> POS_HomingVelSwitch = new(0x37B4, 0x00);
        public static readonly SDO<uint, uint> POS_HomingVelZero = new(0x37B4, 0x01);
        public static readonly SDO<uint, uint> POS_HomingAcc = new(0x37B5, 0x00); // in rev/min^2
        public static readonly SDO<uint, uint> POS_HomingDec = new(0x37B5, 0x01); // in rev/min^2

        public static readonly SDO<LimitSwitchInput, LimitSwitchInput> DEV_DinLimitPos = new(0x3055, 0x00);
        public static readonly SDO<LimitSwitchInput, LimitSwitchInput> DEV_DinLimitNeg = new(0x3056, 0x00);

        public static readonly SDO<Void, MPU_CMD> MPU_Cmd = new SDO<Void, MPU_CMD>(0x5000, 0x00);
        public static readonly SDO<bool, bool> MPU_Autostart = new SDO<bool, bool>(0x5000, 0x01);
    }

    public enum MPU_CMD : short
    {
        ClearError = 0x01, //ClearError() Clears an potential error.
        Start = 0x02, //Start() Starts the MPU program in the device.
        Break = 0x03, //Break() Breaks the MPU program in the device. 
        Continue = 0x04, //Continue() Continues the MPU program in the device, after it has been broken.
        Store = 0x80, //Store() Saves the MPU program in non-volatilememory.
        Restore = 0x81, //Restore() Loads the MPU program from the non-volatilememory.
        Default = 0x82, //Default() Deletes the MPU program from RAM (theprogram remains in the non-volatile memory). 
        Clear = 0x83, //Clear() Deletes the MPU program from the device.
    }


    //4210.01h
    public TXPDO1 txPdo1 = new TXPDO1();

    [Serializable]
    public class TXPDO1 : IPDOMapping
    {

        public int VEL_ActualVel;

        public void SetData(byte[] data)
        {
            if (data.Length >= 4)
            {
                VEL_ActualVel = Conversion.CastBytes<int>(data, Conversion.Endianness.Little);
            }
        }
    }
    public RXPDO1 rxPdo1 = new RXPDO1();

    [Serializable]
    public class RXPDO1 : IRxPDOMapping
    {

        public int VEL_DesiredValue;
        public IRxPDOMapping.SendType sendType { get; set; }

        public byte[] GetData()
        {
            return Conversion.GetBytes(VEL_DesiredValue);
        }
    }


    #endregion
    //public void SetPID(MiControllPID pid) {
    //    canBus.WriteSdo(nodeId, VEL_Kp_4000, pid.kp);
    //    canBus.WriteSdo(nodeId, VEL_Ki_4000, pid.ki);
    //    canBus.WriteSdo(nodeId, VEL_Kd_4000, pid.kd);
    //
    //    canBus.WriteSdo(nodeId, VEL_ILimit_4000, pid.iLimit);
    //
    //    canBus.WriteSdo(nodeId, VEL_Kvff_4000, pid.kvff);
    //    canBus.WriteSdo(nodeId, VEL_Kaff_4000, pid.kaff);
    //    canBus.WriteSdo(nodeId, VEL_KIxR_4000, pid.kixr);
    //
    //    canBus.WriteSdo(nodeId, SVEL_Kp_4000, pid.skp);
    //    canBus.WriteSdo(nodeId, SVEL_Ki_4000, pid.ski);
    //
    //    canBus.WriteSdo(nodeId, CURR_Kp_4000, pid.ckp);
    //    canBus.WriteSdo(nodeId, CURR_Ki_4000, pid.cki);
    //    canBus.WriteSdo(nodeId, COP_StoreParameters_All, (uint)0x65766173);
    //
    //}

    public void ReadPID()
    {
        Debug.Log(
            "VEL_Kp_4000: " + canBus.ReadSdo(nodeId, SdoMi.VEL_Kp_4000) + "\n," +
            "VEL_Ki_4000: " + canBus.ReadSdo(nodeId, SdoMi.VEL_Ki_4000) + "\n," +
            "VEL_Kd_4000: " + canBus.ReadSdo(nodeId, SdoMi.VEL_Kd_4000) + "\n," +
            "VEL_ILimit_4000: " + canBus.ReadSdo(nodeId, SdoMi.VEL_ILimit_4000) + "\n," +
            "VEL_Kvff_4000: " + canBus.ReadSdo(nodeId, SdoMi.VEL_Kvff_4000) + "\n," +
            "VEL_Kaff_4000: " + canBus.ReadSdo(nodeId, SdoMi.VEL_Kaff_4000) + "\n," +
            "VEL_KIxR_4000: " + canBus.ReadSdo(nodeId, SdoMi.VEL_KIxR_4000) + "\n," +
            "SVEL_Ki_4000: " + canBus.ReadSdo(nodeId, SdoMi.SVEL_Ki_4000) + "\n," +
            "SVEL_Ki_4000: " + canBus.ReadSdo(nodeId, SdoMi.SVEL_Ki_4000) + "\n," +
            "CURR_Kp_4000: " + canBus.ReadSdo(nodeId, SdoMi.CURR_Kp_4000) + "\n," +
            "CURR_Ki_4000: " + canBus.ReadSdo(nodeId, SdoMi.CURR_Ki_4000) + "\n,");
    }

    public void SetAcceleration(int deltaV, int deltaT)
    {
        canBus.WriteSdo(nodeId, SdoMi.VEL_Acc_dV, deltaV);
        canBus.WriteSdo(nodeId, SdoMi.VEL_Acc_dT, deltaT);
        canBus.WriteSdo(nodeId, SdoMi.VEL_Dec_dV, deltaV);
        canBus.WriteSdo(nodeId, SdoMi.VEL_Dec_dT, deltaT);
    }

    public CanSdoRequest GetActualRpmAsync()
    {
        return canBus.ReadSdoAsync(nodeId, SdoMi.VEL_ActualVel);
    }
    public CanSdoRequest SetTargetRpmAsync(int rpm)
    {
        return canBus.WriteSdoAsync(nodeId, SdoMi.VEL_DesiredValue, rpm);
    }

    public CanSdoRequest<int> GetCurrentVelocity()
    {
        return canBus.ReadSdoAsync(nodeId, SdoMi.VEL_ActualVel);
    }

    public byte[] ReadInPins()
    {
        return new byte[] { canBus.ReadSdo(nodeId, SdoMi.IO_DIN_P0), canBus.ReadSdo(nodeId, SdoMi.IO_DIN_P1) };
    }

    public void SetOutPins(byte pins)
    {
        canBus.WriteSdo(nodeId, SdoMi.IO_DOUT_P0, pins);
    }
    public void DisableMotor()
    {
        canBus.WriteSdo(nodeId, SdoMi.DEV_Enable, false);
    }
    public void EnableMotor()
    {
        canBus.WriteSdo(nodeId, SdoMi.DEV_Enable, true);
    }

    public void Continue()
    {
        canBus.WriteSdo(nodeId, SdoMi.DEV_Cmd, DeviceCommand.CMD_Continue);
    }

    public void SetDeviceMode(DEVMode mode)
    {
        canBus.WriteSdo(nodeId, SdoMi.DEV_Mode, mode);
    }
    private CanSdoRequest<Status> statusRequest;
    public void UpdateStatus()
    {
        if (statusRequest == null)
        {
            statusRequest = canBus.ReadSdoAsync(nodeId, SdoMi.DEV_Status);
        }
        else if (statusRequest.done)
        {
            if (statusRequest.response != null)
            {
                try
                {
                    status = statusRequest.responseData;
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
            statusRequest = null;
        }

    }
    public void UpdateErrorRegister()
    {
        error = canBus.ReadSdo(nodeId, SdoMi.DEV_ErrorReg);

    }
    public void ClearError()
    {
        canBus.WriteSdo(nodeId, SdoMi.DEV_Cmd, DeviceCommand.CMD_ClearError);

    }


#endif
}
