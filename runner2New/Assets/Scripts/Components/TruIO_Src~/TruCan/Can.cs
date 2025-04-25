using System;

namespace TruCan
{
    public readonly struct CanMsg
    {
        public readonly uint canId;
        public readonly byte[] data;
        public readonly bool extended;

        public CanMsg(uint canId, byte[] data, bool extended = false)
        {
            this.canId = canId;
            this.data = data;
            this.extended = extended;
        }

        public int Length => data.Length;

        public override string ToString()
        {
            string dataStr = string.Empty;

            foreach (byte d in data)
            {
                dataStr += d < 16 ? $" 0x0{d:X}" : $" 0x{d:X}";
            }
            return $"CAN Msg -- ID: 0x{canId:X} Data:{dataStr}";
        }
    }

    public interface ICan
    {
        void RegisterCanMessageHandler(Action<CanMsg> handler);
        void UnregisterCanMessageHandler(Action<CanMsg> handler);
        void WriteCanMessage(CanMsg msg);
    }

    public enum CanBaudrate : ushort
    {
        BAUD_1M = 1000,
        BAUD_800K = 800,
        BAUD_500K = 500,
        BAUD_250K = 250,
        BAUD_125K = 125,
        BAUD_100K = 100
    }

    public class CanMessageArgs : EventArgs
    {
        public uint canId;
        public byte[] data;
        public bool extended;

        public CanMessageArgs(uint canId, byte[] data, bool extended=false)
        {
            this.canId = canId;
            this.data = data;
            this.extended = extended;
        }
    }
}
