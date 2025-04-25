using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SimulatedAgvController : DifferentialDriveController
{

    public float torque = 20;
    public WheelCollider leftWheel;
    public WheelCollider rightWheel;
#if UNITY_EDITOR 
    private void Start() {
        Time.fixedDeltaTime = 0.001f;
    }

    public void Update() {
        wheelDistance = (rightWheel.transform.position - leftWheel.transform.position).magnitude;
        wheelRadus = leftWheel.radius;
    }

    void FixedUpdate() {
        VelocityToRpm(targetLinearVelocity, targetAngularVelocity, out float targetRpmLeft, out float targetRpmRight);

        ApplyTargetSpeed(rightWheel, targetRpmRight);
        ApplyTargetSpeed(leftWheel, targetRpmLeft);

        linearVelocity = GetComponent<Rigidbody>().linearVelocity.magnitude;
        angularVelocity = GetComponent<Rigidbody>().angularVelocity.y;
    }

    




    public void ApplyTargetSpeed(WheelCollider wheel, float targetRpm) {
        if (targetRpm == 0) {
            wheel.brakeTorque = torque;
            wheel.motorTorque = 0;
        } else {
            wheel.brakeTorque = 0;
            wheel.motorTorque = torque * Mathf.Clamp((targetRpm - wheel.rpm) / 2, -1, 1);
        }
    }
   

#endif
}
