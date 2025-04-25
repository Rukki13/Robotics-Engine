using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class VariableUI : MonoBehaviour
{
    public Variable variable;
    public TMPro.TMP_Text variableName;
    public TMPro.TMP_InputField variableValue;
   public void Initialize(Variable variable) {
        this.variable = variable;
        variableName.text = variable.name;
        variableValue.text = variable.value;
    }
    public void SetValue() {
        StartCoroutine(AgvClient.main.SetVariable(variable.name, variableValue.text, delegate (bool suc, bool suc2) {

        }));
    }
    public void DeleteVariable() {
        VariablesUI.main.variablesList.Remove(this);
        Destroy(gameObject);
        AgvClient.main.StartCoroutine(AgvClient.main.DeleteVariable(variable.name, null));
    }
}
