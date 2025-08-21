using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class TruosApi : MonoBehaviour
{


    public string serverUrl;
    public string id;


    public void AddProgramToQueueByName(string programName) {
        StartCoroutine(RealtimeCommand(new RealtimeControllCommand<string>(id, "addProgramToQueueByName", programName)));
    }



    IEnumerator PostRequest(string path, string data = null, Action<bool> callback = null, string contentType = "application/json") {
        path = serverUrl + "/" + path;
        Debug.Log(path);

        using (UnityWebRequest webRequest = UnityWebRequest.PostWwwForm(path, data)) {
            webRequest.SetRequestHeader("content-type", contentType);
            yield return webRequest.SendWebRequest();
            switch (webRequest.result) {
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

    IEnumerator GetRequest<T>(string path, Action<bool, T> callback = null) {
        path = serverUrl + "/" + path;

        using (UnityWebRequest webRequest = UnityWebRequest.Get(path)) {
            yield return webRequest.SendWebRequest();

            switch (webRequest.result) {
                case UnityWebRequest.Result.Success:
                    //Debug.Log(path + ":\nReceived: " + webRequest.downloadHandler.text);
                    try {
                        callback?.Invoke(true, JsonUtility.FromJson<HttpResponse<T>>(webRequest.downloadHandler.text).result);
                    } catch (Exception e) {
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
    public IEnumerator RealtimeCommand(RealtimeControllCommand cmd) {
        yield return PostRequest($"RealtimeCommand", cmd.Serialize());
    }
    [System.Serializable]
    public class HttpResponse<T> {
        public T result;
    }

    public abstract class RealtimeControllCommand {
        public string componentId;
        public string fieldName;
        public long sendTime;

        public abstract string Serialize();
    }

    [Serializable]
    public class RealtimeControllCommand<T> : RealtimeControllCommand {
        public T value;

        public RealtimeControllCommand() { }
        public RealtimeControllCommand(string componentId, string fieldName, T value) {
            this.componentId = componentId;
            this.fieldName = fieldName;
            this.value = value;
            sendTime = DateTime.Now.Ticks;
        }


        public override string Serialize() {
            return typeof(T).FullName + "|" + JsonUtility.ToJson(this);
        }
    }

}
