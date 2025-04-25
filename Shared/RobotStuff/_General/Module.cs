using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using System.IO;
[AttributeUsage(validOn: AttributeTargets.Class, AllowMultiple = false , Inherited = false)]
public class ModuleName : Attribute {
    public string name;
    public Color color;
    public ModuleName(string name) {
        this.name = name;
        this.color = new Color(0.2235294f, 0.5647059f, 0.8862745f, 1);
    }
    public ModuleName(string name, string color) {
        this.name = name;
       ColorUtility.TryParseHtmlString(color, out this.color);
    }
}



[AttributeUsage(validOn: AttributeTargets.Class)]
public class CommandName : Attribute {
    public string name;
    public Color color;

    public CommandName(string name) {
        this.name = name;
        this.color = Color.clear;
    }
    public CommandName(string name, string color) {
        this.name = name;
       ColorUtility.TryParseHtmlString(color, out this.color);
    }

}
[AttributeUsage(AttributeTargets.Method)]
public class ModuleInitializationOrder : Attribute {
    public int order;
    public ModuleInitializationOrder(int order) {
        this.order = order;
    }
}

public enum BlockParameterType {
    Text,
    Int,
    Float,
    Slider,
    Dropdown,
    Toggle
}


[AttributeUsage( AttributeTargets.Field)]
public class BlockParameter : Attribute {
    public string name;
    public BlockParameterType type;
    public BlockParameter(string name, BlockParameterType type) {
        this.name = name;
        this.type = type;
    }
}


[AttributeUsage(AttributeTargets.Field)]
public class SerializeParameter : Attribute {
    public byte index;
    public SerializeParameter(byte index) {
        this.index = index;
    }
}

public abstract class Module : ILogable  {
    public string id;

    public abstract ModuleRealtimeInfo _realtimeInfo { get; }


    public virtual void ExecuteRealtimeCommand(DateTime sendTime, ModuleRealtimeControll cmd) {

    }

    public virtual void OnStop() {

    }
}
public abstract class Module<TR,TC> : Module where TR : ModuleRealtimeInfo where TC : ModuleRealtimeControll {
    public TR realtimeInfo;
    public override ModuleRealtimeInfo _realtimeInfo { get { return realtimeInfo; } }

    protected virtual void Awake() {
        realtimeInfo.id = id;
        try {
            realtimeInfo.Load();
        }catch(Exception e) {
            Debug.LogException(e);
        }
        realtimeInfo.id = id;
    }


    public virtual void Initialize() {

    }


    protected virtual void OnApplicationQuit() {
        realtimeInfo.Save();
    }

    public override void ExecuteRealtimeCommand(DateTime sendTime, ModuleRealtimeControll cmd) {
        ExecuteRealtimeCommand(sendTime, cmd as TC);
    }
    public virtual void ExecuteRealtimeCommand(DateTime sendTime, TC realtimeControll) { }
}
public enum ModuleRealtimeInfoLevel {
    Always,
    View,
    Full,
}
public class ModuleRealtimeLevel : Attribute{
    public ModuleRealtimeInfoLevel level;
    public ModuleRealtimeLevel (ModuleRealtimeInfoLevel level) {
        this.level = level;
    }
}
public abstract class ModuleRealtimeInfo {
    [ModuleRealtimeLevel(ModuleRealtimeInfoLevel.Always)]
    public string id;
    //[ModuleRealtimeLevel(ModuleRealtimeInfoLevel.View)]
    //public Vector3 localPosition;
    //[ModuleRealtimeLevel(ModuleRealtimeInfoLevel.View)]
    //public Quaternion localRotation;


    static readonly string seperator = "\n#######\n";
    public static string Serialize(List<ModuleRealtimeInfo> realtimeInfos) {
        List<string> serialized = new List<string>();
        for (int i = 0; i < realtimeInfos.Count; i++) {
            serialized.Add(realtimeInfos[i].GetType().FullName + ":" + JsonUtility.ToJson(realtimeInfos[i]));
        }
        return string.Join(seperator, serialized);
        //using (System.IO.TextWriter twriter = new System.IO.StringWriter()) {
        //    using (JsonTextWriter writer = new JsonTextWriter(twriter)) {
        //        writer.WriteStartObject();
        //        writer.WriteStartArray();
        //        for (int i = 0; i < realtimeInfos.Count; i++) {
        //            realtimeInfos[i].Serialize(writer);
        //        }
        //        writer.WriteEndArray();
        //        writer.WriteEndObject();
        //    }
        //    return twriter.ToString();
        //}
    }

   
    
