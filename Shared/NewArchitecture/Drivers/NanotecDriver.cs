using System;
using System.Collections;
using System.Threading;
using System.Threading.Tasks;
using TruOS.Shared;
using UnityEngine;

public class NanotecDriver : Driver, ILinearAxisDriver, IDIODriver
{
    [Configurable] public LinearAxisDevice axisDevice;
    [Configurable] public CanMasterDevice can;

    [Header("General")]
    [Configurable] public ushort index;
    [Configurable] public uint precisionFactor; // use 100 for most cases. That is a precision of 0.01mm.

    [Header("Homing")]
    [Configurable] public Homing homingSensor;
    [Configurable] public float homingAcceleration;
    [Configurable] public float switchSearchVelocity;
    [Configurable] public float zeroSearchVelocity;

    [Header("Absolute Move")]
    [Configurable] public float velocity;
    [Configurable] public float acceleration;
    [Configurable] public float feedrateFeed;
    [Configurable] public float feedrateShaftRevolutions;
    [Configurable] public uint gearRatioL;
    [Configurable] public uint gearRatioR;

    public enum Homing { Lsp, Lsn }

    private Task _controlTask = null;
    private CancellationTokenSource _controlCancel = null;
    private readonly TimeSpan _controlTaskWait = TimeSpan.FromMilliseconds(25);
    private readonly string _controlTaskName = "Control";

    JogCommand ILinearAxisDriver.velocityJog { set { velocityJog = value; } }
    JogCommand ILinearAxisDriver.positionJog { set { positionJog = value; } }

    private JogCommand? velocityJog = null;
    private JogCommand? positionJog = null;

    private NanotecInputOutputBits inputs = new();
    private NanotecInputOutputBits outputs = new();

    bool[] IDIODriver.inputs => (bool[])inputs;

    bool[] IDIODriver.outputs => (bool[])outputs;

#if ROBOT
    protected override void OnApplicationQuit()
    {
        Stop();
        StopControlTask();
        base.OnApplicationQuit();
    }

    public override void Initialize()
    {
        base.Initialize();

        if (Ownership == Ownership.Local)
        {
            OperationState = OperationState.Connecting;
            StartControlTask();
        }
    }

    private void StartControlTask()
    {
        _controlCancel = new CancellationTokenSource();
        CancellationToken token = _controlCancel.Token;

        _controlTask = Task.Run(async () =>
        {
            Debug.Log($"Starting {_controlTaskName} task");

            WaitForMotor(token);
            InitMotor();
            OperationState = OperationState.Ready;

            while (!token.IsCancellationRequested)
            {
                WaitForMotor(token);
                axisDevice.position = GetPosition() / precisionFactor;
                axisDevice.velocity = GetVelocity() / precisionFactor;

                inputs = GetNanotecInputs();
                outputs = GetNanotecOutputs();

                await Task.Delay(_controlTaskWait);
            }

            Debug.Log($"Stopped {_controlTaskName} task");
        }, token);
    }

    private void WaitForMotor(CancellationToken token)
    {
        bool ready;
        try
        {
            ready = MotorReady();
        }
        catch (Exception ex)
        {
            Debug.Log($"Waiting on Nanotec. Current issue: {ex.Message}");
            ready = false;
        }

        while (!ready && !token.IsCancellationRequested)
        {
            try
            {
                Statusword sw = GetStatusword();
                if (sw.fault)
                {
                    ResetFault();
                    if (MotorReady())
                    {
                        break;
                    }
                }

                InitialStateMachine();
                ready = MotorReady();
            }
            catch (Exception ex)
            {
                Debug.Log($"Waiting on Nanotec. Current issue: {ex.Message}");
                Thread.Sleep(TimeSpan.FromMilliseconds(100));
            }
        }
    }

    private void StopControlTask()
    {
        _controlCancel?.Cancel();

        if (_controlTask != null)
        {
            bool success = _controlTask.Wait(TimeSpan.FromMilliseconds(_controlTaskWait.TotalMilliseconds * 1.5));
            if (!success)
            {
                Debug.LogError($"{_controlTaskName} task did not finish.");
            }
            _controlTask = null;
        }

        _controlCancel?.Dispose();
        _controlCancel = null;
    }

    private void InitMotor()
    {
        SetUnits(PositionUnit.HundredthMillimeters(), TimeUnits.Second);

        SetMaxProfileVelocity((uint)(velocity * precisionFactor));
        SetSpeed((uint)(velocity * precisionFactor));

        SetMaxAcceleration((uint)(acceleration * precisionFactor));
        SetProfileAcceleration((uint)(acceleration * precisionFactor));

        SetFeedConstant(new FeedConstant(
            (uint)(feedrateFeed * precisionFactor),
            (uint)(feedrateShaftRevolutions * precisionFactor)));
        SetGearRatio(new(gearRatioL, gearRatioR));
    }
#endif

    public Statusword GetStatusword()
    {
        return Statusword.FromUShort(can.ReadSdo(index, SdoCiA402.Statusword));
    }

    public Controlword GetControlword()
    {
        return Controlword.FromUShort(can.ReadSdo(index, SdoCiA402.Controlword));
    }

    public bool SetControlword(Controlword cw)
    {
        return can.WriteSdo(index, SdoCiA402.Controlword, cw.ToUShort());
    }

    public bool SetReferenceAcceleration(uint acceleration)
    {
        return can.WriteSdo(index, SdoCiA402.ReferenceAcceleration, acceleration);
    }

    public bool SetReferenceSpeedSwitch(uint speed)
    {
        return can.WriteSdo(index, SdoCiA402.ReferenceSpeedSwitch, speed);
    }

    public bool SetReferenceSpeedZero(uint speed)
    {
        return can.WriteSdo(index, SdoCiA402.ReferenceSpeedZero, speed);
    }

    public bool SetProfileAcceleration(uint acceleration)
    {
        return can.WriteSdo(index, SdoCiA402.ProfileAcceleration, acceleration);
    }

    public bool SetProfileDeceleration(uint deceleration)
    {
        return can.WriteSdo(index, SdoCiA402.ProfileDeceleration, deceleration);
    }

    public bool SetSpeed(uint speed)
    {
        return can.WriteSdo(index, SdoCiA402.ProfileVelocity, speed);
    }

    public bool SetMaxMotorSpeed(uint speed)
    {
        return can.WriteSdo(index, SdoCiA402.MaxMotorSpeed, speed);
    }

    public bool SetTargetTorque(short torque)
    {
        return can.WriteSdo(index, SdoCiA402.TargetTorque, torque);
    }

    public int GetVelocity()
    {
        return can.ReadSdo(index, SdoCiA402.VelocityActualValue);
    }

    public int GetMotorCurrent()
    {
        return can.ReadSdo(index, SdoNanotec.MotorCurrent_IActualCurrent);
    }

    public int GetPosition()
    {
        return can.ReadSdo(index, SdoCiA402.PositionActualValue);
    }

    public uint GetProfileAcceleration(uint acceleration)
    {
        return can.ReadSdo(index, SdoCiA402.ProfileAcceleration);
    }

    public bool SwitchOperationMode(NanotecOperationMode operationalMode)
    {
        bool succ = can.WriteSdo(index, SdoCiA402.ModeOfOperation, (sbyte)operationalMode);
        if (succ)
        {
            sbyte mode = can.ReadSdo(index, SdoCiA402.ModeOfOperationDisplay);

            while (mode != (sbyte)operationalMode)
            {
                Thread.Sleep(TimeSpan.FromMilliseconds(10));
                mode = can.ReadSdo(index, SdoCiA402.ModeOfOperationDisplay);
            }
            return true;
        }
        else
        {
            return false;
        }
    }

