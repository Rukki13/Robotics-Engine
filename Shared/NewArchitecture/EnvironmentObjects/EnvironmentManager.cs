using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
public class EnvironmentManager : MonoBehaviour
{
    public static EnvironmentManager main;
    public RobotEnvironment currentEvironment;
    public List<string> environmentNames = new List<string>();
    public static string environmentPath;

    public void Awake() {
        Initialize();
    }

    
    
    public void Initialize() {
        main = this;
        environmentPath = Application.persistentDataPath + "/Data/Environments/";
        if (!Directory.Exists(environmentPath)) {
            Directory.CreateDirectory(environmentPath);
        }
        environmentNames = Directory.GetFiles(environmentPath, "*.json").Select(val => Path.GetFileNameWithoutExtension(val)).ToList();


        if (!File.Exists(environmentPath + "activeEnvironment.txt")) {
            File.WriteAllText(environmentPath + "activeEnvironment.txt", "Default");
        }

        string activeEnvironment = File.ReadAllText(environmentPath + "activeEnvironment.txt");

        
        LoadEnvironment(activeEnvironment);


        ConfigurationTest.main.Instantiate();

#if UNITY_EDITOR
        ConfigurationTest.SetExpandedRecursive(currentEvironment.gameObject.GetInstanceID(), true);
#endif
    }

    public void Save() {
        string path = environmentPath + currentEvironment.name + ".json";
        File.WriteAllText(path, ConfigurationUtillity.SerializeConfiguration(currentEvironment.transform, typeof(Configurable), out _, true));
    }


    public void LoadEnvironment(string name) {
        if(currentEvironment != null) {
            Destroy(currentEvironment.gameObject);
        }
        if (!File.Exists(environmentPath + name + ".json")) {
            currentEvironment = RobotEnvironment.CreateDefault();
            currentEvironment.name = name;
            Save();
            environmentNames.Add(name);
            Destroy(currentEvironment.gameObject);
        }

        currentEvironment = ConfigurationUtillity.DeserializeConfiguration(File.ReadAllText(environmentPath + name + ".json")).Instantiate(transform).GetComponent<RobotEnvironment>();
        ConfigurationUtillity.InitializeComponents(currentEvironment.transform);

    }


    public EnvironmentChanges GetEnvironmentChanges(long lastStateTime) {
        EnvironmentChanges resullt = new EnvironmentChanges();
        resullt.stateTime = DateTime.Now.Ticks;

        if(lastStateTime != 0) {
            var environmentObjects = currentEvironment.gameObject.GetComponentsInChildren<EnvironmentObject>();
            for (int i = 0; i < environmentObjects.Length; i++) {
                var environmentObject = environmentObjects[i];

                if (environmentObject.lastChange > lastStateTime) {
                    Debug.Log("Environment Changes " + environmentObject.id);
                    resullt.changes.Add(new SerializedComponent(environmentObject, typeof(Configurable)));
                }
            }
        }
        
        return resullt;
    }


   


    [Serializable]
    public class EnvironmentChanges {

        public long stateTime;
        public List<SerializedComponent> changes = new List<SerializedComponent>();

        public string Serialize() {

            using (System.IO.TextWriter twriter = new System.IO.StringWriter()) {
                using (JsonTextWriter writer = new JsonTextWriter(twriter)) {
                    writer.WriteStartObject();

                    writer.WritePropertyName("stateTime");
                    writer.WriteValue(stateTime);

                    writer.WritePropertyName("changes");
                    writer.WriteStartArray();
                    for (int i = 0; i < changes.Count; i++) {
                        changes[i].Write(writer, typeof(Configurable));
                    }
                    writer.WriteEndArray();

                    writer.WriteEndObject();

                }
                return twriter.ToString();
            }
        }

        public static EnvironmentChanges Deserialize(string serialized) {
            EnvironmentChanges result = new EnvironmentChanges();

            List<SerializedComponent> serializedComponents = new List<SerializedComponent>();
            using (System.IO.TextReader treader = new System.IO.StringReader(serialized)) {
                using (JsonTextReader reader = new JsonTextReader(treader)) {
                    reader.Read();
                    if (reader.TokenType != JsonToken.StartObject) { throw new Exception("Expected StartObject"); }
                    reader.Read();
                    result.stateTime = SerializationUtility.ReadProperty<long>("stateTime", reader);

                    SerializationUtility.ReadArray("changes", reader, () => {
                        result.changes.Add(new SerializedComponent(reader));
                        reader.Read();

                    });
                    if (reader.TokenType != JsonToken.EndObject) { throw new Exception("Expected EndObject"); }
                    reader.Read();
                }
            }
            return result;
        }

        public void OverrideChanges(EnvironmentObject[] environmentObjects) {
            Dictionary<string, RobotComponent> referenceLookup = new Dictionary<string, RobotComponent>();
            for (int i = 0; i < environmentObjects.Length; i++) {
                referenceLookup.Add(environmentObjects[i].id, environmentObjects[i]);
            }
            for (int i = 0; i < changes.Count; i++) {
                Debug.Log("Environment Changes " + changes[i].id);

                changes[i].UnpackFields(referenceLookup);
                changes[i].instance.Initialize();
            }
        }
    }



}