    //private void Serialize(JsonTextWriter writer) {
    //    writer.WriteStartObject();
    //    writer.WritePropertyName("type");
    //    writer.WriteValue(this.GetType().FullName);
    //  
    //    var fields = this.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance).Where(val => val.GetCustomAttribute<ModuleRealtimeLevel>() != null && (val.FieldType == typeof(string) || val.FieldType.GetMethod("Parse", new Type[] { typeof(string) }) != null)).ToArray();
    //    for (int i = 0; i < fields.Length; i++) {
    //        var field = fields[i];
    //        writer.WritePropertyName(field.Name);
    //        writer.WriteValue(field.GetValue(this).ToString());
    //    }
    //    writer.WriteEndObject();
    //}
    public static List<ModuleRealtimeInfo> Deserialize(string s) {
        List<ModuleRealtimeInfo> result = new List<ModuleRealtimeInfo>();
        List<string> serialized = s.Split(seperator, StringSplitOptions.RemoveEmptyEntries).ToList();
        for (int i = 0; i < serialized.Count; i++) {
            int colonIndex = serialized[i].IndexOf(":");
            Type t = typeof(ModuleRealtimeInfo).Assembly.GetType(serialized[i].Substring(0, colonIndex));
            result.Add((ModuleRealtimeInfo)JsonUtility.FromJson(serialized[i].Substring(colonIndex + 1, serialized[i].Length - colonIndex - 1), t));
            
        }
        return result;



        //List<ModuleRealtimeInfo> modules = new List<ModuleRealtimeInfo>();
        //using (System.IO.TextReader treader = new System.IO.StringReader(s)) {
        //    using (JsonTextReader reader = new JsonTextReader(treader)) {
        //        reader.Read();
        //        if (reader.TokenType == JsonToken.StartObject) {
        //            reader.Read();
        //            if (reader.TokenType == JsonToken.StartArray) {
        //                reader.Read();
        //                while (reader.TokenType != JsonToken.EndArray) {
        //                    modules.Add(Deserialize(reader));
        //                    reader.Read();
        //                }
        //            }
        //        }
        //    }
        //}
        //return modules;
    }
    //private static ModuleRealtimeInfo Deserialize(JsonReader reader) {
    //    ModuleRealtimeInfo info = null;
    //    if (reader.TokenType == JsonToken.StartObject) {
    //        reader.Read();
    //        if (reader.TokenType == JsonToken.PropertyName) {
    //            if (reader.Value as string == "type") {
    //                reader.Read();
    //                info = Activator.CreateInstance(typeof(ModuleRealtimeInfo).Assembly.GetType(reader.Value as string)) as ModuleRealtimeInfo;
    //                reader.Read();
    //                var fields = info.GetType().GetFields().Where(val => val.GetCustomAttribute<ModuleRealtimeLevel>() != null).ToArray();
    //
    //                while (reader.TokenType != JsonToken.EndObject) {
    //                    if (reader.TokenType == JsonToken.PropertyName) {
    //                        string fieldName = reader.Value.ToString();
    //                        var field = fields.FirstOrDefault(val => val.Name == fieldName);
    //                        reader.Read();
    //                        if (field != null) {
    //                            var value = field.FieldType == typeof(string) ? reader.Value : field.FieldType.GetMethod("Parse", new Type[] { typeof(string) }).Invoke(null, new object[] { reader.Value.ToString() });
    //                            field.SetValue(info, value);
    //                        } else {
    //                            Debug.Log($"Could not find field '{fieldName}'");
    //                        }
    //                    } else {
    //                        Debug.LogError("Ohnio");
    //                    }
    //                    reader.Read();
    //                }
    //            } else {
    //                Debug.LogError("Cant get type of RealtimeInfo");
    //            }
    //        } 
    //
    //    }
    //    return info;
    //}


    public void Save() {
        if(!Directory.Exists(Application.persistentDataPath + "/Data/")) {
            Directory.CreateDirectory(Application.persistentDataPath + "/Data/");
        }
        if (!Directory.Exists(Application.persistentDataPath + "/Data/ModuleInfos")) {
            Directory.CreateDirectory(Application.persistentDataPath + "/Data/ModuleInfos");
        }
        File.WriteAllText(Application.persistentDataPath + "/Data/ModuleInfos/" + this.GetType().Name + "_" + id + ".json", JsonUtility.ToJson(this));



    }
    public void Load() {
        if (!Directory.Exists(Application.persistentDataPath + "/Data/")) {
            Directory.CreateDirectory(Application.persistentDataPath + "/Data/");
        }
        if (!Directory.Exists(Application.persistentDataPath + "/Data/ModuleInfos")) {
            Directory.CreateDirectory(Application.persistentDataPath + "/Data/ModuleInfos");
        }
        if (File.Exists(Application.persistentDataPath + "/Data/ModuleInfos/" + this.GetType().Name + "_" + id + ".json")) {
            string s = File.ReadAllText(Application.persistentDataPath + "/Data/ModuleInfos/" + this.GetType().Name + "_" + id + ".json");
            var intermediate = JsonUtility.FromJson(s, this.GetType());
            var fields = this.GetType().GetFields().Where(val => val.GetCustomAttribute<ModuleRealtimeLevel>() != null).ToArray();
            for (int i = 0; i < fields.Length; i++) {
                var value = fields[i].GetValue(intermediate);
                fields[i].SetValue(this, value);
            }
            //using (System.IO.TextReader treader = new System.IO.StringReader(s)) {
            //    using (JsonTextReader reader = new JsonTextReader(treader)) {
            //        reader.Read();
            //        if (reader.TokenType == JsonToken.StartObject) {
            //            reader.Read();
            //            if (reader.TokenType == JsonToken.PropertyName) {
            //                var fields = this.GetType().GetFields().Where(val => val.GetCustomAttribute<ModuleRealtimeLevel>() != null).ToArray();
            //                while (reader.TokenType != JsonToken.EndObject) {
            //                    if (reader.TokenType == JsonToken.PropertyName) {
            //                        string fieldName = reader.Value.ToString();
            //                        var field = fields.FirstOrDefault(val => val.Name == fieldName);
            //                        reader.Read();
            //                        if (field != null) {
            //                            var value = field.FieldType == typeof(string) ? reader.Value : field.FieldType.GetMethod("Parse", new Type[] { typeof(string) }).Invoke(null, new object[] { reader.Value.ToString() });
            //                            field.SetValue(this, value);
            //                        } else {
            //                            Debug.Log($"Could not find field '{fieldName}'");
            //                        }
            //                    } else {
            //                        Debug.LogError("Ohnio");
            //                    }
            //                    reader.Read();
            //                }
            //            }
            //
            //        }
            //    }
            //}
        }
    }
}

public  class ModuleRealtimeControllPlaceholder : ModuleRealtimeControll {

}
public abstract class ModuleRealtimeControll{
    public string id;

}