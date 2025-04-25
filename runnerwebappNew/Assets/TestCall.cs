using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
public class TestCall : MonoBehaviour
{
    public string url = "http://127.0.0.1:13579/";

    public TMPro.TMP_InputField input;

    // Start is called before the first frame update
    void Start()
    {
        StartCoroutine(TestCrossSite());
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void Test() {
        //StartCoroutine(GetRequest(url + "CustomObjectReturnMethodWithQuery?code=1111&msg={" + input.text + "}"));
        //FleetClient.main.AddAgv(input.text, "2345");

    }


    IEnumerator TestCrossSite() {
        while (true) {
            using (UnityWebRequest webRequest = UnityWebRequest.Get("http://172.23.22.40:9421/GetRealtimeInfo?agvGuid=asfsadf")) {
                // Request and wait for the desired page.
                yield return webRequest.SendWebRequest();

                switch (webRequest.result) {
                    case UnityWebRequest.Result.ConnectionError:
                    case UnityWebRequest.Result.DataProcessingError:
                        Debug.LogError(": Error: " + webRequest.error);
                        break;
                    case UnityWebRequest.Result.ProtocolError:
                        Debug.LogError(": HTTP Error: " + webRequest.error);
                        break;
                    case UnityWebRequest.Result.Success:
                        Debug.Log(webRequest.downloadHandler.text);
                        break;
                }
            }
            yield return new WaitForSecondsRealtime(1);
        }
    }

    IEnumerator GetRequest(string uri) {
        using (UnityWebRequest webRequest = UnityWebRequest.Get(uri)) {
            // Request and wait for the desired page.
            yield return webRequest.SendWebRequest();

            string[] pages = uri.Split('/');
            int page = pages.Length - 1;

            switch (webRequest.result) {
                case UnityWebRequest.Result.ConnectionError:
                case UnityWebRequest.Result.DataProcessingError:
                    Debug.LogError(pages[page] + ": Error: " + webRequest.error);
                    break;
                case UnityWebRequest.Result.ProtocolError:
                    Debug.LogError(pages[page] + ": HTTP Error: " + webRequest.error);
                    break;
                case UnityWebRequest.Result.Success:
                    Debug.Log(pages[page] + ":\nReceived: " + webRequest.downloadHandler.text);
                    break;
            }
        }
    }
}
