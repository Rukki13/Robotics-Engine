using System;
using System.Collections.Generic;
using TruOS.Features.TransformationSpaces;
using TruOS.Shared;
using UnityEngine;

[Serializable]
public struct JointAngles
{
    public float joint0;
    public float joint1;
    public float joint2;
    public float joint3;
    public float joint4;
    public float joint5;


    public float this[int index]
    {
        readonly get
        {
            return index switch
            {
                0 => joint0,
                1 => joint1,
                2 => joint2,
                3 => joint3,
                4 => joint4,
                5 => joint5,
                _ => 0,
            };
        }

        set
        {
            switch (index)
            {
                case 0:
                    joint0 = value;
                    break;
                case 1:
                    joint1 = value;
                    break;
                case 2:
                    joint2 = value;
                    break;
                case 3:
                    joint3 = value;
                    break;
                case 4:
                    joint4 = value;
                    break;
                case 5:
                    joint5 = value;
                    break;
                default:
                    break;
            }
        }
    }

    public readonly float[] ToArray()
    {
        return new float[] { joint0, joint1, joint2, joint3, joint4, joint5 };
    }
}

public class ArmDevice : RobotDevice
{

    public IArmDriver armDriver { get { return driver as IArmDriver; } }

    [Configurable(TruOS.Shared.Configurable.PermissionLevel.Admin)]
    public float jogLinearVelocity = 0.1f;
    [Configurable(TruOS.Shared.Configurable.PermissionLevel.Admin)]
    public float jogLinearAcceleration = 0.1f;
    [Configurable(TruOS.Shared.Configurable.PermissionLevel.Admin)]
    public float jogAngularVelocity = 0.1f;
    [Configurable(TruOS.Shared.Configurable.PermissionLevel.Admin)]
    public float jogAngularAcceleration = 0.1f;


    [RealtimeControll("Joint Jog Target", ValueDisplayType.None, delayCutoff = 0.3f)]
    public JointAngles jointAngles { get { return _jointAngles; } set { if (Ownership == Ownership.Local) { jogType = JogType.JointTarget; jogStopwatch.Restart(); jogTargetJoints = value.ToArray(); } else { _jointAngles = value; } } }
    [Realtime(Realtime.RealtimeLevel.Always)]
    public JointAngles _jointAngles;


    [RealtimeControll("Joint Jog Velocity", ValueDisplayType.None, delayCutoff = 0.3f)]
    public JointAngles jointVelocities { get { return _jointVelocities; } set { if (Ownership == Ownership.Local) { jogType = JogType.JointVel; jogStopwatch.Restart(); armDriver.JogJoints(value.ToArray(), jogAngularAcceleration); } else { _jointVelocities = value; } } }
    [Realtime(Realtime.RealtimeLevel.Always)]
    public JointAngles _jointVelocities;


    [RealtimeControll("Linear Jog Target", ValueDisplayType.None, delayCutoff = 0.3f)]
    public Transformation tcpTransformation { get { return _tcpTransformation; } set { if (Ownership == Ownership.Local) { jogType = JogType.CartTarget; jogStopwatch.Restart(); targetTransformation = value; } else { _tcpTransformation = value; } } }
    [Realtime(Realtime.RealtimeLevel.Always)]
    public Transformation _tcpTransformation;


    [RealtimeControll("Linear Jog Velocity", ValueDisplayType.None, delayCutoff = 0.3f)]
    public Transformation tcpVelocity { get { return _tcpVelocity; } set { if (Ownership == Ownership.Local) { jogType = JogType.CartVel; jogStopwatch.Restart(); armDriver.JogCartesian(value.translation, value.rotation, jogLinearAcceleration, jogAngularAcceleration); } else { _tcpVelocity = value; } } }
    [Realtime(Realtime.RealtimeLevel.Always)]
    public Transformation _tcpVelocity;


    System.Diagnostics.Stopwatch jogStopwatch = new System.Diagnostics.Stopwatch();

