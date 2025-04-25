using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
public class VelocityUI : CommandUI<AgvModule.SetSpeedCommand> {
    public Slider velocityMulitplier;

    public override MissionCommand Compile() {
        crommad.multiplier= Mathf.Clamp01(velocityMulitplier.value);
        return crommad;
    }

    public override void Decompile(MissionCommand cmd) {
        _command = cmd;
        velocityMulitplier.value = crommad.multiplier;
    }
}
