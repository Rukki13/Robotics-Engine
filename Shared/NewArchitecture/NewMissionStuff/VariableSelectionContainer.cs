using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class VariableSelectionContainer : MonoBehaviour
{
    public List<VariableSelectionOption> options;
    public RectTransform container;
    public RectTransform expandInicator;

    public void ToggleExpand()
    {
        container.gameObject.SetActive(!container.gameObject.activeSelf);
        if (container.gameObject.activeSelf)
        {
            expandInicator.rotation = Quaternion.Euler(0f, 0f, -90f);
        }
        else
        {
            expandInicator.rotation = Quaternion.Euler(0f, 0f, 0f);
        }
    }

    public void Clear()
    {
        for (int i = 0; i < options.Count; i++)
        {
            if (Application.isPlaying)
            {
                Destroy(options[i].gameObject);
            }
            else
            {
                DestroyImmediate(options[i].gameObject);
            }
        }
        options.Clear();
    }

    public void Initialize(List<ProgramVariableReference> variables)
    {
        Clear();
        for (int i = 0; i < variables.Count; i++)
        {
            AddVariable(variables[i]);
        }
    }

    public void AddVariable(ProgramVariableReference variable)
    {
        var currentOption = Instantiate(ProgramEditor.main.variableSelectionPopup.variableOptionPrefab, container);
        currentOption.Initialize(variable);
        options.Add(currentOption);
    }


    public void FilterOptions(string searchPattern, UIProgramParameter receiver)
    {
        var targetType = receiver.type;
        for (int i = 0; i < options.Count; i++)
        {
            var option = options[i];
            if (receiver.isOutParameter && !option.variable.Access.Writable)
            {
                option.gameObject.SetActive(false);
            }
            else
            {
                if (targetType.IsAssignableFrom(option.variable.type) && option.variable.name.ToLower().Contains(searchPattern))
                {
                    option.gameObject.SetActive(true);
                }
                else
                {
                    option.gameObject.SetActive(false);
                }
            }
        }
    }
}
