using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Web;
using UnityEngine;
using UnityEngine.Networking;

public class Cluster : MonoBehaviour
{
    private static Cluster _main;
    public static Cluster main
    {
        get
        {
            if (_main == null)
            {
                _main = FindAnyObjectByType<Cluster>();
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
    public DiscoveredNodeInfo DEBUG_Middleman;

    public static int DiscoveryPort = 42069;
    public static int ApiPort = 42024;

    public string currentCommitId;

    public string sessionId = string.Empty;

    private string serverUrl;
#if UNITY_WEBGL
    [DllImport("__Internal")]
    private static extern string GetURLFromPage();
#endif
    public IEnumerator Initialize()
    {
        _main = this;


#if UNITY_EDITOR || UNITY_STANDALONE_WIN

        if (File.Exists(Application.dataPath + "/ip.txt")) {
            serverUrl = $"http://{File.ReadAllText(Application.dataPath + "/ip.txt")}";
        } else {
            File.WriteAllText(Application.dataPath + "/ip.txt", "0.0.0.0");
        }

#else
#if UNITY_WEBGL 
        var url = new Uri(GetURLFromPage());
        serverUrl = url.GetLeftPart(UriPartial.Authority);
        Debug.Log(serverUrl);

        WebGLInput.captureAllKeyboardInput = true;
#endif
#endif
        Debug.Log("ServerUrl is " +  serverUrl);
        yield return node.Initialize();


    }

    public void Update()
    {

        lock (discoveryLock)
        {
            if (discoveredNodes.Count > 0)
            {
                discoveredNodes = discoveredNodes.Where(val => (DateTime.Now - val.Value.discoveryTime).TotalSeconds < 60).ToDictionary(val => val.Key, val => val.Value);
            }
            discoveredNodesList = discoveredNodes.Select(val => val.Value).ToList();
#if UNITY_EDITOR
            DEBUG_LeaderNodeInfo = leaderNodeInfo;
            DEBUG_Middleman = middleman;
#endif
        }
    }

    public static void OnNodeDiscovered(DiscoveredNodeInfo discoveredNodeInfo)
    {

        lock (discoveryLock)
        {
            if (!discoveredNodes.TryAdd(discoveredNodeInfo.nodeId, discoveredNodeInfo))
            {
                discoveredNodes[discoveredNodeInfo.nodeId] = discoveredNodeInfo;
            }
            if (EnvironmentManager.main != null && EnvironmentManager.main.activeEnvironment != null && !string.IsNullOrWhiteSpace(EnvironmentManager.main.activeEnvironment.id))
            {
                discoveredNodes.TryGetValue(EnvironmentManager.main.activeEnvironment.ownerId, out leaderNodeInfo);
            }
        }
    }

   

    public static void OnNodesDiscovered(DiscoveredNodeInfo discoveredMiddleman, List<DiscoveredNodeInfo> discoveredNodeInfos)
    {
        middleman = discoveredMiddleman;
        for (int i = 0; i < discoveredNodeInfos.Count; i++)
        {
            OnNodeDiscovered(discoveredNodeInfos[i]);
        }
    }
    public IEnumerator GetClusterNodes(Action<DiscoveredNodeInfo, List<DiscoveredNodeInfo>> callback) {
        yield return GetRequest<HttpResponse<List<DiscoveredNodeInfo>>>(new DiscoveredNodeInfo(System.Net.IPAddress.Parse(new Uri(serverUrl).Host), new DiscoveryMessage(null, null)), new("api/listnodes"), delegate (bool success, HttpResponse<List<DiscoveredNodeInfo>> response) {
            if (success) {
                var nodes = response.result;
                var middleman = nodes[0];
                middleman.ip = new Uri(serverUrl).Host.ToString();
                callback(middleman, nodes.Skip(1).ToList());
            } else {
                callback(null, null);
            }
        });
    }

    public IEnumerator RealtimeCommand(RealtimeControllCommand cmd) {
        yield return PostRequest(middleman, new($"api/cmd"), cmd.Serialize(), delegate(bool success) {
            if (!success) {
                Debug.LogError("RealtimeCommand " + cmd.fieldName + " failed");
            }
        });
    }
    public IEnumerator Commit(EnvironmentInfo environmentInfo, RobotEnvironment.EnvironmentCommit commit, bool retry, Action<RobotEnvironment.EnvironmentCommit, bool> commitCallback)
    {

        while (true)
        {
            bool done = false;
            float newRequestDelay = 1;
            DiscoveredNodeInfo requestNode;
            if (middleman.Valid)
            {
                requestNode = middleman;
            }
            else if (discoveredNodes.TryGetValue(environmentInfo.owner, out requestNode))
            {

            }
            else
            {
                requestNode = null;
            }
            if (requestNode != null)
            {
                var postData = commit.Serialize();

                yield return PostRequest(requestNode, new("api/commit", ("environmentId", environmentInfo.id)), postData, delegate (bool success)
                {
                    if (success)
                    {
                        newRequestDelay = newRequestDelay * 2;
                        try
                        {
                            commitCallback.Invoke(commit, true);
                        }
                        catch (Exception e)
                        {
                            UnityEngine.Debug.LogException(e);
                        }
                    }
                    else
                    {
                        newRequestDelay = 1;
                    }
                    done = success;
                });
            }
            else
            {
                Debug.LogError($"Commit failed: Could not find owner node of environment {JsonUtility.ToJson(environmentInfo, true)}");
                newRequestDelay = 1;
            }

            if (done)
            {
                yield break;
            }

            if (!retry)
            {
                try
                {
                    commitCallback.Invoke(commit, false);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
                yield break;
            }

            Debug.LogError($"Retrying Commit in {newRequestDelay} seconds. ");

            yield return new WaitForSeconds(newRequestDelay);
        }
    }

    private static DiscoveredNodeInfo GetRequestNode(EnvironmentInfo environmentInfo)
    {
        DiscoveredNodeInfo requestNode;
        if (middleman.Valid)
        {
            requestNode = middleman;
        }
        else if (discoveredNodes.TryGetValue(environmentInfo.owner, out requestNode))
        {

        }
        else
        {
            requestNode = null;
        }

        return requestNode;
    }
    public IEnumerator GetClock(EnvironmentInfo environmentInfo, Action<bool, string> clockCallback) {
        DiscoveredNodeInfo requestNode = GetRequestNode(environmentInfo);

        if (requestNode != null) {
            yield return GetRequest(requestNode, new("api/getclock"), clockCallback);
        } else {
            Debug.LogError($"Pull failed: Could not find owner node of environment {JsonUtility.ToJson(environmentInfo, true)}");
        }
    }

    public IEnumerator Pull(EnvironmentInfo environmentInfo, long lastCommitState, Action<bool, string> pullCallback)
    {
        DiscoveredNodeInfo requestNode = GetRequestNode(environmentInfo);

        if (requestNode != null)
        {
            yield return GetRequest(requestNode, new("api/pull", ("environmentId", environmentInfo.id), ("state", lastCommitState)), pullCallback);
        }
        else
        {
            Debug.LogError($"Pull failed: Could not find owner node of environment {JsonUtility.ToJson(environmentInfo, true)}");
        }
    }

    public IEnumerator GetRealtime(EnvironmentInfo environmentInfo, string robotId, Action<bool, string> realtimeCallback)
    {
        DiscoveredNodeInfo requestNode = GetRequestNode(environmentInfo);

        if (requestNode != null)
        {
            yield return GetRequest(requestNode, new("api/realtime", ("robotid", robotId)), realtimeCallback);
        }
        else
        {
            Debug.LogError($"GetRealtime failed: Could not find owner node of environment {JsonUtility.ToJson(environmentInfo, true)}");
        }
    }

    public IEnumerator Clone(EnvironmentInfo environmentInfo, bool retry, Action<string> cloneCallback)
    {
        while (true)
        {
            bool done = false;
            float newRequestDelay = 1;
            DiscoveredNodeInfo requestNode = GetRequestNode(environmentInfo);
            if (requestNode != null)
            {
                yield return GetRequest(requestNode, new("api/clone", ("environmentId", environmentInfo.id)), delegate (bool success, string serializedPull)
                {

                    if (success)
                    {
                        newRequestDelay = newRequestDelay * 2;
                        try
                        {
                            cloneCallback(serializedPull);
                        }
                        catch (Exception e)
                        {
                            UnityEngine.Debug.LogException(e);
                            success = false;
                        }
                    }
                    else
                    {
                        newRequestDelay = 1;
                    }
                    done = success;
                });
            }
            else
            {
                Debug.LogError($"Clone failed: Could not find owner node of environment {JsonUtility.ToJson(environmentInfo, true)}");
                newRequestDelay = 1;
            }

            if (done)
            {
                yield break;
            }

            if (!retry)
            {
                try
                {
                    cloneCallback.Invoke(null);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
                yield break;
            }

            Debug.LogError($"Retrying Clone in {newRequestDelay} seconds. ");

            yield return new WaitForSeconds(newRequestDelay);
        }
    }

    public IEnumerator Login(EnvironmentInfo environmentInfo, string user, string pw, Action<bool, string> callback)
    {
        DiscoveredNodeInfo requestNode = GetRequestNode(environmentInfo);

        if (requestNode != null)
        {
            yield return GetRequest(requestNode, new("session/login", ("user", user), ("pw", pw)), callback);
        }
        else
        {
            Debug.LogError($"Login failed: Could not find owner node of environment {JsonUtility.ToJson(environmentInfo, true)}");
        }
    }

    public IEnumerator UpdateSession(EnvironmentInfo environmentInfo, SessionData sessionData, Action<bool> callback)
    {
        DiscoveredNodeInfo requestNode = GetRequestNode(environmentInfo);

        if (requestNode != null)
        {
            string data = JsonConvert.SerializeObject(sessionData);
            yield return PostRequest(requestNode, new("session/login", ("id", sessionId)), data, callback);
        }
        else
        {
            Debug.LogError($"UpdateSession failed: Could not find owner node of environment {JsonUtility.ToJson(environmentInfo, true)}");
        }
    }

    static string GenerateURL(DiscoveredNodeInfo nodeInfo, string method, (string name, object val)[] parameters)
    {
        string url = method;
        if (parameters.Length > 0)
        {
            url += "?";
        }
        url += string.Join("&", parameters.Select(val => val.name + "=" + HttpUtility.UrlEncode(val.val.ToString())));
        return "http://" + UserAuth.main.GetAuth() + nodeInfo.ip + ":" + ApiPort + "/" + url;
    }

    public class RequestInfo
    {
        public string methodName;
        public (string name, object val)[] parameters;
        public RequestInfo(string methodName, params (string name, object val)[] parameters)
        {
            this.methodName = methodName;
            this.parameters = parameters;
        }
    }

    IEnumerator GetRequest<T>(DiscoveredNodeInfo nodeInfo, RequestInfo requestInfo, Action<bool, T> callback)
    {
        string path = null;
        try
        {
            //return userIdentity != null && userIdentity.Name == "truuser" && userIdentity.Password == "3fsd0i=)I";
            //
            path = GenerateURL(nodeInfo, requestInfo.methodName, requestInfo.parameters);

        }
        catch (Exception e)
        {
            Debug.LogException(e);
            callback?.Invoke(false, default(T));
            yield break;
        }

        using (UnityWebRequest webRequest = UnityWebRequest.Get(path))
        {
            yield return webRequest.SendWebRequest();

            switch (webRequest.result)
            {
                case UnityWebRequest.Result.Success:
                    try
                    {
                        //Debug.Log(path + "\n" + webRequest.downloadHandler.text);
                        T result;
                        if (typeof(T) == typeof(string))
                        {
                            result = (T)(object)webRequest.downloadHandler.text;
                        }
                        else
                        {
                            result = JsonUtility.FromJson<T>(webRequest.downloadHandler.text);
                        }
                        try
                        {
                            callback?.Invoke(true, result);
                        }
                        catch (Exception e)
                        {
                            Debug.LogException(e);
                        }
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e);
                        callback?.Invoke(false, default(T));
                    }
                    break;
                case UnityWebRequest.Result.ConnectionError:
                case UnityWebRequest.Result.ProtocolError:
                case UnityWebRequest.Result.DataProcessingError:
                default:
                    // Debug.LogError(path + ":\nError: " + webRequest.error);
                    callback?.Invoke(false, default(T));
                    break;
            }
        }
    }

    IEnumerator Login() {
        yield return null;
    }

    IEnumerator PostRequest(DiscoveredNodeInfo nodeInfo, RequestInfo requestInfo, object postData, Action<bool> callback) {

        string path = null;
        try
        {
            path = GenerateURL(nodeInfo, requestInfo.methodName, requestInfo.parameters);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            callback?.Invoke(false);
            yield break;
        }
        string postString = postData.ToString();
        using (UnityWebRequest webRequest = UnityWebRequest.Post(path, postString, "application/json"))
        {


            //using (UnityWebRequest webRequest = UnityWebRequest.PostWwwForm(path, postData.ToString())) {
            //    webRequest.SetRequestHeader("content-type", "application/json");
            yield return webRequest.SendWebRequest();
            switch (webRequest.result)
            {
                case UnityWebRequest.Result.Success:
                    callback?.Invoke(true);
                    break;
                case UnityWebRequest.Result.ConnectionError:
                case UnityWebRequest.Result.DataProcessingError:
                case UnityWebRequest.Result.ProtocolError:
                    Debug.LogError(path + ":\nHTTP Error: " + webRequest.error);
                    callback?.Invoke(false);
                    break;
            }
        }
    }

    public IEnumerator ListFiles(string path, string[] extensions, Action<bool, FileInformations> callback)
    {
        if (node.state == ClusterNode.NodeState.Guest)
        {
            yield return GetRequest(middleman, new("file/list", ("path", path), ("extensions", string.Join("|", extensions))), callback);
        }
        else
        {
            callback.Invoke(true, FileManager.main.ListFiles(path, extensions));
        }
    }
    public IEnumerator SaveFile(string path, string content, Action<bool> callback)
    {
        if (node.state == ClusterNode.NodeState.Guest)
        {
            yield return PostRequest(middleman, new("file/save", ("path", path)), content, callback);
        }
        else
        {
            FileManager.main.SaveFile(path, content);
            callback.Invoke(true);
        }
    }
    public IEnumerator LoadFile(string path, Action<bool, string> callback)
    {
        if (node.state == ClusterNode.NodeState.Guest)
        {
            yield return GetRequest(middleman, new("file/load", ("path", path)), callback);
        }
        else
        {
            callback.Invoke(true, FileManager.main.LoadFile(path));
        }
    }

    public IEnumerator DeleteFile(string path, Action<bool, string> callback)
    {
        if (node.state == ClusterNode.NodeState.Guest)
        {
            yield return GetRequest<string>(middleman, new("file/delete", ("path", path)), callback);
        }
        else
        {
            callback.Invoke(true, FileManager.main.DeleteFile(path).ToString());
        }
    }





}
