using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public class Wise : ILogable {
    public string ip = "192.168.12.60";
    public DOValList outData;
    public DIValList inputData;
    string url;
    string username = "root";
    string password = "00000000";
    string apiKey;
    private void Start() {
        url = GetAPIAddress(ip);
        string auth = $"{username}:{password}";
        apiKey = Convert.ToBase64String(Encoding.UTF8.GetBytes(auth));
        //StartCoroutine(Test());
       
       
    }

    //IEnumerator Test() {
    //    yield return GetDOStatus((status) => { string.Join(", ", status); });
    //    yield return GetDIStatus((status) => { string.Join(", ", status); });
    //    yield return new WaitForSeconds(1f);
    //    bool[] status = new bool[] { true, false, true, true };
    //    yield return SetDOStatus(status);
    //}


     string GetAPIAddress(string ip) {
        return $"http://{ip}/";
    }

    public IEnumerator GetDOStatus(Action<bool[]> callback) {
        yield return GetWISEData<DOValList>(url, "do_value/slot_0", (DOdata) => {
            outData = DOdata;
            bool[] status = DOdata.DOVal.Select(DO => DO.Val > 0).ToArray();
            callback.Invoke(status);
        });
    }

    public IEnumerator GetDIStatus(Action<bool[]> callback) {
        yield return GetWISEData<DIValList>(url, "di_value/slot_0", (DIdata) => {
            inputData = DIdata;
            bool[] status = DIdata.DIVal.Select(di => di.Val > 0).ToArray();
            callback.Invoke(status);
        });
    }

    public IEnumerator SetDOStatus(bool[] status, Action<string> callback = null) {
        var valuelist = SetDOValueList(status);
        yield return SetWISEData(url, "do_value/slot_0", valuelist, callback);
    }

    DOValList SetDOValueList(bool[] status) {
        DOValList DO = new DOValList();
        for (int i = 0; i < 4; i++) {
            DOValue value = new DOValue();
            value.Ch = i;
            value.Stat = status[i] ? 1 : 0;
            value.Val = value.Stat;
            DO.DOVal.Add(value);
        }
        return DO;
    }

    IEnumerator GetWISEData<T>(string t_url, string endpoint, Action<T> callback = null) {
        while (true) {
            using (UnityWebRequest webRequest = CreateUnityWebRequest(t_url, endpoint)) {
                yield return webRequest.SendWebRequest();
                Debug.Log("url: " + webRequest.url);

                if (webRequest.result != UnityWebRequest.Result.Success) {
                    Debug.LogError("Error: " + webRequest.error);
                    //callback?.Invoke(default);
                    LogEvent("Failed to Get io Wise." + webRequest.error);
                    yield return new WaitForSecondsRealtime(1);
                    continue;
                } else {
                    try {
                        string responseText = webRequest.downloadHandler.text;
                        //Debug.Log(responseText);
                        T DIValues = JsonUtility.FromJson<T>(responseText);
                        callback?.Invoke(DIValues);
                        break;
                    } catch (Exception e) {
                        Debug.LogError("Parsing error: " + e.Message);
                        LogEvent("Failed to get io Wise." + e.Message);
                        //callback?.Invoke(default);
                    }
                    yield return new WaitForSecondsRealtime(1);
                    continue;

                }
            }
        }
    }

    IEnumerator SetWISEData<T>(string t_url, string endpoint, T requestData, Action<string> callback = null) {
        string jsonData = JsonUtility.ToJson(requestData);
        byte[] byteData = Encoding.UTF8.GetBytes(jsonData);
        while(true) {
            using (UnityWebRequest webRequest = CreateUnityWebRequest(t_url, endpoint, "Patch", byteData)) {
                yield return webRequest.SendWebRequest();
                Debug.Log("url: " + webRequest.url);
                if (webRequest.result != UnityWebRequest.Result.Success) {
                    Debug.LogError("Error: " + webRequest.error);
                    //callback?.Invoke(webRequest.error);
                    LogEvent("Failed to set io Wise." + webRequest.error);
                    yield return new WaitForSecondsRealtime(1);
                    continue;
                } else {
                    try {
                        string responseText = webRequest.downloadHandler.text;
                        //Debug.Log(responseText);
                        callback?.Invoke(responseText);
                        break;
                    } catch (Exception e) {
                        Debug.LogError("Parsing error: " + e.Message);
                        LogEvent("Failed to set io Wise." + e.Message);
                        //callback?.Invoke(e.Message);
                    }
                    yield return new WaitForSecondsRealtime(1);
                    continue;
                }
            }
        }
    }
    private UnityWebRequest CreateUnityWebRequest(string t_url, string t_command, string method = "GET", byte[] data = null) {
        UnityWebRequest webRequest;
        if (method == "GET")
            webRequest = UnityWebRequest.Get(t_url + t_command);
        else {
            webRequest = new UnityWebRequest(url + t_command, method);
            if (data != null)
                webRequest.uploadHandler = new UploadHandlerRaw(data);
            webRequest.downloadHandler = new DownloadHandlerBuffer();
        }
        webRequest.timeout = 2;
        webRequest.SetRequestHeader("Accept-Language", "en_US");
        webRequest.SetRequestHeader("Content-Type", "application/json");
        webRequest.SetRequestHeader("Authorization", $"Basic {apiKey}");
        return webRequest;
    }
}

