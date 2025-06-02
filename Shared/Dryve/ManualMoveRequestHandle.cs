using System;

namespace Dryve
{
    [Serializable]
    public class ManualMoveRequestHandle : RequestHandle
    {
        public float velocity;
        public bool velocityUpdated;
        public ManualMoveRequestHandle(float velocity)
        {
            this.velocity = velocity;
        }
        public void UpdateVelocity(float velocity)
        {
            this.velocity = velocity;
            velocityUpdated = true;
        }
    }
}