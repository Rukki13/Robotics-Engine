using System;

namespace Dryve
{
    [Serializable]
    public class Request
    {
        public RequestHandle handle;
        public bool started;

        public Request() { }

        public virtual void Execute(DryveController dryve) { }
    }
}