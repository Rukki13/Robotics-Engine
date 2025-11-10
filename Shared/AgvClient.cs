using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;
using UnityEngine;
using UnityEngine.Networking;
using static EnvironmentManager;

public class AgvClient : MonoBehaviour
{

#if UNITY_WEBGL
    [DllImport("__Internal")]
    private static extern string GetURLFromPage();
#endif
    private static AgvClient _main;
    public static AgvClient main
    {
        get
        {
            if (_main == null)
            {
                _main = FindAnyObjectByType<AgvClient>();
            }
            return _main;
        }
    }

    public string serverUrl;
    public delegate void Callback<T>(T result);

    public bool initialized;
    public IEnumerator Initialize()
    {
        _main = this;

#if UNITY_EDITOR || UNITY_STANDALONE_WIN

        if (File.Exists(Application.dataPath + "/ip.txt"))
        {
            serverUrl = $"http://{File.ReadAllText(Application.dataPath + "/ip.txt")}:9421";
        }
        else
        {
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



        //StartCoroutine(InitializeAndUpdateRealtimeInfo());
        yield return null;
    }

    IEnumerator GetRequest<T>(string path, Action<bool, T> callback = null)
    {
        path = serverUrl + "/" + path;

        using (UnityWebRequest webRequest = UnityWebRequest.Get(path))
        {
            yield return webRequest.SendWebRequest();

            switch (webRequest.result)
            {
                case UnityWebRequest.Result.Success:
                    //Debug.Log(path + ":\nReceived: " + webRequest.downloadHandler.text);
                    try
                    {
                        callback?.Invoke(true, JsonUtility.FromJson<HttpResponse<T>>(webRequest.downloadHandler.text).result);
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e);
                    }
                    break;
                case UnityWebRequest.Result.ConnectionError:
                case UnityWebRequest.Result.ProtocolError:
                case UnityWebRequest.Result.DataProcessingError:
                default:
                    Debug.Log("TODO Make popup");
                    Debug.LogError(path + ":\nError: " + webRequest.error);
                    callback?.Invoke(false, default(T));
                    break;
            }
        }
    }

    IEnumerator PostRequest(string path, string data = null, Action<bool> callback = null, string contentType = "application/json")
    {
        path = serverUrl + "/" + path;
        Debug.Log(path);

        using (UnityWebRequest webRequest = UnityWebRequest.PostWwwForm(path, data))
        {
            webRequest.SetRequestHeader("content-type", contentType);
            yield return webRequest.SendWebRequest();
            switch (webRequest.result)
            {
                case UnityWebRequest.Result.Success:
                    callback?.Invoke(true);
                    break;
                case UnityWebRequest.Result.ConnectionError:
                case UnityWebRequest.Result.DataProcessingError:
                case UnityWebRequest.Result.ProtocolError:
                    Debug.Log("TODO Make popup");
                    Debug.LogError(path + ":\nHTTP Error: " + webRequest.error);
                    callback?.Invoke(false);
                    break;
            }
        }
    }

   // public IEnumerator GetClock(Action<bool, long> c)
   // {
   //     return GetRequest($"GetClock", c);
   // }

    public IEnumerator RealtimeCommand(RealtimeControllCommand cmd)
    {
        yield return PostRequest($"RealtimeCommand", cmd.Serialize());
    }
   //public IEnumerator GetClusterNodes(Action<DiscoveredNodeInfo, List<DiscoveredNodeInfo>> callback)
   //{
   //    yield return GetRequest<List<DiscoveredNodeInfo>>($"GetClusterNodes", delegate (bool success, List<DiscoveredNodeInfo> nodes)
   //    {
   //        if (success)
   //        {
   //            var middleman = nodes[0];
   //            middleman.ip = new Uri(serverUrl).Host.ToString();
   //            callback(middleman, nodes.Skip(1).ToList());
   //        }
   //        else
   //        {
   //            callback(null, null);
   //        }
   //    });
   //}


