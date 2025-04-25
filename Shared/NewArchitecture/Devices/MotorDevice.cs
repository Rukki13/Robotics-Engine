using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MotorDevice : RobotDevice {
    public IMotorDriver motorDriver { get { return driver as IMotorDriver; } }
    [Configurable]
    public float gearRatio;
    public float targetRPM;
    public float actualRPM;

    private void Update() {
#if ROBOT
        motorDriver.SetRPM(targetRPM);
        actualRPM = motorDriver.GetRPM();
#endif
    }



}

public interface IMotorDriver {
    public void SetRPM(float rpm);
    public float GetRPM();


    
}