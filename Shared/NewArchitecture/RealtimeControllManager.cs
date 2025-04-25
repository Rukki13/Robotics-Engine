using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using UnityEditor.PackageManager;
using UnityEngine;

public class RealtimeControllManager : MonoBehaviour
{

    public static RealtimeControllManager main;
    private void Awake() {
        main = this;
    }

   
   


        // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start() {
        var cmd = new RealtimeControllCommand<Vector2>();
        cmd.value = new Vector2(123, 456);
        cmd.sendTime = 12341325;
        var asd = RealtimeControllCommand.Deserialize(cmd.Serialize());

        string serialized = JsonUtility.ToJson(cmd);
        Debug.Log(serialized);
        cmd = (RealtimeControllCommand<Vector2>)JsonUtility.FromJson(serialized, typeof(RealtimeControllCommand<Vector2>));
        serialized = JsonUtility.ToJson(cmd);
        Debug.Log(serialized);
    }

    public List<RealtimeControllCommand> newCommands = new List<RealtimeControllCommand>();
    public void AddRealtimeCommand(RealtimeControllCommand cmd) {
        lock (newCommands) {
            newCommands.Add(cmd);
        }
    }


    // Update is called once per frame
    void Update()
    {
        lock (newCommands) {
            for (int i = 0; i < newCommands.Count; i++) {
                newCommands[i].Apply();
            }
            newCommands.Clear();
        }
    }











    public void GetRealtimeInfos(DateTime lastState) {
        lock (realtimeComponents) {


            //for (int i = 0; i < realtimeComponents.Count; i++) {
            //
            //}
            //var type = component.GetType();
            //
            //var typeFields = type.GetFields().Where(val => val.GetCustomAttribute<Realtime>() != null).ToArray();
            //for (int i = 0; i < typeFields.Length; i++) {
            //    var field = typeFields[i];
            //    var attr = field.GetCustomAttribute<Realtime>();
            //    switch (attr.level) {
            //        case Realtime.RealtimeLevel.Always:
            //            fields.Add(new SerializedField(field.Name, field.GetValue(component), field.FieldType));
            //            break;
            //        case Realtime.RealtimeLevel.Timed:
            //            fields.Add(new SerializedField(field.Name, field.GetValue(component), field.FieldType));
            //            break;
            //        case Realtime.RealtimeLevel.OnChange:
            //            if ((DateTime)attr.changeDatetimeField.GetValue(component) > dateTime) {
            //                fields.Add(new SerializedField(field.Name, field.GetValue(component), field.FieldType));
            //            }
            //            break;
            //        case Realtime.RealtimeLevel.OnRequest:
            //            break;
            //        default:
            //            break;
            //    }
            //}
        }
    }








    public List<RealtimeComponentFields> realtimeComponents = new List<RealtimeComponentFields>();
    [Serializable]
    public class RealtimeComponentFields {
        public RobotComponent component;
        public List<RealtimeComponentField> realtimeFields = new List<RealtimeComponentField>();
        public class RealtimeComponentField {
            public Realtime.RealtimeLevel level;
            public FieldInfo fieldInfo;
            public Realtime attriute;
            public FieldInfo changeFieldInfo;
            public RealtimeComponentField(FieldInfo fieldInfo) {
                this.fieldInfo = fieldInfo;
                attriute = fieldInfo.GetCustomAttribute<Realtime>();
                level = attriute.level;
                if(attriute.changeDatetimeField != null) {
                    changeFieldInfo = fieldInfo.DeclaringType.GetField(attriute.changeDatetimeField);
                }
            }

            public void TryWrite(JsonTextWriter writer, DateTime lastState) {
                switch (level) {
                    case Realtime.RealtimeLevel.Always:
                        break;
                    case Realtime.RealtimeLevel.Timed:
                        break;
                    case Realtime.RealtimeLevel.OnChange:
                        break;
                    case Realtime.RealtimeLevel.OnRequest:
                        break;
                    default:
                        break;
                }

            }

        }


        public RealtimeComponentFields(RobotComponent component, FieldInfo[] fieldInfos) {
            this.component = component;
            for (int i = 0; i < fieldInfos.Length; i++) {
                var field = fieldInfos[i];
                realtimeFields.Add(new RealtimeComponentField(field));
            }
        }

        //public Dictionary<Realtime.RealtimeLevel, List<FieldInfo>> 

        public static bool TryCreate(RobotComponent component, out RealtimeComponentFields realtimeComponentFields) {

            var type = component.GetType();

            var fieldInfos = type.GetFields().Where(val => val.GetCustomAttribute<Realtime>() != null).ToArray();
            if (fieldInfos.Length > 0) {
                realtimeComponentFields = new RealtimeComponentFields(component, fieldInfos);
                return true;
            } else {
                realtimeComponentFields = null;
                return false;
            }
        }


        public void WriteFields(JsonTextWriter writer) {


        }
    }


    public void AddRealtimeInfo(RobotComponent component) {
        lock (realtimeComponents) {
            if (realtimeComponents.FirstOrDefault(val => val.component == component) == null) {
                if (RealtimeComponentFields.TryCreate(component, out var realtimeComponentFields)) {
                    realtimeComponents.Add(realtimeComponentFields);
                }
            }
        }
    }

    public void RemoveFromRealtimeInfo(RobotComponent component) {
        lock (realtimeComponents) {
            int index = realtimeComponents.FindIndex(val => val.component == component);
            if (index > -1) {
                realtimeComponents.RemoveAt(index);
            }
        }
    }
}
