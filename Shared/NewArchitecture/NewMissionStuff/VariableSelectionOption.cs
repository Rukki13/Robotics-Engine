using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class VariableSelectionOption : MonoBehaviour
{
    public TMPro.TMP_Text name;
    public ProgramVariableReference variable;

    public void Initialize(ProgramVariableReference variable) {
        this.variable = variable;
        name.text = variable.name;
    }

    public void OnClick() {
        ProgramEditor.main.variableSelectionPopup.Hide();

       var newVar = Instantiate(ProgramEditor.main.variablePrefab, ProgramEditor.main.programContainer);
        ProgramEditor.main.variableSelectionPopup.receiver.AddContent(0, newVar);
        newVar.Initialize(variable);
    }
}
