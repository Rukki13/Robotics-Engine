using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Linq;
using System;

public class SetLifterHeightUI : CommandUI<SetLifterHeightCommand> {
    public TMP_InputField position;

    public override MissionCommand Compile() {
        crommad.position = float.Parse(position.text);
        return crommad;
    }

    public override void Decompile(MissionCommand cmd) {
        _command = cmd;
        position.text = crommad.position.ToString();
    }
}
