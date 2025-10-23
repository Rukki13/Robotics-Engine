using Newtonsoft.Json.Linq;
using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using Newtonsoft.Json;
using System.ComponentModel;
using System.Security.Cryptography;

public class UIProgramBlockInlineDefine : UIProgramBlock {

    public FieldInfo field;
    public void Initialize(string name, Type type, FieldInfo field = null, object value = null) {
        this.field = field;
        this.returnType = type;
        title.text = name;
        if (type == typeof(float)) {
            Instantiate(UIPrefabs.main.floatField, parameterHolder).text = value != null ? value.ToString() : "";
        } else if (type == typeof(int)) {
            Instantiate(UIPrefabs.main.intField, parameterHolder).text = value != null ? value.ToString() : "";
        } else if (type == typeof(bool)) {
            Instantiate(UIPrefabs.main.boolField, parameterHolder).isOn = value != null && value.GetType() == typeof(bool) ? (bool)value : true;
        } else if (type == typeof(string)) {
            Instantiate(UIPrefabs.main.stringField, parameterHolder).text = value != null ? value.ToString() : "";
        } else if (typeof(EnvironmentObject).IsAssignableFrom(type)) {
            Instantiate(UIPrefabs.main.defaultEnvironmentObject, parameterHolder);
        } else if (typeof(RobotTransform).IsAssignableFrom(type)) {
            Instantiate(UIPrefabs.main.defaultEnvironmentObject, parameterHolder);
        } else if (type != null && type.IsEnum) {
            Instantiate(UIPrefabs.main.enumField, parameterHolder).Initialize(returnType);
        } else {
            if (type != typeof(List<ProgramFunction>)) {
                var fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public);
                for (int i = 0; i < fields.Length; i++) {
                    var inlineDefine = Instantiate(ProgramEditor.main.inlineDefinePrefab, parameterHolder);
                    inlineDefine.Initialize(fields[i].Name, fields[i].FieldType, fields[i], value != null ? fields[i].GetValue(value) : null);
                }
            }
        }
    }

    public override object Pack() {
        var inlineDefine = new ProgramInlineDefine();

        inlineDefine.fieldInfo = field;
        inlineDefine.type = returnType;

        if (returnType == typeof(float)) {
            if(float.TryParse(parameterHolder.GetChild(0).GetComponent<TMPro.TMP_InputField>().text, out float val)) { inlineDefine.value = val; } else { inlineDefine.value = 0; }
        } else if (returnType == typeof(int)) {
            if(int.TryParse(parameterHolder.GetChild(0).GetComponent<TMPro.TMP_InputField>().text, out int val)) { inlineDefine.value = val; } else { inlineDefine.value = 0; }
        } else if (returnType == typeof(bool)) {
            inlineDefine.value = parameterHolder.GetChild(0).GetComponent<Toggle>().isOn;
        } else if (returnType == typeof(string)) {
            inlineDefine.value = parameterHolder.GetChild(0).GetComponent<TMPro.TMP_InputField>().text;
        } else if (typeof(EnvironmentObject).IsAssignableFrom(returnType)) {
            inlineDefine.value = null;
        } else if (returnType.IsEnum) {
            inlineDefine.value = parameterHolder.GetChild(0).GetComponent<EnumDropdown>().GetValue();
        } else {
            if (returnType != typeof(List<ProgramFunction>)) {
                for (int i = 0; i < parameterHolder.childCount; i++) {
                    inlineDefine.children.Add(parameterHolder.GetChild(i).GetComponent<UIProgramBlockInlineDefine>().Pack() as ProgramInlineDefine);
                }
            }
        }
        return inlineDefine;
    }


    public object GetValue() {
        if (returnType == typeof(float)) {
            if (float.TryParse(parameterHolder.GetChild(0).GetComponent<TMPro.TMP_InputField>().text, out float val)) { return val; } else { return 0; }
        } else if (returnType == typeof(int)) {
            if (int.TryParse(parameterHolder.GetChild(0).GetComponent<TMPro.TMP_InputField>().text, out int val)) { return val; } else { return 0; }
        } else if (returnType == typeof(bool)) {
            return parameterHolder.GetChild(0).GetComponent<Toggle>().isOn;
        } else if (returnType == typeof(string)) {
            return parameterHolder.GetChild(0).GetComponent<TMPro.TMP_InputField>().text;
        } else if (typeof(EnvironmentObject).IsAssignableFrom(returnType)) {
            return null;
        } else if (returnType.IsEnum) {
            return parameterHolder.GetChild(0).GetComponent<EnumDropdown>().GetValue();
        } else {
            if (returnType != typeof(List<ProgramFunction>)) {
                //for (int i = 0; i < parameterHolder.childCount; i++) {
                //    inlineDefine.children.Add(parameterHolder.GetChild(i).GetComponent<UIProgramBlockInlineDefine>().Pack() as ProgramInlineDefine);
                //}
            }
        }
        return null;
    }

    public void Unpack(ProgramInlineDefine inlineDefine) {
        field = inlineDefine.fieldInfo;
        returnType = inlineDefine.type;
        title.text = inlineDefine.fieldInfo != null ? inlineDefine.fieldInfo.Name : "";

        var value = inlineDefine.value;
        if (value != null && value.GetType() == typeof(ProgramVariableReference)) {
            Instantiate(ProgramEditor.main.variablePrefab, parameterHolder).Unpack(inlineDefine.value as ProgramVariableReference);
        } else {
            if (returnType == typeof(float)) {
                Instantiate(UIPrefabs.main.floatField, parameterHolder).text = (value == null ? 0 : value).ToString();
            } else if (returnType == typeof(int)) {
                Instantiate(UIPrefabs.main.intField, parameterHolder).text = (value == null ? 0 : value).ToString();
            } else if (returnType == typeof(bool)) {
                Instantiate(UIPrefabs.main.boolField, parameterHolder).isOn = (value == null ? false : (bool)value);
            } else if (returnType == typeof(string)) {
                Instantiate(UIPrefabs.main.stringField, parameterHolder).text = (string)inlineDefine.value;
            } else if (typeof(EnvironmentObject).IsAssignableFrom(returnType)) {
                Instantiate(UIPrefabs.main.defaultEnvironmentObject, parameterHolder);
            } else if (returnType.IsEnum) {
                var enumField = Instantiate(UIPrefabs.main.enumField, parameterHolder);
                enumField.Initialize(typeof(LogicController.ComparisonType)); 
                enumField.SetValue(value);
            } else {
                if (returnType != typeof(List<ProgramFunction>)) {

                    var fields = returnType.GetFields(BindingFlags.Instance | BindingFlags.Public);
                    
                    for (int i = 0; i < fields.Length; i++) {
                        var currentField = fields[i];
                        var child = inlineDefine.children.FirstOrDefault(val => val.fieldInfo.Name == currentField.Name);
                        var newInline = Instantiate(ProgramEditor.main.inlineDefinePrefab, parameterHolder);

                        if (child == null) {
                            newInline.Initialize(currentField.Name, currentField.FieldType, currentField);
                        } else {
                            newInline.Unpack(child);
                        }

                        //var inlineDefine = Instantiate(ProgramEditor.main.inlineDefinePrefab, parameterHolder);
                        //inlineDefine.Unpack(fields[i].Name, fields[i].FieldType, fields[i].GetValue(value), fields[i]);
                    }
                }
            }
        }
    }
}
public class ProgramInlineDefine : ProgramInstruction{
    public RobotProgram program;
    public Type type;
    public object value;
    public FieldInfo fieldInfo;
    public List<ProgramInlineDefine> children = new List<ProgramInlineDefine>();

