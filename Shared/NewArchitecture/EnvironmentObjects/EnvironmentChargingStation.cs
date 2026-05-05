using TruOS.Shared;
using UnityEngine;


[EnvironmentObjectCreateMenuAttr("General/ChargingStation")]
public class EnvironmentChargingStation : EnvironmentObject2D {
    [Configurable]
    public EnvironmentMarker marker;


    public override void SetDirty() {
        base.SetDirty();
        robotTransform.SetDirty();
    }

}