    public bool MotorReady()
    {
        Statusword statusword = GetStatusword();
        return statusword.readyToSwitchOn && statusword.switchedOn && statusword.notQuickStop && !statusword.fault;
    }

    public bool InitialStateMachine()
    {
        Controlword cw = new();
        SetControlword(cw);

        cw.enableVoltage = true;
        cw.notQuickStop = true;
        SetControlword(cw);
        cw.switchedOn = true;
        SetControlword(cw);

        return MotorReady();
    }

    public bool ResetFault()
    {
        bool faultReset;
        Statusword sw = GetStatusword();
        if (!sw.fault && !sw.warning)
        {
            Debug.Log($"No fault or warning to reset for motor {index}");
            faultReset = true;
        }
        else
        {
            Controlword cw = GetControlword();

            cw.faultReset = false;
            SetControlword(cw);
            cw.faultReset = true;
            SetControlword(cw);
            cw.faultReset = false;
            SetControlword(cw);

            sw = GetStatusword();
            if (!sw.fault && !sw.warning)
            {
                Debug.Log($"Fault successfully reset for motor {index}");
                faultReset = true;
            }
            else
            {
                faultReset = true;
                if (sw.fault)
                {
                    Debug.LogError($"Could not reset fault for motor {index}");
                    faultReset = false;
                }
                if (sw.warning)
                {
                    Debug.LogWarning($"Could not reset warning for motor {index}");
                }
            }
        }

        sw = GetStatusword();

        if (faultReset || !sw.voltageEnabled)
        {
            bool ready = InitialStateMachine();

            if (ready)
            {
                Debug.Log($"Motor ID {index} is ready after fault reset");
                return true;
            }
            else
            {
                Debug.LogError($"Motor ID {index} could not successfully go through state machine after fault reset.");
                return false;
            }
        }

        return false;
    }

    public void GoToPositionAbsolute(int goal, bool immediateMove = false, bool passToNext = false)
    {
        can.WriteSdo(index, SdoCiA402.TargetPosition, goal);
        SwitchOperationMode(NanotecOperationMode.ProfilePosition);

        Controlword cw = GetControlword();
        cw.operationModeSpecificBit4 = false;
        SetControlword(cw);

        if (!cw.enableVoltage || !cw.notQuickStop || !cw.switchedOn)
        {
            InitialStateMachine();
        }

        cw.enableOperation = true;
        cw.operationModeSpecificBit5 = immediateMove;
        if (immediateMove)
        {
            cw.operationModeSpecificBit9 = false;
        }
        else
        {
            cw.operationModeSpecificBit9 = passToNext;
        }

        cw.operationModeSpecificBit4 = true;

        SetControlword(cw);
    }

    public void StartTorqueMove(short torque)
    {
        Controlword cw = GetControlword();
        SwitchOperationMode(NanotecOperationMode.ProfileTorque);
        SetTargetTorque(torque);

        cw.enableOperation = true;
        SetControlword(cw);
    }

    public void StartVelocityMove(int velocity)
    {
        Controlword cw = GetControlword();
        SwitchOperationMode(NanotecOperationMode.ProfileVelocity);
        SetVelocity(velocity);

        cw.enableOperation = true;
        SetControlword(cw);
    }

    public bool SetVelocity(int velocity)
    {
        return can.WriteSdo(index, SdoCiA402.TargetVelocity, velocity);
    }

    public bool IsReferenced()
    {
        sbyte origMode = can.ReadSdo(index, SdoCiA402.ModeOfOperationDisplay);
        SwitchOperationMode(NanotecOperationMode.Homing);

        Statusword status = GetStatusword();

        SwitchOperationMode((NanotecOperationMode)origMode);

        return status.operationModeSpecificBit12;
    }

    public bool SetHomeOffset(int offset)
    {
        return can.WriteSdo(index, SdoCiA402.HomeOffset, offset);
    }

    public bool SetHomingAcceleration(uint offset)
    {
        return can.WriteSdo(index, SdoCiA402.HomingAcceleration, offset);
    }

    public bool SetHomingSpeedSearchForSwitch(uint offset)
    {
        return can.WriteSdo(index, SdoCiA402.HomingSpeedSearchForSwitch, offset);
    }

    public bool SetHomingSpeedSearchForZero(uint offset)
    {
        return can.WriteSdo(index, SdoCiA402.HomingSpeedSearchForZero, offset);
    }

    public bool SetInputInverted(NanotecInputOutputBits inputBitMask)
    {
        uint input = inputBitMask.ToByte();
        return can.WriteSdo(index, SdoNanotec.InputInverted, input);
    }

    public bool SetDigitalInputsSpecialFunctionEnable(bool enableNLS, bool enablePLS, bool enableHS, bool enableINT)
    {
        BitArray bits = new(32);
        bits[0] = enableNLS;
        bits[1] = enablePLS;
        bits[2] = enableHS;
        bits[3] = enableINT;

        uint[] uintArr = new uint[1];
        bits.CopyTo(uintArr, 0);

        return can.WriteSdo(index, SdoNanotec.DigitalInputsSpecialFunctionEnable, uintArr[0]);
    }
    public bool SetMinimumCurrentForBlockDetection(int minimumCurrent)
    {
        return can.WriteSdo(index, SdoNanotec.MinimumCurrentForBlockDetection, minimumCurrent);
    }

    public bool SetPeriodOfBlocking(int blockingPeriod)
    {
        return can.WriteSdo(index, SdoNanotec.PeriodOfBlocking, blockingPeriod);
    }

    public bool SetHomingMethod(NanotecHomingMethod homingMethod)
    {
        return can.WriteSdo(index, SdoCiA402.HomingMethod, (sbyte)homingMethod);
    }

    public void StartReference(int homeOffset, uint homingAcceleration, uint velocitySearchForSwitch, uint velocitySearchForZero, bool useLsp)
    {
        SetHomeOffset(homeOffset);
        SetHomingAcceleration(homingAcceleration);
        SetHomingSpeedSearchForSwitch(velocitySearchForSwitch);
        SetHomingSpeedSearchForZero(velocitySearchForZero);

        if (useLsp)
        {
            SetInputInverted(new NanotecInputOutputBits() { Input2 = true });
        }
        else
        {
            SetInputInverted(new NanotecInputOutputBits() { Input1 = true });
        }

        if (useLsp)
        {
            SetDigitalInputsSpecialFunctionEnable(false, true, false, false);
        }
        else
        {
            SetDigitalInputsSpecialFunctionEnable(true, false, false, false);
        }

        SetMinimumCurrentForBlockDetection(1050);
        SetPeriodOfBlocking(200);

        SwitchOperationMode(NanotecOperationMode.Homing);

        if (useLsp)
        {
            SetHomingMethod(NanotecHomingMethod.PosLimitSwitch_PosDir);
        }
        else
        {
            SetHomingMethod(NanotecHomingMethod.NegLimitSwitch_NegDir);
        }

        Controlword cw = new()
        {
            enableVoltage = true,
            notQuickStop = true,
            switchedOn = true,
            enableOperation = true,
            operationModeSpecificBit4 = true
        };

        SetControlword(cw);
    }

    public bool IsReferenceFinished()
    {
        Statusword status = GetStatusword();
        return status.target && status.operationModeSpecificBit12;
    }

    public void Stop()
    {

        Controlword cw = new()
        {
            switchedOn = true,
            enableVoltage = true,
            notQuickStop = false,
            enableOperation = false
        };

        SetControlword(cw);
    }

