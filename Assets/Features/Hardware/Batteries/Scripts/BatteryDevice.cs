using System.Collections;
using UnityEngine;
using System;
using TruOS.Features;
using TruOS.Shared;

[Serializable]
public struct BatteryChargeInfo
{
    public float percentage;
    public bool charging;

    public BatteryChargeInfo(float percentage, bool charging)
    {
        this.percentage = percentage;
        this.charging = charging;
    }
}

public class BatteryDevice : RobotDevice
{
    public IBatteryDriver batteryDriver { get { return Driver as IBatteryDriver; } }

    [Realtime(Realtime.RealtimeLevel.Always)]
    public BatteryChargeInfo batteryCharge;


    public override void Initialize()
    {
        base.Initialize();
        OperationState = OperationState.Ready;
    }
    protected override void Update()
    {

        if (OperationState != OperationState.Ready) { return; }
        if (Driver == null) { return; }
        if (Driver.OperationState != OperationState.Ready) { return; }
        base.Update();
        batteryCharge = batteryDriver.GetBatteryChargeInfo();
    }


    [ExportFunction("GetBatteryPercentage")]
    public float GetBatteryPercentage()
    {
        return batteryCharge.percentage;
    }

    [ExportFunction("Is Charging")]
    public bool IsCharging()
    {
        return batteryCharge.charging;
    }
}

public interface IBatteryDriver
{
    public BatteryChargeInfo GetBatteryChargeInfo();
}