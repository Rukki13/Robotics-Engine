using System;
using System.Net.Sockets;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Threading;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using System.Collections;
using Newtonsoft.Json.Linq;
using UnityEditor.AssetImporters;


public class ClusterNode : MonoBehaviour
{
    private static ClusterNode _main;
    public static ClusterNode main {
        get {
            if (_main == null) {
                _main = FindObjectOfType<ClusterNode>();
            }
            return _main;
        }
    }
    public string id;

    public NodeState state;
    public enum NodeState {
        Undefined,
        Follower,
        Candidate,
        Leader,
        Guest,
    }

#if UI
    public IEnumerator Initialize() {
        id = OwnerShipManager.OwnershipId;
        state = NodeState.Guest;
        yield return ReceiveClusterNodes();
        StartCoroutine(StartListening());
    }



    IEnumerator StartListening() {
        while (true) {
            yield return ReceiveClusterNodes();

            yield return new WaitForSeconds(5);
        }
    }

    IEnumerator ReceiveClusterNodes() {
        while (true) {
            Debug.Log("GetNodes Start");
            bool success = false;
            yield return AgvClient.main.GetClusterNodes(delegate (DiscoveredNodeInfo middleman, List<DiscoveredNodeInfo> discoveredNodeInfos) {
                if (discoveredNodeInfos != null && discoveredNodeInfos.Count > 0) {
                    Cluster.OnNodesDiscovered(middleman, discoveredNodeInfos);
                    success = true;
                }
            });
            Debug.Log("GetNodes Done");

            if (success) {
                yield break;
            } else {
                Debug.LogError("GetNodes Failed");
                yield return new WaitForSeconds(1);
            }
            yield break;
        }
    }


#else
    public DiscoveryMessage nodeDiscoveryMessage;
    public DiscoveredNodeInfo nodeDiscoveryInfo { get { return new DiscoveredNodeInfo(new IPAddress(0), nodeDiscoveryMessage); } }

    public IEnumerator Initialize () {
        id = OwnerShipManager.OwnershipId;
        cts?.Cancel();
        cts = new CancellationTokenSource();
        var token = cts.Token;
        var broadcasterTask = StartBroadcasting(token);
        var listenerTask = StartListening(token);
        yield return null;
    }


    CancellationTokenSource cts;

    private void OnDestroy() {
        cts?.Cancel();
    }

    private void OnApplicationQuit() {
        cts?.Cancel();
    }

    static async Task StartListening(CancellationToken token) {
        using var udpClient = new UdpClient(Cluster.DiscoveryPort);
        Debug.Log("Listening for discovery messages...");

        while (!token.IsCancellationRequested) {
            var receiveTask = udpClient.ReceiveAsync();
            var completed = await Task.WhenAny(receiveTask, Task.Delay(-1, token));

            if (completed == receiveTask) {
                var result = receiveTask.Result;
                var message = Encoding.UTF8.GetString(result.Buffer);
                var sender = result.RemoteEndPoint;
                Debug.Log($"[RECV] '{message}' from {sender}");
                try {
                    var discoveryMessage = JsonUtility.FromJson<DiscoveryMessage>(message);
                    var discoveredNodeInfo = new DiscoveredNodeInfo(sender.Address, discoveryMessage);
                    Cluster.OnNodeDiscovered(discoveredNodeInfo);

                } catch (Exception e) {
                    Debug.LogException(e);
                }
            }
        }
    }
    async Task StartBroadcasting(CancellationToken token) {
        using var udpClient = new UdpClient();
        udpClient.EnableBroadcast = true;

        var endpoint = new IPEndPoint(IPAddress.Broadcast, Cluster.DiscoveryPort);
        while (!token.IsCancellationRequested &&
            (EnvironmentManager.main == null || EnvironmentManager.main.currentEvironment == null || string.IsNullOrWhiteSpace(EnvironmentManager.main.currentEvironment.id))) {
            try {
                await Task.Delay(100, token); 
            } catch (TaskCanceledException) {
                return;
            }
        }
        await Task.Delay(100, token);

        while (!token.IsCancellationRequested) {
           
            try {
                switch (EnvironmentManager.main.currentEvironment.ownership) {
                    case Ownership.Local:
                        state = ClusterNode.NodeState.Leader;
                        break;
                    case Ownership.Remote:
                        state = ClusterNode.NodeState.Follower;
                        break;
                    case Ownership.Undefined:
                    default:
                        state = ClusterNode.NodeState.Undefined;
                        break;
                }
                nodeDiscoveryMessage = new DiscoveryMessage(OwnerShipManager.OwnershipId, EnvironmentManager.main.currentEvironment.id, EnvironmentManager.main.currentEvironment.name);
                var message = Encoding.UTF8.GetBytes(JsonUtility.ToJson(nodeDiscoveryMessage));

                await udpClient.SendAsync(message, message.Length, endpoint);
                Debug.Log("[BROADCAST] Discovery message sent.");
                await Task.Delay(5000, token);
            } catch (TaskCanceledException) {
                break;
            }catch(Exception e) {
                Debug.LogException(e);
            }
        }
    }

#endif

}

[Serializable]
public class DiscoveredNodeInfo {
    public string ip;
    public string nodeId;
    public string envId;
    public string envName;
    public long discoveryTicks;
    public DateTime discoveryTime { get { return new DateTime(discoveryTicks); } set { discoveryTicks = value.Ticks; } }
#if UNITY_EDITOR
    public string DEBUG_discoveryTime;
#endif
    public DiscoveredNodeInfo(IPAddress ip, DiscoveryMessage discoveryMessage) {
        this.ip = ip.ToString();
        this.nodeId = discoveryMessage.nodeId;
        this.envId = discoveryMessage.envId;
        this.envName = discoveryMessage.envName;
        discoveryTime = DateTime.Now;
#if UNITY_EDITOR
        DEBUG_discoveryTime = discoveryTime.ToLongTimeString();
#endif


    }
}

public class DiscoveryMessage {
    public string nodeId;
    public string envId;
    public string envName;

    public DiscoveryMessage(string nodeId, string envId, string envName) {
        this.nodeId = nodeId;
        this.envId = envId;
        this.envName = envName;
    }
}