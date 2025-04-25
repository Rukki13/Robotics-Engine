using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class VariablesUI : MonoBehaviour {
    public static VariablesUI main;
    public VariableUI variableInstancePrefab;
    public List<VariableUI> variablesList;

    public Transform listContainer;

    private void Awake() {
        main = this;
    }

    private void OnEnable() {
        variablesList.Clear();

        for (int i = 0; i < AgvClient.main.variables.Count; i++) {
            if (AgvClient.main.variables[i].name != "Battery" && AgvClient.main.variables[i].name != "Time") {
                var current = Instantiate(variableInstancePrefab, listContainer);
                current.Initialize(AgvClient.main.variables[i]);
                variablesList.Add(current);
            }
        }

    }



    public void AddVariable(string varName) {
        StartCoroutine(AgvClient.main.SetVariable(varName, "", delegate (bool suc, bool suc2) {

        }));
        var current = Instantiate(variableInstancePrefab, listContainer);
        current.Initialize(new Variable(varName, ""));
        variablesList.Add(current);
    }
    
    
    
    private void OnDisable() {

        for (int i = 0; i < variablesList.Count; i++) {
            Destroy(variablesList[i].gameObject);
        }
        variablesList.Clear();
    }


 



}
