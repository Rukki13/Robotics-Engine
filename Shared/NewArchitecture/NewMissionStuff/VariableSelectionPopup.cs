using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using TMPro;
using UnityEngine;
using static ProgramEditor;

public class VariableSelectionPopup : MonoBehaviour
{
    public VariableSelectionOption variableOptionPrefab;
    public TMPro.TMP_InputField searchBar;
    public Type targetType = typeof(AMRFootprint);
    public UIProgramParameter receiver;
    public RectTransform rectTransform;
    public RectTransform variablesContainer;

    public VariableSelectionContainer localVariablesContainer;


    public List<VariableSelectionOption> options;

    Dictionary<string, VariableSelectionOption> variableLookup = new Dictionary<string, VariableSelectionOption>();
    //public VariableSelectionContainer globalVariablesContainer;
    //public VariableSelectionContainer componentVariablesContainer;
    //public VariableSelectionContainer componentFunctionsContainer;
    //public VariableSelectionContainer environmentObjectsContainer;

    public void Clear()
    {

        for (int i = localVariablesContainer.transform.childCount - 1; i >= 0; i--)
        {
            if (Application.isPlaying)
            {
                Destroy(localVariablesContainer.transform.GetChild(i).gameObject);
            }
            else
            {
                DestroyImmediate(localVariablesContainer.transform.GetChild(i).gameObject);
            }
        }
        options.Clear();
        variableLookup.Clear();


    }

    public void Initialize(List<ProgramVariableReference> variables)
    {
        Clear();
        //globalVariablesContainer.Clear();
        //componentVariablesContainer.Clear();
        //componentFunctionsContainer.Clear();

        //for (int i = 0; i < variables.Count; i++) {
        //    switch (variables[i].variableType) {
        //        case ProgramVariableReference.VariableType.local:
        //            localVariablesContainer.AddVariable(variables[i]);
        //            break;
        //        case ProgramVariableReference.VariableType.global:
        //            globalVariablesContainer.AddVariable(variables[i]);
        //            break;
        //        case ProgramVariableReference.VariableType.componentField:
        //            componentVariablesContainer.AddVariable(variables[i]);
        //            break;
        //        case ProgramVariableReference.VariableType.componentFunction:
        //            componentFunctionsContainer.AddVariable(variables[i]);
        //            break;
        //        case ProgramVariableReference.VariableType.environmentObject:
        //            environmentObjectsContainer.AddVariable(variables[i]);
        //            break;
        //        default:
        //            break;
        //    }
        //    
        //}

        for (int i = 0; i < variables.Count; i++)
        {
            AddVariable(variables[i]);
        }




        searchBar.onSubmit.RemoveAllListeners();
        searchBar.onSubmit.AddListener(OnSearchSubmit);
    }
    public bool VariableExists(ProgramVariableReference variable)
    {
        return variableLookup.TryGetValue(variable.variableType.ToString() + "|" + variable.type.FullName + "|" + variable.name, out _);
    }
    public void AddVariable(ProgramVariableReference variable)
    {
        var currentOption = Instantiate(ProgramEditor.main.variableSelectionPopup.variableOptionPrefab, variablesContainer);
        currentOption.Initialize(variable);
        options.Add(currentOption);
        variableLookup.Add(variable.variableType.ToString() + "|" + variable.type.FullName + "|" + variable.name, currentOption);
    }

    public void RemoveVariable(ProgramVariableReference variable)
    {
        var pattern = variable.variableType.ToString() + "|" + variable.type.FullName + "|" + variable.name;
        if (variableLookup.TryGetValue(pattern, out var option))
        {
            variableLookup.Remove(pattern);
            if (Application.isPlaying)
            {
                Destroy(option.gameObject);
            }
            else
            {
                DestroyImmediate(option.gameObject);
            }
        }
    }


    void OnSearchSubmit(string msg)
    {
        if (searchBar.wasCanceled)
            return;

        Debug.Log("TODO select best match");
    }
    public void Show(UIProgramParameter receiver)
    {
        var envObjects = FindObjectOfType<RobotEnvironment>().GetComponent<RobotTransform>().FindComponentsInChildren<EnvironmentObject>();
        for (int i = 0; i < envObjects.Length; i++)
        {
            var current = envObjects[i];
            var envVar = new ProgramVariableReference(current);
            if (!VariableExists(envVar))
            {
                AddVariable(envVar);

            }
        }
        var robbottrans = FindObjectOfType<RobotEnvironment>().transform.GetComponentsInChildren<RobotTransform>();
        for (int i = 0; i < robbottrans.Length; i++)
        {
            var current = robbottrans[i];
            var envVar = new ProgramVariableReference(current);
            if (!VariableExists(envVar))
            {
                AddVariable(envVar);

            }
        }

        this.receiver = receiver;
        targetType = receiver.type;

        searchBar.text = "";
        gameObject.SetActive(true);
        FilterOptions();
        searchBar.Select();
    }

    public void FilterOptions()
    {
        string searchPattern = searchBar.text.ToLower();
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
        //localVariablesContainer.gameObject.SetActive(false);

        //if (targetType == typeof(List<ProgramFunction>)) {
        //    localVariablesContainer.gameObject.SetActive(false);
        //    globalVariablesContainer.gameObject.SetActive(false);
        //    componentVariablesContainer.gameObject.SetActive(true);
        //    componentVariablesContainer.gameObject.SetActive(false);
        //    environmentObjectsContainer.gameObject.SetActive(false);
        //
        //} else if (typeof(EnvironmentObject).IsAssignableFrom(targetType)) {
        //    localVariablesContainer.gameObject.SetActive(false);
        //    globalVariablesContainer.gameObject.SetActive(false);
        //    componentVariablesContainer.gameObject.SetActive(false);
        //    componentFunctionsContainer.gameObject.SetActive(false);
        //    environmentObjectsContainer.gameObject.SetActive(true);
        //    environmentObjectsContainer.FilterOptions(searchPattern, receiver);
        //
        //} else { 
        //    localVariablesContainer.gameObject.SetActive(true);
        //    globalVariablesContainer.gameObject.SetActive(true);
        //    componentVariablesContainer.gameObject.SetActive(true);
        //    componentFunctionsContainer.gameObject.SetActive(true);
        //    environmentObjectsContainer.gameObject.SetActive(false);
        //
        //    localVariablesContainer.FilterOptions(searchPattern, receiver);
        //    globalVariablesContainer.FilterOptions(searchPattern, receiver);
        //    componentVariablesContainer.FilterOptions(searchPattern, receiver);
        //    componentFunctionsContainer.FilterOptions(searchPattern, receiver);
        //
        //}

    }

    public void SetInlineDefine()
    {

        receiver.CreateInlineDefine();
        Hide();
    }


    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
