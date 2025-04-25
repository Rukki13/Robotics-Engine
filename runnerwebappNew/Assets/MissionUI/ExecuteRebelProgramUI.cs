using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Linq;
using System;

public class ExecuteRebelProgramUI : CommandUI<ExecuteRebelProgramCommand> {
    public TMP_InputField programName;

    public override MissionCommand Compile() {
        Debug.Log(gameObject.name);
        crommad.programName = programName.text;
        return crommad;
    }

    public override void Decompile(MissionCommand cmd) {
        _command = cmd;
        Debug.Log(gameObject.name);
        programName.text = crommad.programName;
    }
}
