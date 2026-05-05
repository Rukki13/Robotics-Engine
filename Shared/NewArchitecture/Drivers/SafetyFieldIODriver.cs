using TruOS.Shared;
using UnityEngine;

public class SafetyFieldIODriver : Driver, ISafetyFieldDriver {

    [Configurable]
    public OutputPinAddress enablePin;
    [Configurable]
    public InputPinAddress triggeredPin;



    public override void Initialize() {
        base.Initialize();
        operationState = OperationState.Ready;
    }
    protected override void Update() {
        base.Update();
    }
    void ISafetyFieldDriver.Disable() {
        enablePin.value = false;
    }

    void ISafetyFieldDriver.Enable() {
        enablePin.value = true;
    }


}
