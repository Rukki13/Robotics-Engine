using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ButtonAppVariableSelectionItem : MonoBehaviour {
    public TMPro.TMP_Text variableNameText;
    public InputField nameText;
    public InputField value;
    public Toggle enableVariable;
    public VariableSetting variable;
    public void Initialize(VariableSetting variable) {
        this.variable = variable;
        nameText.text = variable.name;
        variableNameText.text = variable.variableName;
        value.text = variable.variableValue.ToString();
    }
    public VariableSetting GetSetting() {
        variable.name = nameText.text;
        variable.variableValue = value.text;
        return variable;
    }
}
