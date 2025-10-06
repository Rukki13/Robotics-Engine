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

using System.Collections.Specialized;
using UnityEngine.Profiling;


public class ClusterNode : MonoBehaviour
{
    private static ClusterNode _main;
    public static ClusterNode main
    {
        get
        {
            if (_main == null)
            {
                _main = FindObjectOfType<ClusterNode>();
            }
            return _main;
        }
    }
    public string id;

    public NodeState state;
    public enum NodeState
    {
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
                if (middleman != null && discoveredNodeInfos != null) {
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

    CancellationTokenSource cts;
    public IEnumerator Initialize()
    {
        id = OwnerShipManager.OwnershipId;
        cts?.Cancel();
        cts = new CancellationTokenSource();
        var token = cts.Token;
        Task.Run(() => StartBroadcasting(token));
        Task.Run(() => StartDiscovery(token));
        //Task.Run(() => StartApiServer(token));

        yield return null;
    }
    public IEnumerator StartAPIServer()
    {
        var token = cts.Token;
        Task.Run(() => StartApiServer(token));
        yield return null;
    }




    private List<Action> playerLoopRequests = new List<Action>();
    private void Update()
    {
        List<Action> _playerLoopRequests;
        lock (playerLoopRequests)
        {
            _playerLoopRequests = playerLoopRequests.ToList();
            playerLoopRequests.Clear();
        }
        for (int i = 0; i < _playerLoopRequests.Count; i++)
        {
            _playerLoopRequests[i].Invoke();
        }
    }
    private void AddPlayerLoopRequest(Action action)
    {
        lock (playerLoopRequests) { playerLoopRequests.Add(action); }
    }

    private void OnDestroy()
    {
        cts?.Cancel();
    }

    private void OnApplicationQuit()
    {
        cts?.Cancel();
    }

    static async Task StartDiscovery(CancellationToken token)
    {
        using var udpClient = new UdpClient(Cluster.DiscoveryPort);
        Debug.Log("Listening for discovery messages...");

        while (!token.IsCancellationRequested)
        {
            var receiveTask = udpClient.ReceiveAsync();
            var completed = await Task.WhenAny(receiveTask, Task.Delay(-1, token));

            if (completed == receiveTask)
            {
                var result = receiveTask.Result;
                var message = Encoding.UTF8.GetString(result.Buffer);
                var sender = result.RemoteEndPoint;
                Debug.Log($"[RECV] '{message}' from {sender}");
                try
                {
                    var discoveryMessage = JsonUtility.FromJson<DiscoveryMessage>(message);
                    var discoveredNodeInfo = new DiscoveredNodeInfo(sender.Address, discoveryMessage);
                    Cluster.OnNodeDiscovered(discoveredNodeInfo);

                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
        }
    }
    async Task StartBroadcasting(CancellationToken token)
    {

        using var udpClient = new UdpClient();
        udpClient.EnableBroadcast = true;

        var endpoint = new IPEndPoint(IPAddress.Broadcast, Cluster.DiscoveryPort);

        while (true)
        {
            try
            {

                if (!token.IsCancellationRequested && (EnvironmentManager.main == null || EnvironmentManager.main.activeEnvironment == null || string.IsNullOrWhiteSpace(EnvironmentManager.main.activeEnvironment.id)))
                {

                }
                else
                {
                    break;
                }

            }
            catch (TaskCanceledException)
            {
                return;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            try
            {
                await Task.Delay(100, token);
            }
            catch (TaskCanceledException)
            {
                return;
            }
        }

        await Task.Delay(100, token);

        while (!token.IsCancellationRequested)
        {

            try
            {
                switch (EnvironmentManager.main.activeEnvironment.ownership)
                {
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
                nodeDiscoveryMessage = new DiscoveryMessage(OwnerShipManager.OwnershipId, new EnvironmentInfo(EnvironmentManager.main.activeEnvironment));
                var message = Encoding.UTF8.GetBytes(JsonUtility.ToJson(nodeDiscoveryMessage));

                await udpClient.SendAsync(message, message.Length, endpoint);
                Debug.Log("[BROADCAST] Discovery message sent.");
                await Task.Delay(5000, token);
            }
            catch (TaskCanceledException)
            {
                break;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                await Task.Delay(1000, token);
            }
        }
    }



    static async Task StartApiServer(CancellationToken token)
    {
        using (var listener = new HttpListener())
        {
            listener.Prefixes.Add($"http://+:{Cluster.ApiPort}/");
            //listener.AuthenticationSchemes = AuthenticationSchemes.Basic; //AUTHDISABLE

            listener.Start();
            while (!token.IsCancellationRequested)
            {
                var contextTask = listener.GetContextAsync();

                var completedTask = await Task.WhenAny(contextTask, Task.Delay(Timeout.Infinite, token));
                if (completedTask == contextTask)
                {
                    _ = Task.Run(() => HandleAPIRequestAsync(contextTask.Result, token), token);
                }
            }
            listener.Stop();
            listener.Close();
        }

    }


    public class HttpData<T>
    {
        public T data;
    }

    static bool IsAuthorized(HttpListenerBasicIdentity userIdentity)
    {
        return userIdentity != null && UserAuth.main.IsAuthorized(userIdentity.Name, userIdentity.Password);
    }


    static async Task HandleAPIRequestAsync(HttpListenerContext context, CancellationToken token)
    {
        var request = context.Request;
        var response = context.Response;
        var user = context.User;

        if (request.HttpMethod == "OPTIONS")
        {
            // CORS Headers must still be sent on OPTIONS too!
            response.AddHeader("Access-Control-Allow-Origin", "*");
            response.AddHeader("Access-Control-Allow-Methods", "*");
            response.AddHeader("Access-Control-Allow-Headers", "*");

            response.StatusCode = 204; // No Content
            response.Close();
            return;
        }
        response.AppendHeader("Access-Control-Allow-Origin", "*");

        if (!(request.HttpMethod == "GET" && (request.Url.AbsolutePath == "/api/pull" || request.Url.AbsolutePath == "/api/realtime")))
        {
            Debug.Log($"{request.HttpMethod} {request.Url.AbsolutePath} {user}");
        }

        //if (!IsAuthorized(user.Identity as HttpListenerBasicIdentity)) { //AUTHDISABLE
        //    context.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
        //    context.Response.Close();
        //    return;
        //}

        try
        {
            NameValueCollection queryParameters = request.QueryString;

            if (request.Url.AbsolutePath.StartsWith("/api"))
            {

                if (request.HttpMethod == "GET" && request.Url.AbsolutePath == "/api/clone")
                {
                    string json = "{}";
                    bool success = false;

                    try
                    {
                        json = EnvironmentManager.main.activeEnvironment.Clone();
                        success = true;
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e);
                    }

                    response.ContentType = "application/json";

                    if (success)
                    {
                        response.StatusCode = (int)HttpStatusCode.OK;
                    }
                    else
                    {
                        response.StatusCode = (int)HttpStatusCode.InternalServerError;
                    }
                    byte[] buffer = Encoding.UTF8.GetBytes(json);
                    await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
                }
                else if (request.HttpMethod == "GET" && request.Url.AbsolutePath == "/api/pull")
                {

                    long.TryParse(queryParameters["state"], out long lastState);
                    string json = "{}";
                    bool success = false;

                    if (lastState == 0)
                    {
                        response.StatusCode = (int)HttpStatusCode.NotAcceptable;
                    }
                    else
                    {
                        try
                        {
                            json = EnvironmentManager.main.activeEnvironment.Pull(lastState);
                            success = true;
                        }
                        catch (Exception e)
                        {
                            Debug.LogException(e);
                        }
                    }

                    response.ContentType = "application/json";

                    if (success)
                    {
                        response.StatusCode = (int)HttpStatusCode.OK;
                    }
                    else
                    {
                        response.StatusCode = (int)HttpStatusCode.InternalServerError;
                    }
                    byte[] buffer = Encoding.UTF8.GetBytes(json);
                    await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
                }
                else if (request.HttpMethod == "POST" && request.Url.AbsolutePath == "/api/commit")
                {


                    string json = "{}";
                    bool success = false;
                    bool done = false;

                    using var reader = new System.IO.StreamReader(request.InputStream, request.ContentEncoding);
                    string requestBody = await reader.ReadToEndAsync();
                    string contentType = request.ContentType ?? "";


                    Cluster.main.node.AddPlayerLoopRequest(delegate ()
                    {
                        try
                        {
                            //TODO routing of ownerstuff
                            var commit = RobotEnvironment.EnvironmentCommit.Deserialize(requestBody);

                            EnvironmentManager.main.activeEnvironment.Commit(commit, delegate (RobotEnvironment.EnvironmentCommit commit, bool _success)
                            {
                                success = true;
                                done = true;
                            });

                            success = true;
                        }
                        catch (Exception e)
                        {
                            Debug.LogException(e);
                        }
                        finally
                        {
                            done = true;
                        }
                    });
                    while (!done)
                    {
                        await Task.Delay(16, token);
                    }

                    response.ContentType = "application/json";

                    if (success)
                    {
                        response.StatusCode = (int)HttpStatusCode.OK;
                    }
                    else
                    {
                        response.StatusCode = (int)HttpStatusCode.InternalServerError;
                    }
                    byte[] buffer = Encoding.UTF8.GetBytes(json);
                    await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
                }
                else if (request.HttpMethod == "GET" && request.Url.AbsolutePath == "/api/realtime")
                {

                    string json = "{}";
                    bool success = false;
                    bool done = false;

                    using var reader = new System.IO.StreamReader(request.InputStream, request.ContentEncoding);
                    string requestBody = await reader.ReadToEndAsync();
                    string contentType = request.ContentType ?? "";

                    var robotid = queryParameters["robotid"];

                    Cluster.main.node.AddPlayerLoopRequest(delegate ()
                    {
                        try
                        {
                            var conrigurationRoots = FindObjectsOfType<RobotConrigurationRoot>();
                            var configurationRoot = conrigurationRoots.FirstOrDefault(val => val.id == robotid);
                            if (configurationRoot == null)
                            {
                                configurationRoot = conrigurationRoots[0];
                            }
                            Profiler.BeginSample("Serialize2");
                            //var asdf = ConfigurationUtillity.SerializeConfigurationV2(configurationRoot.GetComponent<RobotTransform>(), typeof(Realtime));

                            Profiler.EndSample();

                            Profiler.BeginSample("Serialize3");
                            var asdf2 = ConfigurationUtillity.SerializeConfigurationV3(configurationRoot.GetComponent<RobotTransform>(), typeof(Realtime));
                            Profiler.EndSample();

                            Profiler.BeginSample("ToJson");

                            json = ConfigurationUtillity.ToJson(asdf2, typeof(Realtime));

                            Profiler.EndSample();
                            success = true;
                        }
                        catch (Exception e)
                        {
                            Debug.LogException(e);
                        }
                        done = true;
                    });
                    while (!done)
                    {
                        await Task.Delay(16, token);
                    }

                    response.ContentType = "application/json";

                    if (success)
                    {
                        response.StatusCode = (int)HttpStatusCode.OK;
                    }
                    else
                    {
                        response.StatusCode = (int)HttpStatusCode.InternalServerError;
                    }
                    byte[] buffer = Encoding.UTF8.GetBytes(json);
                    await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);


                }
                else if (request.HttpMethod == "POST" && request.Url.AbsolutePath == "/api/cmd")
                {


                    string json = "{}";
                    bool success = false;
                    bool done = false;

                    using var reader = new System.IO.StreamReader(request.InputStream, request.ContentEncoding);
                    string requestBody = await reader.ReadToEndAsync();
                    string contentType = request.ContentType ?? "";

                    RealtimeControllManager.main.HandleRealtimeCommand(RealtimeControllCommand.Deserialize(requestBody));


                    response.ContentType = "application/json";

                    if (success)
                    {
                        response.StatusCode = (int)HttpStatusCode.OK;
                    }
                    else
                    {
                        response.StatusCode = (int)HttpStatusCode.InternalServerError;
                    }
                    byte[] buffer = Encoding.UTF8.GetBytes(json);
                    await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);


                }
                else if (request.HttpMethod == "POST" && request.Url.AbsolutePath == "/api/echo")
                {
                    using var reader = new System.IO.StreamReader(request.InputStream, request.ContentEncoding);
                    string requestBody = await reader.ReadToEndAsync();

                    response.ContentType = "application/json";
                    response.StatusCode = (int)HttpStatusCode.OK;

                    byte[] buffer = Encoding.UTF8.GetBytes(requestBody);
                    await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
                }
                else
                {
                    response.StatusCode = (int)HttpStatusCode.NotFound;
                    byte[] buffer = Encoding.UTF8.GetBytes("404 - Not Found");
                    await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
                }

            }
            else if (request.Url.AbsolutePath.StartsWith("/file"))
            {

                if (request.HttpMethod == "GET" && request.Url.AbsolutePath == "/file/list")
                {

                    string json = "{}";
                    bool success = false;

                    try
                    {
                        var extensions = queryParameters["extensions"];
                        json = JsonUtility.ToJson(FileManager.main.ListFiles(queryParameters["path"], extensions == null ? null : extensions.Split("|")));
                        success = true;
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e);
                    }
                    response.ContentType = "application/json";

                    if (success)
                    {
                        response.StatusCode = (int)HttpStatusCode.OK;
                    }
                    else
                    {
                        response.StatusCode = (int)HttpStatusCode.InternalServerError;
                    }

                    byte[] buffer = Encoding.UTF8.GetBytes(json);
                    await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
                }
                else if (request.HttpMethod == "GET" && request.Url.AbsolutePath == "/file/load")
                {

                    string json = "";
                    bool success = false;

                    try
                    {
                        json = FileManager.main.LoadFile(queryParameters["path"]);
                        success = true;
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e);
                    }
                    response.ContentType = "application/json";

                    if (success)
                    {
                        response.StatusCode = (int)HttpStatusCode.OK;
                    }
                    else
                    {
                        response.StatusCode = (int)HttpStatusCode.InternalServerError;
                    }

                    byte[] buffer = Encoding.UTF8.GetBytes(json);
                    await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
                }
                else if (request.HttpMethod == "POST" && request.Url.AbsolutePath == "/file/save")
                {
                    using var reader = new System.IO.StreamReader(request.InputStream, request.ContentEncoding);
                    string requestBody = await reader.ReadToEndAsync();
                    string contentType = request.ContentType ?? "";

                    string json = "{}";
                    bool success = false;

                    try
                    {
                        FileManager.main.SaveFile(queryParameters["path"], requestBody);
                        success = true;
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e);
                    }

                    response.ContentType = "application/json";
                    if (success)
                    {
                        response.StatusCode = (int)HttpStatusCode.OK;
                    }
                    else
                    {
                        response.StatusCode = (int)HttpStatusCode.InternalServerError;
                    }
                    response.Close();
                }
                else
                {
                    response.StatusCode = (int)HttpStatusCode.NotFound;
                    byte[] buffer = Encoding.UTF8.GetBytes("404 - Not Found");
                    await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
                }
            }


        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
        }
        finally
        {
            response.Close();
        }
    }


#endif

}

