using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using Newtonsoft.Json;
using TruOS.Shared;
using UnityEngine;
using UnityEngine.UI;

public class UIProgramBlock : MonoBehaviour
{
    public BlockType blockType;
    public enum BlockType
    {
        ComponentFunction,
        Variable,

    }

    public string guid;

    public string componentName;
    public string methodName;
    public MethodInfo method;
    public Type returnType;

    public TMPro.TMP_Text title;
    public string tooltip;
    public List<UIProgramParameter> uiParameters = new List<UIProgramParameter>();


    public RectTransform parameterHolder;
    public RectTransform functionsHolder;
    public RectTransform deltailHolder;
    public bool active = true;
    
    private void Update() {
        bool executing = false;
        bool currentExecuting = false;
        if (!string.IsNullOrEmpty(guid)) {
            for (int i = 0; i < ProgramEditor.main.connectedRobot.callStacks.Count; i++) {
                if (ProgramEditor.main.connectedRobot.callStacks[i].guids.LastOrDefault() == guid) {
                    currentExecuting = true;
                    break;
                }
                if (ProgramEditor.main.connectedRobot.callStacks[i].guids.Contains(guid)){
                    executing = true;
                    break;
                }
            }

            if (currentExecuting) {
                GetComponent<Image>().color = Color.yellow;
            } else if (executing) {
                GetComponent<Image>().color = new Color(1,1,0.8f,1);
            } else {
                GetComponent<Image>().color = Color.white;
            }
        }
        Color currcol = GetComponent<Image>().color;
        if (active) {
            GetComponent<Image>().color = new Color(currcol.r, currcol.g, currcol.b, 1);
        } else {
            GetComponent<Image>().color = new Color(currcol.r, currcol.g, currcol.b, 0.5f);
        }
    }

    public virtual void Initialize(string componentId, MethodInfo method)
    {
        guid = Guid.NewGuid().ToString();
        this.componentName = componentId;
        this.method = method;
        methodName = method.Name;
        ExportFunction function = method.GetCustomAttribute<ExportFunction>();

        returnType = method.ReturnType;
        title.text = componentId + "." + function.name;//(returnType != null ? $"({returnType.FullName}) " : "") +
        tooltip = function.tooltip;
        ParameterInfo[] parameters = method.GetParameters();

        Depreceated depreceatedAttr = method.GetCustomAttribute<Depreceated>();
        if (depreceatedAttr != null)
        {
            GetComponent<Image>().color = Color.red;
            if (!title.text.StartsWith("[Depreceated]"))
            {
                title.text = "[Depreceated]" + title.text;
            }
        }
        uiParameters.Clear();

        for (int i = 0; i < parameters.Length; i++)
        {
            ParameterInfo parameter = parameters[i];
            ExportParameter attr = parameter.GetCustomAttribute<ExportParameter>();

            bool isFunction = parameter.ParameterType == typeof(List<ProgramFunction>);
            UIProgramParameter uiParameter;
            if (attr != null && attr.detail)
            {
                uiParameter = Instantiate(ProgramEditor.main.parameterPrefab, deltailHolder);
            }
            else
            {
                uiParameter = Instantiate(ProgramEditor.main.parameterPrefab, isFunction ? functionsHolder : parameterHolder);
            }
            uiParameters.Add(uiParameter);

            uiParameter.Initialize(componentName, parameter);
        }
    }
    public void ToggleActive() {
        active = !active;
    }
    public void ShowDetails()
    {
        ProgramEditor.main.detailView.Show(this);
    }
    public void StartDrag()
    {
        ProgramEditor.main.StartDrag(this);
    }

