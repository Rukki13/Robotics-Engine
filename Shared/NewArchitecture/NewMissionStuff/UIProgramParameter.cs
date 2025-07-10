using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework.Interfaces;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data.Common;
using System.Diagnostics.Tracing;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static UIProgramBlock;

public class UIProgramParameter : MonoBehaviour {
    public TMPro.TMP_Text name;
    public RectTransform holder;
    public RectTransform expandInicator;
    public RectTransform expandButton;
    public Type type;
    public string typeName;
    public bool isOutParameter;

    public bool allowInlineDefine = true;
    public ParameterInfo parameterInfo;
    public bool collapsible = true;

    public Button setDefaultValueButton;
    public string componentName;
    public void Initialize(string componentName, ParameterInfo parameter) {
        parameterInfo = parameter;
        this.componentName = componentName;
        var attr = parameterInfo.GetCustomAttribute<ExportParameter>();

        if (attr != null && !string.IsNullOrEmpty(attr.realtimeParameterName)) {
            setDefaultValueButton.gameObject.SetActive(true);
        }

        if (parameterInfo.ParameterType == typeof(ProgramVariableReference)) {
            isOutParameter = true;
            allowInlineDefine = false;
            SetType(attr != null ? attr.variableType : typeof(object));
            

        } else {
            SetType(parameter.ParameterType);
        }


        if (attr != null) {
            name.text = attr.name;
            GetComponent<LayoutElement>().flow = attr.flow;
        } else {
            name.text = parameterInfo.Name;
        }
    }
    public void Initialize(Type type, string name) {
        SetType(type);
        typeName = type.FullName;
        this.name.text = name;
        expandInicator.gameObject.SetActive(collapsible);
    }

    public void SetType(Type type) {
        if(this.type == type) { return; }
        this.type = type;
        typeName = type.FullName;
        if (type == typeof(List<ProgramFunction>) ) {
           allowInlineDefine = false;
        }
        if (allowInlineDefine) {
            if (holder.childCount == 0) {
                if (type != typeof(List<ProgramFunction>)) {
                    CreateInlineDefine();
                }
            } else {
                if (type != typeof(List<ProgramFunction>)) {
                    if (!type.IsAssignableFrom(holder.GetChild(0).GetComponent<UIProgramBlock>().returnType)) {
                        CreateInlineDefine();
                    }
                }
            }
        }
    }


    public void SetDefaultValue() {
        CreateInlineDefine();
    }


    public void CreateInlineDefine() {
        ClearContent();
        if (allowInlineDefine) {
            var inlineDefine = Instantiate(ProgramEditor.main.inlineDefinePrefab, holder);
            object defaultValue = null;
            try {
                var attr = parameterInfo.GetCustomAttribute<ExportParameter>();
                if (attr != null) {

                    if (attr.defaultValue != null) {
                        defaultValue = attr.defaultValue;
                    }


                    if (!string.IsNullOrEmpty(attr.realtimeParameterName)) {
                        var component = ProgramEditor.main.connectedRobot?.GetComponentsInChildren<RobotBehaviour>().FirstOrDefault(val => val.name == componentName);
                        if (component != null) {
                            var varinfo = VarInfo.Create(component.GetType(), attr.realtimeParameterName, BindingFlags.Public | BindingFlags.Instance);
                            defaultValue = varinfo.GetValue(component);
                        }
                    }
                }
            } catch(Exception e) {
                Debug.LogException(e);
            }

            inlineDefine.Initialize("", type, null, defaultValue);

        }
    }
    private void Update() {
        if(holder.childCount == 0) {
            if (allowInlineDefine) {
                CreateInlineDefine();
            }
        }
    }
    public void Initialize(string name, Type type) {
        this.name.text = name;
        this.type = type;
        expandInicator.gameObject.SetActive(collapsible);
    }

    public Action OnChange;
    public void SelectVariable() {
        ProgramEditor.main.variableSelectionPopup.Show(this);
    }


    public void SetVariable() {

    }
    public void ToggleExpand() {
        holder.gameObject.gameObject.SetActive(!holder.gameObject.gameObject.activeSelf);
        if (holder.gameObject.gameObject.activeSelf) {
            expandInicator.rotation = Quaternion.Euler(0, 0, -90);
        } else {
            expandInicator.rotation = Quaternion.Euler(0, 0, 0);
        }
    }