[System.Serializable]
public class DOValue {
    public int Ch;          //Channel Number
    //public int Md;          //Mode
    public int Stat;        //Signal Logic Status
    public int Val;         //Channel Value
    //public int PsCtn;       //Pulse Output Continue State   1 / 0: Pulse outputting is continuous or not
    //public int PsStop;      //Stop Pulse Output      1: Stop the pulse outputting
    //public int PsIV;        //Incremental Pulse Output Value
}

[System.Serializable]
public class DIValue {
    public int Ch;
    public int Md;
    public int Stat;
    public int Val;
    public int Cnting;      //Start Counter
    public int ClrCnt;      //Clear Counter
    public int OvLch;       //Get/Clear Counter Overflow or Latch Status
}

[System.Serializable]
public class DOValList {
    public List<DOValue> DOVal = new List<DOValue>();
}
[System.Serializable]
public class DIValList {
    public List<DIValue> DIVal = new List<DIValue>();
}
//using System;
//using System.Collections;
//using System.Collections.Generic;
//using System.Linq;
//using System.Text;
//using UnityEngine;
//using UnityEngine.Networking;
//
//public class Wise : MonoBehaviour {
//    public string ip = "192.168.12.60";
//    public DOValList outData;
//    public DIValList inputData;
//    string url;
//    string username = "root";
//    string password = "00000000";
//    string apiKey;
//    int maxRetries = 10;
//    float retryDelay = 3;
//    object readLock = new object();
//    object writeLock = new object();
//    private void Start() {
//        url = GetAPIAddress(ip);
//        string auth = $"{username}:{password}";
//        apiKey = Convert.ToBase64String(Encoding.UTF8.GetBytes(auth));
//        StartCoroutine(Test());
//    }
//
//    IEnumerator Test() {
//        yield return GetDOStatus((status) => { string.Join(", ", status); });
//        yield return GetDIStatus((status) => { string.Join(", ", status); });
//        yield return new WaitForSeconds(1f);
//        bool[] status = new bool[] { true, false, true, true };
//        yield return SetDOStatus(status);
//    }
//
//
//    public string GetAPIAddress(string ip) {
//        return $"http://{ip}/";
//    }
//
//    IEnumerator GetDOStatus(Action<bool[]> callback) {
//        lock (readLock) {
//            int attempt = 0;
//            bool[] status = null;
//
//            while (attempt < maxRetries) {
//                bool isSuccessful = false;
//                yield return GetWISEData<DOValList>(url, "do_value/slot_0", (DOdata) => {
//                    if (DOdata != null) {
//                        outData = DOdata;
//                        status = DOdata.DOVal.Select(di => di.Val > 0).ToArray();
//                        isSuccessful = true;
//                    }
//                });
//                if (isSuccessful) {
//                    callback.Invoke(status);
//                    break;
//                }
//                attempt++;
//                Debug.Log($"Retrying... Attempt {attempt} of {maxRetries}");
//                yield return new WaitForSeconds(retryDelay);
//            }
//            Debug.LogError("Max retries reached. Failed to get a valid response.");
//            callback.Invoke(null);
//        }
//    }
//
//    public IEnumerator GetDIStatus(Action<bool[]> callback) {
//        lock (readLock) {
//            int attempt = 0;
//            bool[] status = null;
//
//            while (attempt < maxRetries) {
//                bool isSuccessful = false;
//
//                yield return GetWISEData<DIValList>(url, "di_value/slot_0", (DIdata) => {
//                    if (DIdata != null) {
//                        inputData = DIdata;
//                        status = DIdata.DIVal.Select(di => di.Val > 0).ToArray();
//                        isSuccessful = true;
//                    }
//                });
//
//                if (isSuccessful) {
//                    callback.Invoke(status);
//                    yield break;
//                }
//
//                attempt++;
//                Debug.Log($"Retrying... Attempt {attempt} of {maxRetries}");
//                yield return new WaitForSeconds(retryDelay);
//            }
//
//            Debug.LogError("Max retries reached. Failed to get a valid response.");
//            callback.Invoke(null);
//        }
//    }
//
//    public IEnumerator SetDOStatus(bool[] status, Action<string> callback = null) {
//        lock (writeLock) {
//            var valuelist = SetDOValueList(status);
//            int attempt = 0;
//            yield return StartCoroutine(SetWISEData(url, "do_value/slot_0", valuelist, callback));
//
//            while (attempt < maxRetries) {
//                bool isSuccessful = false;
//
//                yield return SetWISEData(url, "do_value/slot_0", valuelist, (result) => {
//                    if (result == "Successed")
//                        isSuccessful = true;
//                });
//
//                if (isSuccessful) {
//                    callback.Invoke("Successed");
//                    yield break;
//                }
//
//                attempt++;
//                Debug.Log($"Retrying... Attempt {attempt} of {maxRetries}");
//                yield return new WaitForSeconds(retryDelay);
//            }
//
//            Debug.LogError("Max retries reached. Failed to get a valid response.");
//            callback.Invoke("Failed");
//        }
//    }
//
//    DOValList SetDOValueList(bool[] status) {
//        DOValList DO = new DOValList();
//        for (int i = 0; i < 4; i++) {
//            DOValue value = new DOValue();
//            value.Ch = i;
//            value.Stat = status[i] ? 1 : 0;
//            value.Val = value.Stat;
//            DO.DOVal.Add(value);
//        }
//        return DO;
//    }
//
//    IEnumerator GetWISEData<T>(string t_url, string endpoint, Action<T> callback = null) {
//        using (UnityWebRequest webRequest = CreateUnityWebRequest(t_url, endpoint)) {
//            yield return webRequest.SendWebRequest();
//            Debug.Log("url: " + webRequest.url);
//
//            if (webRequest.result == UnityWebRequest.Result.ConnectionError || webRequest.result == UnityWebRequest.Result.ProtocolError) {
//                Debug.Log("Error: " + webRequest.error);
//                callback?.Invoke(default);
//            } else {
//                try {
//                    string responseText = webRequest.downloadHandler.text;
//                    Debug.Log(responseText);
//                    T DIValues = JsonUtility.FromJson<T>(responseText);
//                    callback?.Invoke(DIValues);
//                } catch (Exception e) {
//                    Debug.Log("Parsing error: " + e.Message);
//                    callback?.Invoke(default);
//                }
//            }
//        }
//    }
//
//    IEnumerator SetWISEData<T>(string t_url, string endpoint, T requestData, Action<string> callback = null) {
//        string jsonData = JsonUtility.ToJson(requestData);
//        byte[] byteData = Encoding.UTF8.GetBytes(jsonData);
//        using (UnityWebRequest webRequest = CreateUnityWebRequest(t_url, endpoint, "Patch", byteData)) {
//            yield return webRequest.SendWebRequest();
//            Debug.Log("url: " + webRequest.url);
//
//            if (webRequest.result == UnityWebRequest.Result.ConnectionError || webRequest.result == UnityWebRequest.Result.ProtocolError) {
//                Debug.Log("Error: " + webRequest.error);
//                callback?.Invoke("Failed");
//            } else {
//                try {
//                    string responseText = webRequest.downloadHandler.text;
//                    Debug.Log(responseText);
//                    callback?.Invoke("Successed");
//                } catch (Exception e) {
//                    Debug.Log("Parsing error: " + e.Message);
//                    callback?.Invoke("Failed");
//                }
//            }
//        }
//    }
//    private UnityWebRequest CreateUnityWebRequest(string t_url, string t_command, string method = "GET", byte[] data = null) {
//        UnityWebRequest webRequest;
//        if (method == "GET")
//            webRequest = UnityWebRequest.Get(t_url + t_command);
//        else {
//            webRequest = new UnityWebRequest(url + t_command, method);
//            if (data != null)
//                webRequest.uploadHandler = new UploadHandlerRaw(data);
//            webRequest.downloadHandler = new DownloadHandlerBuffer();
//        }
//        webRequest.timeout = 2;
//        webRequest.SetRequestHeader("Accept-Language", "en_US");
//        webRequest.SetRequestHeader("Content-Type", "application/json");
//        webRequest.SetRequestHeader("Authorization", $"Basic {apiKey}");
//        return webRequest;
//    }
//}
//
//[System.Serializable]
//public class DOValue {
//    public int Ch;          //Channel Number
//    //public int Md;          //Mode
//    public int Stat;        //Signal Logic Status
//    public int Val;         //Channel Value
//    //public int PsCtn;       //Pulse Output Continue State   1 / 0: Pulse outputting is continuous or not
//    //public int PsStop;      //Stop Pulse Output      1: Stop the pulse outputting
//    //public int PsIV;        //Incremental Pulse Output Value
//}
//
//[System.Serializable]
//public class DIValue {
//    public int Ch;
//    public int Md;
//    public int Stat;
//    public int Val;
//    public int Cnting;      //Start Counter
//    public int ClrCnt;      //Clear Counter
//    public int OvLch;       //Get/Clear Counter Overflow or Latch Status
//}
//
//[System.Serializable]
//public class DOValList {
//    public List<DOValue> DOVal = new List<DOValue>();
//}
//[System.Serializable]
//public class DIValList {
//    public List<DIValue> DIVal = new List<DIValue>();
//}