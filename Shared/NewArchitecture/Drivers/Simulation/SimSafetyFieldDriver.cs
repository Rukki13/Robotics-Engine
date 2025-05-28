using UnityEngine;

public class SimSafetyFieldDriver : Driver, ISafetyFieldDriver
{



    public override void Initialize() {
        base.Initialize();
        driverState = DriverState.Ready;
    }

    void ISafetyFieldDriver.Disable() {
       
    }

    void ISafetyFieldDriver.Enable() {
        
    }

   
}