    public void Continue()
    {
        var origMode = (NanotecOperationMode)can.ReadSdo(index, SdoCiA402.ModeOfOperationDisplay);

        Controlword cw = GetControlword();
        switch (origMode)
        {
            case NanotecOperationMode.Homing:
                cw.operationModeSpecificBit4 = true;
                SetControlword(cw);
                break;
            case NanotecOperationMode.ProfilePosition:
                cw.halt = false;
                SetControlword(cw);
                break;
            case NanotecOperationMode.ProfileVelocity:
                cw.halt = false;
                SetControlword(cw);
                break;
            case NanotecOperationMode.ProfileTorque:
                cw.halt = false;
                SetControlword(cw);
                break;
            default:
                Debug.LogError($"No Continue option defined for current operational mode ({origMode}).");
                break;
        }
    }

    public NanotecInputOutputBits GetNanotecInputs()
    {
        uint ins = can.ReadSdo(index, SdoCiA402.DigitalInputs);

        // Current IO state starts at bit 16 for Input 1
        NanotecInputOutputBits result = new()
        {
            Input1 = ((ins >> 16) & 1) == 1,
            Input2 = ((ins >> 17) & 1) == 1,
            Input3 = ((ins >> 18) & 1) == 1,
            Input4 = ((ins >> 19) & 1) == 1,
            Input5 = ((ins >> 20) & 1) == 1,
            Input6 = ((ins >> 21) & 1) == 1,
            Input7 = ((ins >> 22) & 1) == 1,
            Input8 = ((ins >> 23) & 1) == 1
        };

        return result;
    }

    public bool SetNanotecOutputs(NanotecInputOutputBits bits)
    {
        uint outs = (uint)bits.ToByte() << 16;
        return can.WriteSdo(index, SdoCiA402.DigitalOutputs, outs);
    }

    public NanotecInputOutputBits GetNanotecOutputs()
    {
        uint ins = can.ReadSdo(index, SdoCiA402.DigitalOutputs);

        // Current IO state starts at bit 16 for Output 1
        NanotecInputOutputBits result = new()
        {
            Input1 = ((ins >> 16) & 1) == 1,
            Input2 = ((ins >> 17) & 1) == 1,
            Input3 = ((ins >> 18) & 1) == 1,
            Input4 = ((ins >> 19) & 1) == 1,
            Input5 = ((ins >> 20) & 1) == 1,
            Input6 = ((ins >> 21) & 1) == 1,
            Input7 = ((ins >> 22) & 1) == 1,
            Input8 = ((ins >> 23) & 1) == 1
        };

        return result;
    }

    public bool SetSiUnitPosition(PositionUnit positionUnit)
    {
        uint posUint = BitConverter.ToUInt32(positionUnit.ToBytes());
        return can.WriteSdo(index, SdoCiA402.SiUnitPosition, posUint);
    }

    public bool SetSiUnitVelocity(SpeedUnit speedUnit)
    {
        uint speedUint = BitConverter.ToUInt32(speedUnit.ToBytes());
        return can.WriteSdo(index, SdoCiA402.SiUnitVelocity, speedUint);
    }

    public bool SetGearRatioMotorRevolutions(uint motorRevolutions)
    {
        return can.WriteSdo(index, SdoCiA402.GearRatioMotorRevolutions, motorRevolutions);
    }

    public bool SetGearRatioShaftRevolutions(uint shaftRevolutions)
    {
        return can.WriteSdo(index, SdoCiA402.GearRatioShaftRevolutions, shaftRevolutions);
    }

    public bool SetFeedConstantFeed(uint feed)
    {
        return can.WriteSdo(index, SdoCiA402.FeedConstantFeed, feed);
    }

    public bool SetFeedConstantShaftRevolutions(uint shaftRevolutions)
    {
        return can.WriteSdo(index, SdoCiA402.FeedConstantShaftRevolutions, shaftRevolutions);
    }

    public bool SetGearRatio(GearRatio gearRatio)
    {
        return SetGearRatioMotorRevolutions(gearRatio.motorRevolutions) &&
            SetGearRatioShaftRevolutions(gearRatio.shaftRevolutions);
    }

    public bool SetFeedConstant(FeedConstant feedConstant)
    {
        return SetFeedConstantFeed(feedConstant.feed) && SetFeedConstantShaftRevolutions(feedConstant.shaftRevolutions);
    }

    public bool SetMaxProfileVelocity(uint velocity)
    {
        return can.WriteSdo(index, SdoCiA402.MaxProfileVelocity, velocity);
    }

    public bool SetMaxAcceleration(uint acceleration)
    {
        return can.WriteSdo(index, SdoCiA402.MaxAcceleration, acceleration);
    }

    public bool SetMaxDeceleration(uint deceleration)
    {
        return can.WriteSdo(index, SdoCiA402.MaxDeceleration, deceleration);
    }

    public bool SetQuickStopDeceleration(uint deceleration)
    {
        return can.WriteSdo(index, SdoCiA402.QuickStopDeceleration, deceleration);
    }

    private void SetUnits(PositionUnit positionUnit, TimeUnits timeUnit)
    {
        Controlword cw = GetControlword();
        bool alreadyEnabled = cw.enableOperation;

        if (alreadyEnabled)
        {
            cw.enableOperation = false;
            SetControlword(cw);
        }

        SetSiUnitPosition(positionUnit);
        SetSiUnitVelocity(new SpeedUnit(positionUnit, timeUnit));

        if (alreadyEnabled)
        {
            cw.enableOperation = true;
            SetControlword(cw);
        }
    }

    void ILinearAxisDriver.Homing()
    {
        if (!IsReferenced())
        {
            InitialStateMachine();
            StartReference(0,
                (uint)(homingAcceleration * precisionFactor),
                (uint)(switchSearchVelocity * precisionFactor),
                (uint)(zeroSearchVelocity * precisionFactor),
                homingSensor switch
                {
                    Homing.Lsp => true,
                    Homing.Lsn => false,
                    _ => throw new Exception(),
                });

            while (!IsReferenceFinished())
            {
                Thread.Sleep(TimeSpan.FromMilliseconds(100));
            }
        }
    }

    void ILinearAxisDriver.GotoPosition(float pos)
    {
        GoToPositionAbsolute((int)(pos * precisionFactor));
    }

    void ILinearAxisDriver.GotoPositionRelative(float pos)
    {
        GoToPositionAbsolute((int)((axisDevice.position + pos) * precisionFactor));
    }

    void IDIODriver.SetOutput(int index, bool value)
    {
        NanotecInputOutputBits bits = GetNanotecOutputs();
        bits[index] = value;
        SetNanotecOutputs(bits);
    }

    public readonly struct SdoNanotec
    {
        public static readonly SDO<int, int> MinimumCurrentForBlockDetection = new(0x203A, 1);
        public static readonly SDO<int, int> PeriodOfBlocking = new(0x203A, 2);
        public static readonly SDO<int, Void> MotorCurrent_Id = new(0x2039, 1);
        public static readonly SDO<int, Void> MotorCurrent_Iq = new(0x2039, 2);
        public static readonly SDO<int, Void> MotorCurrent_Ialpha = new(0x2039, 3);
        public static readonly SDO<int, Void> MotorCurrent_Ibeta = new(0x2039, 4);
        public static readonly SDO<int, Void> MotorCurrent_IActualCurrent = new(0x2039, 5);

        public static readonly SDO<uint, uint> DigitalInputsSpecialFunctionEnable = new(0x3240, 1);
        public static readonly SDO<uint, uint> InputInverted = new(0x3240, 2);
    }

