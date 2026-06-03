using TruOS.Shared;
using UnityEngine;
using static TruOS.Shared.Configurable;

namespace TruOS.Features.Hardware.Joints
{
    public class JointDevice : RobotDevice
    {
        [Configurable(PermissionLevel.Admin)]
        public Vector3 Axis;
        [Configurable(PermissionLevel.Admin)]
        public float MinAngle;
        [Configurable(PermissionLevel.Admin)]
        public float MaxAngle;
        [Configurable(PermissionLevel.Admin)]
        public float AngleOffset;

        [RealtimeControll("Angle", ValueDisplayType.None, delayCutoff = 0.3f)]
        [Realtime(Realtime.RealtimeLevel.Always)]
        public float Angle { get; set; }

        [RealtimeControll("Speed", ValueDisplayType.None, delayCutoff = 0.3f)]
        [Realtime(Realtime.RealtimeLevel.Always)]
        public float Velocity { get; set; }
        private Transform _transform;

        public override void Initialize()
        {
            base.Initialize();
            _transform = transform;
        }

        void Awake()
        {
            _transform = transform;
        }

        private void Update()
        {
            // if (!initialized) { Initialize(); }
            const float DAMP = 50f;
            _transform.localRotation = Quaternion.Lerp(_transform.localRotation, Quaternion.AngleAxis(Angle + AngleOffset, Axis), DAMP * Time.deltaTime);
        }

        public static float WrapAngle(float angle)
        {
            angle = (angle + 180) % 360;
            if (angle < 0)
                angle += 360;
            return angle - 180;
        }
    }
}