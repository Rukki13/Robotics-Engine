using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using Newtonsoft.Json;
using TruOS.Shared.Utilities.Logging;


#if !UI
using System.Collections.Specialized;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
#endif
using UnityEngine;


public class ClusterNode : MonoBehaviour
{
    private static ClusterNode _main;
    public static ClusterNode main
    {
        get
        {
            if (_main == null)
            {
                _main = FindAnyObjectByType<ClusterNode>();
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
    public IEnumerator Initialize()
    {
        id = OwnerShipManager.OwnershipId;
        state = NodeState.Guest;
        yield return ReceiveClusterNodes();
        StartCoroutine(StartListening());
    }

    IEnumerator StartListening()
    {
        while (true)
        {
            yield return ReceiveClusterNodes();

            yield return new WaitForSeconds(5);
        }
    }

    IEnumerator ReceiveClusterNodes()
    {
        while (true)
        {
            //Debug.Log("GetNodes Start");
            bool success = false;
            yield return Cluster.main.GetClusterNodes(delegate (DiscoveredNodeInfo middleman, List<DiscoveredNodeInfo> discoveredNodeInfos)
            {
                if (middleman != null && discoveredNodeInfos != null)
                {
                    Cluster.OnNodesDiscovered(middleman, discoveredNodeInfos);
                    success = true;
                }
            });
            //Debug.Log("GetNodes Done");

            if (success)
            {
                yield break;
            }
            else
            {
                // MyLogger<ClusterNode>.StaticLogError("GetClusterNodes() Failed");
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
        CancellationToken token = cts.Token;
        Task.Run(() => StartBroadcasting(token));
        Task.Run(() => StartDiscovery(token));
        //Task.Run(() => StartApiServer(token));

        yield return null;
    }
    public IEnumerator StartAPIServer()
    {
        CancellationToken token = cts.Token;
        Task.Run(() => StartApiServer(token));
        yield return null;
    }

    [Serializable]
    public class SessionInfo
    {
        public string id = Guid.NewGuid().ToString();
        public string user;
        public SessionData data;

    }
    static Dictionary<string, SessionInfo> sessions = new Dictionary<string, SessionInfo>();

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
        using UdpClient udpClient = new UdpClient(Cluster.DiscoveryPort);
        Debug.Log("Listening for discovery messages...");

        while (!token.IsCancellationRequested)
        {
            Task<UdpReceiveResult> receiveTask = udpClient.ReceiveAsync();
            Task completed = await Task.WhenAny(receiveTask, Task.Delay(-1, token));

            if (completed == receiveTask)
            {
                UdpReceiveResult result = receiveTask.Result;
                string message = Encoding.UTF8.GetString(result.Buffer);
                IPEndPoint sender = result.RemoteEndPoint;
                //Debug.Log($"[RECV] '{message}' from {sender}");
                try
                {
                    DiscoveryMessage discoveryMessage = JsonUtility.FromJson<DiscoveryMessage>(message);
                    DiscoveredNodeInfo discoveredNodeInfo = new DiscoveredNodeInfo(sender.Address, discoveryMessage);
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

        using UdpClient udpClient = new UdpClient();
        udpClient.EnableBroadcast = true;

        IPEndPoint endpoint = new IPEndPoint(IPAddress.Broadcast, Cluster.DiscoveryPort);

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

        int exCnt = 0;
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
                byte[] message = Encoding.UTF8.GetBytes(JsonUtility.ToJson(nodeDiscoveryMessage));

                await udpClient.SendAsync(message, message.Length, endpoint);
                //Debug.Log("[BROADCAST] Discovery message sent.");
                await Task.Delay(5000, token);
            }
            catch (TaskCanceledException)
            {
                break;
            }
            catch (Exception e)
            {
                exCnt++;
                Debug.LogError($"Broadcast problem for {endpoint}: {e}");
                await Task.Delay(1000, token);

                if (exCnt > 10)
                {
                    Debug.Log("Quitting!");
                    Application.Quit(10);
                }
            }
        }
    }

    static async Task StartApiServer(CancellationToken token)
    {
        using (HttpListener listener = new HttpListener())
        {
            listener.Prefixes.Add($"http://+:{Cluster.ApiPort}/");
            //listener.AuthenticationSchemes = AuthenticationSchemes.Basic; //AUTHDISABLE

            listener.Start();
            while (!token.IsCancellationRequested)
            {
                Task<HttpListenerContext> contextTask = listener.GetContextAsync();

                Task completedTask = await Task.WhenAny(contextTask, Task.Delay(Timeout.Infinite, token));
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
        HttpListenerRequest request = context.Request;
        HttpListenerResponse response = context.Response;
        System.Security.Principal.IPrincipal user = context.User;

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

        if (!(request.HttpMethod == "GET" && (request.Url.AbsolutePath == "/api/pull" || request.Url.AbsolutePath == "/api/realtime" || request.Url.AbsolutePath == "/api/getclock")))
        {
            Debug.Log($"{request.HttpMethod} {request.Url.AbsolutePath} {user}");
        }

        try
        {
            NameValueCollection queryParameters = request.QueryString;

            bool properRequest = false;
            if (request.Url.AbsolutePath.StartsWith("/session"))
            {
                if (request.HttpMethod == "GET" && request.Url.AbsolutePath == "/session/login")
                {
                    properRequest = true;
                    await HandleSessionLogin(response, request);
                }
                else if (request.HttpMethod == "POST" && request.Url.AbsolutePath == "/session/update")
                {
                    properRequest = true;
                    await HandleSessionUpdate(response, request);
                }
            }


            //            public HttpResponse<List<DiscoveredNodeInfo>> GetClusterNodes()
            // {
            //     return new HttpResponse<List<DiscoveredNodeInfo>>() { result = Cluster.main.discoveredNodesList.Prepend(Cluster.main.node.nodeDiscoveryInfo).ToList() };
            // }

            if (request.Url.AbsolutePath.StartsWith("/api"))
            {
                if (request.HttpMethod == "GET")
                {
                    if (request.Url.AbsolutePath == "/api/listnodes")
                    {


                        properRequest = true;
                        response.ContentType = "application/json";
                        response.StatusCode = (int)HttpStatusCode.OK;
                        string json = "{}";
                        bool success = false;

                        try
                        {
                            var result = new HttpResponse<List<DiscoveredNodeInfo>>() { result = Cluster.main.discoveredNodesList.Prepend(Cluster.main.node.nodeDiscoveryInfo).ToList() };
                            json = JsonUtility.ToJson(result);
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
                    else if (request.Url.AbsolutePath == "/api/getclock")
                    {
                        properRequest = true;
                        response.ContentType = "application/json";
                        response.StatusCode = (int)HttpStatusCode.OK;
                        byte[] buffer = Encoding.UTF8.GetBytes(DateTime.Now.Ticks.ToString());
                        await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
                    }
                    else if (request.Url.AbsolutePath == "/api/clone")
                    {
                        properRequest = true;
                        await HandleApiClone(response);
                    }
                    else if (request.Url.AbsolutePath == "/api/pull")
                    {
                        properRequest = true;
                        await HandleApiPull(response, request);
                    }
                    else if (request.Url.AbsolutePath == "/api/realtime")
                    {
                        properRequest = true;
                        await HandleApiRealtime(response, request, token);
                    }
                }

                if (request.HttpMethod == "POST")
                {
                    if (request.Url.AbsolutePath == "/api/commit")
                    {
                        properRequest = true;
                        await HandleApiCommit(response, request, token);
                    }
                    else if (request.Url.AbsolutePath == "/api/cmd")
                    {
                        properRequest = true;
                        await HandleApiCmd(response, request);
                    }
                    else if (request.Url.AbsolutePath == "/api/echo")
                    {
                        properRequest = true;
                        await HandleApiEcho(response, request);
                    }


                }
            }
            else if (request.Url.AbsolutePath.StartsWith("/file"))
            {
                if (request.HttpMethod == "GET")
                {
                    if (request.Url.AbsolutePath == "/file/list")
                    {
                        properRequest = true;
                        await FileList(response, request);
                    }
                    else if (request.Url.AbsolutePath == "/file/load")
                    {
                        properRequest = true;
                        await FileLoad(response, request);
                    }
                    else if (request.Url.AbsolutePath == "/file/delete")
                    {
                        properRequest = true;
                        await FileDelete(response, request);
                    }
                }

                if (request.HttpMethod == "POST")
                {
                    if (request.Url.AbsolutePath == "/file/save")
                    {
                        properRequest = true;
                        await FileSave(response, request);
                    }
                }
            }

            if (!properRequest)
            {
                response.StatusCode = (int)HttpStatusCode.NotFound;
                byte[] buffer = Encoding.UTF8.GetBytes("404 - Not Found");
                await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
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

    private static async Task HandleApiClone(HttpListenerResponse response)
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

    private static async Task HandleApiPull(HttpListenerResponse response, HttpListenerRequest request)
    {
        long.TryParse(request.QueryString["state"], out long lastState);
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

    private static async Task HandleApiRealtime(HttpListenerResponse response, HttpListenerRequest request, CancellationToken token)
    {
        string json = "{}";
        bool success = false;
        bool done = false;

        using System.IO.StreamReader reader = new System.IO.StreamReader(request.InputStream, request.ContentEncoding);
        string requestBody = await reader.ReadToEndAsync();
        string contentType = request.ContentType ?? "";

        string robotid = request.QueryString["robotid"];

        Cluster.main.node.AddPlayerLoopRequest(delegate ()
        {
            try
            {
                RobotConrigurationRoot[] conrigurationRoots = FindObjectsByType<RobotConrigurationRoot>(FindObjectsSortMode.None);
                RobotConrigurationRoot configurationRoot = conrigurationRoots.FirstOrDefault(val => val.id == robotid);
                if (configurationRoot == null)
                {
                    configurationRoot = conrigurationRoots[0];
                }
                UnityEngine.Profiling.Profiler.BeginSample("Serialize2");
                //var asdf = ConfigurationUtillity.SerializeConfigurationV2(configurationRoot.GetComponent<RobotTransform>(), typeof(Realtime));

                UnityEngine.Profiling.Profiler.EndSample();

                UnityEngine.Profiling.Profiler.BeginSample("Serialize3");
                SerializedComponent[] serializedConfig = ConfigurationUtillity.SerializeConfigurationV3(configurationRoot.GetComponent<RobotTransform>(), typeof(Realtime));
                UnityEngine.Profiling.Profiler.EndSample();

                UnityEngine.Profiling.Profiler.BeginSample("ToJson");

                json = ConfigurationUtillity.ToJson(serializedConfig, typeof(Realtime));

                UnityEngine.Profiling.Profiler.EndSample();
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

    private static async Task HandleApiCommit(HttpListenerResponse response, HttpListenerRequest request, CancellationToken token)
    {
        string json = "{}";
        bool success = false;
        bool done = false;

        using System.IO.StreamReader reader = new System.IO.StreamReader(request.InputStream, request.ContentEncoding);
        string requestBody = await reader.ReadToEndAsync();
        string contentType = request.ContentType ?? "";


        Cluster.main.node.AddPlayerLoopRequest(delegate ()
        {
            try
            {
                //TODO routing of ownerstuff
                RobotEnvironment.EnvironmentCommit commit = RobotEnvironment.EnvironmentCommit.Deserialize(requestBody);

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

    private static async Task HandleApiCmd(HttpListenerResponse response, HttpListenerRequest request)
    {
        string json = "{}";
        bool success = false;
        //bool done = false;
        try
        {
            using System.IO.StreamReader reader = new System.IO.StreamReader(request.InputStream, request.ContentEncoding);
            string requestBody = await reader.ReadToEndAsync();
            string contentType = request.ContentType ?? "";

            RealtimeControllManager.main.HandleRealtimeCommand(RealtimeControllCommand.Deserialize(requestBody));

            response.ContentType = "application/json";
            success = true;
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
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

    private static async Task HandleApiEcho(HttpListenerResponse response, HttpListenerRequest request)
    {
        using System.IO.StreamReader reader = new System.IO.StreamReader(request.InputStream, request.ContentEncoding);
        string requestBody = await reader.ReadToEndAsync();

        response.ContentType = "application/json";
        response.StatusCode = (int)HttpStatusCode.OK;

        byte[] buffer = Encoding.UTF8.GetBytes(requestBody);
        await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
    }

    private static async Task HandleSessionLogin(HttpListenerResponse response, HttpListenerRequest request)
    {
        string json = "{}";
        bool success = false;

        using System.IO.StreamReader reader = new System.IO.StreamReader(request.InputStream, request.ContentEncoding);
        string requestBody = await reader.ReadToEndAsync();

        string user = request.QueryString["user"];
        string pw = request.QueryString["pw"];

        try
        {
            // TODO actual user management
            if (user == "truuser" && pw == "1234567890!")
            {
                SessionInfo newSession = new();
                sessions.Add(newSession.id, newSession);

                json = newSession.id;
                success = true;

                Debug.Log($"New session for user {user}");
            }
            else
            {
                Debug.LogError($"Failed login with {user}/{pw}");
                success = false;
            }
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

    private static async Task HandleSessionUpdate(HttpListenerResponse response, HttpListenerRequest request)
    {
        string json = "{}";
        bool success = false;

        using System.IO.StreamReader reader = new System.IO.StreamReader(request.InputStream, request.ContentEncoding);
        string requestBody = await reader.ReadToEndAsync();

        string id = request.QueryString["id"];

        try
        {
            // TODO actual user management
            if (sessions.ContainsKey(id))
            {
                sessions[id].data = JsonConvert.DeserializeObject<SessionData>(requestBody);
                success = true;
                Debug.Log($"Updated session for id {id}");
            }
            else
            {
                Debug.LogError($"Unknown id: {id}");
                success = false;
            }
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

    private static async Task FileList(HttpListenerResponse response, HttpListenerRequest request)
    {

        string json = "{}";
        bool success = false;

        try
        {
            string extensions = request.QueryString["extensions"];
            json = JsonUtility.ToJson(FileManager.main.ListFiles(request.QueryString["path"], extensions == null ? null : extensions.Split("|")));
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

    private static async Task FileLoad(HttpListenerResponse response, HttpListenerRequest request)
    {

        string json = "";
        bool success = false;

        try
        {
            json = FileManager.main.LoadFile(request.QueryString["path"]);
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

    private static async Task FileSave(HttpListenerResponse response, HttpListenerRequest request)
    {
        using System.IO.StreamReader reader = new System.IO.StreamReader(request.InputStream, request.ContentEncoding);
        string requestBody = await reader.ReadToEndAsync();
        string contentType = request.ContentType ?? "";

        string json = "{}";
        bool success = false;

        try
        {
            FileManager.main.SaveFile(request.QueryString["path"], requestBody);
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

    private static async Task FileDelete(HttpListenerResponse response, HttpListenerRequest request)
    {
        bool success = false;
        string json = "{}";

        try
        {
            FileManager.main.DeleteFile(request.QueryString["path"]);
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

[Serializable]
public class SessionData
{
    public Dictionary<string, List<string>> requestedFields = new();
}