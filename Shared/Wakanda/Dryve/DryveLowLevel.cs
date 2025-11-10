using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;
namespace Dryve.Lowlevel
{
    public static class Conversion
    {
        public enum Endianness
        {
            Little,
            Big
        }

        public static byte[] GetBytes<T>(T en, Endianness endianness = Endianness.Little)
        {
            Type type = typeof(T);
            if (type.IsEnum)
            {
                type = Enum.GetUnderlyingType(type);
            }

            byte[] bytes;
            if (type == typeof(byte))
            {
                bytes = new byte[] { (byte)(object)en };
            }
            else if (type == typeof(sbyte))
            {
                bytes = new byte[] { unchecked((byte)(sbyte)(object)en) };
            }
            else if (type == typeof(ushort))
            {
                bytes = BitConverter.GetBytes((ushort)(object)en);
            }
            else if (type == typeof(uint))
            {
                bytes = BitConverter.GetBytes((uint)(object)en);
            }
            else if (type == typeof(int))
            {
                bytes = BitConverter.GetBytes((int)(object)en);
            }
            else if (type == typeof(float))
            {
                bytes = BitConverter.GetBytes((float)(object)en);
            }
            else
            {
                throw new NotImplementedException(en.GetType().Name);
            }
            return BitConverter.IsLittleEndian && endianness == Endianness.Little ? bytes : bytes.Reverse().ToArray();
        }

        public static T CastBytes<T>(byte[] bytes, Endianness endianness = Endianness.Little)
        {
            bytes = BitConverter.IsLittleEndian && endianness == Endianness.Little ? bytes : bytes.Reverse().ToArray();

            Type type = typeof(T);
            if (type.IsEnum)
            {
                type = Enum.GetUnderlyingType(type);
            }

            if (type == typeof(byte))
            {
                return (T)(object)bytes[0];
            }
            else if (type == typeof(sbyte))
            {
                return (T)(object)unchecked((sbyte)bytes[0]);
            }
            else if (type == typeof(ushort))
            {
                return (T)(object)BitConverter.ToUInt16(bytes, 0);
            }
            else if (type == typeof(uint))
            {
                return (T)(object)BitConverter.ToUInt32(bytes, 0);
            }
            else if (type == typeof(int))
            {
                return (T)(object)BitConverter.ToInt32(bytes, 0);
            }
            else if (type == typeof(float))
            {
                return (T)(object)BitConverter.ToSingle(bytes, 0);
            }
            else if (type == typeof(bool))
            {
                return (T)(object)(bytes[0] > 0);
            }
            else
            {
                throw new NotImplementedException();
            }
        }