    public enum NanotecOperationMode : sbyte
    {
        AutoSetup = -2,
        TactDirectionMode = -1,
        NoModeChange_Or_NoModeAssigned = 0,
        Homing = 6,
        ProfilePosition = 1,
        ProfileVelocity = 3,
        ProfileTorque = 4
    }

    public struct NanotecInputOutputBits
    {
        public bool Input1;
        public bool Input2;
        public bool Input3;
        public bool Input4;
        public bool Input5;
        public bool Input6;
        public bool Input7;
        public bool Input8;

        public bool this[int index]
        {
            readonly get => index switch
            {
                0 => Input1,
                1 => Input2,
                2 => Input3,
                3 => Input4,
                4 => Input5,
                5 => Input6,
                6 => Input7,
                7 => Input8,
                _ => throw new ArgumentOutOfRangeException("index"),
            };

            set
            {
                switch (index)
                {
                    case 0:
                        Input1 = value;
                        break;
                    case 1:
                        Input2 = value;
                        break;
                    case 2:
                        Input3 = value;
                        break;
                    case 3:
                        Input4 = value;
                        break;
                    case 4:
                        Input5 = value;
                        break;
                    case 5:
                        Input6 = value;
                        break;
                    case 6:
                        Input7 = value;
                        break;
                    case 7:
                        Input8 = value;
                        break;
                    default:
                        throw new ArgumentOutOfRangeException("index");
                }
            }
        }

        public static explicit operator bool[](NanotecInputOutputBits bits)
        {
            return new bool[] { bits.Input1, bits.Input2, bits.Input3, bits.Input4, bits.Input5, bits.Input6, bits.Input7, bits.Input8 };
        }

        public readonly byte ToByte()
        {
            BitArray bits = new(8);

            bits[0] = Input1;
            bits[1] = Input2;
            bits[2] = Input3;
            bits[3] = Input4;
            bits[4] = Input5;
            bits[5] = Input6;
            bits[6] = Input7;
            bits[7] = Input8;

            byte[] aByte = new byte[1];
            bits.CopyTo(aByte, 0);
            return aByte[0];
        }
    }

    // There are 51 homing methods.
    // See ReferencingNotes.txt for some details and section 6.5.2 (Referenzfahrt-Methode [Referencing-Method]) in
    // the manual (page 82 in the German manual) for some more details (especially pictures).
    public enum NanotecHomingMethod : sbyte
    {
        NegLimitSwitch_NegDir_ImpulseR = 1,
        PosLimitSwitch_PosDir_ImpulseL = 2,
        ReferenceSwitch_LeftSide_PosDir_ImpulseL = 3,
        ReferenceSwitch_LeftSide_PosDir_ImpulseR = 4,
        ReferenceSwitch_RightSide_NegDir_ImpulseL = 5,
        ReferenceSwitch_RightSide_NegDir_ImpulseR = 6,
        ReferenceSwitch_LeftSide_PosDir_LimitReverse_ImpulseL = 7,
        ReferenceSwitch_LeftSide_PosDir_LimitReverse_ImpulseR = 8,
        ReferenceSwitch_RightSide_PosDir_LimitReverse_ImpulseL = 9,
        ReferenceSwitch_RightSide_PosDir_LimitReverse_ImpulseR = 10,
        ReferenceSwitch_RightSide_NegDir_LimitReverse_ImpulseR = 11,
        ReferenceSwitch_RightSide_NegDir_LimitReverse_ImpulseL = 12,
        ReferenceSwitch_LeftSide_NegDir_LimitReverse_ImpulseR = 13,
        ReferenceSwitch_LeftSide_NegDir_LimitReverse_ImpulseL = 14,
        NegLimitSwitch_NegDir = 17,
        PosLimitSwitch_PosDir = 18,
        ReferenceSwitch_LeftSide_PosDir_RightApproach = 19,
        ReferenceSwitch_LeftSide_PosDir_LeftApproach = 20,
        ReferenceSwitch_RightSide_NegDir_LeftApproach = 21,
        ReferenceSwitch_RightSide_NegDir_RightApproach = 22,
        ReferenceSwitch_LeftSide_PosDir_RightApproach_LimitReverse = 23,
        ReferenceSwitch_LeftSide_PosDir_LeftApproach_LimitReverse = 24,
        ReferenceSwitch_RightSide_PosDir_RightApproach_LimitReverse = 25,
        ReferenceSwitch_RightSide_PosDir_LeftApproach_LimitReverse = 26,
        ReferenceSwitch_RightSide_NegDir_LeftApproach_LimitReverse = 27,
        ReferenceSwitch_RightSide_NegDir_RightApproach_LimitReverse = 28,
        ReferenceSwitch_LeftSide_NegDir_LeftApproach_LimitReverse = 29,
        ReferenceSwitch_LeftSide_NegDir_RightApproach_LimitReverse = 30,
        CurrentPosition_ImpulseL = 33,
        CurrentPosition_ImpulseR = 34,
        CurrentPosition = 35,
        Block_NegDir_ImpulseR = -1,
        Block_PosDir_ImpulseL = -2,
        ReferenceSwitch_LeftSide_PosDir_ImpulseL_BlockReverse = -7,
        ReferenceSwitch_LeftSide_PosDir_ImpulseR_BlockReverse = -8,
        ReferenceSwitch_RightSide_PosDir_ImpulseL_BlockReverse = -9,
        ReferenceSwitch_RightSide_PosDir_ImpulseR_BlockReverse = -10,
        ReferenceSwitch_RightSide_NegDir_ImpulseR_BlockReverse = -11,
        ReferenceSwitch_RightSide_NegDir_ImpulseL_BlockReverse = -12,
        ReferenceSwitch_LeftSide_NegDir_ImpulseR_BlockReverse = -13,
        ReferenceSwitch_LeftSide_NegDir_ImpulseL_BlockReverse = -14,
        Block_NegDir = -17,
        Block_PosDir = -18,
        ReferenceSwitch_LeftSide_PosDir_RightApproach_BlockReverse = -23,
        ReferenceSwitch_LeftSide_PosDir_LeftApproach_BlockReverse = -24,
        ReferenceSwitch_RightSide_PosDir_RightApproach_BlockReverse = -25,
        ReferenceSwitch_RightSide_PosDir_LeftApproach_BlockReverse = -26,
        ReferenceSwitch_RightSide_NegDir_LeftApproach_BlockReverse = -27,
        ReferenceSwitch_RightSide_NegDir_RightApproach_BlockReverse = -28,
        ReferenceSwitch_LeftSide_NegDir_LeftApproach_BlockReverse = -29,
        ReferenceSwitch_LeftSide_NegDir_RightApproach_BlockReverse = -30
    }

    public struct Polarity
    {
        // Bit 6: VEL(Velocity)
        // If true, reverses the spin direction in the following modes:
        //  - Profile Velocity Mode
        //  - Cyclic Synchronous Velocity Mode

        // Bit 7: POS(Position)
        // If true, reverses the spin direction in the following modes:
        //  - Profile Position Mode
        //  - Cyclic Synchronous Position Mode

        public bool profileVelocityReversed;
        public bool profilePositionReversed;

        public byte[] ToBytes()
        {
            byte[] bytes = new byte[1];

            BitArray bits = new(new byte[] { 0 });

            bits[6] = profileVelocityReversed;
            bits[7] = profilePositionReversed;

            bits.CopyTo(bytes, 0);

            return bytes;
        }

        public static Polarity FromBytes(byte[] polarityByte)
        {
            if (polarityByte.Length != 1)
            {
                throw new ArgumentException($"Invalid number of bytes for Polarity. Expected 1 got {polarityByte.Length}.");
            }

            BitArray polarityBits = new(polarityByte);

            return new Polarity()
            {
                profileVelocityReversed = polarityBits[6],
                profilePositionReversed = polarityBits[7]
            };
        }