    [Configurable]
    public Transform tcpTransform;


    public float[] jogTargetJoints;
    public Transformation targetTransformation;

    [Configurable(permissionLevel = TruOS.Shared.Configurable.PermissionLevel.Admin)]
    public List<ArmJointDevice> joints;

    [Realtime(Realtime.RealtimeLevel.Always)]
    public List<string> availablePrograms;

    JogType jogType;
    enum JogType
    {
        JointVel,
        JointTarget,
        CartVel,
        CartTarget,
    }

    void Awake()
    {
        for(int i = 0; i < 6; i++)
        {
            joints[i].Index = i;
        }
    }

    void Update()
    {
        if (tcpTransform)
        {
            tcpTransform.localPosition = _tcpTransformation.translation;
            tcpTransform.localRotation = Quaternion.Euler(_tcpTransformation.rotation);
        }

        foreach(ArmJointDevice joint in joints)
        {
            joint.Angle = _jointAngles[joint.Index];
            joint.Velocity = _jointVelocities[joint.Index];
        }

        return;
        if (jogStopwatch.IsRunning)
        {
            if (jogStopwatch.ElapsedMilliseconds > 300)
            {
                jogStopwatch.Stop();
                armDriver.Stop();

            }
            else
            {
                switch (jogType)
                {
                    case JogType.JointVel:
                        break;
                    case JogType.JointTarget:
                        armDriver.JogJointsTarget(jogTargetJoints, jogAngularVelocity, jogAngularAcceleration);
                        break;
                    case JogType.CartVel:
                        break;
                    case JogType.CartTarget:
                        armDriver.JogCartesianTarget(targetTransformation.translation, targetTransformation.rotation, jogLinearVelocity, jogAngularVelocity, jogLinearAcceleration, jogAngularAcceleration);
                        break;
                    default:
                        break;
                }
            }
        }
    }

    public override void StopExecution()
    {
        base.StopExecution();

    }
    Vector3 startDragPosLocal;
    Quaternion startRotLocal;

    public Vector3 relRotasdf;

    Quaternion rotationA;
    Quaternion rotationB;
    Transform transformC;
    public void OnTransformHandleChange(RobotTransformHandle handle)
    {

        if (handle.transformHandleModel.dragState == RobotTransfromHandleModel.DragState.Start)
        {
            startDragPosLocal = transform.InverseTransformPoint(handle.transformHandleModel.transform.position);
            startRotLocal = handle.transformHandleModel.transform.rotation * Quaternion.Inverse(transform.rotation);
            rotationA = handle.transformHandleModel.transform.rotation;
        }
        relRotasdf = (((handle.transformHandleModel.transform.rotation * Quaternion.Inverse(transform.rotation)) * Quaternion.Inverse(startRotLocal))).eulerAngles;
        rotationB = handle.transformHandleModel.transform.rotation;
        transformC = transform;

        // Step 1: Get the world-space relative rotation from A to B

        // Step 1: Get relative rotation from A to B in world space
        Quaternion relativeRotationWorld = rotationB * Quaternion.Inverse(rotationA);

        // Step 2: Convert to C's local space
        Quaternion relativeRotationLocalToC = Quaternion.Inverse(transformC.rotation) * relativeRotationWorld * transformC.rotation;

        // Step 3: Convert to axis-angle
        relativeRotationWorld.ToAngleAxis(out float angle, out Vector3 axis);
        Debug.DrawRay(transform.position, axis);
        axis = transform.InverseTransformDirection(axis);
        // Ensure axis is normalized and angle is minimal
        if (angle > 180f)
        {
            angle = 360f - angle;
            axis = -axis;
        }
        //relRotasdf = axis *angle;

        Cluster.main.StartCoroutine(Cluster.main.RealtimeCommand(new RealtimeControllCommand<Transformation>(Id, nameof(tcpVelocity),
            //new Transformation(transform.InverseTransformDirection( handle.transformHandleModel.transform.position - handle.transform.position),
            //new Transformation(handle.transform.InverseTransformPoint(handle.transformHandleModel.transform.position),
            new Transformation(transform.InverseTransformPoint(handle.transformHandleModel.transform.position) - startDragPosLocal,
            //transform.InverseTransformRotation(handle.transformHandleModel.transform.rotation).eulerAngles
            relRotasdf

            ))));
    }
    public bool doOnlyDebugTransform = false;
    [ExportFunction("Linear Move")]
    public void MoveCartesian([ExportParameter("Speed")] float speed, [ExportParameter("Blend")] float blend,
        [ExportParameter("Pos", realtimeParameterName = nameof(tcpTransformation), detail = true)] Transformation position)
    {
        PlayerLoopActionManager.main.AddPlayerLoopAction(delegate ()
        {
            var s = new GameObject();
            s.name = "Debug point ";
            s.transform.parent = transform;
            s.transform.localPosition = position.translation;
            s.transform.localRotation = Quaternion.Euler(position.rotation);
        });
        if (doOnlyDebugTransform)
        {
            PlayerLoopActionManager.main.AddPlayerLoopAction(delegate ()
            {
                var s = new GameObject();
                s.name = "Debug point ";
                s.transform.parent = transform;
                s.transform.localPosition = position.translation;
                s.transform.localRotation = Quaternion.Euler(position.rotation);
            });
        }
        else
        {
            Debug.Log("Hellooo!");
            armDriver.MoveCartesian(position.translation, position.rotation, speed, 0.1f, speed, 0.1f);
        }


        //
    }