        public static State ToState(this StatusWord sw)
        {
            if (((ushort)sw & 0b__0000_0000__0100_1111u) == 0b__0000_0000__0000_0000u)
            {
                return State.NotReadyToSwitchOn;
            }
            else if (((ushort)sw & 0b__0000_0010__0100_1111u) == 0b__0000_0010__0100_0000u)
            {
                return State.SwitchOnDisabled;
            }
            else if (((ushort)sw & 0b__0000_0010__0110_1111u) == 0b__0000_0010__0010_0001u)
            {
                return State.ReadyToSwitchOn;
            }
            else if (((ushort)sw & 0b__0000_0010__0110_1111u) == 0b__0000_0010__0010_0011u)
            {
                return State.SwitchedOn;
            }
            else if (((ushort)sw & 0b__0000_0010__0110_1111u) == 0b__0000_0010__0010_0111u)
            {
                return State.OperationEnabled;
            }
            else if (((ushort)sw & 0b__0000_0010__0110_1111u) == 0b__0000_0010__0000_0111u)
            {
                return State.QuickStopActive;
            }
            else if (((ushort)sw & 0b__0000_0010__0100_1111u) == 0b__0000_0010__0000_1111u)
            {
                return State.FaultReactionActive;
            }
            else if (((ushort)sw & 0b__0000_0010__0100_1111u) == 0b__0000_0010__0000_1000u)
            {
                return State.Fault;
            }
            else
            {
                byte[] bytes = GetBytes(sw);
                Debug.LogError($"No State properly defined for StatusWord " + $"'{Convert.ToString(bytes[1], 2).PadLeft(8, '0')}'_" +
                                                                              $"'{Convert.ToString(bytes[0], 2).PadLeft(8, '0')}'");
                return State.NotReadyToSwitchOn;
            }
        }
        public static HomingState ToHomingState(this StatusWord sw)
        {
            if (((ushort)sw & 0b__0011_0100__0000_0000u) == 0b__0000_0000__0000_0000u)
            {
                return HomingState.Executing;
            }
            else if (((ushort)sw & 0b__0011_0100__0000_0000u) == 0b__0000_0100__0000_0000u)
            {
                return HomingState.NotStarted_or_Interupted;
            }
            else if (((ushort)sw & 0b__0011_0100__0000_0000u) == 0b__0001_0000__0000_0000u)
            {
                return HomingState.Executing_TargetNotYetReached;
            }
            else if (((ushort)sw & 0b__0011_0100__0000_0000u) == 0b__0001_0100__0000_0000u)
            {
                return HomingState.Success;
            }
            else if (((ushort)sw & 0b__0011_0100__0000_0000u) == 0b__0010_0000__0000_0000u)
            {
                return HomingState.Error_VelocityGreaterThanZero;
            }
            else if (((ushort)sw & 0b__0011_0100__0000_0000u) == 0b__0010_0100__0000_0000u)
            {
                return HomingState.Error_VelocityZero;
            }
            else if (((ushort)sw & 0b__0011_0000__0000_0000u) == 0b__0011_0000__0000_0000u)
            {
                return HomingState.Reserved;
            }
            else
            {
                byte[] bytes = GetBytes(sw);
                Debug.LogError($"No HomingState properly defined for StatusWord " + $"'{Convert.ToString(bytes[1], 2).PadLeft(8, '0')}'_" +
                                                                                    $"'{Convert.ToString(bytes[0], 2).PadLeft(8, '0')}'");
                return HomingState.NotStarted_or_Interupted;
            }
        }
        public static AbsolutPositioningState ToAbsolutPositioningState(this StatusWord sw)
        {
            return (AbsolutPositioningState)((ushort)sw & 0b__0001_0100__0000_0000u);
        }

        public static int ToExponent(this SIUnit_Exponent siUnit)
        {
            byte masked = (byte)(((uint)siUnit & 0xFF000000) >> 24);
            return (int)unchecked((sbyte)masked);
        }

        public static float ToMultiplier(this SIUnit_Exponent siUnit)
        {
            return Mathf.Pow(10, siUnit.ToExponent());
        }
    }

    [Flags]
    public enum StatusWord : ushort
    { //6041h
        ReadytoSwitchOn = 1 << 0,
        SwitchedOn = 1 << 1,
        OperationEnabled = 1 << 2,
        Fault = 1 << 3,
        VoltageEnable = 1 << 4,
        QuickStop = 1 << 5,
        SwitchOnDisabled = 1 << 6,
        Warning = 1 << 7,
        ManufacturerSpecific_A = 1 << 8,
        Remote = 1 << 9,
        TargetReached = 1 << 10,
        InternalLimitActive = 1 << 11,
        ModeSpecifi_A = 1 << 12,
        ModeSpecific_B = 1 << 13,
        ManufacturerSpecific_B = 1 << 14,
        ManufacturerSpecific_C = 1 << 15,
    }

    public enum State : ushort
    { //6041h
        NotReadyToSwitchOn = (ushort)0b__0000_0000__0000_0000u,
        SwitchOnDisabled = (ushort)0b__0000_0010__0100_0000u,
        ReadyToSwitchOn = (ushort)0b__0000_0010__0010_0001u,
        SwitchedOn = (ushort)0b__0000_0010__0010_0011u,
        OperationEnabled = (ushort)0b__0000_0010__0010_0111u,
        QuickStopActive = (ushort)0b__0000_0010__0000_0111u,
        FaultReactionActive = (ushort)0b__0000_0010__0000_1111u,
        Fault = (ushort)0b__0000_0010__0000_1000u,
    }

    [Flags]
    public enum ControllWord : ushort
    { //6040h
        SwitchOn = 1 << 0,
        EnableVoltage = 1 << 1,
        QuickStop = 1 << 2,
        EnableOperation = 1 << 3,
        ModeSpecific_A = 1 << 4,
        ModeSpecific_B = 1 << 5,
        ModeSpecific_C = 1 << 6,
        FaultReset = 1 << 7,
        Halt = 1 << 8,
        ModeSpecific_D = 1 << 9,
        Reserved = 1 << 10,
        ManufacturerSpecific_A = 1 << 11,
        ManufacturerSpecific_B = 1 << 12,
        ManufacturerSpecific_C = 1 << 13,
        ManufacturerSpecific_D = 1 << 14,
        ManufacturerSpecific_E = 1 << 15,
    }

