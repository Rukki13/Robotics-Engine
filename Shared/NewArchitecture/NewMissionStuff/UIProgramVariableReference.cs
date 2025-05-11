using Newtonsoft.Json;
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using TMPro;

public class UIProgramVariableReference : UIProgramBlock {

    public ProgramVariableReference programVariable;
    public TMP_Text name;

    public void Initialize(ProgramVariableReference programVariable) {
        this.returnType = programVariable.type;
        this.programVariable = programVariable;
        if(programVariable.variableType == ProgramVariableReference.VariableType.componentField) {
            name.text = programVariable.referenceId + "." + programVariable.name;
        } else {
            name.text = programVariable.name;
        }
    }

    public override object Pack() {
        return programVariable;
    }

    public void Unpack(ProgramVariableReference variable) {
        Initialize(variable);
    }
}




[Serializable]
public class ProgramVariableReference {
    public RobotProgram program;

    public string name;
    public Type type;
    public string typeName;

    public bool writeable = true;
    public bool readable = true;
    public VariableType variableType;

    public string referenceId;
    public int order;
    public enum VariableType {
        local,
        global,
        component,
        componentField,
        componentFunction,
        environmentObject,
    }
    public ProgramVariableReference() { }
    public ProgramVariableReference(SerializedComponent component, FieldInfo fieldInfo) {
        type = fieldInfo.FieldType;
        typeName = type.FullName;
        var attr = fieldInfo.GetCustomAttribute<ExportVariable>();
        name = component.id + "." + attr.name;
        readable = attr.read;
        writeable = attr.write;
        referenceId = component.id;
        variableType = VariableType.component;
        order = attr.order;

    }

    public ProgramVariableReference(Type type, string componentName, FieldInfo fieldInfo) {
        type = fieldInfo.FieldType;
        typeName = type.FullName;
        var attr = fieldInfo.GetCustomAttribute<ExportVariable>();
        name = componentName + "." + attr.name;
        readable = attr.read;
        writeable = attr.write;
        referenceId = componentName;
        variableType = VariableType.component;
        order = attr.order;

    }

    public IEnumerator GetValue() {
        switch (variableType) {
            case VariableType.local:
                yield return program.localVariables.First(val => val.name == name && val.type == type).value;
                break;
            case VariableType.global:
                break;
            case VariableType.component:
                break;
            case VariableType.componentField:
                break;
            case VariableType.componentFunction:
                break;
            case VariableType.environmentObject:
                break;
            default:
                break;
        }
    }
    public IEnumerator SetValue(object value) {
        switch (variableType) {
            case VariableType.local:
                program.localVariables.First(val => val.name == name && val.type == type).value = value;
                yield return null;
                break;
            case VariableType.global:
                break;
            case VariableType.component:
                break;
            case VariableType.componentField:
                break;
            case VariableType.componentFunction:
                break;
            case VariableType.environmentObject:
                break;
            default:
                break;
        }
    }
    public static ProgramVariableReference Deserialize(JsonTextReader reader, RobotProgram program) {
        var result = new ProgramVariableReference();
        result.program = program;
        if (reader.TokenType != JsonToken.StartObject) { throw new Exception("Expected StartObject"); }
        reader.Read();
        result.name = SerializationUtility.ReadProperty<string>("name",reader);
        string typeName = SerializationUtility.ReadProperty<string>("type", reader); 
        result.type = SerializationUtility.FindType(typeName);
       
        result.writeable = SerializationUtility.ReadProperty<bool>("writeable", reader);
        result.readable = SerializationUtility.ReadProperty<bool>("readable", reader);
        result.variableType = SerializationUtility.ReadProperty<VariableType>("variableType", reader);
        result.referenceId = SerializationUtility.ReadProperty<string>("referenceId", reader);

        if (reader.TokenType != JsonToken.EndObject) { throw new Exception("Expected EndObject"); }
        reader.Read();
        return result;
    }
    public void Serialize(JsonTextWriter writer) {
        writer.WriteStartObject();
        writer.WritePropertyName("name");
        writer.WriteValue(name);
        writer.WritePropertyName("type");
        writer.WriteValue(type.FullName);
        writer.WritePropertyName("writeable");
        writer.WriteValue(writeable);
        writer.WritePropertyName("readable");
        writer.WriteValue(readable);
        writer.WritePropertyName("variableType");
        writer.WriteValue(variableType);
        writer.WritePropertyName("referenceId");
        writer.WriteValue(referenceId);
        writer.WriteEndObject();

    }
}