    public void AddContent(int index, UIProgramBlock block) {

        if (type == typeof(List<ProgramFunction>)) {
            block.transform.parent = holder;
            block.transform.SetSiblingIndex(index);
        } else {
            block.transform.parent = holder;

            for (int i = holder.childCount -1; i >= 0; i--) {
                var child = holder.GetChild(i);
                if (child != block.transform) {
                    Destroy(child.gameObject);
                }
            }
        }
    }

    void ClearContent() {
        for (int i = holder.childCount - 1; i >= 0; i--) {
            var child = holder.GetChild(i);
            Destroy(child.gameObject);
        }
    }


    public bool VerifyDrop(UIProgramBlock block) {
        switch (block.blockType) {
            case BlockType.ComponentFunction:
                if (isOutParameter) {
                    return false;
                }

                if (type != typeof(List<ProgramFunction>)) {
                    if (!type.IsAssignableFrom(block.returnType)) {
                        return false;
                    }
                }
                break;
            case BlockType.Variable:

                break;
            default:
                break;
        }
        return true;
    }
    public ProgramParameter Pack() {
        var result = new ProgramParameter();
        result.type = type;
        result.parameterInfo = parameterInfo;
        if (type == typeof(List<ProgramFunction>)) {
            List<ProgramFunction> childFunctions = new List<ProgramFunction>();
            for (int i = 0; i < holder.childCount; i++) {
                childFunctions.Add(holder.GetChild(i).GetComponent<UIProgramBlock>().Pack() as ProgramFunction);
            }
            result.value = childFunctions;
        } else {
            if(holder.childCount > 0) {
                result.value = holder.GetChild(0).GetComponent<UIProgramBlock>().Pack();
            }
        }
        return result;
    }

    public virtual void Unpack(string componentName, ProgramParameter parameter) {
        parameterInfo = parameter.parameterInfo;
        this.componentName = componentName;
        var attr = parameter.parameterInfo.GetCustomAttribute<ExportParameter>();
        if (attr != null) {
            name.text = attr.name;
            GetComponent<LayoutElement>().flow = attr.flow;
        } else {
            name.text = parameter.parameterInfo.Name;
        }

        if (attr != null && !string.IsNullOrEmpty(attr.realtimeParameterName)) {
            setDefaultValueButton.gameObject.SetActive(true);
        }
        if (parameter.value != null) {

            switch (parameter.value) {
                case List<ProgramFunction> functions:
                    for (int i = 0; i < functions.Count; i++) {
                        ProgramEditor.main.CreateBlock(functions[i].method, holder).Unpack(functions[i]);
                    }
                    break;
                case ProgramFunction function:
                    ProgramEditor.main.CreateBlock(function.method, holder).Unpack(function);
                    break;
                case ProgramVariableReference variable:
                    Instantiate(ProgramEditor.main.variablePrefab, holder).Unpack(variable);
                    break;
                case ProgramInlineDefine inline:
                    Instantiate(ProgramEditor.main.inlineDefinePrefab, holder).Unpack(inline);
                    break;
                default:
                   
                    break;
            }
        }
        if(parameter.type == typeof(ProgramVariableReference)) {
            isOutParameter = true;
            allowInlineDefine = false;
            SetType(attr != null ? attr.variableType : typeof(object));
        } else { 
            SetType(parameter.type);
        }
    }
}

[Serializable]
public class ProgramParameter : ProgramInstruction {
    public RobotProgram program;

    public ParameterInfo parameterInfo;
    public Type type;
    public object value;
    protected override object Execute() {
        if (type == typeof(List<ProgramFunction>)) {
            return value;
        } else if (type == typeof(ProgramVariableReference)) {
            return value;
        } else {
            var valueType = value?.GetType();

            var instruction = value as ProgramInstruction;
            if (instruction != null) {
                return instruction.ExecuteInstruction();
                
            } else {
                throw new Exception($"Parameter '{parameterInfo.Name}' is not set!");

                ///Lets not do this Parameter should always be set at least to inline define  by programeditor 
                //if (parameterInfo.ParameterType.IsClass) {
                //    return null;
                //} else {
                //    return Activator.CreateInstance(parameterInfo.ParameterType);
                //}
            }
        }
    }
   


