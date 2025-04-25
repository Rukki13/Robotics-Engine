using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Linq;
using System;

public class MoveToTranslatioRotationUI : CommandUI<AgvModule.MoveToCustomCommand> {
    public TMP_InputField x;
    public TMP_InputField y;
    public TMP_InputField rot;

    public override MissionCommand Compile() {
        crommad.translationX = float.Parse(x.text);
        crommad.translationY = float.Parse(y.text);
        crommad.rotation = float.Parse(rot.text);

        return crommad;
    }

    public override void Decompile(MissionCommand cmd) {
        _command = cmd;
        x.text = crommad.translationX.ToString();
        y.text = crommad.translationY.ToString();
        rot.text = crommad.rotation.ToString();
    }
}
