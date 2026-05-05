using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using TruOS.Shared;
using UnityEngine;
using static RobotEnvironment;

[Serializable]
public class EnvironmentInfo
{
    public string name;
    public string id;
    public string owner;


    public string basePath { get { return EnvironmentManager.environmentPath + "/" + id + "/"; } }
    public string sourcePath { get { return basePath + "Source/"; } }
    public string commitPath { get { return basePath + "Commits/"; } }

    public string environmentInfoPath { get { return basePath + "EnvironmentInfo.json"; } }
    public EnvironmentInfo()
    {

    }
    public EnvironmentInfo(RobotEnvironment robotEnvironment)
    {
        name = robotEnvironment.name;
        id = robotEnvironment.id;
        owner = robotEnvironment.ownerId;
    }



    public static EnvironmentInfo CreateDefault()
    {
        EnvironmentInfo result = new EnvironmentInfo();
        result.name = "Default";
        result.id = nameof(RobotEnvironment) + Guid.NewGuid().ToString();
        result.owner = OwnerShipManager.OwnershipId;
        return result;
    }

    public bool Valid
    {
        get
        {
            return !string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(owner);
        }
    }
}
public class EnvironmentManager : MonoBehaviour
{
    private static EnvironmentManager _main;
    public static EnvironmentManager main
    {
        get
        {
            if (_main == null)
            {
                _main = FindAnyObjectByType<EnvironmentManager>();
            }

            return _main;
        }
    }
    public RobotEnvironment activeEnvironment;
    public List<EnvironmentInfo> environmentInfos = new List<EnvironmentInfo>();
    public static string environmentPath;

    public bool DEBUG_PreventInitialization;




    public IEnumerator Initialize()
    {
        while (DEBUG_PreventInitialization)
        {
            yield return null;
        }
#if ROBOT

        environmentPath = Application.persistentDataPath + "/Data/Environments/";
        if (!Directory.Exists(environmentPath)) {
            Directory.CreateDirectory(environmentPath);
        }

        if (!File.Exists(environmentPath + "ActiveEnvironmentInfo.json")) {
            File.WriteAllText(environmentPath + "ActiveEnvironmentInfo.json", JsonUtility.ToJson(EnvironmentInfo.CreateDefault()));
        }
        EnvironmentInfo activeEnvironmentInfo = JsonUtility.FromJson<EnvironmentInfo>(File.ReadAllText(environmentPath + "ActiveEnvironmentInfo.json"));

        string[] environmentDirectories =  Directory.GetDirectories(environmentPath);

        for (int i = 0; i < environmentDirectories.Length; i++) {
            var evironmentInfoFile = environmentDirectories[i] + "/EnvironmentInfo.json";
            if(File.Exists(evironmentInfoFile)) {
                try {
                    environmentInfos.Add(JsonUtility.FromJson<EnvironmentInfo>(File.ReadAllText(evironmentInfoFile)));
                } catch (Exception e) {
                    Debug.LogException(e);
                    throw new Exception("FATAL: Error during environmentInfo parsing!");
                }
            }
        }

        if(environmentInfos.FirstOrDefault(val => val.id == activeEnvironmentInfo.id) == null) {
            CreateEnvironment(activeEnvironmentInfo);
        }

#endif
        ConfigurationManager.main?.Unload();
#if UI
        while (Cluster.middleman == null || !Cluster.middleman.Valid)
        {
            // Debug.LogError("Middleman not initialized.. waiting");
            yield return new WaitForSeconds(1);
        }
        EnvironmentInfo activeEnvironmentInfo = Cluster.middleman.envInfo;
#endif

        SerializedTransform serializedEnvironment = null;
        if (activeEnvironmentInfo.owner == OwnerShipManager.OwnershipId)
        {
            activeEnvironment = RobotEnvironment.Load(activeEnvironmentInfo);
            if (activeEnvironment.GetComponentInChildren<EnvironmentMap>() == null) {
                EnvironmentObject defaultMap = activeEnvironment.CreateEnvironmentObject(typeof(EnvironmentMap), "DefaultMap", activeEnvironment, Vector3.zero, Quaternion.identity, null);
                defaultMap.GetComponent<RobotTransform>().parent = activeEnvironment.robotTransform;
                defaultMap.transform.parent = activeEnvironment.robotTransform.transform;
            }
        }
        else
        {
            string serializedClone = "";

            yield return Cluster.main.Clone(activeEnvironmentInfo, true, delegate (string _serializedClone)
            {//does not return unitil got anser from leader
                serializedClone = _serializedClone;
            });
            var commit = RobotEnvironment.EnvironmentCommit.Deserialize(serializedClone);
            activeEnvironment = LoadClone(commit);
            
            if (Cluster.main.node.state != ClusterNode.NodeState.Guest)
            {
                RobotEnvironment.ClearSource(activeEnvironmentInfo);
                activeEnvironment.WriteCommit(commit);
            }
        }
        yield return null;
        if (ConfigurationManager.main != null)
        {
            yield return ConfigurationManager.main.InstantiateOrOverride();
            yield return null;
            //activeEnvironment.WriteCommit(new EnvironmentCommit(activeEnvironment.GetComponentsInChildren<RobotComponent>().ToList(), new List<string>(), OwnerShipManager.OwnershipId));
        }
        PersistenceManager.main?.LoadPersistentFields(activeEnvironment.transform);

        yield return null;
        ConfigurationUtillity.InitializeComponents(activeEnvironment.transform);

#if UNITY_EDITOR
        ConfigurationManager.SetExpandedRecursive(activeEnvironment.gameObject.GetInstanceID(), true);
#endif
    }


