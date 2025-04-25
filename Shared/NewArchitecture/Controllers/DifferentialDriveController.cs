using System.Collections.Generic;
using System.Threading;
using System;
using UnityEngine;




public class DifferentialDriveControler : DriveController {
    [Configurable]
    public WheelComponent leftWheel;
    [Configurable]
    public WheelComponent rightWheel;


    [RealtimeControll("Move", ValueDisplayType.Joystick, delayCutoff = 0.3f)]
    public Vector2 manualMove;

    public float maxLinearVelocity = 2;

    [Header("Settings")]
    public float wheelDistance;

    public void Start() {
        wheelDistance = Vector3.Distance(leftWheel.transform.position, rightWheel.transform.position);
    }

    System.Diagnostics.Stopwatch manualMoveStopwatch = new System.Diagnostics.Stopwatch();
    public void Update() {
        
        if(!float.IsNaN(manualMove.x) && !float.IsNaN(manualMove.y)) {
            targetLinearVelocity = new Vector2(manualMove.x, 0);
            targetAngularVelocity = manualMove.y;
            manualMove = new Vector2(float.NaN, float.NaN);
            manualMoveStopwatch.Restart();
        }

        if (manualMoveStopwatch.IsRunning) {
            if(manualMoveStopwatch.ElapsedMilliseconds > 300) {
                targetLinearVelocity = new Vector2();
                targetAngularVelocity = 0;
                manualMoveStopwatch.Stop();
            }
        }

        LinAngToVelocities(targetLinearVelocity.x, targetAngularVelocity, out float velRight, out float velLeft);
        rightWheel.targetVelocity = Mathf.Clamp(velRight, -maxLinearVelocity, maxLinearVelocity);
        leftWheel.targetVelocity = Mathf.Clamp(velLeft, -maxLinearVelocity, maxLinearVelocity);
        VelocitiesTOLinAng(rightWheel.actualVelocity, leftWheel.actualVelocity, out float actualLinear, out float actualAngular);
        actualLinearVelocity.x = actualLinear;
        actualAngularVelocity = actualAngular;
    }


    public void LinAngToVelocities(float linearVelocity, float angularVelocity, out float velRight, out float velLeft) {
        float steerCircle = Mathf.PI * wheelDistance;
        float rps = angularVelocity / (Mathf.PI * 2);

        float differentialVel = steerCircle * rps;
        velRight = -linearVelocity + differentialVel;
        velLeft = -linearVelocity - differentialVel;
    }

    public void VelocitiesTOLinAng(float velRight, float velLeft, out float linear, out float angular) {
        float steerCircle = Mathf.PI * wheelDistance;

        linear = (velLeft + velRight) / 2;
        float differentialVel = velRight - linear;
        float rps = differentialVel / steerCircle;
        angular = rps * (Mathf.PI * 2);
        linear = -linear;
        angular = -angular;
    }


}