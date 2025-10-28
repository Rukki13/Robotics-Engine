using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UIVariableDefinitions : MonoBehaviour {

    public static List<Type> allowedTypes = new List<Type>() {
        typeof(bool),
        typeof(int),
        typeof(float),
        typeof(string),
        typeof(EnvironmentPosition),
        typeof(EnvironmentMarker),
        typeof(Transformation),
        typeof(RobotTransform),
    };
    public UIVariableDefinition definitionPrefab;
    public List<UIVariableDefinition> uiLocalVariables = new List<UIVariableDefinition>();
    public TMPro.TMP_InputField newNameInput;
    public TMPro.TMP_Dropdown newTypeDropdown;
    public RectTransform variablesContainer;

    public void LoadTypes(List<RobotBehaviour> components) {
        //TODO get exposed types and add to allowedTypes
    }

    public void Initialize(List<ProgramVariableReference> localVariables) {
        newTypeDropdown.options.Clear();
        for (int i = 0; i < allowedTypes.Count; i++) {
            newTypeDropdown.options.Add(new TMPro.TMP_Dropdown.OptionData(allowedTypes[i].Name));
        }
        newTypeDropdown.value = 0;
        newTypeDropdown.RefreshShownValue();

        for (int i = variablesContainer.transform.childCount - 1; i >= 0; i--) {
            if (Application.isPlaying) {
                Destroy(variablesContainer.transform.GetChild(i).gameObject);
            } else {
                DestroyImmediate(variablesContainer.transform.GetChild(i).gameObject);
            }
        }
        uiLocalVariables.Clear();
       

        for (int i = 0; i < localVariables.Count; i++) {
            TryAddVariable(localVariables[i]);
        }
    }

    bool TryAddVariable(ProgramVariableReference variable) {

        if (!string.IsNullOrWhiteSpace(variable.name) && variable.typeName != null && !ProgramEditor.main.variableSelectionPopup.VariableExists(variable)) {
            var current = Instantiate(definitionPrefab, variablesContainer);
            current.Initialize(variable);
            uiLocalVariables.Add(current);
            ProgramEditor.main.variableSelectionPopup.AddVariable(variable);
            return true;
        }
        return false;
    }
    public RectTransform expandIndicator;
    public void ToggleExpand() {
        variablesContainer.gameObject.SetActive(!variablesContainer.gameObject.activeSelf);
        if (variablesContainer.gameObject.activeSelf) {
            expandIndicator.rotation = Quaternion.Euler(0, 0, -90);
        } else {
            expandIndicator.rotation = Quaternion.Euler(0, 0, 0);
        }
    }
    public void OnClickAddNewVariable() {
        var newName = newNameInput.text;
        var newType = allowedTypes[newTypeDropdown.value];
        var newVariable = new ProgramVariableReference() { name = newName, type = newType, variableType = ProgramVariableReference.VariableType.local, typeName = newType.FullName };

        TryAddVariable(newVariable);
    }

    public void DeleteVariable(UIVariableDefinition uiVariable) {
        uiLocalVariables.Remove(uiVariable);
        ProgramEditor.main.variableSelectionPopup.RemoveVariable(uiVariable.variable);
        Destroy(uiVariable.gameObject);
    }
    

    public List<ProgramVariable> Pack() {
        List<ProgramVariable> result = new List<ProgramVariable>();
        for (int i = 0; i < uiLocalVariables.Count; i++) {
            result.Add(new ProgramVariable() { name = uiLocalVariables[i].variable.name, type = uiLocalVariables[i].variable.type });
        }
        return result;
    }
  
}
