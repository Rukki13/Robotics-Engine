using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;


public abstract class RealtimeControllCommand {
    public string componentId;
    public string fieldName;
    public long sendTime;
    
    public static RealtimeControllCommand Deserialize(string serialized) {
        int seperatorIndex = serialized.IndexOf('|');
        string typeName = serialized.Substring(0, seperatorIndex);
        string json = serialized.Substring(seperatorIndex +1);
        Type type = SerializationUtility.FindType(typeName);
        var commandType = typeof(RealtimeControllCommand<>).MakeGenericType(new Type[] { type });
        return (RealtimeControllCommand)JsonUtility.FromJson(json, commandType);
    }


    public abstract string Serialize();
    public abstract object GetValue();
    public abstract string GetIdentifier();
    public abstract object GetDefaultValue();




}

[Serializable]
public class RealtimeControllCommand<T> : RealtimeControllCommand {
    public T value;

    public RealtimeControllCommand(){ }
    public RealtimeControllCommand(string componentId, string fieldName, T value){ 
        this.componentId = componentId;
        this.fieldName = fieldName;
        this.value = value;
        sendTime = DateTime.Now.Ticks + TimeSync.syncTimeOffset;
    }

    public override object GetDefaultValue() {
        if (typeof(T).IsClass) {
            return Activator.CreateInstance(typeof(T));
        } else {
            return default(T);
        }
    }

    public override string GetIdentifier() {
        return componentId + "." + fieldName;
    }

    public override object GetValue() {
        return value;
    }

    public override string Serialize() {
        return typeof(T).FullName + "|" + JsonUtility.ToJson(this);
    }




}
