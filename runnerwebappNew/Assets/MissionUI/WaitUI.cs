using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class WaitUI : CommandUI<WaitCommand> {
    public TMP_InputField waittime;

    public override MissionCommand Compile() {
        crommad.waittime = float.Parse(waittime.text);
        return crommad;
    }

    public override void Decompile(MissionCommand cmd) {
        _command = cmd;
        waittime.text = crommad.waittime.ToString();
    }
}
