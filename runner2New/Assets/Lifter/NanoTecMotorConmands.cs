using System;
using System.Collections;
using System.Threading;
using UnityEngine;

namespace Nanotec
{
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

            Array.Reverse(bytes);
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
            string factorString;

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
                return "µm";
            }

            switch (factor)
            {
                case UnitsFactor.Million:
                    factorString = $"10^6";
                    break;
                case UnitsFactor.HundredThousand:
                    factorString = $"10^5";
                    break;
                case UnitsFactor.TenThousand:
                    factorString = $"10^4";
                    break;
                case UnitsFactor.Thousand:
                    factorString = $"1000";
                    break;
                case UnitsFactor.Hundred:
                    factorString = $"100";
                    break;
                case UnitsFactor.Ten:
                    factorString = $"10";
                    break;
                case UnitsFactor.One:
                    factorString = $"1";
                    break;
                case UnitsFactor.Tenth:
                    factorString = $"0.1";
                    break;
                case UnitsFactor.Hundredth:
                    factorString = $"0.01";
                    break;
                case UnitsFactor.Thousandth:
                    factorString = $"0.001";
                    break;
                case UnitsFactor.TenThousandth:
                    factorString = $"10^-4";
                    break;
                case UnitsFactor.HundredThousandth:
                    factorString = $"10^-5";
                    break;
                case UnitsFactor.Millionth:
                    factorString = $"10^-6";
                    break;
                default:
                    factorString = $"???";
                    break;
            }

            string unitString;
            switch (unit)
            {
                case PositionUnits.Meter:
                    unitString = "m";
                    break;
                case PositionUnits.Inch:
                    unitString = "in";
                    break;
                case PositionUnits.Foot:
                    unitString = "ft";
                    break;
                case PositionUnits.Grade:
                    unitString = "g";
                    break;
                case PositionUnits.Radian:
                    unitString = "rad";
                    break;
                case PositionUnits.Degree:
                    unitString = "°";
                    break;
                case PositionUnits.Arcminute:
                    unitString = "'";
                    break;
                case PositionUnits.Arcsecond:
                    unitString = "\"";
                    break;
                case PositionUnits.MechanicalRevolution:
                    unitString = "mechanical revolution(s)";
                    break;
                case PositionUnits.EncoderIncrement:
                    unitString = "encoder increment(s)";
                    break;
                case PositionUnits.Step:
                    unitString = "step(s)";
                    break;
                case PositionUnits.ElectricalPole:
                    unitString = "electrical pole(s)";
                    break;
                case PositionUnits.Dimensionless:
                    unitString = "dimensionless";
                    break;
                default:
                    unitString = "Unknown";
                    break;
            }

            return $"{factorString}{unitString}";
        }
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
            string timeUnitStr;
            switch (timeUnit)
            {
                case TimeUnits.Second:
                    timeUnitStr = "s";
                    break;
                case TimeUnits.Minute:
                    timeUnitStr = "min";
                    break;
                case TimeUnits.Hour:
                    timeUnitStr = "h";
                    break;
                case TimeUnits.Day:
                    timeUnitStr = "d";
                    break;
                case TimeUnits.Year:
                    timeUnitStr = "a";
                    break;
                default:
                    timeUnitStr = "?t";
                    break;
            }

            return $"{positionUnit}/{timeUnitStr}";
        }

        public byte[] ToBytes()
        {
            byte[] bytes = new byte[4];

            bytes[0] = 0x00;
            bytes[1] = (byte)timeUnit;
            bytes[2] = (byte)positionUnit.unit;
            bytes[3] = (byte)positionUnit.factor;

            Array.Reverse(bytes);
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
    // There are 51 homing methods.
    // See ReferencingNotes.txt for some details and section 6.5.2 (Referenzfahrt-Methode [Referencing-Method]) in
    // the manual (page 82 in the German manual) for some more details (especially pictures).
    public enum HomingMethod : sbyte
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

    public enum OperationalMode : sbyte
    {
        AutoSetup = -2,
        TactDirectionMode = -1,
        NoModeChange_Or_NoModeAssigned = 0,
        Homing = 6,
        ProfilePosition = 1,
        ProfileVelocity = 3,
        ProfileTorque = 4
    }
    public enum Direction { Horizontal, Vertical }

    public struct InputBitMask
    {
        public bool Input1;
        public bool Input2;
        public bool Input3;
        public bool Input4;
        public bool Input5;
        public bool Input6;
        public bool Input7;
        public bool Input8;

        public byte ToByte()
        {
            BitArray bits = new BitArray(8);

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


        public readonly bool notReadyToSwitchOn;

        public static Statusword FromBytes(byte[] statusBytes)
        {
            if (statusBytes.Length != 2)
            {
                throw new ArgumentException($"Invalid number of bytes for Statusword. Expected 2 got {statusBytes.Length}.");
            }


            BitArray statusBits = new BitArray(statusBytes);
            string s = "";

            for (int i = statusBits.Length - 1; i >= 0; i--)
            {
                s += statusBits[i] ? 1 : 0;
            }
            Debug.Log("statusbits" + s);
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
                closedLoopActive: statusBits[15],
                notReadyToSwitchOn: !(statusBits[0] || statusBits[10] || statusBits[2] || statusBits[3] || statusBits[6])//((BitConverter.ToUInt16(statusBytes, 0) & 0b_0000_0000_0100_1111) == 0)
            );
        }

        private Statusword(bool readyToSwitchOn, bool switchedOn, bool operationEnabled,
            bool fault, bool voltageEnabled, bool notQuickStop,
            bool switchedOnDisabled, bool warning, bool synchronisation,
            bool remote, bool target, bool internalLimitActive,
            bool operationModeSpecificBit12, bool operationModeSpecificBit13, bool bit14,
            bool closedLoopActive, bool notReadyToSwitchOn)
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
            this.notReadyToSwitchOn = notReadyToSwitchOn;
        }

        public override string ToString()
        {
            return $"" +
                $"Statusword:" + "\n" +
                $"notReadyToSwitchOn: {notReadyToSwitchOn}" + "\n" +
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
        //Bedeutung abhängig vom gewählten Betriebsmodus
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

        public byte[] ToBytes()
        {
            byte[] bytes = new byte[2];

            BitArray bits = new BitArray(new byte[] { 0, 0 });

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
            //Array.Reverse(bytes);

            return bytes;
        }

        public static Controlword FromBytes(byte[] controlBytes)
        {
            if (controlBytes.Length != 2)
            {
                throw new ArgumentException($"Invalid number of bytes for Controlword. Expected 2 got {controlBytes.Length}.");
            }

            BitArray controlBits = new BitArray(controlBytes);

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
    }
    public class NanoTecMotorConmands : MonoBehaviour
    {
        public CanBusInterface canBus;
        public ushort nodeId;


        #region Dictionary
        public static readonly SDO<ushort, Void> GET_STATUS_WORD = new SDO<ushort, Void>(0x6041, 0x00);
        public static readonly SDO<byte[], Void> GET_CONTROL_WORD = new SDO<byte[], Void>(0x6040, 0x00);
        public static readonly SDO<Void, byte> SET_OPERATION_MODE = new SDO<Void, byte>(0x6060, 0x00);
        public static readonly SDO<byte[], Void> GET_ACCELERATION = new SDO<byte[], Void>(0x6083, 0x00);
        public static readonly SDO<byte[], Void> GET_DECELERATION = new SDO<byte[], Void>(0x6084, 0x00);
        #endregion






        public bool InitialStateMachine()
        {
            Controlword cw = new Controlword();
            Debug.Log("Statemachine 0 " + SendControlWord(cw));

            cw.enableVoltage = true;
            cw.notQuickStop = true;
            Debug.Log("Statemachine 1 " + SendControlWord(cw));
            cw.switchedOn = true;
            Debug.Log("Statemachine 2 " + SendControlWord(cw));

            return MotorReady();
        }


        public bool ResetFault()
        {
            Statusword sw = GetStatusword();
            if (!sw.fault && !sw.warning)
            {
                Debug.Log($"No fault or warning to reset for motor 0x{nodeId:X2}");
                //return false;
            }

            Controlword cw = GetControlWord();

            cw.faultReset = false;
            SendControlWord(cw);
            cw.faultReset = true;
            SendControlWord(cw);
            cw.faultReset = false;
            SendControlWord(cw);

            sw = GetStatusword();

            if ((!sw.fault && !sw.warning) || !sw.voltageEnabled)
            {
                bool ready = InitialStateMachine();

                if (ready)
                {
                    Debug.Log($"Motor ID 0x{nodeId:X2} is ready after fault reset");
                }
                else
                {
                    Debug.LogError($"Motor ID 0x{nodeId:X2} could not successfully go through state machine after fault reset.");
                }
            }

            sw = GetStatusword();
            if (!sw.fault && !sw.warning)
            {
                Debug.Log($"Fault successfully reset for motor 0x{nodeId:X2}");
                return true;
            }
            else
            {
                if (sw.fault)
                {
                    Debug.Log($"Could not reset fault for motor 0x{nodeId:X2}");
                    return false;
                }
                if (sw.warning)
                {
                    Debug.Log($"Could not reset warning for motor 0x{nodeId:X2}");
                }
                return true;
            }
        }






        public int homeOffset;
        public uint homingAcceleration;
        public uint searchForSwitchSpeed;
        public uint searchForZeroSpeed;
        public bool useLsp;
        public bool motorInverted;
        public HomingMethod homingMethod;
        public bool inputInverted;
        public bool invertRoute;

        public void StartReference()
        {
            if (!MotorReady())
            {
                ResetFault();
                if (!MotorReady())
                {
                    Debug.LogError($"Cannot reference motor id 0x{nodeId}, because it is not ready to move.");
                    return;
                }
            }

            SetHomeOffset(homeOffset);
            SetHomingAcceleration(homingAcceleration);
            SetHomingSpeedSearchForSwitch(searchForSwitchSpeed);
            SetHomingSpeedSearchForZero(searchForZeroSpeed);

            //if (inputInverted)
            //{
            //    SetInputInverted(new InputBitMask() { Input2 = true });
            //}
            //else
            //{
            //    SetInputInverted(new InputBitMask() { Input1 = true });
            //}

            //if (useLsp)
            //{
            //    SetDigitalInputsSpecialFunctionEnable(false, true, false, false);
            //}
            //else
            //{
            //    SetDigitalInputsSpecialFunctionEnable(true, false, false, false);
            //}

            SetInputRouting(false);

            SetDigitalInputsSpecialFunctionEnable(true, true, false, false);
            SetInputInverted(new InputBitMask() { Input1 = true, Input2 = true });

            SetMinimumCurrentForBlockDetection(1050);
            SetPeriodOfBlocking(200);

            SetOperationalMode(OperationalMode.Homing);

            SetHomingMethod(homingMethod);

            //if (useLsp) {
            //    SetHomingMethod(HomingMethod.PosLimitSwitch_PosDir);
            //} else {
            //    SetHomingMethod(HomingMethod.NegLimitSwitch_NegDir);
            //}

            //if (invertRoute)
            //{
            //    SetInputRouting(true);
            //    //RouteInput(0x01, 0x02);
            //    RouteInput(0x02, 0x01);
            //}
            //else
            //{
            //    SetInputRouting(false);
            //}

            if (!MotorReady())
            {
                ResetFault();
                if (!MotorReady())
                {
                    Debug.LogError($"Cannot reference motor id 0x{nodeId}, because it is not ready to move and fault reset failed.\n" + "\n" + $"{GetStatusword()}\n");
                    return;
                }
            }

            //Controlword controlword = default(Controlword);
            Controlword controlword = GetControlWord();
            controlword.enableVoltage = true;
            controlword.notQuickStop = true;
            controlword.switchedOn = true;
            controlword.enableOperation = true;
            controlword.operationModeSpecificBit4 = true;
            Controlword cw = controlword;
            SendControlWord(cw);
            Debug.Log($"Motor {nodeId}: Started reference with " + $"Acceleration: {homingAcceleration}  -- " + $"Search Speed: {searchForSwitchSpeed} *  -- " + $"Zero Speed: {searchForZeroSpeed} * ");
        }

        public bool IsReferenced()
        {
            return GetStatusword().operationModeSpecificBit12;
        }


        public void StartPositionMove(int goal, bool immediateMove = false, bool passToNext = false)
        {
            if (!MotorReady())
            {
                ResetFault();
                if (!MotorReady())
                {
                    Debug.LogError($"Cannot position move motor id 0x{nodeId}, because it is not ready to move and fault reset failed.\n" + "\n" + $"{GetStatusword()}\n");
                    return;
                }
            }

            Debug.Log($"Going to {goal} for motor id 0x{nodeId}" + (immediateMove ? " Immediate Move" : "") + (passToNext ? " Pass To Next Move" : ""));
            SetTargetPosition(((!motorInverted) ? 1 : (-1)) * goal);
            SwitchOperationMode(OperationalMode.ProfilePosition);
            Controlword controlWord = GetControlWord();
            controlWord.operationModeSpecificBit4 = false;
            SendControlWord(controlWord);
            if (!controlWord.enableVoltage || !controlWord.notQuickStop || !controlWord.switchedOn)
            {
                InitialStateMachine();
            }

            controlWord.enableOperation = true;
            controlWord.operationModeSpecificBit5 = immediateMove;
            if (immediateMove)
            {
                controlWord.operationModeSpecificBit9 = false;
            }
            else
            {
                controlWord.operationModeSpecificBit9 = passToNext;
            }

            controlWord.operationModeSpecificBit4 = true;
            SendControlWord(controlWord);
        }

        public bool IsPositionMoveFinished()
        {
            return GetStatusword().target;
        }

        public void SwitchOperationMode(OperationalMode newMode)
        {
            OperationalMode operationalMode = GetOperationalMode();
            TimeSpan timeSpan = TimeSpan.FromMilliseconds(1000.0);
            if (operationalMode == newMode)
            {
                return;
            }

            SetOperationalMode(newMode);
            DateTime now = DateTime.Now;
            while (GetOperationalMode() != newMode)
            {
                Thread.Sleep(TimeSpan.FromMilliseconds(50.0));
                if (DateTime.Now - now > timeSpan)
                {
                    throw new Exception($"Motor control did not switch operational mode after a wait of {timeSpan.TotalSeconds:F2}s");
                }
            }
        }

        public bool SendControlWord(Controlword cw)
        {
            cw.ToBytes();
            var response = canBus.WriteSdo(nodeId, new SDO<Void, byte[]>(0x6040, 0x00), cw.ToBytes());
            return response;
        }

        public MotorStatus GetStatus()
        {
            Statusword statusword = GetStatusword();
            return new MotorStatus(statusword.fault, statusword.warning,
                statusword.readyToSwitchOn && statusword.switchedOn && statusword.notQuickStop, statusword);
        }

        public bool MotorReady()
        {
            Statusword statusword = GetStatusword();
            Debug.Log(statusword.ToString());
            return statusword.readyToSwitchOn && statusword.switchedOn && statusword.notQuickStop;
        }

        public Statusword GetStatusword()
        {
            var response = canBus.ReadSdo(nodeId, GET_STATUS_WORD);
            while (!canBus.ready) { Thread.Sleep(1); }
            var request = canBus.ReadSdoAsync(nodeId, GET_STATUS_WORD);
            while (!request.done)
            {
                Thread.Sleep(1);
            }
            //var t = response.Reverse().ToArray();
            return Statusword.FromBytes(request.response.data);
        }



        public Controlword GetControlWord()
        {
            var response = canBus.ReadSdo(nodeId, GET_CONTROL_WORD);
            return Controlword.FromBytes(response);
        }

        public bool SetOperationalMode(OperationalMode mode)
        {
            var response = canBus.WriteSdo(nodeId, new SDO<OperationalMode, OperationalMode>(0x6060, 0x00), mode);
            return response;
        }
        public virtual bool SetHomingMethod(HomingMethod homingMethod)
        {
            return canBus.WriteSdo(nodeId, new SDO<Void, HomingMethod>(0x6098, 0), homingMethod);
        }
        public uint GetProfileAcceleration()
        {
            var response = canBus.ReadSdo(nodeId, new SDO<byte[], Void>(0x6083, 0x00));
            return CanOpenHelper.BytesToUInt32(response);
        }

        public uint GetProfileDeceleration()
        {
            var response = canBus.ReadSdo(nodeId, new SDO<byte[], Void>(0x6084, 0x00));
            return CanOpenHelper.BytesToUInt32(response);
        }

        public void SetQuickStop()
        {
            Controlword cw = new Controlword()
            {
                switchedOn = true,
                enableVoltage = true,
                notQuickStop = false,
                enableOperation = false
            };
            SendControlWord(cw);
        }

        public bool SetQuickStopDeceleration(uint quickStopDeceleration)
        {
            var response = canBus.WriteSdo(nodeId, new SDO<Void, byte[]>(0x6085, 0x00), CanOpenHelper.NumberToBytes(quickStopDeceleration));
            return response;
        }

        public bool SetMotionProfileType(MotionProfileType profileType)
        {
            var response = canBus.WriteSdo(nodeId, new SDO<Void, byte[]>(0x6086, 0x00), CanOpenHelper.NumberToBytes((ushort)profileType));
            return response;
        }

        public bool SetTargetVelocity(int velocity)
        {
            var response = canBus.WriteSdo(nodeId, new SDO<Void, int>(0x60FF, 0x00), velocity);
            return response;
        }


        public int GetCurrentPosition()
        {
            return ((!motorInverted) ? 1 : (-1)) * GetPositionActualValue();
        }
        public int GetPositionActualValue()
        {
            return canBus.ReadSdo(nodeId, new SDO<int, Void>(0x6064));
        }


        public bool SetTargetPosition(int position)
        {
            var response = canBus.WriteSdo(nodeId, new SDO<Void, int>(0x607A, 0x00), position);
            return response;
        }

        public bool SetProfileVelocity(uint velocity)
        {
            var response = canBus.WriteSdo(nodeId, new SDO<Void, uint>(0x6081, 0x00), velocity);
            return response;
        }

        public bool SetMinimumPositionLimit(int limit)
        {
            var response = canBus.WriteSdo(nodeId, new SDO<Void, byte[]>(0x607D, 0x01), CanOpenHelper.NumberToBytes(limit));
            return response;
        }

        public bool SetMaximumPositionLimit(int limit)
        {
            var response = canBus.WriteSdo(nodeId, new SDO<Void, byte[]>(0x607D, 0x02), CanOpenHelper.NumberToBytes(limit));
            return response;
        }
        public bool SetPolarity(Polarity polarity)
        {
            var response = canBus.WriteSdo(nodeId, new SDO<Void, byte[]>(0x607E, 0x00), polarity.ToBytes());
            return response;
        }

        public bool SetMaxMotorSpeed(uint speed)
        {
            var response = canBus.WriteSdo(nodeId, new SDO<Void, byte[]>(0x6080, 0x00), CanOpenHelper.NumberToBytes(speed));
            return response;
        }

        public bool SetMaxProfileVelocity(uint speed)
        {
            var response = canBus.WriteSdo(nodeId, new SDO<Void, byte[]>(0x607F, 0x00), CanOpenHelper.NumberToBytes(speed));
            return response;
        }

        public bool SetMaxAcceleration(uint acceleration)
        {
            var response = canBus.WriteSdo(nodeId, new SDO<Void, byte[]>(0x60C5, 0x00), CanOpenHelper.NumberToBytes(acceleration));
            return response;
        }

        public bool SetMaxDeceleration(uint deceleration)
        {
            var response = canBus.WriteSdo(nodeId, new SDO<Void, byte[]>(0x60C6, 0x00), CanOpenHelper.NumberToBytes(deceleration));
            return response;
        }
        public virtual bool SetHomeOffset(int homeOffset)
        {
            return canBus.WriteSdo(nodeId, new SDO<Void, int>(0x607C, 0x00), homeOffset);
        }
        public bool SetHomingAcceleration(uint acceleration)
        {
            var response = canBus.WriteSdo(nodeId, new SDO<Void, uint>(0x609A, 0x00), acceleration);
            return response;
        }
        public virtual bool SetHomingSpeedSearchForSwitch(uint speed)
        {
            var response = canBus.WriteSdo(nodeId, new SDO<Void, uint>(0x6099, 0x01), speed);
            return response;
        }
        public virtual bool SetHomingSpeedSearchForZero(uint speed)
        {
            return canBus.WriteSdo(nodeId, new SDO<Void, uint>(0x6099, 0x02), speed);
        }
        public bool SetDigitalOutputs(OutputBits outputBits)
        {
            var response = canBus.WriteSdo(nodeId, new SDO<Void, byte[]>(0x60FE, 0x01), outputBits.ToBytes());
            return response;
        }
        public OperationalMode GetOperationalMode()
        {
            var response = canBus.ReadSdo(nodeId, new SDO<byte[], Void>(0x6061, 0x00));

            if (Enum.IsDefined(typeof(OperationalMode), (sbyte)response[0]))
            {
                return (OperationalMode)response[0];
            }
            else
            {
                Debug.Log($"Motor returned unknown operational mode: {response[0]}");
                return 0;
            }
        }

        public uint GetQuickStopDeceleration()
        {
            var response = canBus.ReadSdo(nodeId, new SDO<byte[], Void>(0x6085, 0x00));
            return CanOpenHelper.BytesToUInt32(response);
        }

        public MotionProfileType GetMotionProfileType()
        {
            var response = canBus.ReadSdo(nodeId, new SDO<byte[], Void>(0x6086, 0x00));

            if (Enum.IsDefined(typeof(MotionProfileType), (int)response[0]))
            {
                return (MotionProfileType)response[0];
            }
            else
            {
                Debug.Log($"Motor returned unknown motion profile type: {response[0]}");
                return 0;
            }
        }

        public Polarity GetPolarity()
        {
            var response = canBus.ReadSdo(nodeId, new SDO<byte[], Void>(0x607E, 0x00));
            return Polarity.FromBytes(response);
        }

        public InputBits GetInputBits()
        {
            var response = canBus.ReadSdo(nodeId, new SDO<byte[], Void>(0x60FD, 0x00));
            return new InputBits(response);
        }

        public OutputBits GetOutputBits()
        {
            var response = canBus.ReadSdo(nodeId, new SDO<byte[], Void>(0x60FE, 0x01));
            return new OutputBits(response);
        }

        public int GetTargetVelocity()
        {
            var response = canBus.ReadSdo(nodeId, new SDO<byte[], Void>(0x60FF, 0x00));
            return CanOpenHelper.BytesToInt32(response);
        }


        // Write Commands
        public bool SetDigitalInputsSpecialFunctionEnable(bool enableNLS, bool enablePLS, bool enableHS, bool enableINT)
        {
            BitArray bits = new BitArray(32);
            bits[0] = enableNLS;
            bits[1] = enablePLS;
            bits[2] = enableHS;
            bits[3] = enableINT;

            //uint[] uintArr = new uint[1];
            //bits.CopyTo(uintArr, 0);
            uint uintVal = (uint)(
                (enableNLS ? 1 << 0 : 0) +
                (enablePLS ? 1 << 1 : 0) +
                (enableHS ? 1 << 2 : 0) +
                (enableINT ? 1 << 3 : 0));
            var response = canBus.WriteSdo(nodeId, new SDO<Void, uint>(0x3240, 0x01), uintVal);
            return response;
        }

        public bool SetInputInverted(InputBitMask inputBitMask)
        {
            uint input = inputBitMask.ToByte();
            return canBus.WriteSdo(nodeId, new SDO<Void, uint>(0x3240, 2), input);
        }

        //■ 203Ah:01h (Minimum Current For Block Detection):
        //Minimale Stromschwelle, durch deren Überschreiten, das Blockieren des Motors an einem Block erkannt
        //werden soll.
        public bool SetMinimumCurrentForBlockDetection(int minimumCurrent)
        {
            var response = canBus.WriteSdo(nodeId, new SDO<Void, int>(0x203A, 0x01), minimumCurrent);
            return response;
        }

        //■ 203Ah:02h (Period Of Blocking):
        //Gibt die Zeit in ms an, die der Motor nach der Blockdetektion trotzdem noch gegen den Block fahren soll.
        public bool SetPeriodOfBlocking(int blockingPeriod)
        {
            var response = canBus.WriteSdo(nodeId, new SDO<Void, int>(0x203A, 0x02), blockingPeriod);
            return response;
        }

        public bool SetInputRouting(bool routingOn)
        {
            var response = canBus.WriteSdo(nodeId, new SDO<Void, byte[]>(0x3240, 0x08), CanOpenHelper.NumberToBytes((uint)(routingOn ? 1 : 0)));
            return response;
        }

        public bool RouteInput(byte input, byte inputSource)
        {
            if (input > 32)
            {
                return false;
            }
            //not sure if input work like this
            var response = canBus.WriteSdo(nodeId, new SDO<Void, byte[]>(0x3242, input), CanOpenHelper.NumberToBytes(inputSource));
            return response;
        }

        // Motor Current is in mA
        // Documentation for object 0x2039 says:
        // 
        // Total current divided by √2, i.e., calculated down to a motor phase. In closed-loop, the sign of Iq is
        // also used.The current value can then be placed on a scale to compare with the current from 6075h,
        // 2031h and 203Bh:05h.
        //   Open-loop: I = √(Iα² + Iβ²) / √2
        // Closed Loop: I = sgn(Iq) * √(Iα² + Iβ²) / √2
        public int GetActualMotorCurrent()
        {
            var response = canBus.ReadSdo(nodeId, new SDO<byte[], Void>(0x2039, 0x02));
            return CanOpenHelper.BytesToInt32(response);
        }

        public enum MotionProfileType
        {
            TrapezoidalRamp = 0,
            RampWithLimitedJerk = 3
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

                BitArray bits = new BitArray(new byte[] { 0 });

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

                BitArray polarityBits = new BitArray(polarityByte);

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
        public struct OutputBits
        {
            public bool Break;

            public bool Output1;
            public bool Output2;
            public bool Output3;
            public bool Output4;
            public bool Output5;
            public bool Output6;
            public bool Output7;
            public bool Output8;

            public byte[] ToBytes()
            {
                BitArray bits = new BitArray(32);

                bits[0] = Break;

                bits[16] = Output1;
                bits[17] = Output2;
                bits[18] = Output3;
                bits[19] = Output4;
                bits[20] = Output5;
                bits[21] = Output6;
                bits[22] = Output7;
                bits[23] = Output8;

                byte[] bytes = new byte[4];
                bits.CopyTo(bytes, 0);
                Array.Reverse(bytes);
                return bytes;
            }

            public OutputBits(byte[] bytes)
            {
                //byte[] bytes = new byte[byts.Length];
                //Array.Copy(byts, bytes, byts.Length);
                //Array.Reverse(bytes);

                BitArray bits = new BitArray(bytes);

                Break = bits[0];

                Output1 = bits[16];
                Output2 = bits[17];
                Output3 = bits[18];
                Output4 = bits[19];
                Output5 = bits[20];
                Output6 = bits[21];
                Output7 = bits[22];
                Output8 = bits[23];
            }

            public override string ToString()
            {
                return $"Digital Outputs:" + Environment.NewLine +
                        $"  BRK -> {CanOpenHelper.BoolToHiLo(Break)}" + Environment.NewLine +
                        $"Out 1 -> {CanOpenHelper.BoolToHiLo(Output1)}" + "   " +
                        $"Out 2 -> {CanOpenHelper.BoolToHiLo(Output2)}" + "   " +
                        $"Out 3 -> {CanOpenHelper.BoolToHiLo(Output3)}" + "   " +
                        $"Out 4 -> {CanOpenHelper.BoolToHiLo(Output4)}" + Environment.NewLine +
                        $"Out 5 -> {CanOpenHelper.BoolToHiLo(Output5)}" + "   " +
                        $"Out 6 -> {CanOpenHelper.BoolToHiLo(Output6)}" + "   " +
                        $"Out 7 -> {CanOpenHelper.BoolToHiLo(Output7)}" + "   " +
                        $"Out 8 -> {CanOpenHelper.BoolToHiLo(Output8)}" +
                        $"";
            }
        }
        public readonly struct InputBits
        {
            public readonly bool NegativeLimitSwitch;
            public readonly bool PositiveLimitSwitch;
            public readonly bool HomeSwitch;
            public readonly bool Interlock;

            public readonly bool Input1;
            public readonly bool Input2;
            public readonly bool Input3;
            public readonly bool Input4;
            public readonly bool Input5;
            public readonly bool Input6;
            public readonly bool Input7;
            public readonly bool Input8;

            public InputBits(byte[] bytes)
            {
                BitArray bits = new BitArray(bytes);

                NegativeLimitSwitch = bits[0];
                PositiveLimitSwitch = bits[1];
                HomeSwitch = bits[2];
                Interlock = bits[3];

                Input1 = bits[16];
                Input2 = bits[17];
                Input3 = bits[18];
                Input4 = bits[19];
                Input5 = bits[20];
                Input6 = bits[21];
                Input7 = bits[22];
                Input8 = bits[23];
            }

            public override string ToString()
            {
                return $"Digital Inputs:" + Environment.NewLine +
                        $" NLS -> {CanOpenHelper.BoolToHiLo(NegativeLimitSwitch)}" + "   " +
                        $" PLS -> {CanOpenHelper.BoolToHiLo(PositiveLimitSwitch)}" + "   " +
                        $"  HS -> {CanOpenHelper.BoolToHiLo(HomeSwitch)}" + "   " +
                        $"  IL -> {CanOpenHelper.BoolToHiLo(Interlock)}" + Environment.NewLine +
                        $"In 1 -> {CanOpenHelper.BoolToHiLo(Input1)}" + "   " +
                        $"In 2 -> {CanOpenHelper.BoolToHiLo(Input2)}" + "   " +
                        $"In 3 -> {CanOpenHelper.BoolToHiLo(Input3)}" + "   " +
                        $"In 4 -> {CanOpenHelper.BoolToHiLo(Input4)}" + Environment.NewLine +
                        $"In 5 -> {CanOpenHelper.BoolToHiLo(Input5)}" + "   " +
                        $"In 6 -> {CanOpenHelper.BoolToHiLo(Input6)}" + "   " +
                        $"In 7 -> {CanOpenHelper.BoolToHiLo(Input7)}" + "   " +
                        $"In 8 -> {CanOpenHelper.BoolToHiLo(Input8)}" +
                        $"";
            }
        }
    }


    public static class CanOpenHelper
    {
        public static byte[] NumberToBytes(int number)
        {
            byte[] bytes = BitConverter.GetBytes(number);
            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(bytes);
            }
            return bytes;
        }

        public static byte[] NumberToBytes(byte number)
        {
            return new byte[] { number };
        }

        public static byte[] NumberToBytes(short number)
        {
            byte[] bytes = BitConverter.GetBytes(number);
            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(bytes);
            }
            return bytes;
        }

        public static byte[] NumberToBytes(uint number)
        {
            byte[] bytes = BitConverter.GetBytes(number);
            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(bytes);
            }
            return bytes;
        }

        public static byte[] NumberToBytes(ushort number)
        {
            byte[] bytes = BitConverter.GetBytes(number);
            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(bytes);
            }
            return bytes;
        }

        // ###

        public static int BytesToInt32(byte[] bytes)
        {
            if (bytes.Length != sizeof(int)) { throw new ArgumentException($"Wrong number of bytes for int."); }

            if (!BitConverter.IsLittleEndian)
            {
                Array.Reverse(bytes);
            }

            return BitConverter.ToInt32(bytes, 0);
        }

        public static short BytesToInt16(byte[] bytes)
        {
            if (bytes.Length != sizeof(short)) { throw new ArgumentException($"Wrong number of bytes for short."); }

            if (!BitConverter.IsLittleEndian)
            {
                Array.Reverse(bytes);
            }

            return BitConverter.ToInt16(bytes, 0);
        }

        public static uint BytesToUInt32(byte[] bytes)
        {
            if (bytes.Length != sizeof(uint)) { throw new ArgumentException($"Wrong number of bytes for uint."); }

            if (!BitConverter.IsLittleEndian)
            {
                Array.Reverse(bytes);
            }

            return BitConverter.ToUInt32(bytes, 0);
        }

        public static ushort BytesToUInt16(byte[] bytes)
        {
            if (bytes.Length != sizeof(ushort)) { throw new ArgumentException($"Wrong number of bytes for ushort."); }

            if (!BitConverter.IsLittleEndian)
            {
                Array.Reverse(bytes);
            }

            return BitConverter.ToUInt16(bytes, 0);
        }

        public static string BoolToHiLo(bool theBool) { return theBool ? "H" : "L"; }
    }
}