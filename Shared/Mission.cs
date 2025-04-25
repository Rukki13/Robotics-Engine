using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using Newtonsoft.Json;
using System.Reflection;
using UnityEngine.Networking;
using System.Linq;
using TMPro;
using UnityEngine.UI;
using Newtonsoft.Json.Linq;

public class VDA5050Able : Attribute {
    public VDA5050Able() {
    }
}
public enum NavigationStatus {
    None,
    Planning,
    Navigating,
    NoPathFound,
}


public enum MissionStatus {
    Unknown,
    Queued,
    Assigning,
    Assigned,
    Executing,
    Paused,
    Error,


    _________THRESHOLD_ISDONE_________ = 9000,
    Success = 9001,
    Aborted = 9002,
    Failed = 9003,
    Lost = 9004,

} 

public class CoroutineReturnValue<T> {
    public T value;
}
[System.Serializable]
public class MissionError {
    public string message;
    public List<string> callStack;
}

public class StatusScope : IDisposable {
    public Mission context;

    public StatusScope(Mission context, string statusText) {
        this.context = context;
        context.PushSatus(statusText);
    }

    public void Dispose() {
        context.PopStatus();
    }
}

[System.Serializable]
public class Mission {
    public string name;
    public List<string> modules = new List<string>();
    public List<MissionCommand> commiands = new List<MissionCommand>();
    public List<MissionCommand> callStack = new List<MissionCommand>();
    public bool executing { get { return _executing; } }
    private bool _executing;
    private bool _done = false;
    public bool done { get { return _done; }  }
    public bool returnCalled;

    public Stack<string> status = new Stack<string>();

    public void PushSatus(string statusText) {
        lock (status) {
            status.Push(statusText);
        }
    }
    public void ChangeStatus(string statusText) {
        lock (status) {
            status.Pop();
            status.Push(statusText);
        }
    }
    public void PopStatus() {
        lock (status) {
            status.Pop();
        }
    }

    public StatusScope EnterStatusScope(string statusText) {
        return new StatusScope(this, statusText);
    }



    public MissionError error;
#if ROBOT
    public IEnumerator Execute() {
        MissionManager.main.LogEvent("Start mission " + name);
        _executing = true;
        for (int i = 0; i < commiands.Count; i++) {
            yield return commiands[i].Execute(this);
            if (returnCalled) { returnCalled = false; break; }
        }
        _executing = false;
        _done = true;
        MissionManager.main.LogEvent("Mission " + name + " is done");
        Debug.Log("Mission " + name + " is done");
    }
    public void ResetError() {
        MissionManager.main.LogEvent("Mission " + name + " Reset Error " + (error != null ? error.message : "?"));
        error = null;
    }
    public IEnumerator WaitForErrorResolve(string message) {
        MissionManager.main.LogEvent("Mission " + name + " Wait for error resolve '" + message + "'");
        error = new MissionError() { message = message, callStack = callStack.Select(val => val.GetType() + "|" + val.guid.ToString()).ToList() };
        while(error != null && error.message != "") {
            yield return new WaitForEndOfFrame();
        }
    }

#endif

    public string Serialize() {
        using (System.IO.TextWriter twriter = new System.IO.StringWriter()) {
            using (JsonTextWriter writer = new JsonTextWriter(twriter)) {
                writer.WriteStartObject();
                writer.WritePropertyName("modules");
                writer.WriteValue(string.Join(",", modules));
                writer.WritePropertyName("name");
                writer.WriteValue(name);
                writer.WritePropertyName("commards");
                writer.WriteStartArray();
                for (int i = 0; i < commiands.Count; i++) {
                    commiands[i].Serialize(writer);
                }
                writer.WriteEndArray();
                
                writer.WriteEndObject();
            }
            return twriter.ToString();
        }
    }

    public static Mission Deserialize(string s) {
        Debug.Log(s);
        Mission mission = new Mission();
        using (System.IO.TextReader treader = new System.IO.StringReader(s)) {
            using (JsonTextReader reader = new JsonTextReader(treader)) {
                reader.Read();
                if(reader.TokenType == JsonToken.StartObject) {
                    reader.Read();
                    while (reader.TokenType != JsonToken.EndObject && reader.TokenType != JsonToken.None) {
                        if (reader.TokenType == JsonToken.PropertyName) {
                            switch (reader.Value) {
                                case "name":
                                    reader.Read();
                                    mission.name = reader.Value as string;
                                    break;
                                case "modules":
                                    reader.Read();
                                    mission.modules = (reader.Value as string).Split(",", StringSplitOptions.RemoveEmptyEntries).ToList();
                                    break;
                                case "commards":
                                    reader.Read();
                                    if (reader.TokenType == JsonToken.StartArray) {
                                        reader.Read();
                                        while (reader.TokenType != JsonToken.EndArray && reader.TokenType != JsonToken.None) {
                                            mission.commiands.Add(MissionCommand.Deserialize(reader));
                                            reader.Read();
                                        }
                                    } else {
                                        Debug.Log("42");
                                    }

                                    break;
                            }
                        } else {
                            Debug.LogError("Failed to parse Program json toiken");
                        }
                        reader.Read();
                    }
                }
            }
        }
        return mission;
    }
}

public class CommandCathegory : Attribute {
    public string cathegory;

    public CommandCathegory(string cathegory) {
        this.cathegory = cathegory;
    }
}

[System.Serializable]
public abstract class MissionCommand {
#if UI
    [NonSerializedAttribute]
    public MissionUIBlock uiBlock;
#endif

    public MissionCommand() { }
    [NonSerializedAttribute]
    public Guid guid = Guid.NewGuid();
    [NonSerializedAttribute]
    public string modulleId;


#if ROBOT
    public IEnumerator Execute(Mission context) {
        context.callStack.Add(this);
        Debug.Log($"start execute '{this.GetType().Name}'");
        yield return ExecuteSelf(context);
        context.callStack.Remove(this);
        Debug.Log($"done execute '{this.GetType().Name}'");
    }
    protected abstract IEnumerator ExecuteSelf(Mission context);

#endif
    public void Serialize(JsonTextWriter writer) {
        writer.WriteStartObject();
        writer.WritePropertyName("type");
        writer.WriteValue(this.GetType().FullName);
        writer.WritePropertyName("guid");
        writer.WriteValue(guid.ToString());
        writer.WritePropertyName("modulleId");
        writer.WriteValue(modulleId);
        var fields = this.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance).Where(val => val.GetCustomAttribute<SerializeParameter>() != null && (val.FieldType == typeof(string) || val.FieldType.GetMethod("Parse", new Type[] { typeof(string) }) != null)).ToArray();
        for (int i = 0; i < fields.Length; i++) {
            var field = fields[i];
            writer.WritePropertyName(field.GetCustomAttribute<SerializeParameter>().index.ToString());
            writer.WriteValue(field.GetValue(this)?.ToString());
        }
        SerializeContent(writer);
        writer.WriteEndObject();
    }

    protected virtual void SerializeContent(JsonTextWriter writer) {
        
    }





    public static MissionCommand Deserialize(JsonReader reader) {
        MissionCommand cmd = null;
        if (reader.TokenType == JsonToken.StartObject) {
            reader.Read();

            if (reader.TokenType == JsonToken.PropertyName) {
                if (reader.Value as string == "type") {
                    reader.Read();
                    cmd = Activator.CreateInstance(typeof(MissionCommand).Assembly.GetType(reader.Value as string)) as MissionCommand;
                    reader.Read();

                    while (reader.TokenType != JsonToken.EndObject && reader.TokenType != JsonToken.None) {
                        if (reader.TokenType == JsonToken.PropertyName) {

                            if (reader.Value as string == "guid") {
                                reader.Read();
                                cmd.guid = Guid.Parse(reader.Value as string);
                            } else if(reader.Value as string == "modulleId") {
                                reader.Read();
                                cmd.modulleId = reader.Value as string;
                            } else if (byte.TryParse(reader.Value.ToString(), out byte id)) {
                                reader.Read();
                                var field = cmd.GetType().GetFields().Where(val => val.GetCustomAttribute<SerializeParameter>() != null).First(val => val.GetCustomAttribute<SerializeParameter>().index == id);
                                var value = field.FieldType == typeof(string) ? reader.Value : field.FieldType.GetMethod("Parse", new Type[] { typeof(string) }).Invoke(null, new object[] { reader.Value.ToString() });
                                field.SetValue(cmd, value);
                            } else {
                                cmd.DeserializeContent(reader);
                            }

                        } else {
                            Debug.LogError("Ohnio");
                        }
                        reader.Read();
                    }
                    

                } else {
                    Debug.LogError("Cant get type of missioncomandre");
                }




            } else {
                Debug.LogError("Failed to parse Missioncmd json toiken");
            }
          
        }
        return cmd;
    }

    protected virtual void DeserializeContent(JsonReader reader) {
       
    }