        public override string ToString()
        {
            return $"Profile Velocity: {(profileVelocityReversed ? "Reversed" : "Regular")} direction" +
                $" -- Profile Position: {(profilePositionReversed ? "Reversed" : "Regular")} direction" +
                $"";
        }
    }

    public readonly struct ErrorRegister
    {
        public readonly bool gen;  // General error
        public readonly bool cur;  // Current
        public readonly bool vol;  // Voltage
        public readonly bool temp;  // Temperature
        public readonly bool com;  // Communication
        public readonly bool prof;  // Relates to the device profile
        public readonly bool res;  // Reserved, always "0"
        public readonly bool man;  // Manufacturer-specific
        public readonly byte errorByte;

        public bool Any()
        {
            return gen || cur || vol || temp || com || prof || res || man;
        }

        public override string ToString()
        {
            if (gen) { return $"General error"; }
            if (cur) { return $"Current"; }
            if (vol) { return $"Voltage"; }
            if (temp) { return $"Temperature"; }
            if (com) { return $"Communication"; }
            if (prof) { return $"Device profile related"; }
            if (res) { return $"Reserved, always 0"; }
            if (man) { return $"Manufacturer-specific"; }

            return "No Error";
        }

        public ErrorRegister(byte[] errorByte)
        {
            if (errorByte.Length != 1)
            {
                throw new ArgumentException("Only one error byte allowed");
            }

            this.errorByte = errorByte[0];
            BitArray bits = new(errorByte);

            gen = bits[0];
            cur = bits[1];
            vol = bits[2];
            temp = bits[3];
            com = bits[4];
            prof = bits[5];
            res = bits[6];
            man = bits[7];
        }
    }

    public readonly struct PredefinedError
    {
        public readonly ErrorNumber errNumber;
        public readonly ErrorRegister errClass;
        public readonly ErrorCode errCode;

        public PredefinedError(byte[] errorBytes)
        {
            if (errorBytes.Length == 4)
            {
                errNumber = (ErrorNumber)errorBytes[3];
                errClass = new ErrorRegister(new byte[] { errorBytes[2] });
                errCode = (ErrorCode)BitConverter.ToUInt16(errorBytes, 0);
            }
            else
            {
                throw new ArgumentException($"Bad Predefined Error bytes: {string.Join(" ", errorBytes)}");
            }
        }

        public override string ToString()
        {
            return $"" +
                $"Error Class ({errClass.errorByte}): {errClass}" + Environment.NewLine +
                $"Error Number ({(byte)errNumber}): {GetErrorNumberDescription(errNumber)}" + Environment.NewLine +
                $"Error Code (0x{(ushort)errCode:X}): {GetErrorCodeDescription(errCode)}" +
                $"";
        }

        // Taken from the Nanotec Technical Manual PD4-E
        // Not sure if these are standardized or not, but let's just pretend they are.
        public static string GetErrorNumberDescription(ErrorNumber errorNumber)
        {
            return errorNumber switch
            {
                ErrorNumber.WatchdogReset => "Watchdog-Reset",
                ErrorNumber.InputvoltagePlusUbTooHigh => "Input voltage (+Ub) too high",
                ErrorNumber.OutputcurrentTooHigh => "Output current too high",
                ErrorNumber.InputvoltagePlusUbTooLow => "Input voltage (+Ub) too low",
                ErrorNumber.ErrorAtFieldbus => "Error at fieldbus",
                ErrorNumber.NMTmastertNodeGuardingRequest => "CANopen only: NMT master takes too long to send Nodeguarding request",
                ErrorNumber.Sensor1 => "Sensor 1 (see 3204h): Error through electrical fault or defective hardware",
                ErrorNumber.Sensor2 => "Sensor 2 (see 3204h): Error through electrical fault or defective hardware",
                ErrorNumber.Sensor3 => "Sensor 3 (see 3204h): Error through electrical fault or defective hardware",
                ErrorNumber.PositiveLimitSwitchExceeded => "Warning: Positive limit switch exceeded",
                ErrorNumber.NegativeLimitSwitchExceeded => "Warning: Negative limit switch exceeded",
                ErrorNumber.Overtemperature => "Overtemperature error",
                ErrorNumber.FollowingError => "The values of object 6065h (Following Error Window) and object 6066h (Following Error Time Out) were exceeded; a fault was triggered.",
                ErrorNumber.NonVolatileMemoryFull => "Warning: Nonvolatile memory full. The current save process could not be completed; parts of the data of the save process are lost. Controller must be restarted for cleanup work.",
                ErrorNumber.MotorBlocked => "Motor blocked",
                ErrorNumber.NonVolatileMemoryDamaged => "Warning: Nonvolatile memory damaged; controller must be restarted for cleanup work (all saved objects are reset to default).",
                ErrorNumber.SlaveTookTooLongToSendPDOmessages => "CANopen only: Slave took too long to send PDO messages.",
                ErrorNumber.SensorN => "Sensor n (see 3204h), where n is greater than 3: Error through electrical fault or defective hardware",
                ErrorNumber.PDOnotProcessed => "CANopen only: PDO not processed due to a length error",
                ErrorNumber.PDOlengthExceeded => "CANopen only: PDO length exceeded",
                ErrorNumber.RestartTheControllerNonVolatileMemoryFullCorrupt => "Warning: Restart the controller to avoid future errors when saving (nonvolatile memory full/corrupt).",
                ErrorNumber.RatedCurrentMustBeSet => "Rated current must be set (203Bh:01h/6075h)",
                ErrorNumber.EncoderResolution => "Encoder resolution, number of pole pairs and some other values are incorrect.",
                ErrorNumber.MotorCurrentIsTooHigh => "Motor current is too high, adjust the PI parameters.",
                ErrorNumber.InternalSoftwareError => "Internal software error, generic",
                ErrorNumber.CurrentTooHighAtDigitalOutput => "Current too high at digital output",
                ErrorNumber.UnexpectedSyncLength => "CANopen only: Unexpected sync length",
                ErrorNumber.ErrorInSpeedMonitoring => "Error in speed monitoring: slippage error too large",
                ErrorNumber.CorrectionFactorForReferenceVoltageMissing => "Internal error: Correction factor for reference voltage missing in the OTP",
                ErrorNumber.BallastResistorThermallyOverloaded => "Warning: Ballast resistor thermally overloaded",
                ErrorNumber.InterlockError => "Interlock error: Bit 3 in 60FDh is set to \"0\", the motor may not start (see the section Interlock function in the chapter Digital inputs)",
                _ => $"Unknown error number {(byte)errorNumber}",
            };
        }

        public static string GetErrorCodeDescription(ErrorCode errorCode)
        {
            return errorCode switch
            {
                ErrorCode.GeneralError => "General error",
                ErrorCode.ControllerOutputCurrentTooLarge => "Current at the controller output too large",
                ErrorCode.OvervoltageUndervoltageAtControllerInput => "Overvoltage/undervoltage at controller input",
                ErrorCode.TemperatureErrorWithinTheController => "Temperature error within the controller",
                ErrorCode.InterlockError => "Interlock error: Bit 3 in 60FDh is set to \"0\", the motor may not start (see the section Interlock function in the chapter Digital inputs)",
                ErrorCode.SoftwareResetWatchdog => "Software reset (watchdog)",
                ErrorCode.InternalSoftwareErrorGeneric => "Internal software error, generic",
                ErrorCode.RatedCurrentMustBeSet => "Rated current must be set (203Bh:01h/6075h)",
                ErrorCode.BallastResistorThermallyOverloaded => "Warning: Ballast resistor thermally overloaded",
                ErrorCode.MotorBlocked => "Motor blocked",
                ErrorCode.CorrectionFactorForReferenceVoltageMissing => "Internal error: Correction factor for reference voltage missing in the OTP",
                ErrorCode.Sensor1Faulty => "Sensor 1 (see 3204h) faulty",
                ErrorCode.Sensor2Faulty => "Sensor 2 (see 3204h) faulty",
                ErrorCode.SensorNFaulty => "Sensor n (see 3204h), where n is greater than 2",
                ErrorCode.NonvolatileMemoryFullOrCorrupt => "Warning: Nonvolatile memory full or corrupt; restart the controller for cleanup work",
                ErrorCode.ErrorDuringFieldbusMonitoring => "Error during fieldbus monitoring",
                ErrorCode.LifeGuardOrHeartbeatError => "CANopen only: \"Life Guard\" error or \"Heartbeat\" error",
                ErrorCode.SlaveTookTooLongToSendPDO => "CANopen only: Slave took too long to send PDO messages.",
                ErrorCode.PDOWasNotProcessed => "CANopen only: PDO was not processed due to a length error",
                ErrorCode.PDOLengthExceeded => "CANopen only: PDO length exceeded",
                ErrorCode.UnexpectedSyncLength => "CANopen only: unexpected sync length",
                ErrorCode.SlippageErrorTooLarge => "Error in speed monitoring: slippage error too large",
                ErrorCode.FollowingErrorTooLarge => "Position monitoring error: Following error too large",
                ErrorCode.LimitSwitchExceeded => "Position monitoring error: Limit switch exceeded",
                _ => $"Unknown error code {(ushort)errorCode}",
            };
        }

        public enum ErrorNumber : byte
        {
            WatchdogReset = 0,
            InputvoltagePlusUbTooHigh = 1,
            OutputcurrentTooHigh = 2,
            InputvoltagePlusUbTooLow = 3,
            ErrorAtFieldbus = 4,
            NMTmastertNodeGuardingRequest = 6,
            Sensor1 = 7,
            Sensor2 = 8,
            Sensor3 = 9,
            PositiveLimitSwitchExceeded = 10,
            NegativeLimitSwitchExceeded = 11,
            Overtemperature = 12,
            FollowingError = 13,
            NonVolatileMemoryFull = 14,
            MotorBlocked = 15,
            NonVolatileMemoryDamaged = 16,
            SlaveTookTooLongToSendPDOmessages = 17,
            SensorN = 18,
            PDOnotProcessed = 19,
            PDOlengthExceeded = 20,
            RestartTheControllerNonVolatileMemoryFullCorrupt = 21,
            RatedCurrentMustBeSet = 22,
            EncoderResolution = 23,
            MotorCurrentIsTooHigh = 24,
            InternalSoftwareError = 25,
            CurrentTooHighAtDigitalOutput = 26,
            UnexpectedSyncLength = 27,
            ErrorInSpeedMonitoring = 30,
            CorrectionFactorForReferenceVoltageMissing = 32,
            BallastResistorThermallyOverloaded = 40,
            InterlockError = 46
        }

        public enum ErrorCode : ushort
        {
            GeneralError = 0x1000,
            ControllerOutputCurrentTooLarge = 0x2300,
            OvervoltageUndervoltageAtControllerInput = 0x3100,
            TemperatureErrorWithinTheController = 0x4200,
            InterlockError = 0x5440,
            SoftwareResetWatchdog = 0x6010,
            InternalSoftwareErrorGeneric = 0x6100,
            RatedCurrentMustBeSet = 0x6320,
            BallastResistorThermallyOverloaded = 0x7113,
            MotorBlocked = 0x7121,
            CorrectionFactorForReferenceVoltageMissing = 0x7200,
            Sensor1Faulty = 0x7305,
            Sensor2Faulty = 0x7306,
            SensorNFaulty = 0x7307,
            NonvolatileMemoryFullOrCorrupt = 0x7600,
            ErrorDuringFieldbusMonitoring = 0x8100,
            LifeGuardOrHeartbeatError = 0x8130,
            SlaveTookTooLongToSendPDO = 0x8200,
            PDOWasNotProcessed = 0x8210,
            PDOLengthExceeded = 0x8220,
            UnexpectedSyncLength = 0x8240,
            SlippageErrorTooLarge = 0x8400,
            FollowingErrorTooLarge = 0x8611,
            LimitSwitchExceeded = 0x8612
        }
    }

