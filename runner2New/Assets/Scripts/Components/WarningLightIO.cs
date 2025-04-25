using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WarningLightIO : WarningLight {
    public OutPinAddress pin;
    public override void Activate() {
        pin.value = true;
    }

    public override void Deactivate() {
        pin.value = false;
    }
}