#if UI

    public virtual void Compile() {
        var fields = this.GetType().GetFields().Where(val => val.GetCustomAttribute(typeof(BlockParameter)) != null).ToArray();
        for (int i = 0; i < fields.Length; i++) {
            var field = fields[i];
            BlockParameter parameter = field.GetCustomAttribute<BlockParameter>();


            switch (parameter.type) {
                case BlockParameterType.Text:
                    field.SetValue(this, uiBlock.GetTextField(parameter.name));
                    break;
                case BlockParameterType.Int:
                    field.SetValue(this, uiBlock.GetIntField(parameter.name));
                    break;
                case BlockParameterType.Float:
                    field.SetValue(this, uiBlock.GetFloatField(parameter.name));
                    break;
                case BlockParameterType.Slider:
                    field.SetValue(this, uiBlock.GetSliderField(parameter.name));
                    break;
                case BlockParameterType.Toggle:
                    field.SetValue(this, uiBlock.GetToggleField(parameter.name));
                    break;
                case BlockParameterType.Dropdown:
                    //field.SetValue(this, uiBlock.GetDropdownField(parameter.name));
                    break;
                default:
                    break;
            }
        }
        
    }

    public virtual void Decompile() {
        var fields = this.GetType().GetFields().Where(val => val.GetCustomAttribute(typeof(BlockParameter)) != null).ToArray();
        for (int i = 0; i < fields.Length; i++) {
            var field = fields[i];
            BlockParameter parameter = field.GetCustomAttribute<BlockParameter>();
            switch (parameter.type) {
                case BlockParameterType.Text:
                    uiBlock.AddTextField(parameter.name, (string)field.GetValue(this));
                    break;
                case BlockParameterType.Int:
                    uiBlock.AddFloatField(parameter.name, (int)field.GetValue(this));
                    break;
                case BlockParameterType.Float:
                    uiBlock.AddFloatField(parameter.name, (float)field.GetValue(this));
                    break;
                case BlockParameterType.Slider:
                    uiBlock.AddSliderField(parameter.name, (float)field.GetValue(this));
                    break;
                case BlockParameterType.Dropdown:
                    //uiBlock.AddDrowdownField(parameter.name, (float)field.GetValue(this));
                    break;
                case BlockParameterType.Toggle:
                    uiBlock.AddToggleField(parameter.name, (bool)field.GetValue(this));

                    break;
                default:
                    break;
            }
        }
    }

#endif
}

public enum CompareOperator {
    Equal,
    Smaller,
    Bigger,
    SmallerEqual,
    BiggerEqual,
    NotEqual
}
[System.Serializable]
public class Condition {
    public string compareVariable;
    

    public CompareOperator compareOperator;
    

    public string compareValue;

    public bool useOtherVariable;
    public string otherVariableName = "";

    public Condition() {

    }

    private bool isTrue = false;
    public IEnumerator Execute(Mission context) {
#if ROBOT
        string val = "";

        bool success = false;
        while (!success) {
            switch (compareVariable) {
                case "Battery":
                    val = AgvModule.main.realtimeInfo.batteryPercentage.ToString();
                    success = true;
                    break;
                case "Time":
                    val =  DateTime.Now.TimeOfDay.TotalHours.ToString();
                    success = true;
                    break;
                default:
                    //using (UnityWebRequest webRequest = UnityWebRequest.Get($"http://{AgvServer.main.fleetIp}/GetVariable?name={compareVariable}")) {
                    //    yield return webRequest.SendWebRequest();
                    //    switch (webRequest.result) {
                    //        case UnityWebRequest.Result.ConnectionError:
                    //        case UnityWebRequest.Result.DataProcessingError:
                    //        case UnityWebRequest.Result.ProtocolError:
                    //            //yield return context.WaitForErrorResolve("Connectionerror to Server(" + AgvServer.main.fleetIp + ")! " + webRequest.error);
                    //            yield return new WaitForEndOfFrame();
                    //
                    //            Debug.LogError("Could not reach fleet server at " + AgvServer.main.fleetIp);
                    //            break;
                    //        case UnityWebRequest.Result.Success:
                    //            var variable = JsonUtility.FromJson<HttpResponse<Variable>>(webRequest.downloadHandler.text).result;
                    //
                    //            if (!String.IsNullOrWhiteSpace(variable.name)) {
                    //                success = true;
                    //                val = variable.value;
                    //            } else {
                    //                yield return context.WaitForErrorResolve($"The variable '{compareVariable}' does not exist");
                    //            }
                    //
                    //            break;
                    //    }
                    //}
                    var variable1 = MissionManager.main.GetVariable(compareVariable);
                    if (variable1 == null) {
                        yield return context.WaitForErrorResolve($"The variable '{compareVariable}' does not exist");
                    } else {
                        val = variable1.value;
                        success = true;
                    }
                    break;
            }
            
        }
        if (useOtherVariable) {
            success = false;
            while (!success) {
                switch (otherVariableName) {
                    case "Battery":
                        compareValue = AgvModule.main.realtimeInfo.batteryPercentage.ToString();
                        success = true;
                        break;
                    case "Time":
                        compareValue = DateTime.Now.TimeOfDay.TotalHours.ToString();
                        success = true;
                        break;
                    default:
                        //using (UnityWebRequest webRequest = UnityWebRequest.Get($"http://{AgvServer.main.fleetIp}/GetVariable?name={otherVariableName}")) {
                        //    yield return webRequest.SendWebRequest();
                        //    switch (webRequest.result) {
                        //        case UnityWebRequest.Result.ConnectionError:
                        //        case UnityWebRequest.Result.DataProcessingError:
                        //        case UnityWebRequest.Result.ProtocolError:
                        //            //yield return context.WaitForErrorResolve("Connectionerror to Server(" + AgvServer.main.fleetIp + ")! " + webRequest.error);
                        //            yield return new WaitForEndOfFrame();
                        //
                        //            Debug.LogError("Could not reach fleet server at " + AgvServer.main.fleetIp);
                        //            break;
                        //        case UnityWebRequest.Result.Success:
                        //            var variable = JsonUtility.FromJson<HttpResponse<Variable>>(webRequest.downloadHandler.text).result;
                        //
                        //            if (!String.IsNullOrWhiteSpace(variable.name)) {
                        //                success = true;
                        //                compareValue = variable.value;
                        //            } else {
                        //                yield return context.WaitForErrorResolve($"The variable '{otherVariableName}' does not exist");
                        //            }
                        //
                        //            break;
                        //    }
                        //}
                        var variable1 = MissionManager.main.GetVariable(compareVariable);
                        if (variable1 == null) {
                            yield return context.WaitForErrorResolve($"The variable '{compareVariable}' does not exist");
                        } else {
                            compareValue = variable1.value;
                            success = true;
                        }
                        break;
                }

            }
        }


        float valFloat;
        float compareValueFloat;
        switch (compareOperator) {
            case CompareOperator.Equal:
                if (float.TryParse(val, out valFloat) && float.TryParse(compareValue, out compareValueFloat)) {
                    isTrue = valFloat == compareValueFloat;
                } else {
                    isTrue = val == compareValue;
                }
                break;
            case CompareOperator.Smaller:
                if (float.TryParse(val, out valFloat) && float.TryParse(compareValue, out compareValueFloat)) {
                    isTrue = valFloat < compareValueFloat;
                } else {
                    isTrue = val.Length < compareValue.Length;
                }
                break;
            case CompareOperator.Bigger:
                if (float.TryParse(val, out valFloat) && float.TryParse(compareValue, out compareValueFloat)) {
                    isTrue = valFloat > compareValueFloat;
                } else {
                    isTrue = val.Length > compareValue.Length;
                }
                break;
            case CompareOperator.SmallerEqual:
                if (float.TryParse(val, out valFloat) && float.TryParse(compareValue, out compareValueFloat)) {
                    isTrue = valFloat <= compareValueFloat;
                } else {
                    isTrue = val.Length <= compareValue.Length;
                }
                break;
            case CompareOperator.BiggerEqual:
                if (float.TryParse(val, out valFloat) && float.TryParse(compareValue, out compareValueFloat)) {
                    isTrue = valFloat >= compareValueFloat;
                } else {
                    isTrue = val.Length >= compareValue.Length;
                }
                break;
            case CompareOperator.NotEqual:
                if (float.TryParse(val, out valFloat) && float.TryParse(compareValue, out compareValueFloat)) {
                    isTrue = valFloat != compareValueFloat;
                } else {
                    isTrue = val != compareValue;
                }
                break;
            default:
                isTrue = false;
                break;

        }

#else
        throw new NotImplementedException();

#endif
    }