    public bool VerifyDrop(UIProgramParameter target)
    {
        switch (blockType)
        {
            case BlockType.ComponentFunction:
                if (target.isOutParameter)
                {
                    return false;
                }
                if (target.type != typeof(List<ProgramFunction>))
                {
                    if (!target.type.IsAssignableFrom(returnType))
                    {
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


    public virtual object Pack()
    {
        ProgramFunction result = new ProgramFunction();
        result.guid = guid;
        result.name = title.text;
        result.componentName = componentName;
        result.methodName = methodName;
        result.method = method;
        result.guid = guid;
        result.active = active;
        for (int i = 0; i < uiParameters.Count; i++)
        {
            result.parameters.Add(uiParameters[i].Pack());
        }

        return result;
    }

    public virtual void Unpack(ProgramFunction programFunction)
    {
        guid = programFunction.guid;
        title.text = programFunction.name;
        methodName = programFunction.methodName;
        returnType = programFunction.returnType;
        SerializedComponent component = null;
        //
        ////    component = ProgramEditor.main.components.First(val => val.fields.FirstOrDefault(val => val.name == name).serializedValue == programFunction.componentId);
        for (int i = 0; i < ProgramEditor.main.components.Count; i++)
        {
            try
            {
                if (ProgramEditor.main.components[i].fields.FirstOrDefault(val => val.name == nameof(RobotBehaviour.Name)).serializedValue == programFunction.componentName)
                {
                    component = ProgramEditor.main.components[i];
                    break;
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        if (component == null)
        {
            Debug.LogError("Could not find Component with name " + programFunction.componentName);
        }

        method = programFunction.method;
        componentName = programFunction.componentName;
        active = programFunction.active;
        List<ProgramParameter> programParameters = programFunction.parameters;
        ParameterInfo[] parameters = method.GetParameters();

        for (int i = 0; i < parameters.Length; i++)
        {
            ParameterInfo parameter = parameters[i];
            ExportParameter attr = parameter.GetCustomAttribute<ExportParameter>();

            ProgramParameter programParameter = programParameters.FirstOrDefault(val => val.parameterInfo != null && val.parameterInfo.Name == parameter.Name);


            bool isFunctionParameter = programParameter.type == typeof(List<ProgramFunction>);
            UIProgramParameter uiParameter;
            if (attr != null && attr.detail)
            {
                uiParameter = Instantiate(ProgramEditor.main.parameterPrefab, deltailHolder);
            }
            else
            {
                uiParameter = Instantiate(ProgramEditor.main.parameterPrefab, isFunctionParameter ? functionsHolder : parameterHolder);
            }

            uiParameters.Add(uiParameter);

            if (programParameter == null)
            {
                uiParameter.Initialize(componentName, parameter);
            }
            else
            {
                programParameter.parameterInfo = parameter;
                uiParameter.Unpack(componentName, programParameter);
            }

        }

    }
}

[Serializable]
public class ProgramFunction : ProgramInstruction
{
    public RobotProgram program;
    public string name;
    public List<ProgramParameter> parameters = new List<ProgramParameter>();
    public string componentName;
    public string methodName;
    public Type returnType;
    public MethodInfo method;
    public RobotBehaviour targetComponent;
    public bool active = true;
    //public IEnumerator Execute() {
    //
    //    //find component
    //    var components = program.configuration.GetComponentsInChildren<RobotBehaviour>();
    //    targetComponent = components.FirstOrDefault(val => val.name == componentName);
    //
    //    //find method
    //    method = targetComponent.GetType().GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance);
    //
    //    //Evaluate parameters
    //    object[] parameterValues = new object[parameters.Count];
    //    for (int i = 0; i < parameters.Count; i++) {
    //        object parameterValue = null;
    //        var parameter = parameters[i];
    //
    //        var parameterValueHandle = new ReturnValueHandle();
    //        yield return RobotProgram.EvaluateCustomCoroutine(parameter.Evaluate(), parameterValueHandle);
    //
    //        parameterValues[i] = parameterValueHandle.value;
    //    }
    //
    //    //Get enumerator
    //    IEnumerator itterator = method.Invoke(component, parameterValues) as IEnumerator;
    //
    //    //Execute
    //    var returnValueHandle = new ReturnValueHandle();
    //    yield return RobotProgram.EvaluateCustomCoroutine(itterator, returnValueHandle);
    //
    //
    //    //Set return value
    //    yield return returnValueHandle.value;
    //}

    


    protected override object Execute()
    {
        if (!active) {
            if(returnType.IsValueType && returnType != typeof(void)) {
                return Activator.CreateInstance(returnType);
            } else {
                return null;
            }
        }
        // PAUSE HERE
        ProgramController.WaitPause();

        //Find Component
        if (targetComponent == null)
        {
            RobotBehaviour[] components = context.configuration.robotTransform.FindComponentsInChildren<RobotBehaviour>();
            targetComponent = components.FirstOrDefault(val => val.Name == componentName);

            if (targetComponent == null)
            {
                throw new Exception($"Could not find RobotComponent with name '{componentName}'!");
            }
        }


        //Find method
        if (method == null)
        {
            method = targetComponent.GetType().GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance);
            if (method == null)
            {
                throw new Exception($"Could not find Method with name '{methodName}' in type '{targetComponent.GetType().Name}' with name '{componentName}'!");
            }
        }


        //Evaluate parameters
        object[] parameterValues = new object[parameters.Count];
        for (int i = 0; i < parameters.Count; i++)
        {
            parameterValues[i] = parameters[i].ExecuteInstruction();
        }

        // Debug.Log($"Executing: {name} ({string.Join(" ", parameterValues)})");

        //Execute

        if (!string.IsNullOrEmpty(context.programFunctionGuid)) {
            if (context.programFunctionGuid == guid) {
                context.programFunctionGuid = "";
                return method.Invoke(targetComponent, parameterValues);
            }else if (parameters.Any(val => val.type == typeof(List<ProgramFunction>))){
                return method.Invoke(targetComponent, parameterValues);
            } else {
                if (returnType.IsValueType && returnType != typeof(void)) {
                    return Activator.CreateInstance(returnType);
                } else {
                    return null;
                }
            }
        } else {
            return method.Invoke(targetComponent, parameterValues);
        }

    }


    public static ProgramFunction Deserialize(JsonTextReader reader, RobotProgram program)
    {
        ProgramFunction result = new ProgramFunction();
        result.program = program;

        if (reader.TokenType != JsonToken.StartObject) { throw new Exception("Expected StartObject"); }
        reader.Read();

        result.name = SerializationUtility.ReadProperty<string>("name", reader);
        if (SerializationUtility.TryReadReadPropertyName("guid", reader)) {
            result.guid = SerializationUtility.ReadProperty<string>("guid", reader);
        } else {
            result.guid = Guid.NewGuid().ToString();
        }
        if (SerializationUtility.TryReadReadPropertyName("active", reader)) {
            result.active = SerializationUtility.ReadProperty<bool>("active", reader);
        } else {
            result.active = true;
        }
        result.componentName = SerializationUtility.ReadProperty<string>("componentName", reader);
        Type declaringType = SerializationUtility.FindType(SerializationUtility.ReadProperty<string>("declaringType", reader));
        result.methodName = SerializationUtility.ReadProperty<string>("methodName", reader);
        try {
            result.method = declaringType.GetMethod(result.methodName);
        }catch(Exception e) {
            Debug.LogError("Problem with method " + result.methodName + " of " + declaringType.Name);
            throw e;
        }
        result.returnType = result.method.ReturnType;
        SerializationUtility.ReadArray("parameters", reader, () =>
        {
            result.parameters.Add(ProgramParameter.Deserialize(reader, result.method, program));
        });

        if (reader.TokenType != JsonToken.EndObject) { throw new Exception("Expected EndObject"); }
        reader.Read();
        return result;
    }

    public void Serialize(JsonTextWriter writer)
    {
        writer.WriteStartObject();
        writer.WritePropertyName("name");
        writer.WriteValue(name);
        writer.WritePropertyName("guid");
        writer.WriteValue(guid);
        writer.WritePropertyName("active");
        writer.WriteValue(active);
        writer.WritePropertyName("componentName");
        writer.WriteValue(componentName);
        writer.WritePropertyName("declaringType");
        writer.WriteValue(method.DeclaringType.FullName);
        writer.WritePropertyName("methodName");
        writer.WriteValue(method.Name);

        writer.WritePropertyName("parameters");
        writer.WriteStartArray();
        for (int i = 0; i < parameters.Count; i++)
        {
            parameters[i].Serialize(writer);
        }
        writer.WriteEndArray();
        writer.WriteEndObject();

    }

}