    public enum StateCommand : ushort
    { //6040h
        Shutdown = (ushort)0b__0000_0110u,// > ReadyToSwitchOn
        SwitchOn = (ushort)0b__0000_0111u,// > SwitchedOn
        SwitchOnAndEnabledOperation = (ushort)0b__0000_1111u,// > SwitchedOn > OperationEnabled
        DisableVoltage = (ushort)0b__0000_0000u,// > SwitchOnDisabled
        QuickStop = (ushort)0b__0000_0010u,// > SwitchOnDisabled / QuickStopActive
        DisableOperation = (ushort)0b__0000_0111u,// > SwitchedOn
        EnableOperation = (ushort)0b__0000_1111u,// > OperationEnabled
        FaultReset = (ushort)0b__1000_0000u,// > SwitchOnDisabled
        //Those are general for every Profile but maybe put into different Enum for Clearness >>>> 
        Start = (ushort)0b__0001_1111u,// > StartProfile  
        Halt = (ushort)0b__0000_0001_0001_1111u,// > Halt  
        InstantNewParameterAdoption = (ushort)0b__0010_1111u,
        StartInstantNewParameterAdoption = (ushort)0b__0011_1111u,
    }

    [Flags]
    public enum ErrorRegister : byte
    { //1001h
        None = 0,
        GenericError = 1 << 0,
        Current = 1 << 1,
        Voltage = 1 << 2,
        Temperature = 1 << 3,
        Undefined1 = 1 << 4,
        DeviceProfileSpecific = 1 << 5,
        Undefined2 = 1 << 6,
        ManufacturerSpecific = 1 << 7,
    }

    public enum ErrorCode
    {//603Fh
        NoError = 0x0000,
        ErrorConfiguration = 0x6320,
        MotorOverCurrent = 0x2320,
        EncoderOverCurrent = 0x2311,
        V10OutputOverCurrent = 0x2312,
        I_O_SupplyLow = 0x5114,
        LogicSupplyLow = 0x3222,
        LogicSupplyHigh = 0x3112,
        LoadSupplyLow = 0x3221,
        LoadSupplyHigh = 0x3211,
        TemperatureHigh = 0x4310,
        FollowingError = 0x8611,
        LimitSwitch = 0xFF00,
        HallSensor = 0x7306,
        Encoder = 0x7305,
        EncoderChannelA = 0xFF01,
        EncoderChannelB = 0xFF02,
        EncoderChannelI = 0xFF03,
        BrakingResistorOverload = 0x7110,
    }

    public enum Mode : byte
    {
        None = 0,
        ProfilePosition = 1,
        ProfileVelocity = 3,
        Homing = 6,
        CyclicSynchronousPositionMode = 8,
    }

    public enum HomingMethod : byte
    { //6098h
        LimitSwitchNegative = 17,
        LimitSwitchPositive = 18,
        IndexEncoderNegative = 33,
        IndexEncoderPositive = 34,
        SetCurrentPosition = 37,
        AnalogAbsoluteFeedback = 255
    }

    public enum HomingState
    {
        NotStarted_or_Interupted,
        Executing,
        Executing_TargetNotYetReached,
        Success,
        Error_VelocityGreaterThanZero,
        Error_VelocityZero,
        Reserved,
    }
    [Flags]
    public enum AbsolutPositioningState : uint
    {
        None,
        NewSetpoint = 0b__0001_0000__0000_0000u,
        TargetReached = 0b__0000_0100__0000_0000u,
    }
    public enum SIUnit_Exponent : uint
    {
        m100 = 0x02010000u,
        m10 = 0x01010000u,
        m1 = 0x00010000u,
        m0_1 = 0x0FF010000u,
        m0_01 = 0x0FE010000u,
        m0_001 = 0x0FD010000u,
        m0_000_1 = 0x0FC010000u,
        m0_000_01 = 0x0FB010000u,
        m0_000_001 = 0x0FA010000u,

        deg100 = 0x02410000,
        deg10 = 0x01410000,
        deg1 = 0x00410000,
        deg0_1 = 0xFF410000,
        deg0_01 = 0xFE410000,
        deg0_001 = 0xFD410000,
        deg0_000_1 = 0xFC410000,
        deg0_000_01 = 0xFB410000,
        deg0_000_001 = 0xFA410000,

