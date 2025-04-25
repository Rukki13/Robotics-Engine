using UnityEngine;

public class BatteryDevice : RobotDevice {
    public IBatteryDriver batteryDriver { get { return driver as IBatteryDriver; } }
    [Realtime(Realtime.RealtimeLevel.Always)]
    public float batteryPercentage;
    [Realtime(Realtime.RealtimeLevel.Always)]
    public bool charging;
}
public interface IBatteryDriver : IDriver {


}