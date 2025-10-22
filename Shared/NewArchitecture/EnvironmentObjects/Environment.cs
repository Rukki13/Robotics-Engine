using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;

public class RobotEnvironment : EnvironmentObject
{
    public long commitState;

    public List<RobotObject> dirtyObjects = new List<RobotObject>();
    public List<string> dirtyDeletedComponents = new List<string>();

    public List<RobotObject> DEBUG_CommitObjects = new List<RobotObject>();
    public bool DEBUG_Commit;

    public override void Initialize()
    {
        base.Initialize();

        StartCoroutine(PullRoutine());
    }


    protected override void Update()
    {
        if (DEBUG_Commit)
        {
            DEBUG_Commit = false;
            Commit(new EnvironmentCommit(DEBUG_CommitObjects, new List<string>(), OwnerShipManager.OwnershipId), delegate (EnvironmentCommit commit, bool success)
            {
                Debug.Log("DEBUG commit " + (success ? "success" : "fail"));
            });
        }


    }

    private void LateUpdate()
    {
        EnvironmentCommit dirtyCommit = null;
        lock (dirtyObjects)
        {
            if (dirtyObjects.Count > 0 || dirtyDeletedComponents.Count > 0)
            {
                for (int i = 0; i < dirtyObjects.Count; i++)
                {
                    RobotObject dirtyComponent = dirtyObjects[i];
                    dirtyComponent.isDirty = false;
                }
                dirtyCommit = new EnvironmentCommit(dirtyObjects, dirtyDeletedComponents, OwnerShipManager.OwnershipId);


                dirtyDeletedComponents.Clear();
                dirtyObjects.Clear();
            }
        }
        if (dirtyCommit != null)
        {
            Commit(dirtyCommit, delegate (EnvironmentCommit commit, bool success)
            {
                Debug.Log("DEBUG commit " + (success ? "success" : "fail"));
            });
        }
    }

    public IEnumerator PullRoutine()
    {

        if (OwnerShipManager.GetOwnership(this) == Ownership.Remote)
        {

            while (true)
            {
                yield return Cluster.main.Pull(new EnvironmentInfo(this), commitState, delegate (bool success, string serializedPull)
                {
                    if (success)
                    {

                        try
                        {
                            if (string.IsNullOrEmpty(serializedPull))
                            {
                                return;
                            }
                            List<EnvironmentCommit> commits = EnvironmentCommit.DeserializeMultpile(serializedPull);
                            //Debug.Log("Pulled " + commits.Count + " commits");
                            for (int i = 0; i < commits.Count; i++)
                            {
                                EnvironmentCommit commit = commits[i];
                                ApplyCommitChangesToLoadedEnvironment(commit);
                                commitState = commit.stateTime;
                            }


                        }
                        catch (Exception e)
                        {
                            Debug.LogException(e);
                        }
                    }
                });

                yield return new WaitForSeconds(0.1f);
            }
        }
    }


    public static RobotEnvironment CreateDefault(EnvironmentInfo environmentInfo)
    {
        RobotTransform robotTransform = new GameObject().AddComponent<RobotTransform>();
        robotTransform.name = environmentInfo.name;
        robotTransform.ownerId = environmentInfo.owner;
        RobotEnvironment environment = robotTransform.gameObject.AddComponent<RobotEnvironment>();
        environment.id = environmentInfo.id;
        environment.ownerId = environmentInfo.owner;
        environment.name = environmentInfo.name;

        EnvironmentObject defaultMap = environment.CreateEnvironmentObject(typeof(EnvironmentMap), "DefaultMap", environment, Vector3.zero, Quaternion.identity, null);
        defaultMap.GetComponent<RobotTransform>().parent = robotTransform;
        defaultMap.transform.parent = robotTransform.transform;
        return environment;
    }

