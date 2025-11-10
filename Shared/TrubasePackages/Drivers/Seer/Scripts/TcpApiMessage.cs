using System;

namespace SeerApi
{
    internal class TcpApiMessage
    {
        public byte m_sync = 0x5A;
        public byte m_version = 1;
        public ushort m_number;
        public uint m_length;
        public ushort m_type;
        // public byte[] m_reserved = { 0, 0, 0, 0, 0, 0 };
        public string data = string.Empty;

        public static TcpApiMessage FromBytes(in byte[] bytes)
        {
            TcpApiMessage msg = new TcpApiMessage();
            int idx = 0;
            msg.m_sync = bytes[0]; idx++;
            msg.m_version = bytes[1]; idx++;

            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(bytes, idx, sizeof(ushort));
            }
            msg.m_number = BitConverter.ToUInt16(bytes, idx); idx += sizeof(ushort);

            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(bytes, idx, sizeof(uint));
            }
            msg.m_length = BitConverter.ToUInt32(bytes, idx); idx += sizeof(uint);

            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(bytes, idx, sizeof(ushort));
            }
            msg.m_type = BitConverter.ToUInt16(bytes, idx); idx += sizeof(ushort);

            if (msg.m_length > 0)
            {
                idx += 6;
                msg.data = SeerAgvConnection.encoding.GetString(bytes, idx, bytes.Length - idx);
            }

            return msg;
        }

        public byte[] ToBytes()
        {
            byte[] bytes = new byte[16 + data.Length];

            Span<byte> span;
            int size;
            int idx = 0;

            bytes[0] = m_sync; idx++;
            bytes[1] = m_version; idx++;

            size = sizeof(ushort);
            span = new Span<byte>(bytes, idx, size);
            BitConverter.TryWriteBytes(span, m_number);
            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(bytes, idx, size);
            }
            idx += size;

            size = sizeof(uint);
            span = new Span<byte>(bytes, idx, size);
            BitConverter.TryWriteBytes(span, data.Length);
            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(bytes, idx, size);
            }
            idx += size;

            size = sizeof(ushort);
            span = new Span<byte>(bytes, idx, size);
            BitConverter.TryWriteBytes(span, m_type);
            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(bytes, idx, size);
            }
            idx += size;

            if (data.Length > 0)
            {
                idx += 6;
                byte[] dataBytes = SeerAgvConnection.encoding.GetBytes(data);
                Array.Copy(dataBytes, 0, bytes, idx, dataBytes.Length);
            }

            return bytes;
        }
    };
}
