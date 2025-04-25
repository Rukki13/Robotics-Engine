using TruCan;
using System.Text;
using System.Threading.Tasks;
using System;

namespace TruCanOpen
{
    public abstract class CanOpen : ICan
    {
        public abstract void Connect();
        public abstract void Disconnect();
        public abstract Task<byte[]> CanOpenSdoRead(byte canOpenId, byte indexOne, byte indexTwo, byte subIndex);
        public abstract Task<byte[]> CanOpenSdoWrite(byte canOpenId, byte indexOne, byte indexTwo, byte subIndex, byte[] data);

        public abstract void RegisterCanMessageHandler(Action<CanMsg> handler);
        public abstract void UnregisterCanMessageHandler(Action<CanMsg> handler);
        public abstract void WriteCanMessage(CanMsg msg);

        // Should be returned by successful writes
        public static readonly byte writeSuccessByte = 1;

        public static string CanMsgDataToString(byte[] data)
        {
            if (data.Length == 0)
            {
                return string.Empty;
            }

            StringBuilder sb = new StringBuilder(string.Empty);
            sb.Append($"0x{data[0]:X2}");
            for (int i=1; i<data.Length; i++)
            {
                sb.Append($" 0x{data[i]:X2}");
            }

            return sb.ToString();
        }
    }
}
