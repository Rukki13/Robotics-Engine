using UnityEngine;

public class SimSafetyFieldDriver : Driver, ISafetyFieldDriver
{



    public override void Initialize() {
        base.Initialize();
        OperationState = OperationState.Ready;
    }

    void ISafetyFieldDriver.Disable() {
       
    }

    void ISafetyFieldDriver.Enable() {
        
    }

   
}
