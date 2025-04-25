using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class UndockCommandUI : CommandUI<AgvModule.UndockCommand> {

    public override MissionCommand Compile() {
        return crommad;
    }

    public override void Decompile(MissionCommand cmd) {
        _command = cmd;
    }
}

