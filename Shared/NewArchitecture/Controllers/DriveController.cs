using System;
using UnityEngine;


[Serializable]
public struct Velocity2D {
    public float linear;
    public float angluar;

    public Velocity2D(float linear, float angluar) {
        this.linear = linear;
        this.angluar = angluar;
    }
}
public class DriveController : RobotController {
    public Vector2 targetLinearVelocity;
    public float targetAngularVelocity;
    public Vector2 actualLinearVelocity;
    public float actualAngularVelocity;
}

