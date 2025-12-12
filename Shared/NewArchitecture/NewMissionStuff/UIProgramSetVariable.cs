using System;
using System.Collections;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.UI;

public class UIProgramSetVariable : UIProgramBlock {


    public UIProgramParameter variable;
    public UIProgramParameter value;
    public override void Initialize(string componentId, MethodInfo method) {
        //this.componentId = componentId;
        //this.method = method;
        //var function = method.GetCustomAttribute<ExportFunction>();
        //returnType = function.returnType;
        //title.text = (returnType != null ? $"({returnType.FullName}) " : "") + componentId + "." + function.name;
        //
        //
        //var parameters = method.GetParameters();
        //
        //
        //variable = Instantiate(ProgramEditor.main.parameterPrefab, parameterHolder);
        //variable.allowInlineDefine = false;
        //variable.isOutParameter = true;
        //value = Instantiate(ProgramEditor.main.parameterPrefab, parameterHolder);
        //
        //
        //
        //variable.Initialize(typeof(object), "Variable");
        //value.Initialize(typeof(object), "Value");
        //
        //uiParameters.Add(variable);
        //uiParameters.Add(value);
        base.Initialize(componentId, method);
        variable = parameterHolder.GetChild(0).GetComponent<UIProgramParameter>();
        value = parameterHolder.GetChild(1).GetComponent<UIProgramParameter>();
        

    }

    private void Update() {
        if(variable == null) {
            variable = parameterHolder.GetChild(0).GetComponent<UIProgramParameter>();
            value = parameterHolder.GetChild(1).GetComponent<UIProgramParameter>();
        } 
        if (variable.holder.childCount > 0) {
            UIProgramBlock variableTargetBlock = variable.holder.GetChild(0).GetComponent<UIProgramBlock>();
            value.SetType(variableTargetBlock.returnType);
        } else {
            value.SetType(typeof(object));

        }
        bool executing = false;
        for (int i = 0; i < ProgramEditor.main.connectedRobot.callStacks.Count; i++) {
            if (ProgramEditor.main.connectedRobot.callStacks[i].guids.LastOrDefault() == guid) {
                executing = true;
                break;
            }
        }

        if (executing) {
            GetComponent<Image>().color = Color.yellow;
        } else {
            GetComponent<Image>().color = Color.white;
        }
    }


    public void Initialize() {

        variable.OnChange += delegate () {
            value.type = variable.type;
        };
    }
}
