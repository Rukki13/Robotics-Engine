using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Linq;
using UnityEngine.Networking;
using System.IO;

public class CreateNewMapPopup : MonoBehaviour
{

    public UnityEngine.UI.InputField mapName;

    //public TMPro.TMP_Dropdown agvDropdown;
    //public List<AgvInfo> agvs;
    public List<MapInfo> maps;
   

    public void Show() {
        mapName.text = "";
        //FleetClient.main.GetAgvInfos(delegate (List<AgvInfo> agvInfos) {
        //    agvs = agvInfos;
        //    agvDropdown.options.Clear();
        //    agvDropdown.options = agvInfos.Select(val => new TMPro.TMP_Dropdown.OptionData(val.name)).ToList();
        //});
       //FleetClient.main.GetMapInfos(delegate (List<MapInfo> mapInfos) {
       //    maps = mapInfos;
       //});
        maps = AgvClient.main.maps.ToList();

        gameObject.SetActive(true);
    }

   
    public void Create() {
        if (string.IsNullOrWhiteSpace(mapName.text)) {
            return;
        }
        if(maps.Count(val => val.id == mapName.text) > 0) {
            return;
        }
        FindObjectOfType<RecordMap>(true).StartMapRecording( new Map() { info = new MapInfo() { id = mapName.text +  System.Guid.NewGuid().ToString().Replace("-",""), name = mapName.text } });
        gameObject.SetActive(false);
    }
    public void OnCancel() {
        gameObject.SetActive(false);

    }

    //KILL IT WITH FIRE BEFORE IT LAYS EGGS>>>>>>>>>>>>>>>>>>>>>>>>>
    public void ImportMap()
    {
        if (string.IsNullOrWhiteSpace(mapName.text))
        {
            return;
        }
        if (maps.Count(val => val.id == mapName.text) > 0)
        {
            return;
        }
        StartCoroutine(ImportMap(mapName.text));
    }
    private IEnumerator ImportMap(string mapName)
    {
        //var agvInfo = agvs[agvDropdown.value];
        //
        //using (UnityWebRequest webRequest = UnityWebRequest.Get("http://" + agvInfo.ip + $"/TryGetLocalMap?mapName={mapName}"))
        //{
        //
        //    yield return webRequest.SendWebRequest();
        //
        //    switch (webRequest.result)
        //    {
        //        case UnityWebRequest.Result.ConnectionError:
        //        case UnityWebRequest.Result.DataProcessingError:
        //            Debug.Log("TODO Make popup");
        //            Debug.LogError(":\nError: " + webRequest.error);
        //            break;
        //        case UnityWebRequest.Result.ProtocolError:
        //            Debug.LogError(":\nHTTP Error: " + webRequest.error);
        //            break;
        //        case UnityWebRequest.Result.Success:
        //            Debug.Log(":\nReceived: " + webRequest.downloadHandler.text);
        //            FleetClient.main.SaveMap(JsonUtility.FromJson<HttpResponse<Map>>(webRequest.downloadHandler.text).result);
        //            break;
        //    }
        //}
        yield return new WaitForSecondsRealtime(1);
        DefaultHome.main.gameObject.SetActive(false);
        yield return new WaitForSecondsRealtime(1);
        DefaultHome.main.gameObject.SetActive(true);
        gameObject.SetActive(false);
    }
    //<<<<<<<<<<<<<<<<<<<<<<<<<<<<KILL IT WITH FIRE BEFORE IT LAYS EGGS


    private void OnDisable() {
        //agvDropdown.options.Clear();
        //agvs.Clear();
        maps.Clear();
        mapName.text = "";
    }
}