        unset = 0u
    }

    public enum DataTelegramError : byte
    {
        IllegalFunctionCode = 0x01,
        IllegalDataAddresss = 0x02,
        IllegalDataValue = 0x03,
        DeviceFailure = 0x04,
        Acknowledge = 0x05,// TODO The device has accepted the request and is currently processing it, but a long processing time is required to execute the request. This response is sent, to prevent a network timeout error
        ServerBusy = 0x06,
    }

    public enum AbortCodeSDOCommunication : uint
    {
        Toggle_bit_not_alternated = 0x_05_03_00_00,
        SDO_protocol_timed_out = 0x_05_04_00_00,
        Clientserver_command_specifier_not_valid_or_unknown = 0x_05_04_00_01,
        Unsupported_access_to_an_object = 0x_06_01_00_00,
        Attempt_to_read_a_write_only_object = 0x_06_01_00_01,
        Attempt_to_write_a_read_only_object = 0x_06_01_00_02,
        Object_does_not_exist_in_the_object_dictionary = 0x_06_02_00_00,
        Object_cannot_be_mapped_to_the_PDO = 0x_06_04_00_41,
        The_number_and_length_of_the_objects_to_be_mapped_would_exceed_PDO_length = 0x_06_04_00_42,
        General_parameter_incompatibility_reason = 0x_06_04_00_43,
        General_internal_incompatibility_in_the_device = 0x_06_04_00_47,
        Access_failed_due_to_a_hardware_error = 0x_06_06_00_00,
        Data_type_does_not_match1 = 0x_06_07_00_10,
        Data_type_does_not_match2 = 0x_06_07_00_12,
        Data_type_does_not_match3 = 0x_06_07_00_13,
        SubIndex_does_not_exist = 0x_06_09_00_11,
        Invalid_value_for_parameter_download_only = 0x_06_09_00_30,
        Value_of_parameter_written_too_high_download_only = 0x_06_09_00_31,
        Value_of_parameter_written_too_low_download_only = 0x_06_09_00_32,
        Maximum_value_is_less_than_minimum_value = 0x_06_09_00_36,
        Resource_not_available_SDO_connection = 0x_06_0A_00_23,
        General_error = 0x_08_00_00_00,
        Data_cannot_be_transferred_or_stored_to_the_application = 0x_08_00_00_20,
        Data_cannot_be_transferred_or_stored_to_the_application_because_of_local_control = 0x_08_00_00_21,
        Data_cannot_be_transferred_or_stored_to_the_application_because_of_the_present_device_state = 0x_08_00_00_22,
        Object_dictionary_is_generated_from_file_and_generation_fails_because_of_an_file_error = 0x_08_00_00_23,
    }

    public class SDO<R, W>
    {
        public readonly ushort index;
        public readonly byte subIndex;
        public readonly Type dataType;

        public SDO(ushort index, byte subIndex = 0x0)
        {
            this.index = index;
            this.subIndex = subIndex;
            dataType = typeof(R);
        }

        public byte[] EncodeData(W data) { return Conversion.GetBytes(data, Conversion.Endianness.Little); }
        public R DecodeData(byte[] data) { return Conversion.CastBytes<R>(data, Conversion.Endianness.Little); }
        public int dataByteCount
        {
            get
            {
                if (typeof(R) == typeof(Void)) { return 0; }
                if (typeof(R).IsEnum)
                {
                    return System.Runtime.InteropServices.Marshal.SizeOf(Enum.GetUnderlyingType(typeof(R)));
                }
                else
                {
                    return System.Runtime.InteropServices.Marshal.SizeOf(typeof(R));
                }
            }
        }
    }

    public class SDO_SI<R, W> : SDO<R, W>
    {
        public SDO_SI(ushort index, byte subIndex = 0x0) : base(index, subIndex)
        {
        }

        public W ApplyPrecision(float siValue, float siUnitPrecisionMultiplier)
        {
            siValue /= siUnitPrecisionMultiplier;

            Type type = typeof(W);
            if (type.IsEnum)
            {
                type = Enum.GetUnderlyingType(type);
            }
            if (type == typeof(uint))
            {
                return (W)(object)Convert.ToUInt32(siValue);
            }
            else if (type == typeof(int))
            {
                return (W)(object)Convert.ToInt32(siValue);
            }
            else
            {
                throw new NotImplementedException();
            }
        }