    public readonly struct GearRatio
    {
        public readonly uint motorRevolutions;
        public readonly uint shaftRevolutions;

        public GearRatio(uint motorRevolutions, uint shaftRevolutions)
        {
            this.motorRevolutions = motorRevolutions;
            this.shaftRevolutions = shaftRevolutions;
        }

        public override string ToString()
        {
            return $"{motorRevolutions}:{shaftRevolutions}";
        }
    }

    public readonly struct FeedConstant
    {
        public readonly uint feed;
        public readonly uint shaftRevolutions;

        public FeedConstant(uint feed, uint shaftRevolutions)
        {
            this.feed = feed;
            this.shaftRevolutions = shaftRevolutions;
        }

        public override string ToString()
        {
            return $"{feed}:{shaftRevolutions}";
        }
    }

    public readonly struct PositionUnit
    {
        public readonly UnitsFactor factor;
        public readonly PositionUnits unit;

        public PositionUnit(UnitsFactor factor, PositionUnits unit)
        {
            this.factor = factor;
            this.unit = unit;
        }

        public static PositionUnit Millimeters()
        {
            return new PositionUnit(UnitsFactor.Thousandth, PositionUnits.Meter);
        }

        public static PositionUnit Meters()
        {
            return new PositionUnit(UnitsFactor.One, PositionUnits.Meter);
        }

        public static PositionUnit Radians()
        {
            return new PositionUnit(UnitsFactor.One, PositionUnits.Radian);
        }

        public static PositionUnit Degree()
        {
            return new PositionUnit(UnitsFactor.One, PositionUnits.Degree);
        }

        public static PositionUnit Mikrometers()
        {
            return new PositionUnit(UnitsFactor.Millionth, PositionUnits.Meter);
        }

        // 10 Mikrometers
        public static PositionUnit HundredthMillimeters()
        {
            return new PositionUnit(UnitsFactor.HundredThousandth, PositionUnits.Meter);
        }

        public byte[] ToBytes()
        {
            byte[] bytes = new byte[4];

            bytes[0] = 0x00;
            bytes[1] = 0x00;
            bytes[2] = (byte)unit;
            bytes[3] = (byte)factor;

            //Array.Reverse(bytes);
            return bytes;
        }

        public static PositionUnit FromBytes(byte[] bytes)
        {
            if (bytes.Length != 4)
            {
                throw new ArgumentException();
            }

            PositionUnits unit;
            UnitsFactor factor;

            if (Enum.IsDefined(typeof(PositionUnits), bytes[2]))
            {
                unit = (PositionUnits)bytes[2];
            }
            else
            {
                throw new ArgumentException($"Unknown position unit: {bytes[2]}");
            }

            if (Enum.IsDefined(typeof(UnitsFactor), bytes[3]))
            {
                factor = (UnitsFactor)bytes[3];
            }
            else
            {
                throw new ArgumentException($"Unknown unit factor: {bytes[3]}");
            }

            return new PositionUnit(factor, unit);
        }

        public override string ToString()
        {
            if (factor == UnitsFactor.HundredThousandth && unit == PositionUnits.Meter)
            {
                return "mm * 0.01";
            }

            if (factor == UnitsFactor.Thousandth && unit == PositionUnits.Meter)
            {
                return "mm";
            }

            if (factor == UnitsFactor.Millionth && unit == PositionUnits.Meter)
            {
                return "�m";
            }

            string factorString = factor switch
            {
                UnitsFactor.Million => $"10^6",
                UnitsFactor.HundredThousand => $"10^5",
                UnitsFactor.TenThousand => $"10^4",
                UnitsFactor.Thousand => $"1000",
                UnitsFactor.Hundred => $"100",
                UnitsFactor.Ten => $"10",
                UnitsFactor.One => $"1",
                UnitsFactor.Tenth => $"0.1",
                UnitsFactor.Hundredth => $"0.01",
                UnitsFactor.Thousandth => $"0.001",
                UnitsFactor.TenThousandth => $"10^-4",
                UnitsFactor.HundredThousandth => $"10^-5",
                UnitsFactor.Millionth => $"10^-6",
                _ => $"???",
            };
            string unitString = unit switch
            {
                PositionUnits.Meter => "m",
                PositionUnits.Inch => "in",
                PositionUnits.Foot => "ft",
                PositionUnits.Grade => "g",
                PositionUnits.Radian => "rad",
                PositionUnits.Degree => "�",
                PositionUnits.Arcminute => "'",
                PositionUnits.Arcsecond => "\"",
                PositionUnits.MechanicalRevolution => "mechanical revolution(s)",
                PositionUnits.EncoderIncrement => "encoder increment(s)",
                PositionUnits.Step => "step(s)",
                PositionUnits.ElectricalPole => "electrical pole(s)",
                PositionUnits.Dimensionless => "dimensionless",
                _ => "Unknown",
            };
            return $"{factorString}{unitString}";
        }
    }