    enum ParameterValueType  {
        FunctionList,
        Function,
        Variable,
        Inline
    }

    public static ProgramParameter Deserialize(JsonTextReader reader, MethodInfo methodInfo, RobotProgram program) {
        var result = new ProgramParameter();
        result.program = program;

        if (reader.TokenType != JsonToken.StartObject) { throw new Exception("Expected StartObject"); }
        reader.Read();

        ParameterValueType valueType = SerializationUtility.ReadProperty<ParameterValueType>("valueType", reader);
        switch (valueType) {
            case ParameterValueType.FunctionList:
                List<ProgramFunction> programFunctions = new List<ProgramFunction>();
                SerializationUtility.ReadArray("value", reader, delegate () {
                    programFunctions.Add(ProgramFunction.Deserialize(reader, program));
                });
                result.value = programFunctions;
                break;
            case ParameterValueType.Function:
                SerializationUtility.ReadPropertyName("value", reader);
                result.value = ProgramFunction.Deserialize(reader, program);
                break;
            case ParameterValueType.Variable:
                SerializationUtility.ReadPropertyName("value", reader);
                result.value = ProgramVariableReference.Deserialize(reader, program);
                break;
            case ParameterValueType.Inline:
                SerializationUtility.ReadPropertyName("value", reader);
                result.value = ProgramInlineDefine.Deserialize(reader, program);
                break;
            default:
                break;
        }
        var parameterName = SerializationUtility.ReadProperty<string>("parameterName", reader);
        result.parameterInfo = methodInfo.GetParameters().FirstOrDefault(val => val.Name == parameterName);
        if(result.parameterInfo == null) {
            Debug.LogError($"Could not find parameter with name '{parameterName}' in method '{methodInfo.Name}'");
        } else {
            result.type = result.parameterInfo.ParameterType;
        }
        if (reader.TokenType != JsonToken.EndObject) { throw new Exception("Expected EndObject"); }
        reader.Read();
        return result;
    }

    public void Serialize(JsonTextWriter writer) {
        writer.WriteStartObject();

        if (type == typeof(List<ProgramFunction>)) {
            writer.WritePropertyName("valueType"); writer.WriteValue(ParameterValueType.FunctionList);

            var functions = value as List<ProgramFunction>;

            writer.WritePropertyName("value");
            writer.WriteStartArray();
            for (int i = 0; i < functions.Count; i++) {
                functions[i].Serialize(writer);
            }
            writer.WriteEndArray();
        } else if (type == typeof(ProgramVariableReference)) {
            writer.WritePropertyName("valueType"); writer.WriteValue(ParameterValueType.Variable);

            var variable = value as ProgramVariableReference;
            writer.WritePropertyName("value");
            variable.Serialize(writer);
        } else {
            var valueType = value?.GetType();
            if (valueType == typeof(ProgramFunction)) {
                writer.WritePropertyName("valueType"); writer.WriteValue(ParameterValueType.Function);

                var function = value as ProgramFunction;
                writer.WritePropertyName("value");
                function.Serialize(writer);
            } else if (valueType == typeof(ProgramVariableReference)) {
                writer.WritePropertyName("valueType"); writer.WriteValue(ParameterValueType.Variable);

                var variable = value as ProgramVariableReference;
                writer.WritePropertyName("value");
                variable.Serialize(writer);
            } else if (valueType == typeof(ProgramInlineDefine)) {
                writer.WritePropertyName("valueType"); writer.WriteValue(ParameterValueType.Inline);

                var inline = value as ProgramInlineDefine;
                writer.WritePropertyName("value");
                inline.Serialize(writer);
            } else { 
                if (value == null) {
                Debug.LogError($"value is null");
                } else if (!value.GetType().IsAssignableFrom(type)) {
                    Debug.LogError($"Something went wrong expected type {type.FullName} but got {value.GetType().FullName}");
                }
            }
        }
        writer.WritePropertyName("parameterName");
        writer.WriteValue(parameterInfo.Name);
        writer.WriteEndObject();

    }

}