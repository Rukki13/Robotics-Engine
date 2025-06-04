using UnityEngine;


public class SimBatteryDriver : Driver, IBatteryDriver {
    [Configurable]
    public BatteryDevice battery;
    [Configurable]
    public ushort nodeId;


    public override void Initialize() {
        base.Initialize();
        operationState = OperationState.Ready;
    }

    BatteryChargeInfo IBatteryDriver.GetBatteryChargeInfo() {
        return new BatteryChargeInfo(100, false);

    }
}