using CRI;
using MathNet.Numerics.Distributions;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static UnityEngine.Rendering.VirtualTexturing.Debugging;

[Serializable]
public struct JointAngles {
    public float joint0;
    public float joint1;
    public float joint2;
    public float joint3;
    public float joint4;
    public float joint5;


    public float this[int index] {
        get {
            switch (index) {
                case 0:
                    return joint0;
                case 1:
                    return joint1;
                case 2:
                    return joint2;
                case 3:
                    return joint3;
                case 4:
                    return joint4;
                case 5:
                    return joint5;
                default:
                    return 0;
            }
        }
        set {
            switch (index) {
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

    public float[] ToArray() {
        return new float[] { joint0, joint1, joint2, joint3, joint4, joint5 };
    }
}

public class ArmDevice : RobotDevice {

    public IArmDriver armDriver { get { return driver as IArmDriver; } }

    [Configurable(Configurable.PermissionLevel.Admin)]
    public float jogLinearVelocity = 0.1f;
    [Configurable(Configurable.PermissionLevel.Admin)]
    public float jogLinearAcceleration = 0.1f;
    [Configurable(Configurable.PermissionLevel.Admin)]
    public float jogAngularVelocity = 0.1f;
    [Configurable(Configurable.PermissionLevel.Admin)]
    public float jogAngularAcceleration = 0.1f;


    [RealtimeControll("Joint Jog Target", ValueDisplayType.None, delayCutoff = 0.3f)]
    public JointAngles jointAngles { get { return _jointAngles; } set { if (ownership == Ownership.Local) { jogType = JogType.JointTarget;  jogStopwatch.Restart(); jogTargetJoints = value.ToArray(); } else { _jointAngles = value; } } }
    [Realtime(Realtime.RealtimeLevel.Always)]
    public JointAngles _jointAngles;


    [RealtimeControll("Joint Jog Velocity", ValueDisplayType.None, delayCutoff = 0.3f)]
    public JointAngles jointVelocities { get { return _jointVelocities; } set { if (ownership == Ownership.Local) { jogType = JogType.JointVel; jogStopwatch.Restart(); armDriver.JogJoints(value.ToArray(), jogAngularAcceleration); } else { _jointVelocities = value; } } }
    [Realtime(Realtime.RealtimeLevel.Always)]
    public JointAngles _jointVelocities;


    [RealtimeControll("Linear Jog Target", ValueDisplayType.None, delayCutoff = 0.3f)]
    public Transformation tcpTransformation { get { return _tcpTransformation; } set { if (ownership == Ownership.Local) { jogType = JogType.CartTarget; jogStopwatch.Restart(); targetTransformation = value; } else { _tcpTransformation = value; } } }
    [Realtime(Realtime.RealtimeLevel.Always)]
    public Transformation _tcpTransformation;


    [RealtimeControll("Linear Jog Velocity", ValueDisplayType.None, delayCutoff = 0.3f)]
    public Transformation tcpVelocity { get { return _tcpVelocity; } set { if (ownership == Ownership.Local) { jogType = JogType.CartVel; jogStopwatch.Restart(); armDriver.JogCartesian(value.position, value.rotation, jogLinearAcceleration, jogAngularAcceleration); } else { _tcpVelocity = value; } } }
    [Realtime(Realtime.RealtimeLevel.Always)]
    public Transformation _tcpVelocity;

  
    System.Diagnostics.Stopwatch jogStopwatch = new System.Diagnostics.Stopwatch();



   public float[] jogTargetJoints;
   public Transformation targetTransformation;

    [Configurable(permissionLevel = Configurable.PermissionLevel.Developer)]
    public List<ArmJointDevice> joints;

    JogType jogType;
    enum JogType {
        JointVel,
        JointTarget,
        CartVel,
        CartTarget,
    }

    void Update() {
        

        if (jogStopwatch.IsRunning ) {
            if(jogStopwatch.ElapsedMilliseconds > 300) {
                jogStopwatch.Stop();
                armDriver.Stop();
                
            } else {
                switch (jogType) {
                    case JogType.JointVel:
                        break;
                    case JogType.JointTarget:
                        armDriver.JogJointsTarget(jogTargetJoints, jogAngularVelocity, jogAngularAcceleration);
                        break;
                    case JogType.CartVel:
                        break;
                    case JogType.CartTarget:
                        armDriver.JogCartesianTarget(targetTransformation.position, targetTransformation.rotation, jogLinearVelocity, jogAngularVelocity, jogLinearAcceleration, jogAngularAcceleration);
                        break;
                    default:
                        break;
                }
            }
                
           
        }
    }
    public void OnTransformHandleChange(RobotTransformHandle handle) {
        AgvClient.main.StartCoroutine(AgvClient.main.RealtimeCommand(new RealtimeControllCommand<Transformation>(id, nameof(tcpVelocity),
            //new Transformation(transform.InverseTransformDirection( handle.transformHandleModel.transform.position - handle.transform.position),
            new Transformation(handle.transform.InverseTransformPoint(handle.transformHandleModel.transform.position),
            //transform.InverseTransformRotation(handle.transformHandleModel.transform.rotation).eulerAngles
            Vector3.zero
            ))));
    }
    [ExportFunction("Linear Move")]
    public void MoveCartesian([ExportParameter("Speed")] float speed, [ExportParameter("Blend")] float blend, 
        [ExportParameter("", realtimeParameterName = nameof(tcpTransformation))] Transformation position) {
        armDriver.MoveCartesian(position.position, position.rotation, speed, 1, 1, 1);
    }

    [ExportFunction("Joint Move")]
    public void JointMove(float speed, float blend, [ExportParameter("", realtimeParameterName = nameof(jointAngles) )] JointAngles jointAngles) {
        armDriver.MoveJoints(jointAngles.ToArray(), speed, 1);
    }
}


public interface IArmDriver : IDriver {

   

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






}