    public bool IsTrue() {
        return isTrue;
    }

    public void Serialize(JsonTextWriter writer) {
        writer.WriteStartObject();
        writer.WritePropertyName("type");
        writer.WriteValue(this.GetType().Name);
        SerializeContent(writer);
        writer.WriteEndObject();
    }

    protected virtual void SerializeContent(JsonTextWriter writer) {
        writer.WritePropertyName("compVar");
        writer.WriteValue(compareVariable.ToString());

        writer.WritePropertyName("compOp");
        writer.WriteValue(compareOperator.ToString());


        writer.WritePropertyName("compVal");
        writer.WriteValue(compareValue.ToString());


        writer.WritePropertyName("useOthVar");
        writer.WriteValue(useOtherVariable ? "true" : "false");

        writer.WritePropertyName("othVar");
        writer.WriteValue(otherVariableName.ToString());
    }


    public  void DeserializeContent(JsonReader reader) {
        
        if (reader.TokenType == JsonToken.PropertyName) {
            string propname = reader.Value as string;
            reader.Read();
            switch (propname) {
                case "compVar":
                    compareVariable = reader.Value as string;
                    break;
                case "compOp":
                    compareOperator = (CompareOperator)Enum.Parse(typeof(CompareOperator), reader.Value as string);
                    break;
                case "compVal":
                    compareValue = reader.Value.ToString();
                    break;
                case "useOthVar":
                    useOtherVariable = reader.Value.ToString() == "true";
                    break;
                case "othVar":
                    otherVariableName = reader.Value.ToString();
                    break;
            }
        } else {
            Debug.Log("does not work");
        }
        

    }


#if UI
    public TMP_Dropdown compareVariableUI;
    public TMP_Dropdown compareOperatorUI;
    public TMP_InputField compareValueUI;

    public Toggle useVariableToggle;
    public TMP_Dropdown otherVariableDropdown;

    
    void OnToggleChange(bool val) {
        if (useVariableToggle.isOn) {
            compareValueUI.gameObject.SetActive(false);
            otherVariableDropdown.gameObject.SetActive(true);
        } else {
            compareValueUI.gameObject.SetActive(true);
            otherVariableDropdown.gameObject.SetActive(false);
        }
    }



    public void Compile(MissionUIBlock uiBlock) {


        useOtherVariable = useVariableToggle.isOn;
       
        

        try {
            if (MissionEditor.main.variables.Count > 0 && MissionEditor.main.variables.Count > compareVariableUI.value) {
                compareVariable = MissionEditor.main.variables[compareVariableUI.value].name;
            } else {
                compareVariable = "";
            }
        } catch (Exception e) {
            Debug.LogException(e);
        }

        try {
            otherVariableName = MissionEditor.main.variables[otherVariableDropdown.value].name;

        } catch (Exception e) {
            Debug.LogException(e);
        }
        compareOperator = Enum.Parse<CompareOperator>(compareOperatorUI.options[compareOperatorUI.value].text);
        compareValue = compareValueUI.text;
    }

    public void Decompile(MissionUIBlock uiBlock) {
        try {
            compareVariableUI = uiBlock.AddDrowdownField("", MissionEditor.main.variables.Select(val => val.name).ToArray(), MissionEditor.main.variables.FindIndex(val => val.name == compareVariable));
        } catch (Exception e) {
            Debug.LogException(e);
        }
        compareOperatorUI = uiBlock.AddDrowdownField("", Enum.GetValues(typeof(CompareOperator)).Cast<CompareOperator>().Select(val => val.ToString()).ToArray(), 0);
        compareOperatorUI.value = compareOperatorUI.options.Select(val => val.text).ToList().IndexOf(compareOperator.ToString());



        useVariableToggle = uiBlock.AddToggleField(null, useOtherVariable);
        useVariableToggle.onValueChanged.AddListener(OnToggleChange);
        otherVariableDropdown = uiBlock.AddDrowdownField(null, MissionEditor.main.variables.Select(val => val.name).ToArray(), MissionEditor.main.variables.FindIndex(val => val.name == otherVariableName));
        compareValueUI = uiBlock.AddTextField("", compareValue);
        OnToggleChange(true);


    }

#endif
}



//[System.Serializable]
//[CommandCathegory("Move")]
//public class MoveToCustomCommand : MissionCommand {
//    [SerializeParameter(0)]
//    public float translationX;
//    [SerializeParameter(1)]
//    public float translationY;
//    [SerializeParameter(2)]
//    public float rotation;
//    public  MoveToCustomCommand (Vector2 translation, float rotation) {
//        this.translationX = translation.x;
//        this.translationY = translation.y;
//        this.rotation = rotation;
//    }
//
//#if ROBOT
//    protected override IEnumerator ExecuteSelf(Mission context) {
//
//        if (StartTruOS.main.parametersTruOS.isDocked && StartTruOS.main.parametersTruOS.dockedMarker.markerType != MapMarkerType.Rack) {
//            yield return new  UndockCommand().Execute(context);
//        }
//
//        while (LocalizationManager.main.localizationState != LocalizationManager.LocalizationState.Localized) {
//            yield return context.WaitForErrorResolve("Not localized!");
//        }
//        //float velMultiplierBackup = Navigation.NavigationAgent.main.settings.velocityMultiplyer;
//        var navHandle = Navigation.NavigationAgent.main.GoTo(new Vector2(translationX, translationY), (Vector2)(Quaternion.Euler(0, 0, rotation) * new Vector3(0, 1, 0)), true);
//
//        while (!navHandle.done) {
//            yield return new WaitForEndOfFrame();
//        }
//        //Navigation.NavigationAgent.main.SetMaxVelocityMultiplyer(velMultiplierBackup);
//        yield return new WaitForEndOfFrame();
//        yield return new WaitForEndOfFrame();
//
//    }
//#endif
//
//    protected override void SerializeContent(JsonTextWriter writer) {
//       
//    }
//
//
//    protected override void DeserializeContent(JsonReader reader) {
//        
//    }
//
//}



//[System.Serializable]
//[CommandCathegory("Move")]
//public class MoveToCommand : MissionCommand {
//    //public Vector2 translation;
//    //public float rotation;
//    [SerializeParameter(0)]
//    public string positionGuid;
//#if ROBOT
//    protected override IEnumerator ExecuteSelf(Mission context) {
//
//        MapPosition position = null;
//        bool found = false;
//        while (!found) {
//            using (UnityWebRequest webRequest = UnityWebRequest.Get("http://" + AgvServer.main.fleetIp + "/GetPosition?positionGuid=" + positionGuid)) {
//                yield return webRequest.SendWebRequest();
//                switch (webRequest.result) {
//                    case UnityWebRequest.Result.ConnectionError:
//                    case UnityWebRequest.Result.DataProcessingError:
//                    case UnityWebRequest.Result.ProtocolError:
//                        
//                        yield return context.WaitForErrorResolve("Connectionerror to Server(" + AgvServer.main.fleetIp + ")! " + webRequest.error);
//
//                        break;
//                    case UnityWebRequest.Result.Success:
//                        try {
//                            position = JsonUtility.FromJson<HttpResponse<MapPosition>>(webRequest.downloadHandler.text).result;
//                            if(position.guid == positionGuid) {
//                                found = true;
//                                break;
//                            } else {
//                                Debug.LogError("Didnt find position with guid " + positionGuid);
//                            }
//
//                        } catch (Exception e) {
//                            Debug.LogException(e);
//                        }
//                        break;
//                }
//            }
//            if (!found) {
//                yield return context.WaitForErrorResolve("Could not retrieve position with guid " + positionGuid + " from server!");
//            }
//        }
//
//        Debug.Log("TODO check if mapid matches current map");
//
//
//        yield return new MoveToCustomCommand(new Vector2(position.x, position.y), position.r).Execute(context);
//       
//    }
//#endif
//
//    protected override void SerializeContent(JsonTextWriter writer) {
//       
//    }
//
//
//    protected override void DeserializeContent(JsonReader reader) {
//      
//
//    }
//
//}




