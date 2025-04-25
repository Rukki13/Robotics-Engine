using System;
using System.Collections.Generic;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using TruLogger;

namespace TruIo
{
    public class TruIoControl
    {
        private static TruIoControl instance = null;

        private readonly TruIoTcpConnection truIo;
        private readonly ushort maxMessageSize = 10;
        private readonly byte ledCmd = 10;
        private readonly byte ledArrCmd = 11;
        private readonly byte setOutCmd = 20;
        private readonly byte getInCmd = 30;

        private object msgLock = new object();

        private TruIoControl(IPAddress truIoIp, int truIoPort)
        {
            truIo = TruIoTcpConnection.Get(truIoIp, truIoPort);
        }

        public static TruIoControl Get(IPAddress truIoIp, int truIoPort)
        {
            if (instance == null)
            {
                instance = new TruIoControl(truIoIp, truIoPort);
            }

            return instance;
        }

        public void SetLed(byte ledIndex, byte r, byte g, byte b)
        {
            SendGeneralMsg(ledCmd, ledIndex, ledIndex, r, g, b);
        }

        public void SetLeds(byte minLed, byte maxLed, byte r, byte g, byte b)
        {
            SendGeneralMsg(ledCmd, minLed, maxLed, r, g, b);
        }

        public void SetLed<T>(byte ledIndex, T r, T g, T b) where T : struct
        {
            try
            {
                byte _r = Convert.ToByte(r);
                byte _g = Convert.ToByte(g);
                byte _b = Convert.ToByte(b);
                SendGeneralMsg(ledCmd, ledIndex, ledIndex, _r, _g, _b);
            }
            catch (Exception ex)
            {
                Logger.Error($"Bad RGB value for LED: {r},{g},{b} -- {ex.Message}");
            }
        }

        public void SetLeds(byte[] rgbs) {
            var rgbMsg = new List<byte>();
            rgbMsg.Add(ledArrCmd);
            rgbMsg.AddRange(rgbs);
            SendGeneralMsg(rgbMsg.ToArray());
        }

        public void SetLeds<T>(byte minLed, byte maxLed, T r, T g, T b) where T : struct
        {
            try
            {
                byte _r = Convert.ToByte(r);
                byte _g = Convert.ToByte(g);
                byte _b = Convert.ToByte(b);
                SendGeneralMsgSynchonous(ledCmd, minLed, maxLed, _r, _g, _b);
            }
            catch (Exception ex)
            {
                Logger.Error($"Bad RGB value for LED: {r},{g},{b} -- {ex.Message}");
            }
        }

        public void SetOutputs(TruIoDigitalOutputs outputs)
        {
            byte[] bytes = outputs.ToBytes();
            SendGeneralMsg(setOutCmd, bytes[0], bytes[1]);
        }

        public TruIoDigitalInputs GetInputs()
        {
            lock (msgLock)
            {
                SendGeneralMsg(getInCmd);

                List<byte> msg = new List<byte>();
                while (msg.Count < 3)
                {
                    msg.AddRange(truIo.Receive());
                }

                if (msg[2] == 10)
                {
                    return TruIoDigitalInputs.FromBytes(msg[0], msg[1]);
                }
                else
                {
                    Logger.Error("Bad answer from TruIO to GetInputs message");
                    throw new Exception("Bad answer from TruIO to GetInputs message");
                }
            }
        }

        public void Connect()
        {
            truIo.Connect();
        }

        public void Disconnect()
        {
            truIo.Disconnect();
        }

        private Task SendGeneralMsg(params byte[] message)
        {
            if (message.Length > 254) {
                Logger.Error($"Message too long: ({message.Length}) {string.Join(" ", message)}");
                return null;
            } else {
                List<byte> msgBytes = new List<byte>();
                msgBytes.Add((byte)message.Length);
                msgBytes.AddRange(message);
                // Only send one message at the same time
                Task task;
                //UnityEngine.Debug.Log("SendMessage : '" + String.Join(", ", msgBytes.ToArray()) + "'");
                lock (msgLock)
                {
                    task = truIo.Send(msgBytes.ToArray());
                }
                return task;
            }
        }


        private void SendGeneralMsgSynchonous(params byte[] message) {
            var task = SendGeneralMsg(message);
            task?.Wait();
        }
    }


}
