using Newtonsoft.Json;
using System.Collections.Generic;
using System;
using UnityEngine;
using System.Net.Sockets;
using System.Net;
using System.Text;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Collections;

public class Cluster : MonoBehaviour
{
    private static Cluster _main;
    public static Cluster main {
        get {
            if (_main == null) {
                _main = FindObjectOfType<Cluster>();
            }

            return _main;
        }
    }

    public ClusterNode node;

    public static object discoveryLock = new object();
    public static Dictionary<string, DiscoveredNodeInfo> discoveredNodes = new Dictionary<string, DiscoveredNodeInfo>();
    public static DiscoveredNodeInfo leaderNodeInfo;
    public static DiscoveredNodeInfo middleman;
    public List<DiscoveredNodeInfo> discoveredNodesList;
    [SerializeField]
    private DiscoveredNodeInfo DEBUG_LeaderNodeInfo;
    public  DiscoveredNodeInfo DEBUG_Middleman;

    public static int DiscoveryPort = 42069;
    public string commitId;

   

    public IEnumerator Initialize() {
        _main = this;
        yield return node.Initialize();
    }



    public void Update() {

        lock (discoveryLock) {
            if (discoveredNodes.Count > 0) {
                discoveredNodes = discoveredNodes.Where(val => (DateTime.Now - val.Value.discoveryTime).TotalSeconds < 60).ToDictionary(val => val.Key, val => val.Value);
            }
            discoveredNodesList = discoveredNodes.Select(val => val.Value).ToList();
#if UNITY_EDITOR
            DEBUG_LeaderNodeInfo = leaderNodeInfo;
            DEBUG_Middleman = middleman;
#endif
        }
    }


    public static void OnNodeDiscovered(DiscoveredNodeInfo discoveredNodeInfo) {

        lock (discoveryLock) {
            if (!discoveredNodes.TryAdd(discoveredNodeInfo.nodeId, discoveredNodeInfo)) {
                discoveredNodes[discoveredNodeInfo.nodeId] = discoveredNodeInfo;
            }
            if (EnvironmentManager.main != null && EnvironmentManager.main.currentEvironment != null && !string.IsNullOrWhiteSpace(EnvironmentManager.main.currentEvironment.id)) {
                discoveredNodes.TryGetValue(EnvironmentManager.main.currentEvironment.ownerId, out leaderNodeInfo);
            }
        }
    }
    public static void OnNodesDiscovered(DiscoveredNodeInfo discoveredMiddleman, List<DiscoveredNodeInfo> discoveredNodeInfos) {
        middleman = discoveredMiddleman;
        for (int i = 0; i < discoveredNodeInfos.Count; i++) {
            OnNodeDiscovered(discoveredNodeInfos[i]);
        }
    }




    public void Commit(ClusterAction action, Action<bool> commitCallback) {

        switch (node.state) {
            case ClusterNode.NodeState.Follower:
                break;
            case ClusterNode.NodeState.Candidate:
                break;
            case ClusterNode.NodeState.Leader:
                break;
            case ClusterNode.NodeState.Guest:
                
                break;
            default:
                break;
        }
    }

    public IEnumerator Pull() {
        while (true) {

            yield return AgvClient.GetEnvironment(delegate (bool success, SerializedTransform serializedEnvironment) {
                if (success) {
                    try {
                        environment = serializedEnvironment.Instantiate(null).GetComponent<RobotEnvironment>();
                        ConfigurationUtillity.InitializeComponents(environment.transform);
                        configurationRoot = environment.transform.GetComponentInChildren<RobotConrigurationRoot>();
                    } catch (Exception e) {
                        Debug.LogException(e);
                    }
                }
            });

            try {
                UIComponentRealtimeControllManager.main.Initialize(configurationRoot);
                yield break;
            } catch (Exception e) {
                Debug.LogException(e);
            }
            yield return new WaitForSeconds(1);
        }
    }

    public void Clone() {

    }


    


    [Serializable]
    public class ClusterAction {

        public long stateTime;
        public string commitId;
        public List<SerializedTransform> create = new List<SerializedTransform>();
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

        public static ClusterAction Deserialize(string serialized) {
            ClusterAction result = new ClusterAction();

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