        public float ReversePrecision(R data, float siUnitPrecisionMultiplier)
        {
            float siValue = Convert.ToSingle(data) * siUnitPrecisionMultiplier;
            return siValue;
        }
    }

    public class Void { }

    public static class Commands
    {
        public static readonly SDO<Void, ControllWord> ControlWord = new SDO<Void, ControllWord>(0x6040);
        public static readonly SDO<Void, StateCommand> ControlStatus = new SDO<Void, StateCommand>(0x6040);

        public static readonly SDO<StatusWord, Void> StatusWord = new SDO<StatusWord, Void>(0x6041);
        public static readonly SDO<Mode, Mode> ModesOfOperation = new SDO<Mode, Mode>(0x6060);
        public static readonly SDO<Mode, Void> ModesOfOperationDisplay = new SDO<Mode, Void>(0x6061);
        public static readonly SDO<int, Void> PositionWindow = new SDO<int, Void>(0x6064);

        public static readonly SDO<ErrorRegister, Void> ErrorRegister = new SDO<ErrorRegister, Void>(0x1001);
        public static readonly SDO<byte, Void> PreDefinedErrorField_ErrorCount = new SDO<byte, Void>(0x1003);
        public static readonly SDO<ErrorCode, Void>[] PreDefinedErrorField = new SDO<ErrorCode, Void>[] {
                                                                                new SDO<ErrorCode, Void>(0x1003, 0x01),
                                                                                new SDO<ErrorCode, Void>(0x1003, 0x02),
                                                                                new SDO<ErrorCode, Void>(0x1003, 0x03),
                                                                                new SDO<ErrorCode, Void>(0x1003, 0x04),
                                                                                new SDO<ErrorCode, Void>(0x1003, 0x05),
                                                                                new SDO<ErrorCode, Void>(0x1003, 0x06),
                                                                                new SDO<ErrorCode, Void>(0x1003, 0x07),
                                                                                new SDO<ErrorCode, Void>(0x1003, 0x08),
        };

        //Homing
        public static readonly SDO_SI<Void, uint> SwitchSearchVel = new SDO_SI<Void, uint>(0x6099, 0x01);
        public static readonly SDO_SI<Void, uint> ZeroSearchVel = new SDO_SI<Void, uint>(0x6099, 0x02);
        public static readonly SDO_SI<Void, uint> HomingAcceleration = new SDO_SI<Void, uint>(0x609A);
        public static readonly SDO<Void, HomingMethod> HomingMethod = new SDO<Void, HomingMethod>(0x6098);
        public static readonly SDO_SI<Void, int> HomingOffset = new SDO_SI<Void, int>(0x607C);

        public static readonly SDO_SI<int, int> PositionRangeLimitMin = new SDO_SI<int, int>(0x607B, 0x01);
        public static readonly SDO_SI<int, int> PositionRangeLimitMax = new SDO_SI<int, int>(0x607B, 0x02);

        public static readonly SDO_SI<uint, uint> FeedConstantFeed = new SDO_SI<uint, uint>(0x6092, 0x01);
        public static readonly SDO<uint, uint> FeedConstantShaftRevolutions = new SDO<uint, uint>(0x6092, 0x02);
        public static readonly SDO<uint, uint> GearRatioMotorShaftRevolutions = new SDO<uint, uint>(0x6091, 0x01);
        public static readonly SDO<uint, uint> GearRatioDrivingShaftRevolutions = new SDO<uint, uint>(0x6091, 0x02);

        public static readonly SDO<bool, Void> isReferenced = new SDO<bool, Void>(0x2014);

        public static readonly SDO<ushort, Void> MotorCurrentActualValue = new SDO<ushort, Void>(0x2000, 0x01);
        public static readonly SDO<float, Void> controllerTemperature = new SDO<float, Void>(0x2013);

        public static readonly SDO_SI<int, int> targetPosition = new SDO_SI<int, int>(0x607A);
        public static readonly SDO_SI<uint, uint> profileVelocity = new SDO_SI<uint, uint>(0x6081);
        public static readonly SDO_SI<uint, uint> profileMaxVelocity = new SDO_SI<uint, uint>(0x607F);
        public static readonly SDO_SI<uint, uint> profileAcceleration = new SDO_SI<uint, uint>(0x6083);
        public static readonly SDO_SI<uint, uint> profileDeceleration = new SDO_SI<uint, uint>(0x6084);
        public static readonly SDO_SI<uint, uint> MaxAcceleration = new SDO_SI<uint, uint>(0x60C5);