    //public HttpResponse<List<DiscoveredNodeInfo>> GetClusterNodes()
    //{
    //    return new HttpResponse<List<DiscoveredNodeInfo>>() { result = Cluster.main.discoveredNodesList };
    //}
    //public IEnumerator GetConfiguration(Action<bool, SerializedTransform> callback)
    //{
    //    yield return GetRequest<string>($"GetConfiguration", delegate (bool success, string response)
    //    {
    //        callback(success, ConfigurationUtillity.DeserializeConfiguration(response));
    //    });
    //}
    //public IEnumerator CheckPassword(string password, Action<bool, bool> callback)
    //{
    //    yield return GetRequest($"CheckPassword?password={HttpUtility.UrlEncode(password)}", callback);
    //}
    //
    //public IEnumerator GetBackupsList(Action<bool, List<string>> c)
    //{
    //    yield return GetRequest($"GetBackupsList", c);
    //}
    //
    //public IEnumerator CreateBackup(string backupname, Action<bool, bool> c)
    //{
    //    yield return GetRequest($"CreateBackup?backupname={backupname}", c);
    //}
    //public IEnumerator RestoreBackup(string backupname, Action<bool, bool> c)
    //{
    //    yield return GetRequest($"RestoreBackup?backupname={backupname}", c);
    //}
    //
    //
    //public static IEnumerator GetEnvironment(Action<bool, SerializedTransform> callback)
    //{
    //
    //
    //    yield return main.GetRequest<string>($"GetEnvironment", delegate (bool success, string response)
    //    {
    //        SerializedTransform result = null;
    //        try
    //        {
    //            result = ConfigurationUtillity.DeserializeConfiguration(response);
    //        }
    //        catch (Exception e)
    //        {
    //            UnityEngine.Debug.LogException(e);
    //            success = false;
    //        }
    //        callback(success, result);
    //    });
    //}
    //public static IEnumerator GetRealtimeInfo(Action<bool, SerializedTransform> callback)
    //{
    //    yield return main.GetRequest<string>($"GetRealtimeInfo", delegate (bool success, string response)
    //    {
    //        SerializedTransform result = null;
    //        try
    //        {
    //            result = ConfigurationUtillity.DeserializeConfiguration(response);
    //        }
    //        catch (Exception e)
    //        {
    //            UnityEngine.Debug.LogException(e);
    //            success = false;
    //        }
    //        callback(success, result);
    //    });
    //}
    //
    //public static IEnumerator GetEnvironmentChanges(long lastStateTime, Action<bool, EnvironmentChanges> callback)
    //{
    //    yield return main.GetRequest<string>($"GetEnvironmentChanges?lastStateTime=" + lastStateTime, delegate (bool success, string response)
    //    {
    //        EnvironmentChanges result = null;
    //        try
    //        {
    //            result = EnvironmentChanges.Deserialize(response);
    //        }
    //        catch (Exception e)
    //        {
    //            UnityEngine.Debug.LogException(e);
    //            success = false;
    //        }
    //        callback(success, result);
    //    });
    //}
    //
    //
    //public class EnvironmentObjectCreateRequest
    //{
    //    public string name;
    //    public string typeName;
    //    public string parentId;
    //    public Vector3 position;
    //    public Quaternion rotation;
    //    public EnvironmentObjectCreateRequest() { }
    //    public EnvironmentObjectCreateRequest(string name, Type type, EnvironmentObject parent, Vector3 position, Quaternion rotation)
    //    {
    //        this.name = name;
    //        this.typeName = type.FullName;
    //        this.parentId = parent.id;
    //        this.position = position;
    //        this.rotation = rotation;
    //    }
    //}
    //public static IEnumerator CreateEnvironmentObject(string name, Type type, EnvironmentObject parent, Vector3 position, Quaternion rotation, Action<bool, EnvironmentObject> callback)
    //{
    //    var createRequest = new AgvClient.EnvironmentObjectCreateRequest(name, type, parent, position, rotation);
    //    yield return main.GetRequest($"CreateEnvironmentObject?parameters=" + HttpUtility.UrlEncode(JsonUtility.ToJson(createRequest)), delegate (bool success, string response)
    //    {
    //        EnvironmentObject result = null;
    //        try
    //        {
    //            result = (EnvironmentObject)ConfigurationUtillity.DeserializeConfiguration(response).Instantiate(parent.transform).GetComponent(type);
    //        }
    //        catch (Exception e)
    //        {
    //            Debug.LogException(e);
    //            success = false;
    //        }
    //        callback?.Invoke(success, result);
    //    });
    //}

}
