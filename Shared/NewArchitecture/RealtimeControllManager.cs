using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using TruOS.Shared;
using UnityEngine;

public class RealtimeControllManager : MonoBehaviour
{

    public static RealtimeControllManager main;
    private void Awake()
    {
        main = this;
    }



    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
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

    void Update()
    {
        lock (delayCutoffCmds)
        {
            for (int i = 0; i < delayCutoffCmds.Count; i++)
            {
                var handle = delayCutoffCmds.ElementAt(i).Value;
                if (DateTime.Now > handle.timeout)
                {
                    handle.varInfo.SetValue(handle.behavior, handle.cmd.GetDefaultValue());
                    delayCutoffCmds.Remove(delayCutoffCmds.ElementAt(i).Key);
                    i--;
                }
            }
        }
    }




    object delayCutoffLock = new object();
    Dictionary<string, DelayCutoffHandle> delayCutoffCmds = new Dictionary<string, DelayCutoffHandle>();
    class DelayCutoffHandle
    {
        public RealtimeControllCommand cmd;
        public RobotBehaviour behavior;
        public VarInfo varInfo;
        public DateTime timeout;
    }


    public void HandleRealtimeCommand(RealtimeControllCommand cmd)
    {
        var behavior = (RobotBehaviour)EnvironmentManager.main.activeEnvironment.robotTransform.FindComponentsInChildren<RobotBehaviour>().FirstOrDefault(val => ((RobotBehaviour)val).Id == cmd.componentId);
        if (behavior == null)
        {
            Debug.LogError("Could not find component with id " + cmd.componentId);
            return;
        }
        if (!behavior.Controllable)
        {
            Debug.LogError("Component with id " + cmd.componentId + " is disabled for realtimecontroll");
            return;
        }

        var varInfo = VarInfo.Create(behavior.GetType(), cmd.fieldName);

        if (varInfo == null)
        {
            Debug.LogError("Could not find field with name " + cmd.fieldName + " on component " + cmd.componentId + " with type " + behavior.GetType());
            return;
        }

        RealtimeControll attr = varInfo.GetCustomAttribute<RealtimeControll>();
        if (attr == null)
        {
            Debug.LogError("field with name " + cmd.fieldName + " on component " + cmd.componentId + " with type " + behavior.GetType() + " is not realtimecontrollable");
            return;
        }


        if (attr.delayCutoff > 0 && (DateTime.Now - new DateTime(cmd.sendTime)).TotalSeconds > attr.delayCutoff)
        {
            Debug.LogError("delay to big");
            lock (delayCutoffLock)
            {
                var id = cmd.GetIdentifier();

                if (!delayCutoffCmds.TryGetValue(id, out var handle))
                {
                    handle = new DelayCutoffHandle();
                    handle.varInfo = varInfo;
                    handle.timeout = DateTime.Now + TimeSpan.FromSeconds(attr.delayCutoff);
                }
                handle.cmd = cmd;
                handle.behavior = behavior;
            }
            return;
        }

        varInfo.SetValue(behavior, cmd.GetValue());
    }





    public void GetRealtimeInfos(DateTime lastState)
    {
        lock (realtimeComponents)
        {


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
    public class RealtimeComponentFields
    {
        public RobotBehaviour component;
        public List<RealtimeComponentField> realtimeFields = new List<RealtimeComponentField>();
        public class RealtimeComponentField
        {
            public Realtime.RealtimeLevel level;
            public FieldInfo fieldInfo;
            public Realtime attriute;
            public FieldInfo changeFieldInfo;
            public RealtimeComponentField(FieldInfo fieldInfo)
            {
                this.fieldInfo = fieldInfo;
                attriute = fieldInfo.GetCustomAttribute<Realtime>();
                level = attriute.level;
                if (attriute.changeDatetimeField != null)
                {
                    changeFieldInfo = fieldInfo.DeclaringType.GetField(attriute.changeDatetimeField);
                }
            }

            public void TryWrite(JsonTextWriter writer, DateTime lastState)
            {
                switch (level)
                {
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


        public RealtimeComponentFields(RobotBehaviour component, FieldInfo[] fieldInfos)
        {
            this.component = component;
            for (int i = 0; i < fieldInfos.Length; i++)
            {
                var field = fieldInfos[i];
                realtimeFields.Add(new RealtimeComponentField(field));
            }
        }

        //public Dictionary<Realtime.RealtimeLevel, List<FieldInfo>> 

        public static bool TryCreate(RobotBehaviour component, out RealtimeComponentFields realtimeComponentFields)
        {

            var type = component.GetType();

            var fieldInfos = type.GetFields().Where(val => val.GetCustomAttribute<Realtime>() != null).ToArray();
            if (fieldInfos.Length > 0)
            {
                realtimeComponentFields = new RealtimeComponentFields(component, fieldInfos);
                return true;
            }
            else
            {
                realtimeComponentFields = null;
                return false;
            }
        }


        public void WriteFields(JsonTextWriter writer)
        {


        }
    }


    public void AddRealtimeInfo(RobotBehaviour component)
    {
        lock (realtimeComponents)
        {
            if (realtimeComponents.FirstOrDefault(val => val.component == component) == null)
            {
                if (RealtimeComponentFields.TryCreate(component, out var realtimeComponentFields))
                {
                    realtimeComponents.Add(realtimeComponentFields);
                }
            }
        }
    }

    public void RemoveFromRealtimeInfo(RobotObject component)
    {
        lock (realtimeComponents)
        {
            int index = realtimeComponents.FindIndex(val => val.component == component);
            if (index > -1)
            {
                realtimeComponents.RemoveAt(index);
            }
        }
    }
}