    [ExportFunction("Banana")]
    public void Banana([ExportParameter("Speed")] float speed, [ExportParameter("Blend")] float blend,
        [ExportParameter("Pos", realtimeParameterName = nameof(tcpTransformation), detail = true)] Transformation position)
    {
        Debug.Log("Hello!");
        armDriver.MoveCartesian(position.translation, position.rotation, speed, 0.1f, speed, 0.1f);
    }

    [ExportFunction("Joint Move")]
    public void JointMove([ExportParameter("Speed", detail = true, flow = LayoutElement.Flow.Break, defaultValue = 0.1f)] float speed,
        [ExportParameter("Blend", detail = true, flow = LayoutElement.Flow.Break)] float blend,
        [ExportParameter("Joints", flow = LayoutElement.Flow.Break, realtimeParameterName = nameof(jointAngles), detail = true)] JointAngles jointAngles)
    {
        armDriver.MoveJoints(jointAngles.ToArray(), speed, 1);
    }


    [ExportFunction("Play Program")]
    public void PlayProgram([ExportParameter("Name", ExportParameter.DisplayType.Dropdown, flow = LayoutElement.Flow.Inline)] string programName)
    {//
        armDriver.PlayProgram(programName);
    }

    [ExportFunction("Reset")]
    public void Reset()
    {//
        armDriver.Reset();
    }
}


public interface IArmDriver : IDriver
{
    public TransformationSpace TransformationSpace { get; }

    public void JogJoints(float[] angularVelocities, float angularAcceleration);
    public void JogCartesian(Vector3 linearVelocity, Vector3 angularVelocity, float accelerationLinear, float accelerationAngular);

    public void JogJointsTarget(float[] targetAngles, float angularVelocity, float angularAcceleration);
    public void JogCartesianTarget(Vector3 targetPosition, Vector3 targetRotation, float linearVelocity, float angularVelocity, float accelerationLinear, float accelerationAngular);


    public void MoveJoints(float[] angles, float angularVelocity, float angularAcceleration);
    public void MoveCartesian(Vector3 position, Vector3 rotation, float linearVelocity, float angularVelocity, float accelerationLinear, float accelerationAngular);


    public string[] programNames { get; }
    public void PlayProgram(string programName);
    public void Pause();
    public void Continue();

    public void Stop();

    public void Reset();




}