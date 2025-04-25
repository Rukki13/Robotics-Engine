using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class FootprintUI : CommandUI<AgvModule.FootprintCommand> {
    public TMP_InputField x;
    public TMP_InputField y;

    public override MissionCommand Compile() {
        crommad.sizeX = float.Parse(x.text);
        crommad.sizeY = float.Parse(y.text);
        return crommad;
    }

    public override void Decompile(MissionCommand cmd) {
        _command = cmd;
        x.text = crommad.sizeX.ToString();
        y.text = crommad.sizeX.ToString();
    }
}
