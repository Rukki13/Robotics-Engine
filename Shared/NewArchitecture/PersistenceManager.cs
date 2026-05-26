using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using TruOS.Shared;
using UnityEngine;

public class PersistenceManager : MonoBehaviour
{

    private static PersistenceManager _main;
    public static PersistenceManager main {
        get {
            if (_main == null) {
                _main = FindObjectOfType<PersistenceManager>();
            }

            return _main;
        }
    }
    //public string persistentPath = Application.persistentDataPath + "/Data/Persistent/";
    public string persistentPath;

    private void Awake()
    {
        persistentPath = Application.persistentDataPath + "/Data/Persistent/";
    }

    List<PersistentComponentFields> persistentComponents = new List<PersistentComponentFields>();
    public IEnumerator Initialize() {
        persistentPath = Application.persistentDataPath + "/Data/Persistent/";
        if (!Directory.Exists(persistentPath)) {
            Directory.CreateDirectory(persistentPath);
        }
        persistentComponents = new List<PersistentComponentFields>();
        yield return null;
        run = true;
        writeThread = new Thread(WriteThread);
        writeThread.Start();
    }
    bool run;
    private void OnApplicationQuit() {
        run = false;
        writeThread?.Abort();
    }
    Thread writeThread;
    void WriteThread() {
        while (run) {
            try {
                for (int i = 0; i < persistentComponents.Count; i++) {
                    persistentComponents[i].Write();
                }
            }catch(Exception e) {
                Debug.LogException(e);
            }
            Thread.Sleep(1000);
        }
    }

    class PersistentComponentFields {
        public RobotBehaviour behavior;

        public PersistentField[] persitentFields;
        public class PersistentField {
        public RobotBehaviour behavior;
            protected FieldInfo field;
            protected string path;



            [Serializable]
            abstract class JsonWrapper {
                public abstract object _value { get; set; }
                
                public JsonWrapper() { }
            }

            [Serializable]
            class JsonWrapper<T> : JsonWrapper {
                public T val;

                public JsonWrapper() { }
                public JsonWrapper(T value) { this.val = value; }

                public override object _value { get => val; set => val = (T)value; }
            }
            public  void Load() {
                if (File.Exists(path)) {
                    Type typeArgument = field.FieldType;
                    Type genericType = typeof(JsonWrapper<>);
                    Type constructedType = genericType.MakeGenericType(typeArgument);

                    var val = (JsonWrapper)JsonUtility.FromJson(File.ReadAllText(path), constructedType);

                    field.SetValue(behavior, val._value);
                }
            }

           
            public  void Write() {
                Type typeArgument = field.FieldType;
                Type genericType = typeof(JsonWrapper<>);
                Type constructedType = genericType.MakeGenericType(typeArgument);
                string json = JsonUtility.ToJson( Activator.CreateInstance(constructedType, field.GetValue(behavior)));
                File.WriteAllText(path, json);
            }
            public PersistentField(RobotBehaviour behavior, FieldInfo field) {
                this.behavior = behavior;
                this.field = field;
                path = PersistenceManager.main.persistentPath + behavior.Id + "/" + field.Name + ".json";

            }
        }
       


        public PersistentComponentFields(RobotBehaviour behavior, FieldInfo[] persistentFields) {
            this.behavior = behavior;
            this.persitentFields = new PersistentField[persistentFields.Length];

            string dir = PersistenceManager.main.persistentPath + behavior.Id ;
            if (!Directory.Exists(dir)) {
                Directory.CreateDirectory(dir);
            }

            for (int i = 0; i < persistentFields.Length; i++) {
                persitentFields[i] = new PersistentField(behavior, persistentFields[i]); 
            }
        }

        public void Load() {
            for (int i = 0; i < persitentFields.Length; i++) {
                try {
                    persitentFields[i].Load();
                } catch (Exception e) {
                    Debug.LogException(e);
                }
            }
        }
        public void Write() {
            for (int i = 0; i < persitentFields.Length; i++) {
                try {
                    persitentFields[i].Write();
                }catch(Exception e) {
                    Debug.LogException(e);
                }
            }
        }

    }


    public void LoadPersistentFields(Transform root) {
        var components = root.GetComponentsInChildren<RobotBehaviour>();
        

        for (int i = 0; i < components.Length; i++) {
            try {
                var currentComponent = components[i];
                var persistentFields = currentComponent.GetType().GetFields().Where(val => val.GetCustomAttribute(typeof(Persistent)) != null).ToArray();
                if (persistentFields.Length > 0) {
                    persistentComponents.Add(new PersistentComponentFields(currentComponent, persistentFields));
                    persistentComponents[persistentComponents.Count - 1].Load();
                }

            } catch (Exception e) {
                Debug.LogException(e);
            }
        }
    }
}
