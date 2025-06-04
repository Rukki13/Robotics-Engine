using UnityEngine;

public class SimHookDriver : Driver, IHookDriver
{
    bool extended = false;
    public bool GetExtended() {
        return extended;
    }

    public void SetExtended(bool extended) {
        this.extended = extended;
    }
    public override void Initialize() {
        base.Initialize();
        operationState = OperationState.Ready;
    }
}
