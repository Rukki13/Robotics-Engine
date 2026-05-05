using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using TMPro;
using TruOS.Shared;
using TruOS.Shared.Features.AppData;

public class UIProgramVariableReference : UIProgramBlock
{

    public ProgramVariableReference programVariable;
    public TMP_Text name;

    public void Initialize(ProgramVariableReference programVariable)
    {
        this.returnType = programVariable.type;
        this.programVariable = programVariable;
        if (programVariable.variableType == ProgramVariableReference.VariableType.componentField)
        {
            name.text = programVariable.referenceId + "." + programVariable.name;
        }
        else
        {
            name.text = programVariable.name;
        }
    }

    public override object Pack()
    {
        return programVariable;
    }

    public void Unpack(ProgramVariableReference variable)
    {
        Initialize(variable);
    }
}




[Serializable]
public class ProgramVariableReference : ProgramInstruction
{

    public string name;
    public Type type;
    public string typeName;

    public Access Access { get; private set; }
    public VariableType variableType;

    public string referenceId;
    public int order;

    private ProgramVariable variable;

    public enum VariableType
    {
        local,
        global,
        component,
        componentField,
        componentFunction,
        environmentObject,
    }
    public ProgramVariableReference() { }
    public ProgramVariableReference(SerializedComponent component, FieldInfo fieldInfo)
    {
        type = fieldInfo.FieldType;
        typeName = type.FullName;
        var attr = fieldInfo.GetCustomAttribute<ExportVariable>();
        name = component.id + "." + attr.name;
        Access = new Access(attr.read, attr.write);
        referenceId = component.id;
        variableType = VariableType.component;
        order = attr.order;

    }

    public ProgramVariableReference(Type type, string componentName, FieldInfo fieldInfo)
    {
        type = fieldInfo.FieldType;
        typeName = type.FullName;
        var attr = fieldInfo.GetCustomAttribute<ExportVariable>();
        name = componentName + "." + attr.name;
        Access = new Access(attr.read, attr.write);
        referenceId = componentName;
        variableType = VariableType.component;
        order = attr.order;
    }
    public ProgramVariableReference(EnvironmentObject environmentObject)
    {
        type = environmentObject.GetType();
        typeName = type.FullName;
        name = environmentObject.name;
        Access = new Access(true, false);
        referenceId = environmentObject.id;
        variableType = VariableType.environmentObject;
    }
    public ProgramVariableReference(RobotTransform robTrans)
    {
        type = robTrans.GetType();
        typeName = type.FullName;
        name = robTrans.name;
        Access = new Access(true, false);
        referenceId = robTrans.id;
        variableType = VariableType.environmentObject;
    }

    protected override object Execute()
    {
        return GetValue();
    }

    public object GetValue()
    {
        switch (variableType)
        {
            case VariableType.local:
                if (variable == null)
                {
                    List<ProgramInstruction> callstackList;
                    lock (ProgramController.contextLock)
                    {
                        callstackList = context.callStackLookup[Thread.CurrentThread.ManagedThreadId].ToList();
                    }
                    RobotProgram program = null;
                    for (int i = callstackList.Count - 1; i >= 0 && program == null; i--)
                    {
                        program = callstackList[i] as RobotProgram;
                    }
                    variable = program.localVariables.First(val => val.name == name && val.type == type);
                }
                return variable.value;
            case VariableType.global:
                break;
            case VariableType.component:
                break;
            case VariableType.componentField:
                break;
            case VariableType.componentFunction:
                break;
            case VariableType.environmentObject:
                if (type == typeof(RobotTransform))
                {
                    RobotTransform result = null;
                    PlayerLoopActionManager.main.AddPlayerLoopAction(delegate ()
                    {
                        result = EnvironmentManager.main.activeEnvironment.gameObject.GetComponentsInChildren<RobotTransform>().FirstOrDefault(val => val.id == referenceId);
                    }).WaitOne(1000000);
                    return result;
                }
                else
                {
                    return EnvironmentManager.main.activeEnvironment.robotTransform.FindComponentsInChildren(type).FirstOrDefault(val => val.id == referenceId);
                }
            default:
                break;
        }
        return null;
    }
    public void SetValue(object value)
    {
        switch (variableType)
        {
            case VariableType.local:
                if (variable == null)
                {
                    //var callstackList = context.callStackLookup[Thread.CurrentThread.ManagedThreadId].ToList();
                    List<ProgramInstruction> callstackList;
                    lock (ProgramController.contextLock)
                    {
                        callstackList = context.callStackLookup[Thread.CurrentThread.ManagedThreadId].ToList();
                    }
                    RobotProgram program = null;
                    for (int i = callstackList.Count - 1; i >= 0 && program == null; i--)
                    {
                        program = callstackList[i] as RobotProgram;
                    }
                    variable = program.localVariables.First(val => val.name == name && val.type == type);
                }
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
        variable.value = value;
    }
    public static ProgramVariableReference Deserialize(JsonTextReader reader, RobotProgram program)
    {
        var result = new ProgramVariableReference();
        //result.program = program;
        if (reader.TokenType != JsonToken.StartObject) { throw new Exception("Expected StartObject"); }
        reader.Read();
        result.name = SerializationUtility.ReadProperty<string>("name", reader);
        string typeName = SerializationUtility.ReadProperty<string>("type", reader);
        result.type = SerializationUtility.FindType(typeName);

        result.Access = new Access(
            SerializationUtility.ReadProperty<bool>("readable", reader),
            SerializationUtility.ReadProperty<bool>("writeable", reader)
        );
        result.variableType = SerializationUtility.ReadProperty<VariableType>("variableType", reader);
        result.referenceId = SerializationUtility.ReadProperty<string>("referenceId", reader);

        if (reader.TokenType != JsonToken.EndObject) { throw new Exception("Expected EndObject"); }
        reader.Read();
        return result;
    }
    public void Serialize(JsonTextWriter writer)
    {
        writer.WriteStartObject();
        writer.WritePropertyName("name");
        writer.WriteValue(name);
        writer.WritePropertyName("type");
        writer.WriteValue(type.FullName);
        writer.WritePropertyName("writeable");
        writer.WriteValue(Access.Writable);
        writer.WritePropertyName("readable");
        writer.WriteValue(Access.Readable);
        writer.WritePropertyName("variableType");
        writer.WriteValue(variableType);
        writer.WritePropertyName("referenceId");
        writer.WriteValue(referenceId);
        writer.WriteEndObject();
    }
}