//[System.Serializable]
//[CommandCathegory("General")]
//public class ChangeMapCommand : MissionCommand {
//    [SerializeParameter(0)]
//    public string mapId;
//#if ROBOT
//    protected override IEnumerator ExecuteSelf(Mission context) {
//
//        while (true) {
//            bool foundMap = false;
//            using (UnityWebRequest webRequest = UnityWebRequest.Get("http://" + AgvServer.main.fleetIp + "/GetMapFullInfo?id=" + mapId)) {
//                yield return webRequest.SendWebRequest();
//                switch (webRequest.result) {
//                    case UnityWebRequest.Result.ConnectionError:
//                    case UnityWebRequest.Result.DataProcessingError:
//                    case UnityWebRequest.Result.ProtocolError:
//                        yield return context.WaitForErrorResolve("Connectionerror to Server(" + AgvServer.main.fleetIp + ")! " + webRequest.error);
//
//                        Debug.LogError("Could not reach fleet server at " + AgvServer.main.fleetIp);
//                        break;
//                    case UnityWebRequest.Result.Success:
//                        Map map = null;
//                        try {
//
//                            map = JsonUtility.FromJson<HttpResponse<Map>>(webRequest.downloadHandler.text).result;
//
//                            foundMap = true;
//
//                            Debug.Log(map.info.id);
//                         
//
//                        } catch (Exception e) {
//                            Debug.LogException(e);
//                        }
//
//                        if(map != null) {
//                            if (map.info.id == mapId) {
//                                yield return StartTruOS.main.LoadMap(map);
//                                Debug.Log("Changed map to " + map.info.name);
//                                break;
//                            } else {
//                                Debug.LogError("Didnt find map with id " + mapId);
//                            }
//                        }
//                        break;
//                }
//            }
//            if (!foundMap) {
//                yield return context.WaitForErrorResolve("Could not retrieve map with id " + mapId + " from server!");
//            } else {
//                break;
//            }
//
//        }
//
//
//
//
//    }
//#endif
//
//    protected override void SerializeContent(JsonTextWriter writer) {
//       
//    }
//
//
//    protected override void DeserializeContent(JsonReader reader) {
//       
//    }
//
//}



//[System.Serializable]
//[CommandCathegory("General")]
//public class ChargingCommand : MissionCommand {
//    [SerializeParameter(0)]
//    public string markerGuid;
//    [SerializeParameter(1)]
//    public int minCharge;
//#if ROBOT
//    protected override IEnumerator ExecuteSelf(Mission context) {
//
//        bool retryCharging = true;
//        while (retryCharging) {
//            retryCharging = false;
//
//
//            yield return new UndockCommand().Execute(context);
//
//
//            string targetMarkerGuid = markerGuid;
//            bool found = false;
//            while (!found) {
//                if (!string.IsNullOrWhiteSpace(markerGuid)) {
//                    targetMarkerGuid = markerGuid;
//                    found = true;
//                } else {
//                    using (UnityWebRequest webRequest = UnityWebRequest.Get("http://" + AgvServer.main.fleetIp + "/GetMarkers?mapId=" + StartTruOS.main.parametersTruOS.map.info.id)) {
//                        yield return webRequest.SendWebRequest();
//                        switch (webRequest.result) {
//                            case UnityWebRequest.Result.ConnectionError:
//                            case UnityWebRequest.Result.DataProcessingError:
//                            case UnityWebRequest.Result.ProtocolError:
//                                yield return context.WaitForErrorResolve("Connectionerror to Server(" + AgvServer.main.fleetIp + ")! " + webRequest.error);
//
//                                break;
//                            case UnityWebRequest.Result.Success:
//                                try {
//                                    var markers = JsonUtility.FromJson<HttpResponse<List<MapMarker>>>(webRequest.downloadHandler.text).result;
//                                    if (markers.Count > 0) {
//                                        markers = markers.Where(val => val.markerType == MapMarkerType.Charger).ToList();
//                                        if (markers.Count > 0) {
//                                            markers = markers.OrderBy(val => val.entryPos - AgvInterface.main.transform.position.AsVector2()).ToList();
//                                            //marker = markers[0];
//                                            targetMarkerGuid = markers[0].guid;
//                                            found = true;
//                                            break;
//                                        }
//                                    }
//
//                                } catch (Exception e) {
//                                    Debug.LogException(e);
//                                }
//                                if (!found) {
//                                    yield return context.WaitForErrorResolve("Didnt find any charginstation!");
//                                }
//                                break;
//                        }
//                    }
//                }
//                if (!found) {
//                    yield return new WaitForSeconds(3);
//                }
//            }
//
//            Debug.Log("TODO check if mapid matches current map");
//
//
//            yield return new DockingCommand(targetMarkerGuid).Execute(context);
//
//            yield return new WaitForSeconds(15);
//            while (AgvInterface.main.battery.batteryPercentage <= Mathf.Min(minCharge, 90)) {
//                yield return new WaitForSeconds(1);
//                if (!AgvInterface.main.battery.isCharging) {
//                    retryCharging = true;
//                    break;
//                }
//            }
//        }
//        
//
//    }
//#endif
//
//    protected override void SerializeContent(JsonTextWriter writer) {
//       
//    }
//
//
//    protected override void DeserializeContent(JsonReader reader) {
//       
//    }
//
//}

//[CommandCathegory("Move")]
//public class DockingCommand : MissionCommand {
//    [SerializeParameter(0)]
//    public string markerGuid;
//
//
//    public DockingCommand(string markerGuid) {
//        this.markerGuid = markerGuid;
//    }
//
//#if ROBOT
//    protected override IEnumerator ExecuteSelf(Mission context) {
//
//
//        yield return new UndockCommand().Execute(context);
//
//
//        MapMarker marker = null;
//        bool found = false;
//        while (!found) {
//            using (UnityWebRequest webRequest = UnityWebRequest.Get("http://" + AgvServer.main.fleetIp + "/GetMarker?markerGuid=" + markerGuid)) {
//                yield return webRequest.SendWebRequest();
//                switch (webRequest.result) {
//                    case UnityWebRequest.Result.ConnectionError:
//                    case UnityWebRequest.Result.DataProcessingError:
//                    case UnityWebRequest.Result.ProtocolError:
//                        yield return context.WaitForErrorResolve("Connectionerror to Server(" + AgvServer.main.fleetIp + ")! " + webRequest.error);
//                        break;
//                    case UnityWebRequest.Result.Success:
//                        try {
//                            marker = JsonUtility.FromJson<HttpResponse<MapMarker>>(webRequest.downloadHandler.text).result;
//                            if(marker.guid == markerGuid) {
//                                found = true;
//                            } else {
//                                Debug.LogError("Didnt find position with guid " + markerGuid);
//                            }
//
//                        } catch (Exception e) {
//                            Debug.LogException(e);
//                        }
//                        break;
//                }
//            }
//        }
//        Debug.Log("TODO check if mapid matches current map");
//
//
//        yield return new MoveToCustomCommand(new Vector2(marker.x, marker.y) + (Vector2)(Quaternion.Euler(0, 0, marker.r) * marker.entryPos), marker.r).Execute(context);
//
//
//        switch (marker.markerType) {
//            case MapMarkerType.Rack:
//                yield return FollowUnityPath.main.RealTimeDockingStation(new Vector2(marker.x, marker.y), new Vector3(marker.offsetTranslation.x, marker.offsetTranslation.y, marker.offsetRotation), context);
//                AgvInterface.main.SetLifter(true);
//                yield return new WaitForSecondsRealtime(3);
//
//                break;
//            case MapMarkerType.L:
//                break;
//            case MapMarkerType.VL:
//                break;
//            case MapMarkerType.LVL:
//            case MapMarkerType.Charger:
//                yield return FollowUnityPath.main.DockLVLMarker(new Vector2(marker.x, marker.y), marker.isFrontMarker, marker.offsetTranslation, context);
//                break;
//            default:
//                break;
//        }
//
//        StartTruOS.main.SetDockedMarker(marker);
//    }
//#endif
//
//    protected override void SerializeContent(JsonTextWriter writer) {
//       
//    }
//
//
//    protected override void DeserializeContent(JsonReader reader) {
//       
//
//    }
//
//}



