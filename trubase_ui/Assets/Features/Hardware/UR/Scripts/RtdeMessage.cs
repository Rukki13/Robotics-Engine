using System;

// TODO: This needs some work, especially the code that deals with the actual data that the RTDE server sends.
// (same goes for the client)

namespace TruOS.Features.Hardware.UniversalRobots
{
    public enum RtdePackageType
    {
        RTDE_REQUEST_PROTOCOL_VERSION = 86,
        RTDE_GET_URCONTROL_VERSION = 118,
        RTDE_TEXT_MESSAGE = 77,
        RTDE_DATA_PACKAGE = 85,
        RTDE_CONTROL_PACKAGE_SETUP_OUTPUTS = 79,
        RTDE_CONTROL_PACKAGE_SETUP_INPUTS = 73,
        RTDE_CONTROL_PACKAGE_START = 83,
        RTDE_CONTROL_PACKAGE_PAUSE = 80
    }

    public enum RtdeDataType
    {
        BOOL,          // 0 = False, everything else = True -- bits: 8  
        UINT8,         // unsigned integer                  -- bits: 8  
        UINT32,        // unsigned integer                  -- bits: 32  
        UINT64,        // unsigned integer                  -- bits: 64  
        INT32,         // signed integer, two's complement  -- bits: 32  
        DOUBLE,        // IEEE 754 floating point           -- bits: 64  
        VECTOR3D,      // 3xDOUBLE                          -- bits: 3x64  
        VECTOR6D,      // 6xDOUBLE                          -- bits: 6x64  
        VECTOR6INT32,  // 6xINT32                           -- bits: 6x32  
        VECTOR6UINT32, // 6xUINT32                          -- bits: 6x32  
        STRING         // ASCII char array                  -- bits: lengthx8
    }

    public abstract class RtdeMessage
    {
        public readonly ushort packageSize;
        public readonly RtdePackageType packageType;  // encoded as a byte

        public static readonly ushort headerSize = sizeof(ushort) + 1;

        protected RtdeMessage(ushort additionalPackageSize, RtdePackageType packageType)
        {
            packageSize = (ushort)(additionalPackageSize + headerSize);
            this.packageType = packageType;
        }

        // Serialization

        protected byte[] HeaderToBytes(ref int idx)
        {
            byte[] bytes = new byte[packageSize];

            idx = 0;
            Array.Copy(GetBytes(packageSize), 0, bytes, idx, sizeof(ushort)); idx += sizeof(ushort);
            bytes[idx] = (byte)packageType; idx += 1;

            return bytes;
        }

        public static void HeaderFromBytes(ref int idx, in byte[] bytes, out ushort pckgSize, out RtdePackageType pckgType)
        {
            idx = 0;
            pckgSize = GetNumberUInt16(bytes, idx); idx += sizeof(ushort);
            pckgType = (RtdePackageType)bytes[idx]; idx += 1;
        }

        // GetBytes

        protected static byte[] GetBytes(ushort number)
        {
            byte[] bytes = BitConverter.GetBytes(number);
            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(bytes);
            }
            return bytes;
        }

