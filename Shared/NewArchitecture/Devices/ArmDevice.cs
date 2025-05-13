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
}

public class ArmDevice : RobotDevice {

    public IArmDriver armDriver { get { return driver as IArmDriver; } }


    
    [Realtime(Realtime.RealtimeLevel.Always)]
    public JointAngles jointAngles;
    [Realtime(Realtime.RealtimeLevel.Always)]
    public Transformation tcpPosition;

    [RealtimeControll("Joint Move", ValueDisplayType.None, delayCutoff = 0.3f)]
    public JointAngles setTargetJoints { set { armDriver.JointMove(value); } }

    [RealtimeControll("Linear Move", ValueDisplayType.None, delayCutoff = 0.3f)]
    public Transformation setTargetPosition { set { armDriver.LinearMove(value); } }


    [Configurable(permissionLevel = Configurable.PermissionLevel.Developer)]
    public List<ArmJointDevice> joints;

    void Update() {
        for (int i = 0; i < joints.Count; i++) {
            joints[i].angle = jointAngles[i];
        }
    }
    public void OnTransformHandleChange(RobotTransformHandle handle) {
        AgvClient.main.StartCoroutine(AgvClient.main.RealtimeCommand(new RealtimeControllCommand<Transformation>(id, nameof(setTargetPosition), new Transformation(transform.InverseTransformPoint(handle.transformHandleModel.transform.position), transform.InverseTransformRotation(handle.transformHandleModel.transform.rotation).eulerAngles))));
    }
    [ExportFunction("Linear Move")]
    public IEnumerator LinearMove([ExportParameter("Speed")] float speed, [ExportParameter("Blend")] float blend, 
        [ExportParameter("", realtimeParameterName = nameof(tcpPosition))] Transformation position) {
        System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
        sw.Start();

        var startPosition = this.tcpPosition;
        while (sw.Elapsed.TotalSeconds < 1 / speed) {
            armDriver.LinearMove(new Transformation(Vector3.Lerp(startPosition.position, position.position, (float)sw.Elapsed.TotalSeconds / (1 / speed)),
                Vector3.Lerp(startPosition.rotation, position.rotation, (float)sw.Elapsed.TotalSeconds / (1 / speed))));
            yield return null;
        }
    }

    [ExportFunction("Joint Move")]
    public IEnumerator JointMove(float speed, float blend, [ExportParameter("", realtimeParameterName = nameof(jointAngles) )] JointAngles jointAngles) {
        System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
        sw.Start();

        var startJointAngles = this.jointAngles;
        JointAngles currentAngles = startJointAngles;
        while(sw.Elapsed.TotalSeconds < 1 / speed) {
            for (int i = 0; i < 6; i++) {
                currentAngles[i] = Mathf.Lerp(startJointAngles[i], jointAngles[i], (float)sw.Elapsed.TotalSeconds / (1 / speed));
            }
            armDriver.JointMove(currentAngles);
            yield return null;
        }
    }
}


public interface IArmDriver : IDriver {
    public void JointMove(JointAngles target);
    public void LinearMove(Transformation target);

}