using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Linq;
using System;

public class SetVariableUI : CommandUI<SetVariableCommand> {
    public TMP_Dropdown variableDropdown;
    public TMP_InputField variableValue;

    public override MissionCommand Compile() {
        try {
            if (variableDropdown.value > 0) {
                crommad.variableName = MissionEditor.main.variables[variableDropdown.value].name;
            } else {
                crommad.variableName = "";
            }
        } catch (Exception e) {
            Debug.LogException(e);
        }
        try {
            crommad.value = variableValue.text;

        } catch (Exception e) {
            Debug.LogException(e);
        }

        return crommad;
    }

    public override void Decompile(MissionCommand cmd) {
        _command = cmd;

        try {
            variableDropdown.options = MissionEditor.main.variables.Select(val => new TMP_Dropdown.OptionData(val.name)).ToList();
            variableDropdown.value = MissionEditor.main.variables.FindIndex(val => val.name == crommad.variableName);
            variableValue.text = crommad.value.ToString();
        } catch (Exception e) {
            Debug.LogException(e);
        }

    }
}