    void CreateEnvironment(EnvironmentInfo environmentInfo)
    {
        var environment = RobotEnvironment.CreateDefault(environmentInfo);
        RobotEnvironment.Init(environmentInfo);
        var commit = new EnvironmentCommit(environment.GetComponentsInChildren<RobotObject>().ToList(), new List<string>(), OwnerShipManager.OwnershipId);
        environment.WriteCommit(commit);

        Destroy(environment.gameObject);
    }







    SerializedTransform CheckoutEnvironment(EnvironmentInfo environmentInfo)
    {
        return ConfigurationUtillity.DeserializeConfiguration(File.ReadAllText(environmentPath + "/" + environmentInfo.id + "/" + environmentInfo.id + ".json"));

    }

















    SerializedTransform ReadFromDisk(EnvironmentInfo environmentInfo)
    {

        if (!File.Exists(environmentPath + "/" + environmentInfo.id + "/" + environmentInfo.id + ".json"))
        {
            var environment = RobotEnvironment.CreateDefault(environmentInfo);
            Save(environment);
            Destroy(environment.gameObject);
        }
        return ConfigurationUtillity.DeserializeConfiguration(File.ReadAllText(environmentPath + "/" + environmentInfo.id + "/" + environmentInfo.id + ".json"));
    }

    void LoadEnvironment(SerializedTransform serializedEnvironment)
    {
        if (activeEnvironment != null)
        {
            Destroy(activeEnvironment.gameObject);
        }
        activeEnvironment = serializedEnvironment.Instantiate(transform).GetComponent<RobotEnvironment>();
    }

    void Save(RobotEnvironment environment)
    {
        string path = environmentPath + environment.id + ".json";
        File.WriteAllText(path, ConfigurationUtillity.SerializeConfiguration(environment.transform, typeof(Configurable), out _, true));
        File.WriteAllText(environmentPath + environment.id + "EnvironmentInfo.json", JsonUtility.ToJson(new EnvironmentInfo(environment)));
    }




    public void Save()
    {
        Save(activeEnvironment);
    }


    public EnvironmentChanges GetEnvironmentChanges(long lastStateTime)
    {
        EnvironmentChanges resullt = new EnvironmentChanges();
        resullt.stateTime = DateTime.Now.Ticks;

        if (lastStateTime != 0)
        {
            var environmentObjects = activeEnvironment.gameObject.GetComponentsInChildren<EnvironmentObject>();
            for (int i = 0; i < environmentObjects.Length; i++)
            {
                var environmentObject = environmentObjects[i];

                if (environmentObject.lastChange > lastStateTime)
                {
                    Debug.Log("Environment Changes " + environmentObject.id);
                    resullt.changes.Add(new SerializedComponent(environmentObject, typeof(Configurable)));
                }
            }
        }

        return resullt;
    }





    [Serializable]
    public class EnvironmentChanges
    {

        public long stateTime;
        public List<SerializedComponent> changes = new List<SerializedComponent>();

        public string Serialize()
        {

            using (System.IO.TextWriter twriter = new System.IO.StringWriter())
            {
                using (JsonTextWriter writer = new JsonTextWriter(twriter))
                {
                    writer.WriteStartObject();

                    writer.WritePropertyName("stateTime");
                    writer.WriteValue(stateTime);

                    writer.WritePropertyName("changes");
                    writer.WriteStartArray();
                    for (int i = 0; i < changes.Count; i++)
                    {
                        changes[i].Write(writer, typeof(Configurable));
                    }
                    writer.WriteEndArray();

                    writer.WriteEndObject();

                }
                return twriter.ToString();
            }
        }

        public static EnvironmentChanges Deserialize(string serialized)
        {
            EnvironmentChanges result = new EnvironmentChanges();

            List<SerializedComponent> serializedComponents = new List<SerializedComponent>();
            using (System.IO.TextReader treader = new System.IO.StringReader(serialized))
            {
                using (JsonTextReader reader = new JsonTextReader(treader))
                {
                    reader.Read();
                    if (reader.TokenType != JsonToken.StartObject) { throw new Exception("Expected StartObject"); }
                    reader.Read();
                    result.stateTime = SerializationUtility.ReadProperty<long>("stateTime", reader);

                    SerializationUtility.ReadArray("changes", reader, () =>
                    {
                        result.changes.Add(new SerializedComponent(reader));
                        reader.Read();

                    });
                    if (reader.TokenType != JsonToken.EndObject) { throw new Exception("Expected EndObject"); }
                    reader.Read();
                }
            }
            return result;
        }

        public void OverrideChanges(EnvironmentObject[] environmentObjects)
        {
            Dictionary<string, RobotObject> referenceLookup = new Dictionary<string, RobotObject>();
            for (int i = 0; i < environmentObjects.Length; i++)
            {
                referenceLookup.Add(environmentObjects[i].id, environmentObjects[i]);
            }
            for (int i = 0; i < changes.Count; i++)
            {
                Debug.Log("Environment Changes " + changes[i].id);

                changes[i].UnpackFields(referenceLookup);
                changes[i].instance.Initialize();
            }
        }
    }



}
