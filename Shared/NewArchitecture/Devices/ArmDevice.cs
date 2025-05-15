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


    
    [Realtime(Realtime.RealtimeLevel.Always)]
    public JointAngles jointAngles;
    [Realtime(Realtime.RealtimeLevel.Always)]
    public Transformation tcpPosition;

    [RealtimeControll("Joint Jog", ValueDisplayType.None, delayCutoff = 0.3f)]
    public JointAngles jointJog { set { jogStopwatch.Restart(); armDriver.JogJoints(value.ToArray()); } }

    [RealtimeControll("Linear Jog", ValueDisplayType.None, delayCutoff = 0.3f)]
    public Transformation cartesianJog { set { jogStopwatch.Restart(); armDriver.JogCartesian(value.position, value.rotation); } }


    System.Diagnostics.Stopwatch jogStopwatch = new System.Diagnostics.Stopwatch();


    [Configurable(permissionLevel = Configurable.PermissionLevel.Developer)]
    public List<ArmJointDevice> joints;

    void Update() {
        for (int i = 0; i < joints.Count; i++) {
            joints[i].angle = jointAngles[i];
        }

        if (jogStopwatch.IsRunning && jogStopwatch.ElapsedMilliseconds > 300) {
            jogStopwatch.Stop();
            armDriver.Stop();
        }
    }
    public void OnTransformHandleChange(RobotTransformHandle handle) {
        AgvClient.main.StartCoroutine(AgvClient.main.RealtimeCommand(new RealtimeControllCommand<Transformation>(id, nameof(cartesianJog),
            new Transformation(transform.InverseTransformDirection(handle.transformHandleModel.transform.TransformDirection(handle.transformHandleModel.deltaPos)),
            // transform.InverseTransformRotation(handle.transformHandleModel.transform.rotation).eulerAngles
            Vector3.zero
            ))));
    }
    [ExportFunction("Linear Move")]
    public void MoveCartesian([ExportParameter("Speed")] float speed, [ExportParameter("Blend")] float blend, 
        [ExportParameter("", realtimeParameterName = nameof(tcpPosition))] Transformation position) {
        armDriver.MoveCartesian(position.position, position.rotation, speed, 1, 1, 1);
    }

    [ExportFunction("Joint Move")]
    public void JointMove(float speed, float blend, [ExportParameter("", realtimeParameterName = nameof(jointAngles) )] JointAngles jointAngles) {
        armDriver.MoveJoints(jointAngles.ToArray(), speed, 1);
    }
}


public interface IArmDriver : IDriver {
    public void JogJoints(float[] angularVelocities);
    public void JogCartesian(Vector3 linearVelocity, Vector3 angularVelocity);

    public void MoveJoints(float[] angles, float angularVelocity, float angularAcceleration);
    public void MoveCartesian(Vector3 position, Vector3 rotation, float linearVelocity, float angularVelocity, float accelerationLinear, float accelerationAngular);


    public string[] programNames { get; }
    public void PlayProgram(string programName);
    public void Pause();
    public void Continue();

    public void Stop();
}