[Serializable]
public class DiscoveredNodeInfo
{
    public string ip;
    public string nodeId;
    public EnvironmentInfo envInfo;


    public long discoveryTicks;

    public DateTime discoveryTime { get { return new DateTime(discoveryTicks); } set { discoveryTicks = value.Ticks; } }
#if UNITY_EDITOR
    public string DEBUG_discoveryTime;
#endif
    public DiscoveredNodeInfo(IPAddress ip, DiscoveryMessage discoveryMessage)
    {
        this.ip = ip.ToString();
        this.nodeId = discoveryMessage.nodeId;
        this.envInfo = discoveryMessage.envInfo;
        discoveryTime = DateTime.Now;
#if UNITY_EDITOR
        DEBUG_discoveryTime = discoveryTime.ToLongTimeString();
#endif
    }


    public bool Valid
    {
        get
        {
            return !string.IsNullOrWhiteSpace(ip) && !string.IsNullOrWhiteSpace(nodeId) && envInfo.Valid;
        }
    }
}
[Serializable]
public class DiscoveryMessage
{
    public string nodeId;
    public EnvironmentInfo envInfo;

    public DiscoveryMessage(string nodeId, EnvironmentInfo envInfo)
    {
        this.nodeId = nodeId;
        this.envInfo = envInfo;
    }
}