        public static readonly SDO_SI<int, Void> positionActualValue = new SDO_SI<int, Void>(0x6064);
        public static readonly SDO_SI<int, Void> velocityActualValue = new SDO_SI<int, Void>(0x606C);

        public static readonly SDO<uint, uint> digitalOutputs = new SDO<uint, uint>(0x60FE, 1);
        public static readonly SDO<uint, uint> digitalOutputsBitmask = new SDO<uint, uint>(0x60FE, 2);
    }


    public class SDOCommunicationException : Exception { public SDOCommunicationException(string message) : base(message) { } }
    public class DataTelegramException : Exception { public DataTelegramException(string message) : base(message) { } }

    public abstract class Telegram
    {
        //6.6.5 Byte Assignment Modbus TCP Gateway Telegram
        //>>>>> Endianness Big >>>>>>>>>>>>>>
        /* byte 0-1   */
        public ushort transactionIdentifier;//
        /* byte 2-3   */
        public ushort protocolIdentifier;   // 
        /* byte 4     */
        public byte lengthNotUsed;          // 
        /* byte 5     */
        public byte length;                 // how many bytes are sent after byte 5
        /* byte 6     */
        public byte unitIdentifier;         //
        /* byte 7     */
        public byte functioCode = 43;       //
        /* byte 8     */
        public byte meiType = 13;           //
        /* byte 9     */
        public byte protocolControl;        // Read 0 / write 1
        /* byte 10    */
        public byte protocolReserved;       //
        /* byte 11    */
        public byte nodeId;                 //
        /* byte 12-13 */
        public ushort objectIndex;          //
        /* byte 14    */
        public byte subIndex;               //
        /* byte 15-16 */
        public ushort startingAddress;      //
        /* byte 17    */
        public byte sdoObject;              //
        /* byte 18    */
        public byte byteCount;              //
                                            //<<<<<<<<<<<<<< Endianness Big <<<<<<<<<<<<<

        //>>>>>  Endianness Small >>>>>>>>>>>>>>
        /* byte 19-22 */
        public byte[] data;
        //<<<<<<<<<<<<<< Endianness Small <<<<<<<<<<<<<
    }

    public class RequestTelegram : Telegram
    {
        public RequestTelegram(ushort sdoIndex, byte subIndex, int dataByteCount) : this(sdoIndex, subIndex)
        {
            //Read Telegram
            this.data = new byte[0];
            length = (byte)(13 + data.Length);
            byteCount = (byte)dataByteCount;
            protocolControl = 0; //Read 0 Write 1
        }

        public RequestTelegram(ushort sdoIndex, byte subIndex, byte[] data) : this(sdoIndex, subIndex)
        {
            this.data = data;
            length = (byte)(13 + data.Length);
            byteCount = (byte)data.Length;
            protocolControl = 1; //Read 0 Write 1
        }

        private RequestTelegram(ushort sdoIndex, byte subIndex)
        {
            functioCode = 43;
            meiType = 13;

            objectIndex = sdoIndex;
            this.subIndex = subIndex;
        }

        public byte[] ConvertToBytes()
        {
            List<byte> bytes = new List<byte>();

            //>>>>> Endianness Big >>>>>>>>>>>>>>
            /* byte 0-1   */
            bytes.AddRange(Conversion.GetBytes(transactionIdentifier, Conversion.Endianness.Big));
            /* byte 2-3   */
            bytes.AddRange(Conversion.GetBytes(protocolIdentifier, Conversion.Endianness.Big));
            /* byte 4     */
            bytes.Add(lengthNotUsed);
            /* byte 5     */
            bytes.Add(length);
            /* byte 6     */
            bytes.Add(unitIdentifier);
            /* byte 7     */
            bytes.Add(functioCode);
            /* byte 8     */
            bytes.Add(meiType);
            /* byte 9     */
            bytes.Add(protocolControl);
            /* byte 10    */
            bytes.Add(protocolReserved);
            /* byte 11    */
            bytes.Add(nodeId);
            /* byte 12-13 */
            bytes.AddRange(Conversion.GetBytes(objectIndex, Conversion.Endianness.Big));
            /* byte 14    */
            bytes.Add(subIndex);
            /* byte 15-16 */
            bytes.AddRange(Conversion.GetBytes(startingAddress, Conversion.Endianness.Big));
            /* byte 17    */
            bytes.Add(sdoObject);
            /* byte 18    */
            bytes.Add(byteCount);
            //<<<<<<<<<<<<<< Endianness Big <<<<<<<<<<<<<

            //>>>>>  Endianness Small >>>>>>>>>>>>>>
            /* byte 19-22 */
            bytes.AddRange(data);
            //<<<<<<<<<<<<<< Endianness Small <<<<<<<<<<<<<

            return bytes.ToArray();
        }

