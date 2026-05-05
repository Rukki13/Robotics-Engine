using TruOS.Shared;
using UnityEngine;

public class WheelComponent : RobotBehaviour {
    [Configurable]
    public float raduis;
    [Configurable]
    public MotorDevice motor;
    public float targetVelocity { set { motor.SetTargetRPM(VelocityToRpm(value)); } get { return RpmToVelocity(motor.GetTargetRPM()); } }
    public float actualVelocity {  get { return RpmToVelocity(motor.GetActualRPM()); } }

    public float VelocityToRpm(float velocity) {
        return (velocity / (raduis * 2 * Mathf.PI)) * 60;
    }
    public float RpmToVelocity(float rmp) {
        return (rmp / 60) * (raduis * 2 * Mathf.PI);
    }
}