    public RobotObject FindComponentById(string id)
    {
        return GetComponentsInChildren<RobotObject>().FirstOrDefault(val => val.id == id);
    }
    public EnvironmentObject FindEnvironmentObjectById(string id)
    {
        return GetComponentsInChildren<EnvironmentObject>().FirstOrDefault(val => val.id == id);
    }

    public void ApplyCommitChangesToLoadedEnvironment(EnvironmentCommit commit)
    {
        Dictionary<string, RobotObject> referenceLookup = EnvironmentManager.main.activeEnvironment.GetComponentsInChildren<RobotObject>().ToDictionary(key => key.id, val => val);//todo make constant tracked dictionary

        ConfigurationUtillity.InstantiateConfigurationV2(commit.changes, referenceLookup);


        for (int i = 0; i < commit.delete.Count; i++)
        {
            if (referenceLookup.TryGetValue(commit.delete[i], out RobotObject current))
            {
                bool isRobotTransform = current as RobotTransform != null;

                try
                {
                    if (isRobotTransform)
                    {
                        Destroy(current.gameObject);
                    }
                    else
                    {
                        Destroy(current);
                    }
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
        }
        RobotObject[] changesInitOrder = commit.changes.Select(val => val.instance).OrderBy(val => val.initializationOrder).ToArray();
        for (int i = 0; i < changesInitOrder.Length; i++)
        {
            try
            {
                changesInitOrder[i].Initialize(); //todo mark changed comoponents as changed and initialize from update 
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }


    }



    public void Commit(EnvironmentCommit commit, Action<EnvironmentCommit, bool> commitCallback)
    {//TODO AddToCurrentCommit and Push function maybe merge | general cleanup
        if (ownership == Ownership.Local)
        {
            bool success = false;
            try
            {
                WriteCommit(commit);
                if (commit.origin != OwnerShipManager.OwnershipId)
                {
                    ApplyCommitChangesToLoadedEnvironment(commit);
                }

                success = true;
            }
            catch (Exception e)
            {
                success = false;
            }
            commitCallback?.Invoke(commit, true);
        }
        else
        {
            CommitStateToast toast = CommitStateToasts.main?.AddToast();
            toast?.Initialize(commit);
            StartCoroutine(Cluster.main.Commit(new EnvironmentInfo(this), commit, false, delegate (EnvironmentCommit commit, bool success)
            {
                commitCallback?.Invoke(commit, success);
                toast?.CommitCallback(success);
            }));
        }
    }


    public EnvironmentObject CreateEnvironmentObject(Type type, string name, EnvironmentObject parent, Vector3 position, Quaternion rotation, Action<EnvironmentCommit, bool> commitCallback)
    {
        Debug.Log($"HELLO!!!! {type} {name} {parent.name} {position} {rotation}");

        EnvironmentObject result = Instantiate(EnvironmentPrefabs.main.GetPrefab(type), parent.transform);

        Vector3 localPosition = parent.transform.InverseTransformPoint(position);
        localPosition.y = 0;
        Quaternion localRotation = Quaternion.Inverse(parent.transform.rotation) * rotation;
        RobotTransform robotTransform = result.GetComponent<RobotTransform>();
        robotTransform.ownerId = OwnerShipManager.OwnershipId;
        robotTransform.name = name;
        robotTransform.localPosition = localPosition;
        robotTransform.localRotation = localRotation;
        result.name = name;
        List<RobotObject> components = result.GetComponentsInChildren<RobotObject>().OrderBy(val => val.initializationOrder).ToList();
        //result.GetComponentsInChildren<RobotComponent>().OrderBy(val => val.GetType().GetMethod(nameof(RobotComponent.Initialize)).GetCustomAttribute<InitializationOrder>()?.order).ToArray();

        RobotTransform[] transforms = components.Where(val => val.GetType() == typeof(RobotTransform)).Cast<RobotTransform>().ToArray();

        for (int i = 0; i < transforms.Length; i++)
        {
            RobotTransform transform = transforms[i];
            if (transform.transform.parent == null)
            {
                transform.parent = parent.robotTransform;
            }
            else
            {
                transform.parent = transform.transform.parent.GetComponentInParent<RobotTransform>();
            }
        }

        for (int i = 0; i < components.Count; i++)
        {
            RobotObject component = components[i];
            component.ownerId = OwnerShipManager.OwnershipId;
        }

        for (int i = 0; i < components.Count; i++)
        {
            RobotObject component = components[i];
            component.id = component.GetType().Name + Guid.NewGuid();
            component.Initialize();
        }

        Commit(new EnvironmentCommit(components, new List<string>(), OwnerShipManager.OwnershipId), commitCallback);
        return result;
    }

    public void DeleteEnvironmentObject(EnvironmentObject environmentObject)
    {
        RobotObject[] recursive = environmentObject.GetComponentsInChildren<RobotObject>();
        Commit(new EnvironmentCommit(new List<RobotObject>(), environmentObject.GetComponentsInChildren<RobotObject>().Select(val => val.id).ToList(), OwnerShipManager.OwnershipId), null);
    }



    //public IEnumerator CreateEnvironmentObject(Type type, string name, EnvironmentObject parent, Vector3 position, Quaternion rotation, Action<EnvironmentObject> callback) {
    //    switch (ownership) {
    //        case Ownership.Undefined:
    //            break;
    //        case Ownership.Local:
    //            EnvironmentObject result = Instantiate(EnvironmentPrefabs.main.GetPrefab(type), parent.transform);
    //            var localPosition = parent.transform.InverseTransformPoint(position);
    //            localPosition.y = 0;
    //            var localRotation = Quaternion.Inverse(parent.transform.rotation) * rotation;
    //            result.ownerId = OwnerShipManager.OwnershipId;
    //            result.name = name;
    //            result.Position = localPosition;
    //            result.Rotation = localRotation;
    //            var components = result.GetComponentsInChildren<RobotComponent>().OrderBy(val => val.initializationOrder).ToArray();//result.GetComponentsInChildren<RobotComponent>().OrderBy(val => val.GetType().GetMethod(nameof(RobotComponent.Initialize)).GetCustomAttribute<InitializationOrder>()?.order).ToArray();
    //            for (int i = 0; i < components.Length; i++) {
    //                var component = components[i];
    //                component.id = component.GetType().Name + Guid.NewGuid();
    //                component.Initialize();
    //            }
    //
    //            EnvironmentManager.main.Save();
    //            callback.Invoke(result);
    //            break;
    //        case Ownership.Remote:
    //
    //            break;
    //        default:
    //            callback.Invoke(null);
    //            yield return null;
    //            break;
    //    }
    //}
    public IEnumerator DestroyEnvironmentObject(EnvironmentObject environmentObject, Action<bool> callback)
    {
        switch (environmentObject.ownership)
        {
            case Ownership.Local:
                Destroy(environmentObject);
                EnvironmentManager.main.Save();
                callback.Invoke(true);
                break;
            case Ownership.Remote:

                break;
            case Ownership.Undefined:
            default:
                callback.Invoke(false);
                yield return null;
                break;
        }
    }


    string basePath { get { return EnvironmentManager.environmentPath + "/" + id + "/"; } }
    string sourcePath { get { return basePath + "Source/"; } }
    string commitPath { get { return basePath + "Commits/"; } }



    public static void ClearSource(EnvironmentInfo environmentInfo)
    {
        if (Directory.Exists(environmentInfo.sourcePath))
        {
            Directory.Delete(environmentInfo.sourcePath, true);
        }
        Directory.CreateDirectory(environmentInfo.sourcePath);
    }

    public static void Init(EnvironmentInfo environmentInfo)
    {
        Directory.CreateDirectory(environmentInfo.basePath);
        File.WriteAllText(environmentInfo.environmentInfoPath, JsonUtility.ToJson(environmentInfo));
        Directory.CreateDirectory(environmentInfo.sourcePath);
        Directory.CreateDirectory(environmentInfo.commitPath);
    }


    public void WriteCommit(EnvironmentCommit commit)
    {
        if (ownership == Ownership.Local)
        {
            commit.stateTime = DateTime.Now.Ticks; //TODO use cluster time 
        }

        //WriteCommit
        File.WriteAllText(commitPath + commit.stateTime.ToString("D20") + "_" + commit.origin + ".json", commit.Serialize());

        //UpdateSource
        for (int i = 0; i < commit.changes.Count; i++)
        {
            SerializedComponent change = commit.changes[i];
            File.WriteAllText(sourcePath + change.id + ".json", change.ToJson(typeof(Configurable)));
        }

        for (int i = 0; i < commit.delete.Count; i++)
        {
            string deleteId = commit.delete[i];
            File.Delete(sourcePath + deleteId + ".json");
        }

        commitInfos.Add(new EnvironmentCommitInfo(commit));
    }




    public string Clone()
    {
        lock (commitInfos)
        {
            List<string> serializedComponents = new List<string>();
            string[] componentFilePaths = Directory.GetFiles(sourcePath, "*.json");
            for (int i = 0; i < componentFilePaths.Length; i++)
            {
                string componentFilePath = componentFilePaths[i];
                try
                {
                    serializedComponents.Add(File.ReadAllText(componentFilePath));
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    Debug.LogError($"Failed to load component file {componentFilePath}");
                }
            }
            return EnvironmentCommit.CreateFromSerialized(commitInfos.Last().stateTime, OwnerShipManager.OwnershipId, serializedComponents, new List<string>());
        }
    }

    public string Pull(long lastState)
    {
        lock (commitInfos)
        {
            List<EnvironmentCommitInfo> newCommitInfos = new List<EnvironmentCommitInfo>();
            int index = commitInfos.BinarySearch(new EnvironmentCommitInfo(lastState, ""), Comparer<EnvironmentCommitInfo>.Create((a, b) => a.stateTime.CompareTo(b.stateTime)));

            if (index >= 0)
            {
                index = index + 1;
            }
            else
            {
                index = ~index;
            }
            newCommitInfos = commitInfos.Skip(index).ToList();

            List<string> newCommits = new List<string>();

            for (int i = 0; i < newCommitInfos.Count; i++)
            {
                EnvironmentCommitInfo commitInfo = newCommitInfos[i];
                newCommits.Add(File.ReadAllText(commitPath + commitInfo.GetFileName()));//EnvironmentCommit.Deserialize()
            }
            return "[" + string.Join(",", newCommits) + "]";
        }
    }



    public List<EnvironmentCommitInfo> commitInfos = new List<EnvironmentCommitInfo>();

    public static RobotEnvironment Load(EnvironmentInfo environmentInfo)
    {


        List<SerializedComponent> serializedComponents = new List<SerializedComponent>();
        string[] componentFilePaths = Directory.GetFiles(environmentInfo.sourcePath, "*.json");
        for (int i = 0; i < componentFilePaths.Length; i++)
        {
            string componentFilePath = componentFilePaths[i];
            try
            {
                serializedComponents.Add(ConfigurationUtillity.DeserializeComponentV2(File.ReadAllText(componentFilePath)));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Debug.LogError($"Failed to load component file {componentFilePath}");
            }
        }
        ConfigurationUtillity.InstantiateConfigurationV2(serializedComponents, new Dictionary<string, RobotObject>());

        RobotEnvironment environment = serializedComponents.First(val => val.instance.GetType() == typeof(RobotEnvironment)).instance as RobotEnvironment;
        string[] commitFilePaths = Directory.GetFiles(environmentInfo.commitPath, "*.json");
        for (int i = 0; i < commitFilePaths.Length; i++)
        {
            environment.commitInfos.Add(new EnvironmentCommitInfo(commitFilePaths[i]));
        }
        environment.commitInfos = environment.commitInfos.OrderBy(val => val.stateTime).ToList();

        return environment;
    }


    public static RobotEnvironment LoadClone(EnvironmentCommit commit)
    {

        List<SerializedComponent> serializedComponents = commit.changes;

        ConfigurationUtillity.InstantiateConfigurationV2(serializedComponents, new Dictionary<string, RobotObject>());

        RobotEnvironment environment = serializedComponents.First(val => val.instance.GetType() == typeof(RobotEnvironment)).instance as RobotEnvironment;

        environment.commitInfos = new List<EnvironmentCommitInfo>() { new EnvironmentCommitInfo(commit) };
        environment.commitState = commit.stateTime;

        return environment;
    }







    [Serializable]
    public class EnvironmentCommitInfo
    {
        public long stateTime;
        public string origin;


        public EnvironmentCommitInfo()
        {

        }
        public EnvironmentCommitInfo(long stateTime, string origin)
        {
            this.stateTime = stateTime;
            this.origin = origin;
        }
        public EnvironmentCommitInfo(EnvironmentCommit commit)
        {
            stateTime = commit.stateTime;
            origin = commit.origin;
        }

        public EnvironmentCommitInfo(string filename)
        {
            filename = Path.GetFileNameWithoutExtension(filename);
            string[] s = filename.Split("_");
            stateTime = long.Parse(s[0]);
            origin = s[1];
        }

        public string GetFileName()
        {
            return stateTime.ToString("D20") + "_" + origin + ".json";
        }
    }

    [Serializable]
    public class EnvironmentCommit
    {

        public long stateTime = DateTime.Now.Ticks; //TODO strategy to make sure statetime is in order for all commits (maybe queue commit from Leader to get next commitstatetime)
        public string origin;
        public List<SerializedComponent> changes = new List<SerializedComponent>();
        public List<string> delete = new List<string>();



        public EnvironmentCommit() { }
        public EnvironmentCommit(List<RobotObject> modified_created, List<string> deleted, string origin)
        {
            this.origin = origin;
            for (int i = 0; i < modified_created.Count; i++)
            {

            }
            changes = ConfigurationUtillity.SerializeConfigurationV2(modified_created, typeof(Configurable));
            delete = deleted;
        }

        public static string CreateFromSerialized(long stateTime, string origin, List<string> changes, List<string> delete)
        {
            using (System.IO.TextWriter twriter = new System.IO.StringWriter())
            {
                using (JsonTextWriter writer = new JsonTextWriter(twriter))
                {
                    writer.WriteStartObject();

                    writer.WritePropertyName("origin");
                    writer.WriteValue(origin);
                    writer.WritePropertyName("stateTime");
                    writer.WriteValue(stateTime);
                    writer.WritePropertyName("changes");
                    writer.WriteStartArray();
                    writer.WriteRaw(string.Join(",", changes));
                    writer.WriteEndArray();
                    writer.WritePropertyName("delete");
                    writer.WriteStartArray();
                    for (int i = 0; i < delete.Count; i++)
                    {
                        writer.WriteValue(delete[i]);
                    }
                    writer.WriteEndArray();
                    writer.WriteEndObject();

                }
                return twriter.ToString();
            }
        }




        public string Serialize()
        {

            using (System.IO.TextWriter twriter = new System.IO.StringWriter())
            {
                using (JsonTextWriter writer = new JsonTextWriter(twriter))
                {
                    writer.WriteStartObject();

                    writer.WritePropertyName("origin");
                    writer.WriteValue(origin);
                    writer.WritePropertyName("stateTime");
                    writer.WriteValue(stateTime);

                    writer.WritePropertyName("changes");
                    writer.WriteStartArray();
                    for (int i = 0; i < changes.Count; i++)
                    {
                        changes[i].ToJson(writer, typeof(Configurable));
                    }
                    writer.WriteEndArray();
                    writer.WritePropertyName("delete");
                    writer.WriteStartArray();
                    for (int i = 0; i < delete.Count; i++)
                    {
                        writer.WriteValue(delete[i]);
                    }
                    writer.WriteEndArray();



                    writer.WriteEndObject();

                }
                return twriter.ToString();
            }
        }

        public static EnvironmentCommit Deserialize(string serialized)
        {
            EnvironmentCommit result = new EnvironmentCommit();

            List<SerializedComponent> serializedComponents = new List<SerializedComponent>();
            using (System.IO.TextReader treader = new System.IO.StringReader(serialized))
            {
                using (JsonTextReader reader = new JsonTextReader(treader))
                {
                    reader.Read();
                    if (reader.TokenType != JsonToken.StartObject) { throw new Exception("Expected StartObject"); }
                    reader.Read();
                    result.origin = SerializationUtility.ReadProperty<string>("origin", reader);
                    result.stateTime = SerializationUtility.ReadProperty<long>("stateTime", reader);

                    SerializationUtility.ReadArray("changes", reader, () =>
                    {
                        result.changes.Add(SerializedComponent.FromJson(reader));
                        reader.Read();
                    });
                    SerializationUtility.ReadArray("delete", reader, () =>
                    {
                        result.delete.Add(reader.Value as string);
                        reader.Read();
                    });
                    if (reader.TokenType != JsonToken.EndObject) { throw new Exception("Expected EndObject. Got: " + reader.TokenType); }
                    reader.Read();
                }
            }
            return result;
        }
        public static List<EnvironmentCommit> DeserializeMultpile(string serialized)
        {
            List<EnvironmentCommit> result = new List<EnvironmentCommit>();

            List<SerializedComponent> serializedComponents = new List<SerializedComponent>();
            using (System.IO.TextReader treader = new System.IO.StringReader(serialized))
            {
                using (JsonTextReader reader = new JsonTextReader(treader))
                {
                    reader.Read();
                    if (reader.TokenType != JsonToken.StartArray) { throw new Exception("Expected StartArray Got: " + reader.TokenType); }
                    reader.Read();
                    while (reader.TokenType != JsonToken.EndArray && reader.TokenType != JsonToken.None)
                    {
                        EnvironmentCommit current = new EnvironmentCommit();

                        if (reader.TokenType != JsonToken.StartObject) { throw new Exception("Expected StartObject Got: " + reader.TokenType); }
                        reader.Read();
                        current.origin = SerializationUtility.ReadProperty<string>("origin", reader);
                        current.stateTime = SerializationUtility.ReadProperty<long>("stateTime", reader);

                        SerializationUtility.ReadArray("changes", reader, () =>
                        {
                            current.changes.Add(SerializedComponent.FromJson(reader));
                            reader.Read();
                        });
                        SerializationUtility.ReadArray("delete", reader, () =>
                        {
                            current.delete.Add(reader.Value as string);
                            reader.Read();
                        });
                        if (reader.TokenType != JsonToken.EndObject) { throw new Exception("Expected EndObject. Got: " + reader.TokenType); }
                        reader.Read();
                        result.Add(current);
                    }
                }
            }
            return result;
        }

        public static EnvironmentCommit Deserialize(JsonTextReader reader)
        {
            EnvironmentCommit result = new EnvironmentCommit();

            List<SerializedComponent> serializedComponents = new List<SerializedComponent>();
            if (reader.TokenType != JsonToken.StartObject) { throw new Exception("Expected StartObject"); }
            reader.Read();
            result.origin = SerializationUtility.ReadProperty<string>("origin", reader);
            result.stateTime = SerializationUtility.ReadProperty<long>("stateTime", reader);

            SerializationUtility.ReadArray("changes", reader, () =>
            {
                result.changes.Add(SerializedComponent.FromJson(reader));
                reader.Read();
            });
            SerializationUtility.ReadArray("delete", reader, () =>
            {
                result.delete.Add(reader.Value as string);
                reader.Read();
            });
            if (reader.TokenType != JsonToken.EndObject) { throw new Exception("Expected EndObject. Got: " + reader.TokenType); }
            reader.Read();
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