        public ResponseTelegram SendVia(DryveConnection newDryve, int retries = int.MaxValue)
        {
            return newDryve.Send(this, retries);
        }
    }
    public class ResponseTelegram : Telegram
    {
        public ResponseTelegram() { }
        public ResponseTelegram(byte[] bytes, byte requestFunctionCode)
        {
            //>>>>> Endianness Big >>>>>>>>>>>>>>
            /* byte 0-1   */
            transactionIdentifier = Conversion.CastBytes<ushort>(bytes.Skip(0).Take(2).ToArray(), Conversion.Endianness.Big);
            /* byte 2-3   */
            protocolIdentifier = Conversion.CastBytes<ushort>(bytes.Skip(2).Take(2).ToArray(), Conversion.Endianness.Big);
            /* byte 4     */
            lengthNotUsed = bytes[4];
            /* byte 5     */
            length = bytes[5];
            /* byte 6     */
            unitIdentifier = length >= 1 ? bytes[6] : (byte)0;
            /* byte 7     */
            functioCode = length >= 2 ? bytes[7] : (byte)0;
            /* byte 8     */
            meiType = length >= 3 ? bytes[8] : (byte)0;
            /* byte 9     */
            protocolControl = length >= 4 ? bytes[9] : (byte)0;
            /* byte 10    */
            protocolReserved = length >= 5 ? bytes[10] : (byte)0;
            /* byte 11    */
            nodeId = length >= 6 ? bytes[11] : (byte)0;
            /* byte 12-13 */
            objectIndex = length >= 8 ? Conversion.CastBytes<ushort>(bytes.Skip(12).Take(2).ToArray(), Conversion.Endianness.Big) : (ushort)0;
            /* byte 14    */
            subIndex = length >= 9 ? bytes[14] : (byte)0;
            /* byte 15-16 */
            startingAddress = length >= 11 ? Conversion.CastBytes<ushort>(bytes.Skip(15).Take(2).ToArray(), Conversion.Endianness.Big) : (ushort)0;
            /* byte 17    */
            sdoObject = length >= 12 ? bytes[17] : (byte)0;
            /* byte 18    */
            byteCount = length >= 13 ? bytes[18] : (byte)0;
            //<<<<<<<<<<<<<< Endianness Big <<<<<<<<<<<<<

            //>>>>>  Endianness Small >>>>>>>>>>>>>>
            /* byte 19-22 */
            data = length >= 14 ? bytes.Skip(19).ToArray() : new byte[0];
            //<<<<<<<<<<<<<< Endianness Small <<<<<<<<<<<<<

            //Error
            if (functioCode == requestFunctionCode + 0x80 || functioCode >= 0xFF - 0x80)
            { //Stupid Documentation 80h isn't set in byte0 but byte 7 and its added to the fucking function code because of reASonS?!
                if (meiType == 255)
                {//<< Dont ask me why this works
                    AbortCodeSDOCommunication abortCode = (AbortCodeSDOCommunication)Conversion.CastBytes<uint>(bytes.Skip(13).Take(4).ToArray(), Conversion.Endianness.Little);
                    throw new SDOCommunicationException(abortCode.ToString());
                }
                else
                {
                    DataTelegramError telegramError = (DataTelegramError)meiType;
                    throw new DataTelegramException(telegramError.ToString());
                }
            }
        }
    }

    public class DryveConnection
    {
        public string ip;
        public int port;
        private Socket socket;
        private object communicationLock = new object();
        private bool _precisionSet = false;
        public bool precisionSet { get { return _precisionSet; } }
        //Precision
        private SIUnit_Exponent siUnit;
        private float precisionMultiplier;

        private static class ProtectedCommands
        {//Be verry carefull with these
            public static readonly SDO<SIUnit_Exponent, SIUnit_Exponent> SIUnitExponent = new SDO<SIUnit_Exponent, SIUnit_Exponent>(0x60A8);

        }

        public DryveConnection(string ip, int port = 502, SIUnit_Exponent siUnit = SIUnit_Exponent.m0_000_01)
        {
            this.ip = ip;
            this.port = port;
            this.siUnit = siUnit;
        }