//[CommandCathegory("Move")]
//public class ParkStationCommand : MissionCommand {
//    [SerializeParameter(0)]
//    public string markerGuid;
//
//#if ROBOT
//    protected override IEnumerator ExecuteSelf(Mission context) {
//
//        if (StartTruOS.main.parametersTruOS.isDocked) {
//            if (StartTruOS.main.parametersTruOS.dockedMarker.markerType != MapMarkerType.Rack) {
//                yield return new UndockCommand().Execute(context);
//                yield return context.WaitForErrorResolve("Agv has no rack! Reset error to continue.");
//            }
//        } else {
//            yield return context.WaitForErrorResolve("Agv has no rack! Reset error to continue.");
//        }
//
//
//
//        MapMarker marker = null;
//        bool found = false;
//        while (!found) {
//            using (UnityWebRequest webRequest = UnityWebRequest.Get("http://" + AgvServer.main.fleetIp + "/GetMarker?markerGuid=" + markerGuid)) {
//                yield return webRequest.SendWebRequest();
//                switch (webRequest.result) {
//                    case UnityWebRequest.Result.ConnectionError:
//                    case UnityWebRequest.Result.DataProcessingError:
//                    case UnityWebRequest.Result.ProtocolError:
//                        yield return context.WaitForErrorResolve("Connectionerror to Server(" + AgvServer.main.fleetIp + ")! " + webRequest.error);
//                        break;
//                    case UnityWebRequest.Result.Success:
//                        try {
//                            marker = JsonUtility.FromJson<HttpResponse<MapMarker>>(webRequest.downloadHandler.text).result;
//                            if (marker.guid == markerGuid) {
//                                found = true;
//                            } else {
//                                Debug.LogError("Didnt find position with guid " + markerGuid);
//                            }
//
//                        } catch (Exception e) {
//                            Debug.LogException(e);
//                        }
//                        break;
//                }
//            }
//        }
//        Debug.Log("TODO check if mapid matches current map");
//
//
//        yield return new MoveToCustomCommand(new Vector2(marker.x, marker.y) + (Vector2)(Quaternion.Euler(0, 0, marker.r) * marker.entryPos), marker.r).Execute(context);
//
//
//        while (LocalizationManager.main.localizationState != LocalizationManager.LocalizationState.Localized) {
//            yield return context.WaitForErrorResolve("Not localized!");
//        }
//        var navigationHandle = Navigation.NavigationAgent.main.MoveOnPath(new List<Vector2>() { Navigation.NavigationAgent.main.state.position, new Vector2(marker.x, marker.y) + (Vector2)(Quaternion.Euler(0, 0, marker.r) * marker.offsetTranslation) }, !marker.isFrontMarker);
//
//        while (!navigationHandle.done) {
//            yield return new WaitForEndOfFrame();
//        }
//
//        yield return new UndockCommand().Execute(context);
//        AgvInterface.main.SetLifter(false);
//        yield return new WaitForSecondsRealtime(3);
//        if (marker.isFrontMarker) {
//            yield return FollowUnityPath.main.BackwardMovement(marker.entryPos.y, 1);
//        } else {
//            yield return FollowUnityPath.main.ForwardMovement(marker.entryPos.y, 1);
//        }
//        StartTruOS.main.SetDockedMarker(null);
//        AgvInterface.main.setSafetyState(SafetyState.Wide);
//
//
//    }
//#endif
//
//    protected override void SerializeContent(JsonTextWriter writer) {
//       
//    }
//
//
//    protected override void DeserializeContent(JsonReader reader) {
//
//    }
//
//}


//[CommandCathegory("General")]
//public class SetSpeedCommand : MissionCommand {
//    [SerializeParameter(0)]
//    public float multiplier;
//
//#if ROBOT
//    protected override IEnumerator ExecuteSelf(Mission context) {
//        Navigation.NavigationAgent.main.SetMaxVelocityMultiplyer(Mathf.Clamp01(multiplier));
//        yield return new WaitForEndOfFrame();
//    }
//#endif
//
//
//    protected override void SerializeContent(JsonTextWriter writer) {
//        
//    }
//
//
//    protected override void DeserializeContent(JsonReader reader) {
//
//    }
//}
//
//
//[CommandCathegory("General")]
//public class FootprintCommand : MissionCommand {
//    public Vector2 size = new Vector2(0.8f, 0.6f);
//
//#if ROBOT
//    protected override IEnumerator ExecuteSelf(Mission context) {
//      
//        FollowUnityPath.main.SetSizeFootPrint(new Vector4(0, (size.x - 0.8f) / 2, 0, (size.y - 0.6f) / 2), new Vector2(0.8f,0.6f));
//        yield return new WaitForSecondsRealtime(1);
//    }
//#endif
//
//
//    protected override void SerializeContent(JsonTextWriter writer) {
//      
//    }
//
//
//    protected override void DeserializeContent(JsonReader reader) {
//       
//    }
//}


//[CommandCathegory("Move")]
//public class RelativeMoveCommand : MissionCommand {
//    public float relative;
//
//    public RelativeMoveCommand(float relative) {
//        this.relative = relative;
//    }
//   
//    protected override IEnumerator ExecuteSelf(Mission context) {
//#if ROBOT
//
//        while (LocalizationManager.main.localizationState != LocalizationManager.LocalizationState.Localized) {
//            yield return context.WaitForErrorResolve("Not localized!");
//        }
//
//        if (relative > 0) {
//            yield return FollowUnityPath.main.ForwardMovement(relative, Navigation.NavigationAgent.main.settings.velocityMultiplyer);
//        } else {
//            yield return FollowUnityPath.main.BackwardMovement(-relative, Navigation.NavigationAgent.main.settings.velocityMultiplyer);
//        }
//#else
//        throw new NotImplementedException();
//
//#endif
//    }
//
//
//    protected override void SerializeContent(JsonTextWriter writer) {
//        writer.WritePropertyName("r");
//        writer.WriteValue(relative);
//    }
//
//
//    protected override void DeserializeContent(JsonReader reader) {
//        string propname = reader.Value as string;
//        reader.Read();
//        switch (propname) {
//            case "r":
//                relative = float.Parse(reader.Value.ToString());
//                break;
//        }
//
//    }
//}



[CommandCathegory("Logic")]
[CommandName("Return")]
public class ReturnCommand : MissionCommand {
    public ReturnCommand() { }
#if ROBOT
    protected override IEnumerator ExecuteSelf(Mission context) {
        context.returnCalled = true;
        yield return null;
    }
#endif
    

}


[CommandCathegory("Logic")]
[CommandName("Wait for")]
public class WaitCommand : MissionCommand {
    [BlockParameter("Seconds", BlockParameterType.Float)]
    [SerializeParameter(0)]
    public float waittime;
    public WaitCommand() { }
#if ROBOT
    protected override IEnumerator ExecuteSelf(Mission context) {
        Debug.Log($"Waiting for {waittime} seconds..");
        using (context?.EnterStatusScope($"Waiting for 0/{waittime} seconds")) {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while(sw.ElapsedMilliseconds < waittime * 1000) {
                context?.ChangeStatus($"Waiting for {(int)sw.Elapsed.TotalSeconds}/{waittime} seconds");
                yield return new WaitForEndOfFrame();
            }
        }
        Debug.Log($"Waited for {waittime} seconds!");
    }
#endif

    protected override void SerializeContent(JsonTextWriter writer) {
    }


    protected override void DeserializeContent(JsonReader reader) {
    }

#if UI
        public override void Compile() {
            base.Compile();
        }

        public override void Decompile() {
            base.Decompile();
        }
#endif




}


[CommandCathegory("Logic")]
[CommandName("Error", "#CD2E2E")]
public class ErrorCommand : MissionCommand
{
    [BlockParameter("Message", BlockParameterType.Text)]
    [SerializeParameter(0)]
    public string msg;
    public ErrorCommand() { }
#if ROBOT
    protected override IEnumerator ExecuteSelf(Mission context)
    {
       yield return context.WaitForErrorResolve(msg);
    }
#endif

    protected override void SerializeContent(JsonTextWriter writer)
    {
    }


    protected override void DeserializeContent(JsonReader reader)
    {
    }

#if UI
        public override void Compile() {
            base.Compile();
        }

        public override void Decompile() {
            base.Decompile();
        }
#endif




}

[System.Serializable]
[CommandCathegory("Logic")]
[CommandName("If")]
public class IfCommand : MissionCommand {
    public Condition condition = new Condition();
    public List<MissionCommand> coimmands = new List<MissionCommand>();
#if ROBOT
    protected override IEnumerator ExecuteSelf(Mission context) {
        yield return condition.Execute(context);
        if (condition.IsTrue()) {
            for (int i = 0; i < coimmands.Count; i++) {
                yield return coimmands[i].Execute(context);
                if (context.returnCalled) { break; }
            }
        }
    }
#endif
    protected override void SerializeContent(JsonTextWriter writer) {
        writer.WritePropertyName("condition");
        condition.Serialize(writer);
        writer.WritePropertyName("commrands");
        writer.WriteStartArray();
        for (int i = 0; i < coimmands.Count; i++) {
            coimmands[i].Serialize(writer);
        }
        writer.WriteEndArray();
    }


    protected override void DeserializeContent(JsonReader reader) {
        string propname = reader.Value as string;
        reader.Read();
        switch (propname) {
            case "condition":
                
                if (reader.TokenType == JsonToken.StartObject) {
                    condition = new Condition();
                    reader.Read();
                    while (reader.TokenType != JsonToken.EndObject && reader.TokenType != JsonToken.None) {
                        condition.DeserializeContent(reader);
                        reader.Read();
                    }
                } else {
                    Debug.Log("does not work");
                }
                break;
            case "commrands":
                if(reader.TokenType == JsonToken.StartArray) {

                    reader.Read();
                    while (reader.TokenType != JsonToken.EndArray && reader.TokenType != JsonToken.None) {
                        coimmands.Add(MissionCommand.Deserialize(reader));
                        reader.Read();
                    }

                } else {
                    Debug.Log("does not work");
                }
                break;
        }

    }


#if UI
    public RectTransform childContainer;
    
