using System.Collections;
using UnityEngine;
using System;
using TruOS.Shared;

[Serializable]
public struct BatteryChargeInfo {
    public float percentage;
    public bool charging;

    public BatteryChargeInfo(float percentage, bool charging) {
        this.percentage = percentage;
        this.charging = charging;
    }
}

public class BatteryDevice : RobotDevice {
    public IBatteryDriver batteryDriver { get { return driver as IBatteryDriver; } }

    [Realtime(Realtime.RealtimeLevel.Always)]
    public BatteryChargeInfo batteryCharge;


    public override void Initialize() {
        base.Initialize();
        operationState = OperationState.Ready;
    }
    protected override void Update() {

        if(operationState != OperationState.Ready) { return; }
        if (driver == null) { return; }
        if(driver.operationState != OperationState.Ready) { return; }
        base.Update();
        batteryCharge = batteryDriver.GetBatteryChargeInfo();
    }


    [ExportFunction("GetBatteryPercentage")]
    public float GetBatteryPercentage() {
        return batteryCharge.percentage;
    }



    [ExportFunction("Is Charging")]
    public bool IsCharging() {
        return batteryCharge.charging;
    }
}
public interface IBatteryDriver : IDriver {

    public BatteryChargeInfo GetBatteryChargeInfo();


}