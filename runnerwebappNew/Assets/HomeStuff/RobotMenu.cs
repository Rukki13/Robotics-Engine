using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class RobotMenu : MonoBehaviour
{
    public static RobotMenu main;

    public Button localizeButton;
    public Toggle manualMoveButton;
    public Button moreButton;
    public RectTransform morePanel;
    public AgvRealtimeInfo realtimeInfo;
    public AgvInfo current;

    public EditAgvPosition editAgvPosition;

    public Button autoMissionsButton;
    public Image autoMissionsEnabledIndicator;
    private void Awake() {
        main = this;
    }
    public void Show(AgvInfo agvInfo) {
        current = agvInfo;
        manualMoveButton.isOn = false;
        gameObject.SetActive(true);
        realtimeInfo = DefaultHome.main.robotRealtimeInfos.FirstOrDefault(val => val.id == agvInfo.id);
        //if(realtimeInfo != null ) {
        //    DefaultHome.main.mapMenu.LoadMap(realtimeInfo.mapId);
        //}
    }
    public void Hide() {
        //gameObject.SetActive(false);
        //try {
        //    if (current != null) {
        //        DefaultHome.main.agvIcons.FirstOrDefault(val => val.info.id == current.id)?.SetBlur();
        //    }
        //} catch (Exception e){
        //    Debug.LogException(e);
        //}
        //current = null;

    }


    private void Update() {
        realtimeInfo = DefaultHome.main.robotRealtimeInfos.FirstOrDefault(val => val.id == current.id);
        if (realtimeInfo != null) {
            if (realtimeInfo.state == AgvState.Offline) {
                localizeButton.interactable = false;
                manualMoveButton.interactable = false;
                autoMissionsButton.interactable = false;
                moreButton.interactable = false;
            } else {
                localizeButton.interactable = true;
                manualMoveButton.interactable = true;
                autoMissionsButton.interactable = true;
                moreButton.interactable = true;
            }

            //if (realtimeInfo != null && realtimeInfo.state != AgvState.Offline) {
            //    DefaultHome.main.mapMenu.LoadMap(realtimeInfo.mapId);
            //}


            autoMissionsEnabledIndicator.enabled = current.autoMissions;
            
        }
        
    }


    public void ShowAutoMissions() {
        FindObjectOfType<AutoMissionsPopup>(true).Show(current);
    }

    public void ShowMore() {
        morePanel.gameObject.SetActive(true);
    }
    public void HideMore() {
        morePanel.gameObject.SetActive(false);
    }


    public void ToggleRobotView(AgvInfo info) {
       //if(current == null || info.id != current.id) {
       //    if (current != null && !string.IsNullOrEmpty(current.id)) {
       //        DefaultHome.main.agvIcons.FirstOrDefault(val => val.info.id == current.id)?.SetBlur();
       //    }
       //    current = info;
       //    transform.GetComponentInChildren<AgvManualMove>(true).currentAgv = info;
       //
       //    DefaultHome.main.agvIcons.FirstOrDefault(val => val.info.id == current.id)?.SetFocus();
       //    Show(info);
       //} else {
       //    if(current!= null) {
       //        DefaultHome.main.agvIcons.FirstOrDefault(val => val.info.id == current.id)?.SetBlur();
       //    }
       //    current = null;
       //    Hide();
       //}
    }

    public void StartLocalize() {
        editAgvPosition.StartEditPosition(DefaultHome.main.agvIcons.agvRect, current);
    }

    private void OnGUI() {
        if (morePanel.gameObject.activeSelf) {
            if(Event.current.type == EventType.MouseDown) {
                Vector3[] corners = new Vector3[4];
                morePanel.GetWorldCorners(corners);
                var rect = new Rect(new Vector2(corners[0].x, Screen.height - corners[0].y), corners[2] - corners[0]);
                rect.y -= rect.height;
                Debug.Log(rect + " " + Event.current.mousePosition);
                if (rect.Contains(Event.current.mousePosition)) {
                    Debug.Log("Contains");
                } else {
                    HideMore();
                }
            }
        }
    }

    public void ReloadMap() {
        var mission = new Mission() { name = "ReloadMap", modules = new List<string>() { typeof(AgvModule).GetCustomAttribute<ModuleName>().name }, commiands = new List<MissionCommand> { new AgvModule.ChangeMapCommand() { mapId = AgvClient.main.realtimeInfo.mapId } } };
        string serialized = mission.Serialize();

        AgvClient.main.StartCoroutine(AgvClient.main.AddCustomOrder(mission,null));
    }
    public void ChangeMap(string mapId) {
        var mission = new Mission() { name = "ChangeMap", modules = new List<string>() { typeof(AgvModule).GetCustomAttribute<ModuleName>().name }, commiands = new List<MissionCommand> { new AgvModule.ChangeMapCommand() { mapId = mapId } } };
        string serialized = mission.Serialize();
        AgvClient.main.StartCoroutine(AgvClient.main.AddCustomOrder(mission, null));
    }
    public void ImportMap() {
        StartCoroutine(_ImportMap());
    }
    private IEnumerator _ImportMap() {

        using (UnityWebRequest webRequest = UnityWebRequest.Get("http://" + current.ip + $"/TryImportLocalMap")) {

            yield return webRequest.SendWebRequest();

            switch (webRequest.result) {
                case UnityWebRequest.Result.ConnectionError:
                case UnityWebRequest.Result.DataProcessingError:
                    Debug.Log("TODO Make popup");
                    Debug.LogError(":\nError: " + webRequest.error);
                    break;
                case UnityWebRequest.Result.ProtocolError:
                    Debug.LogError(":\nHTTP Error: " + webRequest.error);
                    break;
                case UnityWebRequest.Result.Success:
                    Debug.Log(":\nReceived: " + webRequest.downloadHandler.text);
                    var result = JsonUtility.FromJson<HttpResponse<ImportData>>(webRequest.downloadHandler.text).result;
                    if(result != null) {
                        MapEditor.main.LoadMap(result.map);
                        for (int i = 0; i < result.markers.Count; i++) {
                            yield return AgvClient.main.SaveMarker(result.markers[i], null);
                        }
                    } else {
                        GeneralPopup.main.Show("Failed to import map", "Can't import the currently loaded map on Agv");
                    }
                    
                    break;
            }
        }
        gameObject.SetActive(false);
    }


}
