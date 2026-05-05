using System.Collections;
using System.Collections.Generic;
using TruOS.Shared;
using UnityEngine;

public class MotorDevice : RobotDevice {
    public IMotorDriver motorDriver { get { return driver as IMotorDriver; } }
    [Configurable]
    public float gearRatio = 1;
    public float targetRPM;
    public float actualRPM { get { return motorDriver.GetRPM(); } }
    public float accellerationRPMS;


    public override void Initialize() {
        base.Initialize();
        operationState = OperationState.Ready;
    }

    protected override void Update() {
        base.Update();
        if (operationState != OperationState.Ready) { return; }
        if (driver.operationState != OperationState.Ready) { return; }

#if ROBOT
        motorDriver.SetRPM(targetRPM);

        motorDriver.SetAcceleration(accellerationRPMS);
#endif
    }


    public void SetAcceleration(float rpms) {
        accellerationRPMS = rpms / gearRatio;
    }

    public void SetTargetRPM(float rpm) {
        targetRPM = rpm / gearRatio;
    }
    public float GetTargetRPM() {
        return targetRPM * gearRatio;
    }
    public float GetActualRPM() {
        return actualRPM * gearRatio;
    }

}

public interface IMotorDriver {
    public void SetRPM(float rpm);
    public float GetRPM();

    public void SetAcceleration(float acceleration);

}