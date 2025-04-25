using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEditor.Progress;

public class VariableSelectionContainer : MonoBehaviour
{
    public List<VariableSelectionOption> options;
    public RectTransform container;
    public RectTransform expandInicator;

    public void ToggleExpand() {
        container.gameObject.gameObject.SetActive(!container.gameObject.gameObject.activeSelf);
        if (container.gameObject.gameObject.activeSelf) {
            expandInicator.rotation = Quaternion.Euler(0, 0, -90);
        } else {
            expandInicator.rotation = Quaternion.Euler(0, 0, 0);
        }
    }

    public void Clear() {
        for (int i = 0; i < options.Count; i++) {
            if (Application.isPlaying) {
                Destroy(options[i].gameObject);
            } else {
                DestroyImmediate(options[i].gameObject);
            }
        }
        options.Clear();
    }

    public void Initialize(List<ProgramVariableReference> variables) {
        Clear();
        for (int i = 0; i < variables.Count; i++) {
            AddVariable(variables[i]);
        }
    }

    public void AddVariable(ProgramVariableReference variable) {
        var currentOption = Instantiate(ProgramEditor.main.variableSelectionPopup.variableOptionPrefab, container);
        currentOption.Initialize(variable);
        options.Add(currentOption);
    }


    public void FilterOptions(string searchPattern, UIProgramParameter receiver) {
        var targetType = receiver.type;
        for (int i = 0; i < options.Count; i++) {
            var option = options[i];
            if(receiver.isOutParameter && !option.variable.writeable) {
                option.gameObject.SetActive(false);
            } else {
                if (targetType.IsAssignableFrom(option.variable.type) && option.variable.name.ToLower().Contains(searchPattern)) {
                    option.gameObject.SetActive(true);
                } else {
                    option.gameObject.SetActive(false);
                }
            }

            
        }
    }
}
