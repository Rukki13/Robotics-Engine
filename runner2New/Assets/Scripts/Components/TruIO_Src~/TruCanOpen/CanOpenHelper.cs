using System;

namespace TruCanOpen
{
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
    }
}
