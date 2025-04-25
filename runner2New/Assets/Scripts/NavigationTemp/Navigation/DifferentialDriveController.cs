using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
public abstract class DifferentialDriveController : MonoBehaviour {

    public bool blinkRight;
    public bool blinkLeft;
    public float wheelRadus = 0.08f;
    public float wheelDistance = 0.434f;


    protected float targetLinearVelocity;
    protected float targetAngularVelocity;


    public float linearVelocity;
    public float angularVelocity;


    public float linearVelocityLimit = 2;
    public float angularVelocityLimit = 420;
    /// <summary>
    /// set linear velocity  in m/s and angular velocity in rad/s.
    /// </summary>
    /// <param name="linear">velocity in m/s.</param>
    /// <param name="angular">velocity in rad/s.</param>
    public void SetTargetVelocity(float linear, float angular) {
        targetLinearVelocity = Mathf.Min(Mathf.Abs(linear), linearVelocityLimit) * Mathf.Sign(linear);
        targetAngularVelocity = Mathf.Min(Mathf.Abs(angular), angularVelocityLimit) * Mathf.Sign(angular);
    }

    public void VelocityToRpm(float linearVelocity, float angularVelocity, out float rpmLeft, out float rpmRight) {
        float steerCircle = Mathf.PI * wheelDistance;
        float rps = angularVelocity / (Mathf.PI * 2);

        float differentialVel = steerCircle * rps;
        float targetVelRight = linearVelocity + differentialVel;
        float targetVelLeft = linearVelocity - differentialVel;

        rpmRight = (targetVelRight / (wheelRadus * 2 * Mathf.PI)) * 60;
        rpmLeft = (targetVelLeft / (wheelRadus * 2 * Mathf.PI)) * 60;
    }
    public void RpmToVelocity(float rpmLeft, float rpmRight, out float linear, out float angular) {
        float steerCircle = Mathf.PI * wheelDistance;

        float velRight = (rpmRight / 60) * (wheelRadus * 2 * Mathf.PI);
        float velLeft = (rpmLeft / 60) * (wheelRadus * 2 * Mathf.PI);


        linear = (velLeft + velRight) / 2;
        float differentialVel = velRight - linear;
        float rps = differentialVel / steerCircle;
        angular = rps * (Mathf.PI * 2);
    }


}