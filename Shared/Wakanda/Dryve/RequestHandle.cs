using System;

namespace Dryve
{
    [Serializable]
    public class RequestHandle
    {
        public bool isDone = false;
        public bool success = false;
        public float progress;
        public bool Aborted { get { return abort; } }

        private bool abort;
        public void Abort()
        {
            abort = true;
        }
    }
}