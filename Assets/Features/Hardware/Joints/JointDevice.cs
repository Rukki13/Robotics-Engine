using System.Collections.Generic;
using System.Linq;
using TruOS.Features;
using UnityEngine;

namespace TruOS.Features.Hardware.Joints
{
    public class JointDevice : RobotDevice
    {
        [Configurable(TruOS.Features.Configurable.PermissionLevel.Admin)]
        public Vector3 Axis;
        [Configurable(TruOS.Features.Configurable.PermissionLevel.Admin)]
        public float MinAngle;
        [Configurable(TruOS.Features.Configurable.PermissionLevel.Admin)]
        public float MaxAngle;
        [Configurable(TruOS.Features.Configurable.PermissionLevel.Admin)]
        public float AngleOffset;

        [RealtimeControll("Angle", ValueDisplayType.None, delayCutoff = 0.3f)]
        [Realtime(Realtime.RealtimeLevel.Always)]
        public float Angle { get; set; }

        [RealtimeControll("Speed", ValueDisplayType.None, delayCutoff = 0.3f)]
        [Realtime(Realtime.RealtimeLevel.Always)]
        public float Velocity { get; set; }

        public int Index { get; set; }

        bool initialized;
        Quaternion restRotation;

        public override void Initialize()
        {
            base.Initialize();
            initialized = true;
            restRotation = transform.localRotation;
        }

        private void Update()
        {
            // if (!initialized) { Initialize(); }
            const float DAMP = 50f;
            transform.localRotation = Quaternion.Lerp(transform.localRotation, Quaternion.AngleAxis(Angle + AngleOffset, Axis), DAMP * Time.deltaTime);
        }
        public static float WrapAngle(float angle)
        {
            angle = (angle + 180) % 360;
            if (angle < 0)
                angle += 360;
            return angle - 180;
        }


        public float targetAngle = float.NaN;


        public float deltaAcc;
        public void OnTransformHandleChange(RobotTransformHandle handle)
        {
            var angles = GetComponentInParent<ArmDevice>().JointAngles;

            for (int i = 0; i < 6; i++)
            {
                if (float.IsNaN(angles[i]))
                {
                    Debug.Log("asdf");
                }
            }
            if (handle.transformHandleModel.dragState == RobotTransfromHandleModel.DragState.Start)
            {
                targetAngle = angles[GetComponentInParent<ArmDevice>().joints.IndexOf(this)];
            }
            targetAngle += handle.transformHandleModel.deltaRot;
            deltaAcc += handle.transformHandleModel.deltaRot;
            float deltaAngle = targetAngle - angles[GetComponentInParent<ArmDevice>().joints.IndexOf(this)];

            //float targetAngle = WrapAngle(Vector3.Dot(transform.parent.InverseTransformRotation(handle.transformHandleModel.transform.rotation).eulerAngles, axis)); 
            //var angles = GetComponentInParent<ArmDevice>().jointAngles;
            ////angles[GetComponentInParent<ArmDevice>().joints.IndexOf(this)] = targetAngle;
            //float deltaAngle = targetAngle - angles[GetComponentInParent<ArmDevice>().joints.IndexOf(this)];
            JointAngles jogAngles = new JointAngles();
            if (handle.transformHandleModel.dragState == RobotTransfromHandleModel.DragState.End)
            {
            }
            else
            {
                jogAngles[GetComponentInParent<ArmDevice>().joints.IndexOf(this)] = Mathf.Clamp(deltaAngle * Mathf.Deg2Rad, -1, 1);
            }

            for (int i = 0; i < 6; i++)
            {
                if (float.IsNaN(jogAngles[i]))
                {
                    Debug.Log("asdf");
                }
            }

            Cluster.main.StartCoroutine(Cluster.main.RealtimeCommand(new RealtimeControllCommand<float>(Id, nameof(JointDevice.Angle), targetAngle)));
        }
    }
}