using UnityEngine;

public class SimSafetyFieldDriver : Driver, ISafetyFieldDriver
{



    public override void Initialize() {
        base.Initialize();
        operationState = OperationState.Ready;
    }

    void ISafetyFieldDriver.Disable() {
       
    }

    void ISafetyFieldDriver.Enable() {
        
    }

   
}
