using System.Collections.Generic;
using System.Linq;
using TruOS.Shared;
using UnityEngine;

public class ArmJointDevice : RobotDevice
{
    [Configurable(Configurable.PermissionLevel.Admin)]
    public Vector3 axis;
    [Configurable(Configurable.PermissionLevel.Admin)]
    public float minAngle;
    [Configurable(Configurable.PermissionLevel.Admin)]
    public float maxAngle;
    [Configurable(Configurable.PermissionLevel.Admin)]
    public float angleOffset;

    [RealtimeControll("Angle", ValueDisplayType.None, delayCutoff = 0.3f)]
    [Realtime(Realtime.RealtimeLevel.Always)]
    public float Angle
    {
        get { return arm ? arm._jointAngles[index] : 0f; }
        set
        {
            // if (ownership == Ownership.Local) {
            var angles = arm._jointAngles;
            angles[index] = value;
            arm.jointAngles = angles;
            // } else { arm._jointAngles[index] = value; }
        }
    }

    [RealtimeControll("Speed", ValueDisplayType.None, delayCutoff = 0.3f)]
    [Realtime(Realtime.RealtimeLevel.Always)]
    public float Velocity { get { return arm._jointVelocities[index]; } set { if (ownership == Ownership.Local) { var velocities = arm._jointVelocities; velocities[index] = value; arm.jointVelocities = velocities; } else { arm._jointVelocities[index] = value; } } }


    public ArmDevice arm;
    public int index;

    bool initialized;
    Quaternion restRotation;

    public override void Initialize()
    {
        base.Initialize();
        initialized = true;
        if (!arm)
            arm = robotTransform.FindComponentInParents<ArmDevice>();
        index = arm.joints.IndexOf(this);
        restRotation = transform.localRotation;
    }

    private void Update()
    {
        // if (!initialized) { Initialize(); }
        const float DAMP = 50f;
        transform.localRotation = Quaternion.Lerp(transform.localRotation, Quaternion.AngleAxis(Angle + angleOffset, axis), DAMP * Time.deltaTime);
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
        var angles = GetComponentInParent<ArmDevice>().jointAngles;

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

        Cluster.main.StartCoroutine(Cluster.main.RealtimeCommand(new RealtimeControllCommand<float>(id, nameof(ArmJointDevice.Angle), targetAngle)));
    }
}