    protected override object Execute() {
        if (type == typeof(int)) {
            return (int)value;
        } else {
            return value;
        }
    }


    public static ProgramInlineDefine Deserialize(JsonTextReader reader, RobotProgram program) {
        var result = new ProgramInlineDefine();
        result.program = program;
        if (reader.TokenType != JsonToken.StartObject) { throw new Exception("Expected StartObject"); }
        reader.Read();
        string typename = SerializationUtility.ReadProperty<string>("type", reader);
        result.type = SerializationUtility.FindType(typename);
       
        string fieldDeclaringType = SerializationUtility.ReadProperty<string>("fieldDeclaringType", reader);
        string fieldName = SerializationUtility.ReadProperty<string>("fieldName", reader);

        if(!string.IsNullOrEmpty(fieldDeclaringType)) {
            try {
                var declaringType = SerializationUtility.FindType(fieldDeclaringType);
                result.fieldInfo = declaringType.GetField(fieldName);
                result.type = result.fieldInfo.FieldType;
            }catch(Exception e) {
                Debug.LogException(e);
            }
        }
        if (SerializationUtility.TryReadReadPropertyName("children", reader)) {



            SerializationUtility.ReadArray("children", reader, () => {
               result.children.Add(ProgramInlineDefine.Deserialize(reader, program));
            });


            result.value = Activator.CreateInstance(result.type);
            for (int i = 0; i < result.children.Count; i++) {
                result.children[i].fieldInfo.SetValue(result.value, result.children[i].value);
            }

        } else {
            result.value = SerializationUtility.ReadProperty("value", result.type, reader);
            try {

                if (result.type == typeof(int)) {
                    result.value = (int)(long)result.value;
                } else if (result.type == typeof(float)) {
                    if(result.value.GetType() == typeof(long)) {
                        result.value = (float)(long)result.value;
                    } else {
                        result.value = (float)(double)result.value;
                    }
                }
                //if(result.type == null) {
                //    result.type = result.value?.GetType();
                //}
            }catch(Exception e) {
                Debug.LogError($"Could not parse Property Value: ({(result.value != null ? result.value.GetType().Name : null)}) {result.value} as Type {result.type.Name}");

                throw;
            }
        }


        if (reader.TokenType != JsonToken.EndObject) { throw new Exception("Expected EndObject"); }
        reader.Read();
        return result;
    }
    public void Serialize(JsonTextWriter writer) {
        writer.WriteStartObject();
        writer.WritePropertyName("type");
        writer.WriteValue(type.FullName);

        writer.WritePropertyName("fieldDeclaringType");
        writer.WriteValue(fieldInfo?.DeclaringType.FullName);
        writer.WritePropertyName("fieldName");
        writer.WriteValue(fieldInfo?.Name);

        if (children.Count > 0) {
            writer.WritePropertyName("children");
            writer.WriteStartArray();
            for (int i = 0; i < children.Count; i++) {
                children[i].Serialize(writer);
            }
            writer.WriteEndArray();
        } else {
            writer.WritePropertyName("value");
            writer.WriteValue(value);
        }
        writer.WriteEndObject();

    }
}