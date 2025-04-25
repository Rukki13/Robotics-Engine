using UnityEngine;

public class CanMasterDevice : RobotDevice
{
    public ICanDriver canDriver { get { return driver as ICanDriver; } }


}
