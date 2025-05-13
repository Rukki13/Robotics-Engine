using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using static UnityEditor.Progress;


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
    public abstract void Apply();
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

    public override void Apply() {
        var component = (RobotComponent)EnvironmentManager.main.activeEnvironment.GetComponentsInChildren(typeof(RobotComponent)).FirstOrDefault(val => ((RobotComponent)val).id == componentId);
        if(component == null) {
            Debug.LogError("Could not find component with id " + componentId);
            return;
        }
        if (!component.controllable) {
            Debug.LogError("Component with id " + componentId + " is disabled for realtimecontroll");
            return;
        }

        var varInfo = VarInfo.Create(component.GetType(), fieldName);

        if (varInfo == null) {
            Debug.LogError("Could not find field with name " + fieldName + " on component " + componentId + " with type " + component.GetType());
            return;
        }

        RealtimeControll attr = varInfo.GetCustomAttribute<RealtimeControll>();
        if (attr == null) {
            Debug.LogError("field with name " + fieldName + " on component " + componentId + " with type " + component.GetType() + " is not realtimecontrollable");
            return;
        }


        if(attr.delayCutoff > 0 && (DateTime.Now - new DateTime(sendTime)).TotalSeconds > attr.delayCutoff) {
            Debug.LogError("delay to big");
            return;
        }

        varInfo.SetValue(component, value);
    }

    public override string Serialize() {
        return typeof(T).FullName + "|" + JsonUtility.ToJson(this);
    }
}
