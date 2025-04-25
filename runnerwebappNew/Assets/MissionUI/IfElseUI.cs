using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using System.Linq;
public class IfElseUI : CommandUI<IfElseCommand> {

    public RectTransform childContainer;
    public RectTransform elseContainer;

    public TMP_Dropdown compareVariable;
    public TMP_Dropdown compareOperator;
    public TMP_InputField compareValue;
    public override MissionCommand Compile() {
        try {
            if (MissionEditor.main.variables.Count > 0 && MissionEditor.main.variables.Count > compareVariable.value) {
                crommad.condition.compareVariable = MissionEditor.main.variables[compareVariable.value].name;
            } else {
                crommad.condition.compareVariable = "";
            }
        } catch (Exception e) {
            Debug.LogException(e);
        }
        crommad.condition.compareOperator = Enum.Parse<CompareOperator>(compareOperator.options[compareOperator.value].text);
        crommad.condition.compareValue = compareValue.text;

        crommad.ifCommands.Clear();
        for (int i = 0; i < childContainer.childCount; i++) {
            var cmd = childContainer.GetChild(i).GetComponent<CommandUI>();
            if (cmd != null) {
                crommad.ifCommands.Add(cmd.Compile());
            }
        }

        crommad.elseCommands.Clear();
        for (int i = 0; i < elseContainer.childCount; i++) {
            var cmd = elseContainer.GetChild(i).GetComponent<CommandUI>();
            if (cmd != null) {
                crommad.elseCommands.Add(cmd.Compile());
            }
        }
        return crommad;
    }

    public override void Decompile(MissionCommand cmd) {
        _command = cmd;

        compareOperator.value = compareOperator.options.Select(val => val.text).ToList().IndexOf(crommad.condition.compareOperator.ToString());
        compareValue.text = crommad.condition.compareValue.ToString();


        try {
            compareVariable.options = MissionEditor.main.variables.Select(val => new TMP_Dropdown.OptionData(val.name)).ToList();
            compareVariable.value = MissionEditor.main.variables.FindIndex(val => val.name == crommad.condition.compareVariable);
        } catch (Exception e) {
            Debug.LogException(e);
        }

        for (int i = 0; i < crommad.ifCommands.Count; i++) {
            var currentCmd = crommad.ifCommands[i];
            var cmdUI = Instantiate(MissionEditor.main.GetPrefab(currentCmd), childContainer);
            cmdUI.Decompile(currentCmd);
        }
        for (int i = 0; i < crommad.elseCommands.Count; i++) {
            var currentCmd = crommad.elseCommands[i];
            var cmdUI = Instantiate(MissionEditor.main.GetPrefab(currentCmd), elseContainer);
            cmdUI.Decompile(currentCmd);
        }

    }




}

