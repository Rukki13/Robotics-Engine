using System;
using TruOS.Shared;
using UnityEngine;


public class DifferentialDriveControler : DriveController
{
    [Configurable]
    public WheelComponent leftWheel;
    [Configurable]
    public WheelComponent rightWheel;

    [RealtimeControll("Move", ValueDisplayType.Joystick, delayCutoff = 0.3f)]
    public Vector2 manualMove;

    public Velocity2D velocity
    {
        get { return _velocity; }
        set
        {
            _velocity = value;
            LinAngToVelocities(value.linear, value.angluar, out float velRight, out float velLeft);

            rightWheel.targetVelocity = Mathf.Clamp(velRight, -maxLinearVelocity, maxLinearVelocity);
            leftWheel.targetVelocity = Mathf.Clamp(velLeft, -maxLinearVelocity, maxLinearVelocity);
        }
    }
    public Velocity2D _velocity;

    public float acceleration = 1;

    public float maxLinearVelocity = 2;

    [Header("Settings")]
    public float wheelDistance;

    private DateTime lastMaualMoveTime;
    private System.Diagnostics.Stopwatch manualMoveStopwatch = new System.Diagnostics.Stopwatch();

    protected override void Update()
    {
        base.Update();
        if (Ownership == Ownership.Local)
        {
            VelocitiesTOLinAng(rightWheel.actualVelocity, leftWheel.actualVelocity, out float actualLinear, out float actualAngular);
            actualLinearVelocity = new Vector2(actualLinear, 0);
            actualAngularVelocity = actualAngular;
            if (!float.IsNaN(manualMove.x) && !float.IsNaN(manualMove.y))
            {
                manualMove *= robotTransform.FindComponentInParents<RobotConrigurationRoot>().speedMultiplier;
                DateTime currentTime = DateTime.Now;

                float deltaTime = Mathf.Min((float)(currentTime - lastMaualMoveTime).TotalSeconds, 0.1f);
                lastMaualMoveTime = currentTime;
                float currentVelocity = velocity.linear;
                float targetVelocity = manualMove.x;

                if (currentVelocity == 0 || Mathf.Sign(currentVelocity) == Mathf.Sign(targetVelocity))
                {
                    if (Mathf.Abs(currentVelocity) < Mathf.Abs(targetVelocity))
                    {
                        targetVelocity = currentVelocity + Mathf.Min(Mathf.Abs(targetVelocity) - Mathf.Abs(currentVelocity), (deltaTime * 0.3f)) * Mathf.Sign(targetVelocity);
                    }
                }
                else
                {
                    targetVelocity = 0;
                }

                velocity = new Velocity2D(targetVelocity, manualMove.y);

                manualMove = new Vector2(float.NaN, float.NaN);
                manualMoveStopwatch.Restart();
            }

            if (manualMoveStopwatch.IsRunning)
            {
                if (manualMoveStopwatch.ElapsedMilliseconds > 300)
                {
                    velocity = new Velocity2D(0, 0);
                    manualMoveStopwatch.Stop();
                }
            }
        }
        leftWheel.motor.SetAcceleration(leftWheel.VelocityToRpm(acceleration));
        rightWheel.motor.SetAcceleration(rightWheel.VelocityToRpm(acceleration));
    }

    public override void Initialize()
    {
        base.Initialize();

        wheelDistance = Vector3.Distance(leftWheel.robotTransform.position, rightWheel.robotTransform.position);
    }

    public void LinAngToVelocities(float linearVelocity, float angularVelocity, out float velRight, out float velLeft)
    {
        float steerCircle = Mathf.PI * wheelDistance;
        float rps = angularVelocity / (Mathf.PI * 2);

        float differentialVel = steerCircle * rps;
        velRight = -linearVelocity + differentialVel;
        velLeft = -linearVelocity - differentialVel;
    }

    public void VelocitiesTOLinAng(float velRight, float velLeft, out float linear, out float angular)
    {
        float steerCircle = Mathf.PI * wheelDistance;

        linear = (velLeft + velRight) / 2;
        float differentialVel = velRight - linear;
        float rps = differentialVel / steerCircle;
        angular = rps * (Mathf.PI * 2);
        linear = -linear;
        angular = -angular;
    }
}