using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using System.Linq;
public class WhileUI : CommandUI<WhileCommand> {

    public RectTransform childContainer;

    public TMP_Dropdown compareVariable;
    public TMP_Dropdown compareOperator;
    public TMP_InputField compareValue;
    public override MissionCommand Compile() {
        try {
            if(MissionEditor.main.variables.Count > 0 && MissionEditor.main.variables.Count > compareVariable.value) {
                crommad.condition.compareVariable = MissionEditor.main.variables[compareVariable.value].name;
            } else {
                crommad.condition.compareVariable = "";
            }
        } catch (Exception e) {
            Debug.LogException(e);
        }
        crommad.condition.compareOperator = Enum.Parse<CompareOperator>(compareOperator.options[compareOperator.value].text);
        crommad.condition.compareValue = compareValue.text;

        crommad.coimmands.Clear();
        for (int i = 0; i < childContainer.childCount; i++) {
            var cmd = childContainer.GetChild(i).GetComponent<CommandUI>();
            if (cmd != null) {
                crommad.coimmands.Add(cmd.Compile());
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

        for (int i = 0; i < crommad.coimmands.Count; i++) {
            var currentCmd = crommad.coimmands[i];
            var cmdUI = Instantiate(MissionEditor.main.GetPrefab(currentCmd), childContainer);
            cmdUI.Decompile(currentCmd);
        }


    }




}