    public override void Compile() {
        base.Compile();

        condition.Compile(uiBlock);
        
        coimmands.Clear();
        for (int i = 0; i < childContainer.childCount; i++) {
            var childBlock = childContainer.GetChild(i).GetComponent<MissionUIBlock>();
            if (childBlock != null) {
                coimmands.Add(childBlock.cmd);
                childBlock.cmd.Compile();
            }
        }
    }

    public override void Decompile() {
        base.Decompile();
        condition.Decompile(uiBlock);

        childContainer = uiBlock.AddChildContainer();

        for (int i = 0; i < coimmands.Count; i++) {
            var currentCmd = coimmands[i];
            GameObject.Instantiate(MissionEditor.main.blockPrefab, childContainer).Initialize(currentCmd);
        }
        uiBlock.AddChildContainerSeperator("");
    }




#endif
}

[System.Serializable]
[CommandCathegory("Logic")]
[CommandName("Parallel")]
public class ParallelCommand : MissionCommand {
    public List<MissionCommand> ifCommands = new List<MissionCommand>();
    public List<MissionCommand> elseCommands = new List<MissionCommand>();
#if ROBOT


    class ParallelHandle {
        public bool isDone;
    }
    protected override IEnumerator ExecuteSelf(Mission context) {



        ParallelHandle handle1 = new ParallelHandle();
        ParallelHandle handle2 = new ParallelHandle();

        MissionManager.main.missionCoroutine.StartCoroutine(ParallelTask(ifCommands, context, handle1));
        MissionManager.main.missionCoroutine.StartCoroutine(ParallelTask(elseCommands, context, handle2));


        while (!handle1.isDone || !handle2.isDone) {
            yield return new WaitForEndOfFrame();
        }
    }


    IEnumerator ParallelTask(List<MissionCommand> cmds, Mission context, ParallelHandle handle) {
        for (int i = 0; i < cmds.Count; i++) {
            yield return cmds[i].Execute(context);
            if (context.returnCalled) { break; }
        }
        handle.isDone = true;
    }

#endif
    protected override void SerializeContent(JsonTextWriter writer) {
        writer.WritePropertyName("taks1");
        writer.WriteStartArray();
        for (int i = 0; i < ifCommands.Count; i++) {
            ifCommands[i].Serialize(writer);
        }
        writer.WriteEndArray();
        writer.WritePropertyName("taks2");
        writer.WriteStartArray();
        for (int i = 0; i < elseCommands.Count; i++) {
            elseCommands[i].Serialize(writer);
        }
        writer.WriteEndArray();
    }


    protected override void DeserializeContent(JsonReader reader) {
        string propname = reader.Value as string;
        reader.Read();
        switch (propname) {
            case "taks1":
                if (reader.TokenType == JsonToken.StartArray) {

                    reader.Read();
                    while (reader.TokenType != JsonToken.EndArray && reader.TokenType != JsonToken.None) {
                        ifCommands.Add(MissionCommand.Deserialize(reader));
                        reader.Read();
                    }

                } else {
                    Debug.Log("does not work");
                }
                break;
            case "taks2":
                if (reader.TokenType == JsonToken.StartArray) {

                    reader.Read();
                    while (reader.TokenType != JsonToken.EndArray && reader.TokenType != JsonToken.None) {
                        elseCommands.Add(MissionCommand.Deserialize(reader));
                        reader.Read();
                    }

                } else {
                    Debug.Log("does not work");
                }
                break;
        }

    }


#if UI
    public RectTransform ifChildContainer;
    public RectTransform elseChildContainer;
    public override void Compile() {
        base.Compile();


        ifCommands.Clear();
        for (int i = 0; i < ifChildContainer.childCount; i++) {
            var childBlock = ifChildContainer.GetChild(i).GetComponent<MissionUIBlock>();
            if (childBlock != null) {
                ifCommands.Add(childBlock.cmd);
                childBlock.cmd.Compile();
            }
        }

        elseCommands.Clear();
        for (int i = 0; i < elseChildContainer.childCount; i++) {
            var childBlock = elseChildContainer.GetChild(i).GetComponent<MissionUIBlock>();
            if (childBlock != null) {
                elseCommands.Add(childBlock.cmd);
                childBlock.cmd.Compile();
            }
        }
    }

    public override void Decompile() {
        base.Decompile();
        uiBlock.blockName.text = "Tasks1";

        ifChildContainer = uiBlock.AddChildContainer();

        for (int i = 0; i < ifCommands.Count; i++) {
            var currentCmd = ifCommands[i];
            GameObject.Instantiate(MissionEditor.main.blockPrefab, ifChildContainer).Initialize(currentCmd);
        }
        uiBlock.AddChildContainerSeperator("Tasks2");

        elseChildContainer = uiBlock.AddChildContainer();

        for (int i = 0; i < elseCommands.Count; i++) {
            var currentCmd = elseCommands[i];
            GameObject.Instantiate(MissionEditor.main.blockPrefab, elseChildContainer).Initialize(currentCmd);
        }
        uiBlock.AddChildContainerSeperator("");
    }




#endif

}
[System.Serializable]
[CommandCathegory("Logic")]
[CommandName("IfElse")]
public class IfElseCommand : MissionCommand {
    public Condition condition = new Condition();
    public List<MissionCommand> ifCommands = new List<MissionCommand>();
    public List<MissionCommand> elseCommands = new List<MissionCommand>();
#if ROBOT
    protected override IEnumerator ExecuteSelf(Mission context) {
        yield return condition.Execute(context);
        if (condition.IsTrue()) {
            for (int i = 0; i < ifCommands.Count; i++) {
                yield return ifCommands[i].Execute(context);
                if (context.returnCalled) { break; }
            }
        } else {
            for (int i = 0; i < elseCommands.Count; i++) {
                yield return elseCommands[i].Execute(context);
                if (context.returnCalled) { break; }
            }
        }
    }

#endif
    protected override void SerializeContent(JsonTextWriter writer) {
        writer.WritePropertyName("condition");
        condition.Serialize(writer);
        writer.WritePropertyName("if");
        writer.WriteStartArray();
        for (int i = 0; i < ifCommands.Count; i++) {
            ifCommands[i].Serialize(writer);
        }
        writer.WriteEndArray();
        writer.WritePropertyName("else");
        writer.WriteStartArray();
        for (int i = 0; i < elseCommands.Count; i++) {
            elseCommands[i].Serialize(writer);
        }
        writer.WriteEndArray();
    }


    protected override void DeserializeContent(JsonReader reader) {
        string propname = reader.Value as string;
        reader.Read();
        switch (propname) {
            case "condition":

                if (reader.TokenType == JsonToken.StartObject) {
                    condition = new Condition();
                    reader.Read();
                    while (reader.TokenType != JsonToken.EndObject && reader.TokenType != JsonToken.None) {
                        condition.DeserializeContent(reader);
                        reader.Read();
                    }
                } else {
                    Debug.Log("does not work");
                }
                break;
            case "if":
                if (reader.TokenType == JsonToken.StartArray) {

                    reader.Read();
                    while (reader.TokenType != JsonToken.EndArray && reader.TokenType != JsonToken.None) {
                        ifCommands.Add(MissionCommand.Deserialize(reader));
                        reader.Read();
                    }

                } else {
                    Debug.Log("does not work");
                }
                break;
            case "else":
                if (reader.TokenType == JsonToken.StartArray) {

                    reader.Read();
                    while (reader.TokenType != JsonToken.EndArray && reader.TokenType != JsonToken.None) {
                        elseCommands.Add(MissionCommand.Deserialize(reader));
                        reader.Read();
                    }

                } else {
                    Debug.Log("does not work");
                }
                break;
        }

    }


#if UI
    public RectTransform ifChildContainer;
    public RectTransform elseChildContainer;
    public override void Compile() {
        base.Compile();

        condition.Compile(uiBlock);

        ifCommands.Clear();
        for (int i = 0; i < ifChildContainer.childCount; i++) {
            var childBlock = ifChildContainer.GetChild(i).GetComponent<MissionUIBlock>();
            if (childBlock != null) {
                ifCommands.Add(childBlock.cmd);
                childBlock.cmd.Compile();
            }
        }

        elseCommands.Clear();
        for (int i = 0; i < elseChildContainer.childCount; i++) {
            var childBlock = elseChildContainer.GetChild(i).GetComponent<MissionUIBlock>();
            if (childBlock != null) {
                elseCommands.Add(childBlock.cmd);
                childBlock.cmd.Compile();
            }
        }
    }