        protected static byte[] GetBytes(double number)
        {
            byte[] bytes = BitConverter.GetBytes(number);
            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(bytes);
            }
            return bytes;
        }

        protected static byte[] GetBytes(string text)
        {
            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(text);
            return bytes;
        }

        // Deserialization
        //
        // GetNumber (with correct endianness)

        public static ushort GetNumberUInt16(byte[] bytes, int idx)
        {
            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(bytes, idx, sizeof(ushort));
            }
            return BitConverter.ToUInt16(bytes, idx);
        }

        public static uint GetNumberUInt32(byte[] bytes, int idx)
        {
            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(bytes, idx, sizeof(uint));
            }
            return BitConverter.ToUInt32(bytes, idx);
        }

        public static ulong GetNumberUInt64(byte[] bytes, int idx)
        {
            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(bytes, idx, sizeof(ulong));
            }
            return BitConverter.ToUInt64(bytes, idx);
        }

        public static int GetNumberInt32(byte[] bytes, int idx)
        {
            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(bytes, idx, sizeof(uint));
            }
            return BitConverter.ToInt32(bytes, idx);
        }

        public static double GetNumberDouble(byte[] bytes, int idx)
        {
            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(bytes, idx, sizeof(double));
            }
            return BitConverter.ToDouble(bytes, idx);
        }

        // Helpers

        public static string ConvertBytesToText(byte[] bytes, int count)
        {
            string result = string.Empty;
            for (int i = 0; i < count; i++)
            {
                if (bytes[i] > 39 && bytes[i] < 177)
                {
                    result += System.Text.Encoding.UTF8.GetString(bytes, i, 1);
                }
                else
                {
                    result += "_";
                }
            }

            return result;
        }

        public static void DetermineDataSizes(RtdeDataType[] dataTypes,
            out ushort numberOfBool,
            out ushort numberOfByte,
            out ushort numberOfUint,
            out ushort numberOfUlong,
            out ushort numberOfInt,
            out ushort numberOfDouble,
            out int contentSize)
        {
            numberOfBool = 0;
            numberOfByte = 0;
            numberOfUint = 0;
            numberOfUlong = 0;
            numberOfInt = 0;
            numberOfDouble = 0;

            foreach (RtdeDataType dataType in dataTypes)
            {
                switch (dataType)
                {
                    case RtdeDataType.BOOL:
                        numberOfBool++;
                        break;
                    case RtdeDataType.UINT8:
                        numberOfByte++;
                        break;
                    case RtdeDataType.UINT32:
                        numberOfUint++;
                        break;
                    case RtdeDataType.UINT64:
                        numberOfUlong++;
                        break;
                    case RtdeDataType.INT32:
                        numberOfInt++;
                        break;
                    case RtdeDataType.DOUBLE:
                        numberOfDouble++;
                        break;
                    case RtdeDataType.VECTOR3D:
                        numberOfDouble += 3;
                        break;
                    case RtdeDataType.VECTOR6D:
                        numberOfDouble += 6;
                        break;
                    case RtdeDataType.VECTOR6INT32:
                        numberOfInt += 6;
                        break;
                    case RtdeDataType.VECTOR6UINT32:
                        numberOfUint += 6;
                        break;
                    case RtdeDataType.STRING:
                        throw new ArgumentException("No STRING in data messages!");
                    default:
                        throw new ArgumentException();
                }
            }

            contentSize = numberOfBool + numberOfByte +
                numberOfUint * 4 + numberOfUlong * 8 +
                numberOfInt * 4 + numberOfDouble * 8
                + 1; // One byte for recipe ID
        }
    }

    // Messages

    public class GetUrControlVersion : RtdeMessage
    {
        public GetUrControlVersion() : base(0, RtdePackageType.RTDE_GET_URCONTROL_VERSION)
        {
        }

        public byte[] ToBytes()
        {
            int idx = 0;
            byte[] bytes = HeaderToBytes(ref idx);
            return bytes;
        }
    }

    public class RequestProtocolVersion : RtdeMessage
    {
        private readonly ushort protocolVersion;

        public RequestProtocolVersion(ushort protocolVersion) : base(sizeof(ushort), RtdePackageType.RTDE_REQUEST_PROTOCOL_VERSION)
        {
            this.protocolVersion = protocolVersion;
        }

        public byte[] ToBytes()
        {
            int idx = 0;
            byte[] bytes = HeaderToBytes(ref idx);
            Array.Copy(GetBytes(protocolVersion), 0, bytes, idx, sizeof(ushort)); idx += sizeof(ushort);

            return bytes;
        }
    }

    public class ControlPackageSetupOutputsV1 : RtdeMessage
    {
        private readonly string variableNames;

        public ControlPackageSetupOutputsV1(string variableNames) :
            base((ushort)variableNames.Length, RtdePackageType.RTDE_CONTROL_PACKAGE_SETUP_OUTPUTS)
        {
            this.variableNames = variableNames;
        }

        public byte[] ToBytes()
        {
            int idx = 0;
            byte[] bytes = HeaderToBytes(ref idx);

            byte[] text = GetBytes(variableNames);
            Array.Copy(text, 0, bytes, idx, text.Length); idx += text.Length;

            return bytes;
        }
    }

    public class ControlPackageSetupOutputsV2 : RtdeMessage
    {
        private readonly double outputFrequency;
        private readonly string variableNames;

        public ControlPackageSetupOutputsV2(double outputFrequency, string variableNames) :
            base((ushort)(sizeof(double) + variableNames.Length), RtdePackageType.RTDE_CONTROL_PACKAGE_SETUP_OUTPUTS)
        {
            this.outputFrequency = outputFrequency;
            this.variableNames = variableNames;
        }

        public byte[] ToBytes()
        {
            int idx = 0;
            byte[] bytes = HeaderToBytes(ref idx);
            Array.Copy(GetBytes(outputFrequency), 0, bytes, idx, sizeof(double)); idx += sizeof(double);

            byte[] text = GetBytes(variableNames);
            Array.Copy(text, 0, bytes, idx, text.Length); idx += text.Length;

            return bytes;
        }
    }

    public class ControlPackageStart : RtdeMessage
    {
        public ControlPackageStart() : base(0, RtdePackageType.RTDE_CONTROL_PACKAGE_START)
        { }

        public byte[] ToBytes()
        {
            int idx = 0;
            byte[] bytes = HeaderToBytes(ref idx);
            return bytes;
        }
    }

    public class ControlPackagePause : RtdeMessage
    {
        public ControlPackagePause() : base(0, RtdePackageType.RTDE_CONTROL_PACKAGE_PAUSE)
        {
        }

        public byte[] ToBytes()
        {
            int idx = 0;
            byte[] bytes = HeaderToBytes(ref idx);
            return bytes;
        }
    }

    // Responses

    public class GetUrControlVersionResponse
    {
        public readonly uint major;
        public readonly uint minor;
        public readonly uint bugfix;
        public readonly uint build;

        public readonly ushort contentSize = 4 * sizeof(uint);

        private GetUrControlVersionResponse() { }

        public GetUrControlVersionResponse(byte[] bytes)
        {
            int idx = 0;
            RtdeMessage.HeaderFromBytes(ref idx, in bytes, out ushort packageSize, out RtdePackageType packageType);

            if (packageType != RtdePackageType.RTDE_GET_URCONTROL_VERSION || packageSize != contentSize + RtdeMessage.headerSize)
            {
                throw new ArgumentException($"Exptected package: " +
                    $"Type {RtdePackageType.RTDE_GET_URCONTROL_VERSION} - Size {contentSize + RtdeMessage.headerSize}" +
                    $" --- Instead got: " +
                    $"Type {packageType} - Size {packageSize} - Text: {RtdeMessage.ConvertBytesToText(bytes, packageSize)}" +
                    $"");
            }

            major = RtdeMessage.GetNumberUInt32(bytes, idx); idx += sizeof(uint);
            minor = RtdeMessage.GetNumberUInt32(bytes, idx); idx += sizeof(uint);
            bugfix = RtdeMessage.GetNumberUInt32(bytes, idx); idx += sizeof(uint);
            build = RtdeMessage.GetNumberUInt32(bytes, idx); idx += sizeof(uint);
        }
    }

    public class RequestProtocolVersionResponse
    {
        public readonly byte accepted;

        public readonly ushort contentSize = 1;

        private RequestProtocolVersionResponse() { }

        public RequestProtocolVersionResponse(byte[] bytes)
        {
            int idx = 0;
            RtdeMessage.HeaderFromBytes(ref idx, in bytes, out ushort packageSize, out RtdePackageType packageType);

            if (packageType != RtdePackageType.RTDE_REQUEST_PROTOCOL_VERSION || packageSize != contentSize + RtdeMessage.headerSize)
            {
                throw new ArgumentException($"Exptected package: " +
                    $"Type {RtdePackageType.RTDE_REQUEST_PROTOCOL_VERSION} - Size {contentSize + RtdeMessage.headerSize}" +
                    $" --- Instead got: " +
                    $"Type {packageType} - Size {packageSize} - Text: {RtdeMessage.ConvertBytesToText(bytes, packageSize)}" +
                    $"");
            }

            accepted = bytes[idx]; idx += 1;
        }
    }

    public class ControlPackageSetupOutputsResponseV1
    {
        public readonly string variableTypes;

        private ControlPackageSetupOutputsResponseV1() { }

        public ControlPackageSetupOutputsResponseV1(byte[] bytes)
        {
            int idx = 0;
            RtdeMessage.HeaderFromBytes(ref idx, in bytes, out ushort packageSize, out RtdePackageType packageType);

            if (packageType != RtdePackageType.RTDE_CONTROL_PACKAGE_SETUP_OUTPUTS)
            {
                throw new ArgumentException($"Exptected package: " +
                    $"Type {RtdePackageType.RTDE_CONTROL_PACKAGE_SETUP_OUTPUTS} - Size ?" +
                    $" --- Instead got: " +
                    $"Type {packageType} - Size {packageSize} - Text: {RtdeMessage.ConvertBytesToText(bytes, packageSize)}" +
                    $"");
            }

            variableTypes = System.Text.Encoding.UTF8.GetString(bytes, idx, packageSize - RtdeMessage.headerSize).Trim((char)0);
        }
    }

    public class ControlPackageSetupOutputsResponseV2
    {
        public readonly byte outputRecipeId;
        public readonly string variableTypes;

        private ControlPackageSetupOutputsResponseV2() { }

        public ControlPackageSetupOutputsResponseV2(byte[] bytes)
        {
            int idx = 0;
            RtdeMessage.HeaderFromBytes(ref idx, in bytes, out ushort packageSize, out RtdePackageType packageType);

            if (packageType != RtdePackageType.RTDE_CONTROL_PACKAGE_SETUP_OUTPUTS)
            {
                throw new ArgumentException($"Exptected package: " +
                    $"Type {RtdePackageType.RTDE_CONTROL_PACKAGE_SETUP_OUTPUTS} - Size ?" +
                    $" --- Instead got: " +
                    $"Type {packageType} - Size {packageSize} - Text: {RtdeMessage.ConvertBytesToText(bytes, packageSize)}" +
                    $"");
            }

            outputRecipeId = bytes[idx]; idx += 1;
            variableTypes = System.Text.Encoding.UTF8.GetString(bytes, idx, packageSize - RtdeMessage.headerSize).Trim((char)0);
        }
    }

    public class ControlPackageStartResponse
    {
        public readonly byte accepted;

        public readonly ushort contentSize = 1;

        private ControlPackageStartResponse() { }

        public ControlPackageStartResponse(byte[] bytes)
        {
            int idx = 0;
            RtdeMessage.HeaderFromBytes(ref idx, in bytes, out ushort packageSize, out RtdePackageType packageType);

            if (packageType != RtdePackageType.RTDE_CONTROL_PACKAGE_START || packageSize != contentSize + RtdeMessage.headerSize)
            {
                throw new ArgumentException($"Exptected package: " +
                    $"Type {RtdePackageType.RTDE_CONTROL_PACKAGE_START} - Size {contentSize + RtdeMessage.headerSize}" +
                    $" --- Instead got: " +
                    $"Type {packageType} - Size {packageSize} - Text: {RtdeMessage.ConvertBytesToText(bytes, packageSize)}" +
                    $"");
            }

            accepted = bytes[idx]; idx += 1;
        }
    }

    public class ControlPackagePauseResponse
    {
        public readonly byte accepted;

        public readonly ushort contentSize = 1;

        private ControlPackagePauseResponse() { }

        public ControlPackagePauseResponse(byte[] bytes)
        {
            int idx = 0;
            RtdeMessage.HeaderFromBytes(ref idx, in bytes, out ushort packageSize, out RtdePackageType packageType);

            if (packageType != RtdePackageType.RTDE_CONTROL_PACKAGE_PAUSE || packageSize != contentSize + RtdeMessage.headerSize)
            {
                throw new ArgumentException($"Exptected package: " +
                    $"Type {RtdePackageType.RTDE_CONTROL_PACKAGE_PAUSE} - Size {contentSize + RtdeMessage.headerSize}" +
                    $" --- Instead got: " +
                    $"Type {packageType} - Size {packageSize} - Text: {RtdeMessage.ConvertBytesToText(bytes, packageSize)}" +
                    $"");
            }

            accepted = bytes[idx]; idx += 1;
        }
    }

    namespace RtdeDataPackage
    {
        public class Automatic
        {
            public byte RecipeId => _recipeId;

            public readonly bool[] boolData;
            public readonly byte[] uint8Data;
            public readonly uint[] uint32Data;
            public readonly ulong[] uint64Data;
            public readonly int[] int32Data;
            public readonly double[] doubleData;

            public readonly ushort numberOfBool;
            public readonly ushort numberOfByte;
            public readonly ushort numberOfUint;
            public readonly ushort numberOfUlong;
            public readonly ushort numberOfInt;
            public readonly ushort numberOfDouble;

            public readonly int contentSize;

            public RtdeDataType[] dataTypes;

            private byte _recipeId;

            public Automatic(RtdeDataType[] dataTypes)
            {
                this.dataTypes = dataTypes;

                RtdeMessage.DetermineDataSizes(dataTypes,
                    out numberOfBool, out numberOfByte,
                    out numberOfUint, out numberOfUlong,
                    out numberOfInt, out numberOfDouble,
                    out contentSize);

                boolData = new bool[numberOfBool];
                uint8Data = new byte[numberOfByte];
                uint32Data = new uint[numberOfUint];
                uint64Data = new ulong[numberOfUlong];
                int32Data = new int[numberOfInt];
                doubleData = new double[numberOfDouble];
            }

            public void SetData(byte[] bytes)
            {
                int idx = 0;
                RtdeMessage.HeaderFromBytes(ref idx, in bytes, out ushort packageSize, out RtdePackageType packageType);

                if (packageType != RtdePackageType.RTDE_DATA_PACKAGE || packageSize != contentSize + RtdeMessage.headerSize)
                {
                    throw new ArgumentException($"Exptected package: " +
                        $"Type {RtdePackageType.RTDE_DATA_PACKAGE} - Size {contentSize + RtdeMessage.headerSize}" +
                        $" --- Instead got: " +
                        $"Type {packageType} - Size {packageSize}" +
                        $"");
                }

                int boolIdx = 0;
                int byteIdx = 0;
                int uintIdx = 0;
                int ulongIdx = 0;
                int intIdx = 0;
                int doubleIdx = 0;

                _recipeId = bytes[0]; idx += 1;

                foreach (RtdeDataType dataType in dataTypes)
                {
                    switch (dataType)
                    {
                        case RtdeDataType.BOOL:
                            boolData[boolIdx] = bytes[idx] == 1; idx += 1;
                            boolIdx++;
                            break;
                        case RtdeDataType.UINT8:
                            uint8Data[byteIdx] = bytes[idx]; idx += 1;
                            break;
                        case RtdeDataType.UINT32:
                            uint32Data[uintIdx] = RtdeMessage.GetNumberUInt32(bytes, idx); idx += sizeof(uint);
                            uintIdx++;
                            break;
                        case RtdeDataType.UINT64:
                            uint64Data[ulongIdx] = RtdeMessage.GetNumberUInt64(bytes, idx); idx += sizeof(ulong);
                            ulongIdx++;
                            break;
                        case RtdeDataType.INT32:
                            int32Data[intIdx] = RtdeMessage.GetNumberInt32(bytes, idx); idx += sizeof(int);
                            intIdx++;
                            break;
                        case RtdeDataType.DOUBLE:
                            doubleData[doubleIdx] = RtdeMessage.GetNumberDouble(bytes, idx); idx += sizeof(double);
                            doubleIdx++;
                            break;
                        case RtdeDataType.VECTOR3D:
                            for (int i = 0; i < 3; i++)
                            {
                                doubleData[doubleIdx] = RtdeMessage.GetNumberDouble(bytes, idx); idx += sizeof(double);
                                doubleIdx++;
                            }
                            break;
                        case RtdeDataType.VECTOR6D:
                            for (int i = 0; i < 6; i++)
                            {
                                doubleData[doubleIdx] = RtdeMessage.GetNumberDouble(bytes, idx); idx += sizeof(double);
                                doubleIdx++;
                            }
                            break;
                        case RtdeDataType.VECTOR6INT32:
                            for (int i = 0; i < 6; i++)
                            {
                                int32Data[intIdx] = RtdeMessage.GetNumberInt32(bytes, idx); idx += sizeof(int);
                                intIdx++;
                            }
                            break;
                        case RtdeDataType.VECTOR6UINT32:
                            for (int i = 0; i < 6; i++)
                            {
                                uint32Data[uintIdx] = RtdeMessage.GetNumberUInt32(bytes, idx); idx += sizeof(uint);
                                uintIdx++;
                            }
                            break;
                    }
                }
            }
        }
    }
}
