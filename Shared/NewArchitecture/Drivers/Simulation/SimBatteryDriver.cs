using UnityEngine;


public class SimBatteryDriver : Driver, IBatteryDriver {
    [Configurable]
    public BatteryDevice battery;
    [Configurable]
    public ushort nodeId;


    public override void Initialize() {
        base.Initialize();
        driverState = DriverState.Ready;
    }

    BatteryChargeInfo IBatteryDriver.GetBatteryChargeInfo() {
        return new BatteryChargeInfo(100, false);

    }
}