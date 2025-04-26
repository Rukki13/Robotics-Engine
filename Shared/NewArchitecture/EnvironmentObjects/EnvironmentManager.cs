using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
[Serializable]
public class EnvironmentInfo {
    public string name;
    public string id;
    public string owner;
    public EnvironmentInfo() {

    }
    public EnvironmentInfo(RobotEnvironment robotEnvironment) {
        name = robotEnvironment.name;
        id = robotEnvironment.id;
        owner = robotEnvironment.ownerId;
    }
    public static EnvironmentInfo CreateDefault() {
        EnvironmentInfo result = new EnvironmentInfo();
        result.name = "Default";
        result.id = Guid.NewGuid().ToString();
        result.owner = OwnerShipManager.OwnershipId;
        return result;
    }
}
public class EnvironmentManager : MonoBehaviour
{
    private static EnvironmentManager _main;
    public static EnvironmentManager main {
        get {
            if (_main == null) {
                _main = FindObjectOfType<EnvironmentManager>();
            }

            return _main;
        }
    }
    public RobotEnvironment currentEvironment;
    public List<EnvironmentInfo> environmentInfos = new List<EnvironmentInfo>();
    public static string environmentPath;


    

    public void Awake() {
        Initialize();
    }

    
    
    public IEnumerator Initialize() {
        environmentPath = Application.persistentDataPath + "/Data/Environments/";
        if (!Directory.Exists(environmentPath)) {
            Directory.CreateDirectory(environmentPath);
        }

        if (!File.Exists(environmentPath + "activeEnvironmentInfo_.json")) {
            File.WriteAllText(environmentPath + "activeEnvironmentInfo_.json", JsonUtility.ToJson(EnvironmentInfo.CreateDefault()));
        }
        EnvironmentInfo activeEnvironmentInfo = JsonUtility.FromJson<EnvironmentInfo>(File.ReadAllText(environmentPath + "activeEnvironmentInfo_.json"));

        environmentInfos = Directory.GetFiles(environmentPath, "*EnvironmentInfo.json").Select(val => JsonUtility.FromJson<EnvironmentInfo>(File.ReadAllText(val))).ToList();

        SerializedTransform serializedEnvironment = null;
        if(activeEnvironmentInfo.owner == OwnerShipManager.OwnershipId) {
            serializedEnvironment = ReadFromDisk(activeEnvironmentInfo);
        } else {
            yield return Cluster.main.Pull();
        }

        LoadEnvironment(serializedEnvironment);


        ConfigurationUtillity.InitializeComponents(currentEvironment.transform);

        ConfigurationTest.main.Instantiate();

#if UNITY_EDITOR
        ConfigurationTest.SetExpandedRecursive(currentEvironment.gameObject.GetInstanceID(), true);
#endif
    }

    public void Save() {
        string path = environmentPath + currentEvironment.id + ".json";
        File.WriteAllText(path, ConfigurationUtillity.SerializeConfiguration(currentEvironment.transform, typeof(Configurable), out _, true));
    }


    SerializedTransform ReadFromDisk(EnvironmentInfo environmentInfo) {
        
        if (!File.Exists(environmentPath + environmentInfo.id + ".json")) {
            var environment = RobotEnvironment.CreateDefault(environmentInfo);
            Save(environment);
            Destroy(currentEvironment.gameObject);
        }
        return ConfigurationUtillity.DeserializeConfiguration(File.ReadAllText(environmentInfo.id + ".json"));
    }


    void LoadEnvironment(SerializedTransform serializedEnvironment) {
        if (currentEvironment != null) {
            Destroy(currentEvironment.gameObject);
        }
        currentEvironment = serializedEnvironment.Instantiate(transform).GetComponent<RobotEnvironment>();
    }













    public void LoadEnvironment(EnvironmentInfo environmentInfo) {
        if (currentEvironment != null) {
            Destroy(currentEvironment.gameObject);
        }
        if (!File.Exists(environmentPath + name + ".json")) {
            currentEvironment = RobotEnvironment.CreateDefault();
            currentEvironment.name = name;
            Save();
            environmentInfos.Add(name);
            Destroy(currentEvironment.gameObject);
        }

        currentEvironment = ConfigurationUtillity.DeserializeConfiguration(File.ReadAllText(environmentPath + name + ".json")).Instantiate(transform).GetComponent<RobotEnvironment>();
        ConfigurationUtillity.InitializeComponents(currentEvironment.transform);

    }


    void Save(RobotEnvironment environment) {
        string path = environmentPath + currentEvironment.id + ".json";
        File.WriteAllText(path, ConfigurationUtillity.SerializeConfiguration(currentEvironment.transform, typeof(Configurable), out _, true));
        File.WriteAllText(environmentPath + "EnvironmentInfo.json", JsonUtility.ToJson(new EnvironmentInfo(environment)));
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