    public readonly struct SpeedUnit
    {
        public readonly PositionUnit positionUnit;
        public readonly TimeUnits timeUnit;

        public SpeedUnit(PositionUnit positionUnit, TimeUnits timeUnit)
        {
            this.positionUnit = positionUnit;
            this.timeUnit = timeUnit;
        }

        public SpeedUnit(UnitsFactor factor, PositionUnits unit, TimeUnits timeUnit)
        {
            positionUnit = new PositionUnit(factor, unit);
            this.timeUnit = timeUnit;
        }

        public static SpeedUnit MillimetersPerSecond()
        {
            return new SpeedUnit(PositionUnit.Millimeters(), TimeUnits.Second);
        }

        public static SpeedUnit RevolutionsPerMinute()
        {
            return new SpeedUnit(new PositionUnit(UnitsFactor.One, PositionUnits.MechanicalRevolution), TimeUnits.Minute);
        }

        public override string ToString()
        {
            string timeUnitStr = timeUnit switch
            {
                TimeUnits.Second => "s",
                TimeUnits.Minute => "min",
                TimeUnits.Hour => "h",
                TimeUnits.Day => "d",
                TimeUnits.Year => "a",
                _ => "?t",
            };
            return $"{positionUnit}/{timeUnitStr}";
        }

        public byte[] ToBytes()
        {
            byte[] bytes = new byte[4];

            bytes[0] = 0x00;
            bytes[1] = (byte)timeUnit;
            bytes[2] = (byte)positionUnit.unit;
            bytes[3] = (byte)positionUnit.factor;

            //Array.Reverse(bytes);
            return bytes;
        }

        public static SpeedUnit FromBytes(byte[] bytes)
        {
            if (bytes.Length != 4)
            {
                throw new ArgumentException();
            }

            TimeUnits timeUnit;
            PositionUnits unit;
            UnitsFactor factor;

            if (Enum.IsDefined(typeof(TimeUnits), bytes[1]))
            {
                timeUnit = (TimeUnits)bytes[1];
            }
            else
            {
                throw new ArgumentException($"Unknown time unit: {bytes[1]}");
            }

            if (Enum.IsDefined(typeof(PositionUnits), bytes[2]))
            {
                unit = (PositionUnits)bytes[2];
            }
            else
            {
                throw new ArgumentException($"Unknown position unit: {bytes[2]}");
            }

            if (Enum.IsDefined(typeof(UnitsFactor), bytes[3]))
            {
                factor = (UnitsFactor)bytes[3];
            }
            else
            {
                throw new ArgumentException($"Unknown unit factor: {bytes[3]}");
            }

            return new SpeedUnit(new PositionUnit(factor, unit), timeUnit);
        }
    }

    public readonly struct MotorStatus
    {
        public readonly bool fault;
        public readonly bool warning;
        public readonly bool ready;

        public readonly Statusword statusword;

        public MotorStatus(bool fault, bool warning, bool ready, Statusword statusword)
        {
            this.fault = fault;
            this.warning = warning;
            this.ready = ready;
            this.statusword = statusword;
        }
    }

    public enum OperationalMode
    {
        AutoSetup = -2,
        TactDirectionMode = -1,
        NoModeChange_Or_NoModeAssigned = 0,
        Homing = 6,
        ProfilePosition = 1,
        ProfileVelocity = 3,
        ProfileTorque = 4
    }

    public enum MotionProfileType
    {
        TrapezoidalRamp = 0,
        RampWithLimitedJerk = 3
    }

    public enum CanOpenNetworkCommand : byte
    {
        Operational = 0x01, // Switch to the "Operational" state
        Stop = 0x02, // Switch to the "Stop" state
        PreOperational = 0x80, // Switch to the "Pre-Operational" state
        ResetNode = 0x81, // Reset Node
        ResetCommunication = 0x82 // Reset Communication
    }

    public enum PositionUnits : byte
    {
        Meter = 0x01,
        Inch = 0xC1,
        Foot = 0xC2,
        Grade = 0x40,
        Radian = 0x10,
        Degree = 0x41,
        Arcminute = 0x42,
        Arcsecond = 0x43,
        MechanicalRevolution = 0xB4,
        EncoderIncrement = 0xB5,
        Step = 0xAC,
        ElectricalPole = 0xC0,
        Dimensionless = 0x00
    }

    public enum TimeUnits : byte
    {
        Second = 0x03,
        Minute = 0x47,
        Hour = 0x48,
        Day = 0x49,
        Year = 0x4A  // (1 year = 365.25 days)
    }

    public enum UnitsFactor : byte
    {
        Million = 0x06,
        HundredThousand = 0x05,
        TenThousand = 0x04,
        Thousand = 0x03,
        Hundred = 0x02,
        Ten = 0x01,
        One = 0x00,
        Tenth = 0xFF,
        Hundredth = 0xFE,
        Thousandth = 0xFD,
        TenThousandth = 0xFC,
        HundredThousandth = 0xFB,
        Millionth = 0xFA
    }
}


