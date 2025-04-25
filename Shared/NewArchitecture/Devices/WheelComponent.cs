using UnityEngine;

public class WheelComponent : RobotComponent
{
    [Configurable]
    public float raduis;
    [Configurable]
    public MotorDevice motor;
    public float targetVelocity { set { motor.targetRPM = VelocityToRpm(value); } get { return RpmToVelocity(motor.targetRPM); } }
    public float actualVelocity { set { motor.actualRPM = VelocityToRpm(value); } get { return RpmToVelocity(motor.actualRPM); } }


    public float VelocityToRpm(float velocity) {
        return (velocity / (raduis * 2 * Mathf.PI)) * 60;
    }
    public float RpmToVelocity(float rmp) {
        return (rmp / 60) * (raduis * 2 * Mathf.PI);
    }
}
