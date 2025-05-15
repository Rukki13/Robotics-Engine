using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ArmJointDevice : RobotDevice {
    [Configurable(Configurable.PermissionLevel.Developer)]
    public Vector3 axis;
    [Configurable(Configurable.PermissionLevel.Developer)]
    public float minAngle;
    [Configurable(Configurable.PermissionLevel.Developer)]
    public float maxAngle;

    public float angle;

    private void Update() {
        transform.localRotation = Quaternion.AngleAxis(angle, axis);
    }
    public static float WrapAngle(float angle) {
        angle = (angle + 180) % 360;
        if (angle < 0)
            angle += 360;
        return angle - 180;
    }
    public void OnTransformHandleChange(RobotTransformHandle handle) {
        float targetAngle = WrapAngle(Vector3.Dot(transform.parent.InverseTransformRotation(handle.transformHandleModel.transform.rotation).eulerAngles, axis)); 
        var angles = GetComponentInParent<ArmDevice>().jointAngles;
        //angles[GetComponentInParent<ArmDevice>().joints.IndexOf(this)] = targetAngle;
        float deltaAngle = targetAngle - angles[GetComponentInParent<ArmDevice>().joints.IndexOf(this)];
        JointAngles jogAngles = new JointAngles();
        jogAngles[GetComponentInParent<ArmDevice>().joints.IndexOf(this)] = Mathf.Clamp(deltaAngle * Mathf.Deg2Rad, -1, 1);
        AgvClient.main.StartCoroutine(AgvClient.main.RealtimeCommand(new RealtimeControllCommand<JointAngles>(GetComponentInParent<ArmDevice>().id, nameof(ArmDevice.jointJog), jogAngles)));
    }
}