public readonly struct Statusword
{
    // RTSO (Ready To Switch On)
    public readonly bool readyToSwitchOn;

    // SO (Switched On)
    public readonly bool switchedOn;

    // OE (Operation Enabled)
    public readonly bool operationEnabled;

    // FAULT (see 1003h)
    public readonly bool fault;

    // VE (Voltage Enabled)
    public readonly bool voltageEnabled;

    // QS (Quick Stop)
    // Note that QS' bit is flipped: control is in Quick Stop if bit is 0.
    // (Which is why this variable gets a negation in its name)
    public readonly bool notQuickStop;

    // SOD (Switched On Disabled)
    public readonly bool switchedOnDisabled;

    // WARN (Warning)
    public readonly bool warning;

    // SYNC (Synchronisation)
    // If true, control is synchronized with bus.
    public readonly bool synchronisation;

    // REM (Remote)
    // Should always be true (unless a "special movement mode" is active, whatever that means)
    public readonly bool remote;

    // TARG
    public readonly bool target;

    // ILA (Internal Limit Active)
    public readonly bool internalLimitActive;

    // OMS (Operation Mode Specific)
    // There are two of these
    public readonly bool operationModeSpecificBit12;
    public readonly bool operationModeSpecificBit13;

    // Bit 14 is unused
    public readonly bool bit14;

    // CLA (Closed Loop Active)
    // Is true when Closed Loop is enabled and control has the status Operation Enabled
    public readonly bool closedLoopActive;

    public static Statusword FromBytes(byte[] statusBytes)
    {
        if (statusBytes.Length != 2)
        {
            throw new ArgumentException($"Invalid number of bytes for Statusword. Expected 2 got {statusBytes.Length}.");
        }

        BitArray statusBits = new(statusBytes);

        return new Statusword(
            readyToSwitchOn: statusBits[0],
            switchedOn: statusBits[1],
            operationEnabled: statusBits[2],
            fault: statusBits[3],
            voltageEnabled: statusBits[4],
            notQuickStop: statusBits[5],
            switchedOnDisabled: statusBits[6],
            warning: statusBits[7],
            synchronisation: statusBits[8],
            remote: statusBits[9],
            target: statusBits[10],
            internalLimitActive: statusBits[11],
            operationModeSpecificBit12: statusBits[12],
            operationModeSpecificBit13: statusBits[13],
            bit14: statusBits[14],
            closedLoopActive: statusBits[15]
        );
    }

    public static Statusword FromUShort(ushort statusShort)
    {
        return FromBytes(BitConverter.GetBytes(statusShort));
    }

    private Statusword(bool readyToSwitchOn, bool switchedOn, bool operationEnabled,
        bool fault, bool voltageEnabled, bool notQuickStop,
        bool switchedOnDisabled, bool warning, bool synchronisation,
        bool remote, bool target, bool internalLimitActive,
        bool operationModeSpecificBit12, bool operationModeSpecificBit13, bool bit14,
        bool closedLoopActive)
    {
        this.readyToSwitchOn = readyToSwitchOn;
        this.switchedOn = switchedOn;
        this.operationEnabled = operationEnabled;
        this.fault = fault;
        this.voltageEnabled = voltageEnabled;
        this.notQuickStop = notQuickStop;
        this.switchedOnDisabled = switchedOnDisabled;
        this.warning = warning;
        this.synchronisation = synchronisation;
        this.remote = remote;
        this.target = target;
        this.internalLimitActive = internalLimitActive;
        this.operationModeSpecificBit12 = operationModeSpecificBit12;
        this.operationModeSpecificBit13 = operationModeSpecificBit13;
        this.bit14 = bit14;
        this.closedLoopActive = closedLoopActive;
    }

    public override string ToString()
    {
        return $"" +
            $"Statusword:" + "\n" +
            $"Ready To Switch On: {readyToSwitchOn}" + "\n" +
            $"Switched On: {switchedOn}" + "\n" +
            $"Operation Enabled: {operationEnabled}" + "\n" +
            $"Fault: {fault}" + "\n" +
            $"Voltage Enabled: {voltageEnabled}" + "\n" +
            $"Not Quick Stop: {notQuickStop}" + "\n" +
            $"Switched On Disabled: {switchedOnDisabled}" + "\n" +
            $"Warning: {warning}" + "\n" +
            $"Synchronisation: {synchronisation}" + "\n" +
            $"Remote: {remote}" + "\n" +
            $"Target: {target}" + "\n" +
            $"Internal Limit Active: {internalLimitActive}" + "\n" +
            $"Operation Mode Specific Bit12: {operationModeSpecificBit12}" + "\n" +
            $"Operation Mode Specific Bit13: {operationModeSpecificBit13}" + "\n" +
            $"Bit14 (unused): {bit14}" + "\n" +
            $"Closed Loop Active: {closedLoopActive}" +
            $"";
    }
}

public struct Controlword
{
    // SO(Switched On)
    public bool switchedOn;

    // EV(Enable Voltage)
    public bool enableVoltage;

    // QS(Quick Stop)
    // Note that QS' bit is flipped: control will go to Quick Stop if bit is 0.
    // (Which is why this variable gets a negation in its name)
    public bool notQuickStop;

    // EO(Enable Operation)
    public bool enableOperation;

    // OMS(Operation Mode Specific)
    // There are three of these here, and a fourth one later
    public bool operationModeSpecificBit4;
    public bool operationModeSpecificBit5;
    public bool operationModeSpecificBit6;

    // FR(Fault Reset)
    public bool faultReset;

    // HALT
    // Will cause a stop in the following modes of operation:
    //   - Profile Position
    //   - Velocity
    //   - Profile Velocity
    //   - Profile Torque
    //   - Interpolated Position Mode
    public bool halt;

    // OMS(Operation Mode Specific)
    //Bedeutung abh�ngig vom gew�hlten Betriebsmodus
    public bool operationModeSpecificBit9;

    private Controlword(bool switchedOn, bool enableVoltage, bool notQuickStop,
        bool enableOperation, bool operationModeSpecificBit4, bool operationModeSpecificBit5,
        bool operationModeSpecificBit6, bool faultReset, bool halt, bool operationModeSpecificBit9)
    {
        this.switchedOn = switchedOn;
        this.enableVoltage = enableVoltage;
        this.notQuickStop = notQuickStop;
        this.enableOperation = enableOperation;
        this.operationModeSpecificBit4 = operationModeSpecificBit4;
        this.operationModeSpecificBit5 = operationModeSpecificBit5;
        this.operationModeSpecificBit6 = operationModeSpecificBit6;
        this.faultReset = faultReset;
        this.halt = halt;
        this.operationModeSpecificBit9 = operationModeSpecificBit9;
    }

    public readonly byte[] ToBytes()
    {
        byte[] bytes = new byte[2];

        BitArray bits = new(new byte[] { 0, 0 });

        bits[0] = switchedOn;
        bits[1] = enableVoltage;
        bits[2] = notQuickStop;
        bits[3] = enableOperation;
        bits[4] = operationModeSpecificBit4;
        bits[5] = operationModeSpecificBit5;
        bits[6] = operationModeSpecificBit6;
        bits[7] = faultReset;
        bits[8] = halt;
        bits[9] = operationModeSpecificBit9;

        bits.CopyTo(bytes, 0);
        Array.Reverse(bytes);

        return bytes;
    }
    public readonly ushort ToUShort()
    {
        return BitConverter.ToUInt16(ToBytes(), 0);
    }

    public static Controlword FromBytes(byte[] controlBytes)
    {
        if (controlBytes.Length != 2)
        {
            throw new ArgumentException($"Invalid number of bytes for Controlword. Expected 2 got {controlBytes.Length}.");
        }

        BitArray controlBits = new(controlBytes);

        return new Controlword(
            switchedOn: controlBits[0],
            enableVoltage: controlBits[1],
            notQuickStop: controlBits[2],
            enableOperation: controlBits[3],
            operationModeSpecificBit4: controlBits[4],
            operationModeSpecificBit5: controlBits[5],
            operationModeSpecificBit6: controlBits[6],
            faultReset: controlBits[7],
            halt: controlBits[8],
            operationModeSpecificBit9: controlBits[9]
        );
    }
    public static Controlword FromUShort(ushort cwShort)
    {
        return FromBytes(BitConverter.GetBytes(cwShort));
    }
}

