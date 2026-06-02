using System;

namespace TruOS.Features.AppData
{
    public enum ProgramState
    {
        Playing,
        Paused,
        Stopped
    }

    [Serializable]
    public struct Access
    {
        public bool Readable;
        public bool Writable;

        public Access(bool readable, bool writeable)
        {
            Readable = readable;
            Writable = writeable;
        }
    }
}
