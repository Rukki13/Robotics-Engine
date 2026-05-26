using System.Collections;
using System.Linq;
using TruOS.Shared;
using UnityEngine;

public class SimMotor : Driver, IMotorDriver {

    [Configurable]
    public string hingeId;
    public HingeJoint hingeJoint;
    public MotorDevice motor;
    public override void Initialize() {
        base.Initialize();
        hingeJoint = FindObjectsOfType<HingeJoint>().FirstOrDefault(val => val.gameObject.name == hingeId);
        OperationState = OperationState.Ready;

    }



    void IMotorDriver.SetRPM(float rpm) {
        var motor = hingeJoint.motor;
        motor.targetVelocity = rpm * Mathf.PI * 2;
        hingeJoint.motor = motor;
    }

    float IMotorDriver.GetRPM() {
        var motor = hingeJoint.motor;
        return hingeJoint.velocity / (2f * Mathf.PI);
    }

    void IMotorDriver.SetAcceleration(float acceleration) {
        
    }
}
