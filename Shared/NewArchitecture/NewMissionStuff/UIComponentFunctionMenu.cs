using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TruOS.Shared;
using UnityEngine;

public class UIComponentFunctionMenu : MonoBehaviour
{
    public TMPro.TMP_Text functionName;
    public MethodInfo method;
    public List<PropertyInfo> properties;
    public string componentId;
    public int order;
    public void Initialize(string componentId, MethodInfo method) {
        this.method = method;
        this.componentId = componentId;
        var attr = method.GetCustomAttribute<ExportFunction>();
        functionName.text = attr.Name;
        order = attr.Order;
    }

    public void Create() {
        var newBlock = ProgramEditor.main.CreateBlock(method);
        newBlock.Initialize(componentId, method);
        ProgramEditor.main.programContainer.GetComponentInChildren<UIRobotSubProgram>().functions.AddContent(1000, newBlock );
    }

    public void StartDrag() {
        var newBlock = ProgramEditor.main.CreateBlock(method);
        newBlock.Initialize(componentId, method);
        newBlock.gameObject.SetActive(false);
        ProgramEditor.main.StartDrag(newBlock);
    }
}