    public override void Decompile() {
        base.Decompile();
        condition.Decompile(uiBlock);
        uiBlock.blockName.text = "If";

        ifChildContainer = uiBlock.AddChildContainer();

        for (int i = 0; i < ifCommands.Count; i++) {
            var currentCmd = ifCommands[i];
            GameObject.Instantiate(MissionEditor.main.blockPrefab, ifChildContainer).Initialize(currentCmd);
        }
        uiBlock.AddChildContainerSeperator("Else");

        elseChildContainer = uiBlock.AddChildContainer();

        for (int i = 0; i < elseCommands.Count; i++) {
            var currentCmd = elseCommands[i];
            GameObject.Instantiate(MissionEditor.main.blockPrefab, elseChildContainer).Initialize(currentCmd);
        }
        uiBlock.AddChildContainerSeperator("");
    }




#endif

}


[System.Serializable]
[CommandCathegory("Logic")]
[CommandName("Loop")]
public class LoopCommand : MissionCommand {
    [SerializeParameter(0)]
    public int loopCount = 1;
    public List<MissionCommand> coimmands = new List<MissionCommand>();
#if ROBOT
    protected override IEnumerator ExecuteSelf(Mission context) {
        Debug.Log("Start Loop");
        using (context.EnterStatusScope("Loop")) {
            for (int i = 0; i < loopCount || loopCount < 0; i++) {
                Debug.Log("Loop No " + i);
                context.ChangeStatus("Loop " + i + "/" + loopCount);
                for (int j = 0; j < coimmands.Count; j++) {
                    yield return coimmands[j].Execute(context);
                    if (context.returnCalled) { break; }
                }
            }
        }
        Debug.Log("End Loop");

    }
#endif

    protected override void SerializeContent(JsonTextWriter writer) {
        writer.WritePropertyName("commrands");
        writer.WriteStartArray();
        for (int i = 0; i < coimmands.Count; i++) {
            coimmands[i].Serialize(writer);
        }
        writer.WriteEndArray();
    }


    protected override void DeserializeContent(JsonReader reader) {
        string propname = reader.Value as string;
        reader.Read();
        switch (propname) {
            case "commrands":
                if (reader.TokenType == JsonToken.StartArray) {

                    reader.Read();
                    while (reader.TokenType != JsonToken.EndArray && reader.TokenType != JsonToken.None) {
                        coimmands.Add(MissionCommand.Deserialize(reader));
                        reader.Read();
                    }

                } else {
                    Debug.Log("does not work");
                }
                break;
        }

    }


#if UI
    public RectTransform childContainer;
    public TMP_InputField loopCountField;

    public override void Compile() {
        base.Compile();
        loopCount = int.Parse(loopCountField.text);

        coimmands.Clear();
        for (int i = 0; i < childContainer.childCount; i++) {
            var childBlock = childContainer.GetChild(i).GetComponent<MissionUIBlock>();
            if (childBlock != null) {
                coimmands.Add(childBlock.cmd);
                childBlock.cmd.Compile();
            }
        }
    }

    public override void Decompile() {
        base.Decompile();
        loopCountField = uiBlock.AddIntField("", loopCount);
        childContainer = uiBlock.AddChildContainer();

        for (int i = 0; i < coimmands.Count; i++) {
            var currentCmd = coimmands[i];
            GameObject.Instantiate(MissionEditor.main.blockPrefab, childContainer).Initialize(currentCmd);
        }
        uiBlock.AddChildContainerSeperator("");
    }




#endif
}



[System.Serializable]
[CommandCathegory("Logic")]
[CommandName("MissionCall")]
public class MissionCallCommand : MissionCommand {
    [SerializeParameter(0)]
    public string missionName;
    public List<MissionCommand> cmads = new List<MissionCommand>();
#if ROBOT
    protected override IEnumerator ExecuteSelf(Mission context) {
        //bool found = false;
        //while (!found) {
        //    using (UnityWebRequest webRequest = UnityWebRequest.Get("http://" + AgvServer.main.fleetIp + "/GetMission?missionname=" + missionName)) {
        //        yield return webRequest.SendWebRequest();
        //        switch (webRequest.result) {
        //            case UnityWebRequest.Result.ConnectionError:
        //            case UnityWebRequest.Result.DataProcessingError:
        //            case UnityWebRequest.Result.ProtocolError:
        //                yield return context.WaitForErrorResolve("Connectionerror to Server(" + AgvServer.main.fleetIp + ")! " + webRequest.error);
        //                break;
        //            case UnityWebRequest.Result.Success:
        //                var json = JsonUtility.FromJson<HttpResponse<string>>(webRequest.downloadHandler.text).result;
        //                if (string.IsNullOrWhiteSpace(json)) {
        //                    yield return context.WaitForErrorResolve($"Could not find mission with name '{missionName}'");
        //                    continue;
        //                }
        //                Exception ex = null;
        //                try {
        //                    var mission = Mission.Deserialize(json);
        //                    cmads = mission.commiands != null ? mission.commiands : new List<MissionCommand>();
        //                    found = true;
        //                } catch (Exception e) {
        //                    Debug.LogException(e);
        //                    ex = e;
        //                }
        //                if(ex != null) {
        //                    yield return context.WaitForErrorResolve($"Error while loading mission '{missionName}' " + ex.Message);
        //                }
        //                break;
        //        }
        //    }
        //}


        var missionToCall = MissionManager.main.GetMissionByName(missionName);
        if(missionToCall == null) {
            yield return context.WaitForErrorResolve($"Could not find mission '{missionName}' ");
        } else {
                       Exception ex = null;
            try {
                missionToCall = Mission.Deserialize(missionToCall.Serialize());
                cmads = missionToCall.commiands != null ? missionToCall.commiands : new List<MissionCommand>();
            } catch (Exception e) {
                Debug.LogException(e);
                ex = e;
            }
            if (ex != null) {
                yield return context.WaitForErrorResolve($"Error while loading mission '{missionName}' " + ex.Message);
            } else {

                for (int j = 0; j < cmads.Count; j++) {
                    yield return cmads[j].Execute(context);
                    if (context.returnCalled) { context.returnCalled = false; break; }
                }
            }
        }

     
    }
#endif

    protected override void SerializeContent(JsonTextWriter writer) {
      
    }


    protected override void DeserializeContent(JsonReader reader) {
       

    }

#if UI
    public TMP_Dropdown missionDropdown;
    
    public override void Compile() {
        base.Compile();
        try {
            missionName = MissionEditor.main.missionNames[missionDropdown.value];
        } catch (Exception e) {
            Debug.LogException(e);
        }
    }

    public override void Decompile() {
        base.Decompile();
        missionDropdown = uiBlock.AddDrowdownField("name", MissionEditor.main.missionNames.ToArray(), MissionEditor.main.missionNames.FindIndex(val => val == missionName));
    }
   
#endif
}



[System.Serializable]
[CommandCathegory("Logic")]
[CommandName("While")]
public class WhileCommand : MissionCommand {
    public Condition condition = new Condition();
    public List<MissionCommand> coimmands = new List<MissionCommand>();
#if ROBOT
    protected override IEnumerator ExecuteSelf(Mission context) {
        while (true) {
            yield return condition.Execute(context);
            if (condition.IsTrue()) {
                for (int i = 0; i < coimmands.Count; i++) {
                    yield return coimmands[i].Execute(context);
                    if (context.returnCalled) { break; }
                }
            } else {
                break;
            }
        }
    }
#endif

    protected override void SerializeContent(JsonTextWriter writer) {
        writer.WritePropertyName("condition");
        condition.Serialize(writer);
        writer.WritePropertyName("commrands");
        writer.WriteStartArray();
        for (int i = 0; i < coimmands.Count; i++) {
            coimmands[i].Serialize(writer);
        }
        writer.WriteEndArray();
    }


    protected override void DeserializeContent(JsonReader reader) {
        string propname = reader.Value as string;
        reader.Read();
        switch (propname) {
            case "condition":

                if (reader.TokenType == JsonToken.StartObject) {
                    condition = new Condition();
                    reader.Read();
                    while (reader.TokenType != JsonToken.EndObject && reader.TokenType != JsonToken.None) {
                        condition.DeserializeContent(reader);
                        reader.Read();
                    }
                } else {
                    Debug.Log("does not work");
                }
                break;
            case "commrands":
                if (reader.TokenType == JsonToken.StartArray) {

                    reader.Read();
                    while (reader.TokenType != JsonToken.EndArray && reader.TokenType != JsonToken.None) {
                        coimmands.Add(MissionCommand.Deserialize(reader));
                        reader.Read();
                    }

                } else {
                    Debug.Log("does not work");
                }
                break;
        }

    }



#if UI
    public RectTransform childContainer;

