using TruOS.Shared;
using UnityEngine;


public class SimBatteryDriver : Driver, IBatteryDriver {
    [Configurable]
    public BatteryDevice battery;
    [Configurable]
    public float batteryCharge = 100;
    [Configurable]
    public bool charging;

    public override void Initialize() {
        base.Initialize();
        operationState = OperationState.Ready;
    }

    BatteryChargeInfo IBatteryDriver.GetBatteryChargeInfo() {
        return new BatteryChargeInfo(batteryCharge, charging);

    }
}