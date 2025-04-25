using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;

namespace TruIo
{
    public abstract class TruIoDigitalIos
    {
        // Number of IOs can only change of the board physically changes.
        // In that case, update this entire class.
        public const int numberOfIos = 16;
        protected readonly bool[] ios = new bool[numberOfIos];

        protected string name = "";

        protected TruIoDigitalIos() { }

        protected TruIoDigitalIos(
            bool io1, bool io2, bool io3, bool io4,
            bool io5, bool io6, bool io7, bool io8,
            bool io9, bool io10, bool io11, bool io12,
            bool io13, bool io14, bool io15, bool io16
            )
        {
            ios[0] = io1; ios[1] = io2; ios[2] = io3; ios[3] = io4;
            ios[4] = io5; ios[5] = io6; ios[6] = io7; ios[7] = io8;
            ios[8] = io9; ios[9] = io10; ios[10] = io11; ios[11] = io12;
            ios[12] = io13; ios[13] = io14; ios[14] = io15; ios[15] = io16;
        }

        protected TruIoDigitalIos(params bool[] newIos)
        {
            if (newIos.Length > numberOfIos)
            {
                throw new ArgumentException($"Maximum number of IOs is {numberOfIos}.");
            }

            for (int i = 0; i < ios.Length; i++)
            {
                ios[i] = false;
            }

            Array.Copy(newIos, ios, newIos.Length);
        }

        public override string ToString()
        {
            return $"TruIO {name}:" + Environment.NewLine +
                $"Pin  1: {ios[0]}" + Environment.NewLine +
                $"Pin  2: {ios[1]}" + Environment.NewLine +
                $"Pin  3: {ios[2]}" + Environment.NewLine +
                $"Pin  4: {ios[3]}" + Environment.NewLine +
                $"Pin  5: {ios[4]}" + Environment.NewLine +
                $"Pin  6: {ios[5]}" + Environment.NewLine +
                $"Pin  7: {ios[6]}" + Environment.NewLine +
                $"Pin  8: {ios[7]}" + Environment.NewLine +
                $"Pin  9: {ios[8]}" + Environment.NewLine +
                $"Pin 10: {ios[9]}" + Environment.NewLine +
                $"Pin 11: {ios[10]}" + Environment.NewLine +
                $"Pin 12: {ios[11]}" + Environment.NewLine +
                $"Pin 13: {ios[12]}" + Environment.NewLine +
                $"Pin 14: {ios[13]}" + Environment.NewLine +
                $"Pin 15: {ios[14]}" + Environment.NewLine +
                $"Pin 16: {ios[15]}" +
                $"";
        }
    }

    public class TruIoDigitalOutputs : TruIoDigitalIos
    {
        public TruIoDigitalOutputs()
        {
            name = "Outputs";
        }

        public TruIoDigitalOutputs(
            bool io1, bool io2, bool io3, bool io4,
            bool io5, bool io6, bool io7, bool io8,
            bool io9, bool io10, bool io11, bool io12,
            bool io13, bool io14, bool io15, bool io16) :
              base(io1, io2, io3, io4,
                  io5, io6, io7, io8,
                  io9, io10, io11, io12,
                  io13, io14, io15, io16)
        {
            name = "Outputs";
        }

        public TruIoDigitalOutputs(params bool[] newIos) : base(newIos)
        {
            name = "Outputs";
        }

        public byte[] ToBytes()
        {
            BitArray bits = new BitArray(ios);
            byte[] bytes = new byte[2];
            bits.CopyTo(bytes, 0);
            return bytes;
        }

        public bool this[int i]
        {
            get { return ios[i]; }
            set { ios[i] = value; }
        }

        public bool Pin1 { get { return ios[0]; } set { ios[0] = value; } }
        public bool Pin2 { get { return ios[1]; } set { ios[1] = value; } }
        public bool Pin3 { get { return ios[2]; } set { ios[2] = value; } }
        public bool Pin4 { get { return ios[3]; } set { ios[3] = value; } }
        public bool Pin5 { get { return ios[4]; } set { ios[4] = value; } }
        public bool Pin6 { get { return ios[5]; } set { ios[5] = value; } }
        public bool Pin7 { get { return ios[6]; } set { ios[6] = value; } }
        public bool Pin8 { get { return ios[7]; } set { ios[7] = value; } }
        public bool Pin9 { get { return ios[8]; } set { ios[8] = value; } }
        public bool Pin10 { get { return ios[9]; } set { ios[9] = value; } }
        public bool Pin11 { get { return ios[10]; } set { ios[10] = value; } }
        public bool Pin12 { get { return ios[11]; } set { ios[11] = value; } }
        public bool Pin13 { get { return ios[12]; } set { ios[12] = value; } }
        public bool Pin14 { get { return ios[13]; } set { ios[13] = value; } }
        public bool Pin15 { get { return ios[14]; } set { ios[14] = value; } }
        public bool Pin16 { get { return ios[15]; } set { ios[15] = value; } }
    }

    public class TruIoDigitalInputs : TruIoDigitalIos
    {
        private TruIoDigitalInputs(params bool[] bytes) : base(bytes)
        {
            name = "Inputs";
        }

        public static TruIoDigitalInputs FromBytes(byte byte1, byte byte2)
        {
            byte[] bytes = { byte1, byte2 };
            BitArray bits = new BitArray(bytes);
            bool[] newIos = new bool[numberOfIos];
            bits.CopyTo(newIos, 0);

            // Bit is one/true when there is no signal and zero/false otherwise
            // We invert this to make it more intuitive
            for(int i=0; i<numberOfIos; i++)
            {
                newIos[i] = !newIos[i];
            }

            return new TruIoDigitalInputs(newIos);
        }

        public bool this[int i]
        {
            get { return ios[i]; }
        }

        public bool Pin1 { get { return ios[0]; } }
        public bool Pin2 { get { return ios[1]; } }
        public bool Pin3 { get { return ios[2]; } }
        public bool Pin4 { get { return ios[3]; } }
        public bool Pin5 { get { return ios[4]; } }
        public bool Pin6 { get { return ios[5]; } }
        public bool Pin7 { get { return ios[6]; } }
        public bool Pin8 { get { return ios[7]; } }
        public bool Pin9 { get { return ios[8]; } }
        public bool Pin10 { get { return ios[9]; } }
        public bool Pin11 { get { return ios[10]; } }
        public bool Pin12 { get { return ios[11]; } }
        public bool Pin13 { get { return ios[12]; } }
        public bool Pin14 { get { return ios[13]; } }
        public bool Pin15 { get { return ios[14]; } }
        public bool Pin16 { get { return ios[15]; } }
    }
}
