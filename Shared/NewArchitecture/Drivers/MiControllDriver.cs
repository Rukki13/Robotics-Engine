using System.Collections.Generic;
using UnityEngine;

public class MiControllDriver : Driver, IMotorDriver, IIODriver {
    public CanMasterDevice can;

    public List<IODevice> ios { get => throw new System.NotImplementedException(); set => throw new System.NotImplementedException(); }


    public void SetRPM(float rpm) {
        throw new System.NotImplementedException();
    }

    float IMotorDriver.GetRPM() {
        throw new System.NotImplementedException();
    }
}
