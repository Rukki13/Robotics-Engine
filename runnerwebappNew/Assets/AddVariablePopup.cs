using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public class AddVariablePopup : MonoBehaviour {
    public TMP_InputField variableName;
    List<Variable> variables = new List<Variable>();
    private void OnEnable() {
        variableName.text = "";
        variables = AgvClient.main.variables.ToList();
        //FleetClient.main.GetVariables(delegate (List<Variable> variables) {
        //    this.variables = variables;
        //});
    }



    public void Create() {
        if (variableName.text == "") { return; }
        if (variables.Select(val => val.name).Contains(variableName.text)) { return; }
        VariablesUI.main.AddVariable(variableName.text);
        gameObject.SetActive(false);
    }
}