    public override void Compile() {
        base.Compile();

        condition.Compile(uiBlock);

        coimmands.Clear();
        for (int i = 0; i < childContainer.childCount; i++) {
            var childBlock = childContainer.GetChild(i).GetComponent<MissionUIBlock>();
            if (childBlock != null) {
                coimmands.Add(childBlock.cmd);
                childBlock.cmd.Compile();
            }
        }
    }

    public override void Decompile() {
        base.Decompile();
        condition.Decompile(uiBlock);

        childContainer = uiBlock.AddChildContainer();

        for (int i = 0; i < coimmands.Count; i++) {
            var currentCmd = coimmands[i];
            GameObject.Instantiate(MissionEditor.main.blockPrefab, childContainer).Initialize(currentCmd);
        }
        uiBlock.AddChildContainerSeperator("");
    }




#endif
}



[System.Serializable]
[CommandCathegory("Logic")]
[CommandName("Set Variable")]
public class SetVariableCommand : MissionCommand {
    [SerializeParameter(0)]
    public string variableName;
    [SerializeParameter(1)]
    public string value;
    [SerializeParameter(2)]
    public bool useOtherVariable;
    [SerializeParameter(3)]
    public string otherVariable;
    public SetVariableCommand() { }
    public SetVariableCommand(string variableName, string value) {
        this.variableName = variableName;
        this.value = value;
    }

#if ROBOT
    protected override IEnumerator ExecuteSelf(Mission context) {

        //bool success = false;
        //if (useOtherVariable) {
        //    while (!success) {
        //
        //        string val = "";
        //        switch (otherVariable) {
        //            case "Battery":
        //                val = AgvModule.main.realtimeInfo.batteryPercentage.ToString();
        //                success = true;
        //                break;
        //            case "Time":
        //                val = "0";// (float)DateTime.Now.TimeOfDay.TotalMinutes;
        //                success = true;
        //                break;
        //            default:
        //                using (UnityWebRequest webRequest = UnityWebRequest.Get($"http://{AgvServer.main.fleetIp}/GetVariable?name={otherVariable}")) {
        //                    yield return webRequest.SendWebRequest();
        //                    switch (webRequest.result) {
        //                        case UnityWebRequest.Result.ConnectionError:
        //                        case UnityWebRequest.Result.DataProcessingError:
        //                        case UnityWebRequest.Result.ProtocolError:
        //                            //yield return context.WaitForErrorResolve("Connectionerror to Server(" + AgvServer.main.fleetIp + ")! " + webRequest.error);
        //                            yield return new WaitForEndOfFrame();
        //                            Debug.LogError("Could not reach fleet server at " + AgvServer.main.fleetIp);
        //                            break;
        //                        case UnityWebRequest.Result.Success:
        //                            var variable = JsonUtility.FromJson<HttpResponse<Variable>>(webRequest.downloadHandler.text).result;
        //
        //                            if (!String.IsNullOrWhiteSpace(variable.name)) {
        //                                success = true;
        //                                value = variable.value;
        //                            } else {
        //                                yield return context.WaitForErrorResolve($"The variable '{otherVariable}' does not exist");
        //                            }
        //
        //                            break;
        //                    }
        //                }
        //                break;
        //        }
        //
        //    }
        //}

        //success = false;
        //while (!success) {
        //    using (UnityWebRequest webRequest = UnityWebRequest.Get($"http://{AgvServer.main.fleetIp}/SetVariable?name={variableName}&value={value}")) {
        //        yield return webRequest.SendWebRequest();
        //        switch (webRequest.result) {
        //            case UnityWebRequest.Result.ConnectionError:
        //            case UnityWebRequest.Result.DataProcessingError:
        //            case UnityWebRequest.Result.ProtocolError:
        //                //yield return context.WaitForErrorResolve("Connectionerror to Server(" + AgvServer.main.fleetIp + ")! " + webRequest.error);
        //                yield return new WaitForEndOfFrame();
        //
        //                Debug.LogError("Could not reach fleet server at " + AgvServer.main.fleetIp);
        //                break;
        //            case UnityWebRequest.Result.Success:
        //                success = true;
        //                break;
        //        }
        //    }
        //}
        yield return null;
        MissionManager.main.SetVariable(variableName, value);
       

    }

#endif

    protected override void SerializeContent(JsonTextWriter writer) {
        
    }


    protected override void DeserializeContent(JsonReader reader) {

    }

#if UI
    public TMP_Dropdown variableDropdown;
    public Toggle useVariableToggle;
    public TMP_Dropdown otherVariableDropdown;
    public TMP_InputField valueUI;

    public override void Compile() {
        base.Compile();

        useOtherVariable = useVariableToggle.isOn;
        value = valueUI.text;
        try {
            variableName = MissionEditor.main.variables[variableDropdown.value].name;
            //if (variableDropdown.value > 0) {
            //    variableName = MissionEditor.main.variables[variableDropdown.value].name;
            //} else {
            //    variableName = "";
            //}
        } catch (Exception e) {
            Debug.LogException(e);
        }
        try {
            otherVariable = MissionEditor.main.variables[otherVariableDropdown.value].name;
            //if (otherVariableDropdown.value > 0) {
            //    otherVariable = MissionEditor.main.variables[otherVariableDropdown.value].name;
            //} else {
            //    otherVariable = "";
            //}

        } catch (Exception e) {
            Debug.LogException(e);
        }
    }
    void OnToggleChange(bool val) {
        if (useVariableToggle.isOn) {
            valueUI.gameObject.SetActive(false);
            otherVariableDropdown.gameObject.SetActive(true);
        } else {
            valueUI.gameObject.SetActive(true);
            otherVariableDropdown.gameObject.SetActive(false);
        }
    }

    public override void Decompile() {
        variableDropdown = uiBlock.AddDrowdownField(null, MissionEditor.main.variables.Select(val => val.name).ToArray(), MissionEditor.main.variables.FindIndex(val => val.name == variableName));
        useVariableToggle = uiBlock.AddToggleField(null, useOtherVariable);
        useVariableToggle.onValueChanged.AddListener(OnToggleChange);
        otherVariableDropdown = uiBlock.AddDrowdownField(null, MissionEditor.main.variables.Select(val => val.name).ToArray(), MissionEditor.main.variables.FindIndex(val => val.name == otherVariable));
        valueUI = uiBlock.AddTextField(null, value);
        OnToggleChange(true);

        base.Decompile();
    }

#endif

}

[System.Serializable]
[CommandCathegory("Logic")]
[CommandName("Wait Until")]
public class WaitUntilCommand : MissionCommand {
    public Condition condition = new Condition();
#if ROBOT
    protected override IEnumerator ExecuteSelf(Mission context) {
        using (context?.EnterStatusScope("Waiting for condition")) {
            do {
            
                yield return new WaitForSecondsRealtime(0.1f);
                yield return condition.Execute(context);
            }while(condition.IsTrue());
        }
    }
#endif

    protected override void SerializeContent(JsonTextWriter writer) {

    writer.WritePropertyName("condition");
        condition.Serialize(writer);
    }


    protected override void DeserializeContent(JsonReader reader) {
        string propname = reader.Value as string;
        reader.Read();
        switch (propname) {
            case "condition":

                if (reader.TokenType == JsonToken.StartObject) {
                    condition = new Condition();
                    reader.Read();
                    while (reader.TokenType != JsonToken.EndObject && reader.TokenType != JsonToken.None) {
                        condition.DeserializeContent(reader);
                        reader.Read();
                    }
                } else {
                    Debug.Log("does not work");
                }
                break;
        }

    }



#if UI

    public override void Compile() {
        base.Compile();

        condition.Compile(uiBlock);
    }

    public override void Decompile() {
        base.Decompile();
        condition.Decompile(uiBlock);
    }




#endif
}



[CommandCathegory("Lifter")]
public class SetLifterHeightCommand : MissionCommand {
    [SerializeParameter(0)]
    public float position;

#if ROBOT
    protected override IEnumerator ExecuteSelf(Mission context) {
        yield return LifterController.main.MoveToPosition(position); 
    }
#endif


    protected override void SerializeContent(JsonTextWriter writer) {
        writer.WritePropertyName("p");
        writer.WriteValue(position);
    }


    protected override void DeserializeContent(JsonReader reader) {

    }
}




[CommandCathegory("Rebel")]
public class ExecuteRebelProgramCommand : MissionCommand {
    [SerializeParameter(0)]
    public string programName;

#if ROBOT
    protected override IEnumerator ExecuteSelf(Mission context) {
        yield return GameObject.FindObjectOfType<CriControllerRebel>().RunProgramOnce(programName);
    }
#endif


    protected override void SerializeContent(JsonTextWriter writer) {
       
    }


    protected override void DeserializeContent(JsonReader reader) {
       

    }
}