        public void ApplySIUnitPrecision()
        {
            if (!_precisionSet)
            {
                Set(ProtectedCommands.SIUnitExponent, siUnit);
                siUnit = Get(ProtectedCommands.SIUnitExponent);
                precisionMultiplier = siUnit.ToMultiplier();
                _precisionSet = true;
            }
        }

        public SIUnit_Exponent GetSIUnitPrecision()
        {
            if (!_precisionSet)
            {
                siUnit = Get(ProtectedCommands.SIUnitExponent);
                precisionMultiplier = siUnit.ToMultiplier();
                _precisionSet = true;
            }
            return siUnit;
        }

        public void Shutdown()
        {
            socket?.Shutdown(SocketShutdown.Both);
        }

        public float Get<R, W>(SDO_SI<R, W> sdo, int retries = int.MaxValue) where R : struct
        {
            if (!_precisionSet) { throw new Exception("Dryve precision not set!"); }
            return sdo.ReversePrecision(Get((SDO<R, W>)sdo), precisionMultiplier);
        }
        public void Set<R, W>(SDO_SI<R, W> sdo, float siValue, int retries = int.MaxValue) where W : struct
        {
            if (!_precisionSet) { throw new Exception("Dryve precision not set!"); }
            Set((SDO<R, W>)sdo, sdo.ApplyPrecision(siValue, precisionMultiplier));
        }

        public R Get<R, W>(SDO<R, W> sdo, int retries = int.MaxValue) where R : struct
        {
            RequestTelegram telegram = new RequestTelegram(sdo.index, sdo.subIndex, sdo.dataByteCount);
            return sdo.DecodeData(telegram.SendVia(this, retries).data);
        }
        public void Set<R, W>(SDO<R, W> sdo, W data, int retries = int.MaxValue) where W : struct
        {
            RequestTelegram telegram = new RequestTelegram(sdo.index, sdo.subIndex, sdo.EncodeData(data));
            telegram.SendVia(this, retries);
        }

        public ResponseTelegram Send(RequestTelegram requestTelegram, int retries = int.MaxValue)
        {
            lock (communicationLock)
            {
                for (int i = 0; i < retries; i++)
                {
                    try
                    {
                        if (socket == null)
                        {
                            socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                            socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, 1);
                            socket.SendTimeout = 1000;
                            socket.ReceiveTimeout = 1000;
                        }

                        if (!socket.Connected)
                        {
                            Debug.Log("Connecting to dryve...");
                            socket.Connect(ip, port);
                            if (socket.Connected)
                            {
                                Debug.Log("Successfully connected to Dryve!");

                            }
                            else
                            {
                                Debug.LogWarning("Failed to connect to Dryve!");
                                Thread.Sleep(10);
                                continue;
                            }
                        }

                        socket.Send(requestTelegram.ConvertToBytes());

                        byte[] answerBytes = new byte[24];
                        int received = socket.Receive(answerBytes, 24, SocketFlags.None);
                        answerBytes = answerBytes.Take(received).ToArray();

                        try
                        {
                            ResponseTelegram responseTelegram = new ResponseTelegram(answerBytes, requestTelegram.functioCode);
                            return responseTelegram;
                        }
                        catch (SDOCommunicationException sdoEx)
                        {
                            Debug.LogError($"{sdoEx.GetType()} in response to 0x{requestTelegram.objectIndex:X}.{requestTelegram.subIndex:X}");
                            throw sdoEx;
                        }
                        catch (DataTelegramException dtEx)
                        {
                            Debug.LogError($"{dtEx.GetType()} in response to 0x{requestTelegram.objectIndex:X}.{requestTelegram.subIndex:X}");
                            throw dtEx;
                        }
                    }
                    catch (SocketException e)
                    {
                        Debug.LogException(e);

                        Debug.LogError("Cannot communicate with dryve. Reason: " + e.ToString());
                        if (e.ErrorCode == 10061)
                        {
                            Debug.LogError($"Either the Dryve socket is already occupied, the ip is wrong or the port is wrong! Retrying in 1 second");
                            Thread.Sleep(1000);
                        }
                        try { this.socket.Shutdown(SocketShutdown.Both); } catch { }
                        try { this.socket.Close(); } catch { }
                        socket = null;
                        Thread.Sleep(10);
                    }
                }
                throw new Exception($"Failed after {retries} retries");
            }
        }
    }
}