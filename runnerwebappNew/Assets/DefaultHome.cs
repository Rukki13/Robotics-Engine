using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

//[ExecuteInEditMode]
public class DefaultHome : MonoBehaviour {
    public static DefaultHome main;
    public MapView mapView;
    public RectTransform leftSplit;
    public RectTransform rightSplit;
    public Toggle rightSplitToggle;


    public AgvInfo currentAgv;

    public RectTransform agvRect;
    public Image agvIcon;
    public Image stationIcon;
    public RectTransform laserPoints;
    public RectTransform pathPoints;


    public bool updatePosition = true;
    public PositionUI positionUIPrefab;
    public MarkerUI markerUIPrefab;
    public EditPositionPopup editPositionPopup;
    public EditMarkerPopup editMarkerPopup;


    public RobotMenu robotMenu;
    public MapMenu mapMenu;


    public List<AgvInfo> agvInfos = new List<AgvInfo>();
    public List<AgvRealtimeInfo> robotRealtimeInfos = new List<AgvRealtimeInfo>();
    

    private void Awake() {
        main = this;
        //FindAnyObjectByType<PasswordProtection>(FindObjectsInactive.Include).gameObject.SetActive(true);
    }

    IEnumerator Initialize() {
        while (!AgvClient.main.initialized) {
            yield return null;
        }

    }

    Coroutine updateQueueCoroutine;
    Coroutine updateAgvRealtimeInfoCoroutine;
    public TMPro.TMP_Text orderQueueCount;
    public List<MissionOrder> missionOrders;
    public int missionOrdersUpdateIndex;
    IEnumerator UpdateQueue() {
        while (true) {
            yield return new WaitForSecondsRealtime(1);
            yield return FleetClient.main.GetOrderQueueAsync(delegate (List<MissionOrder> orders) {
                orders.Reverse();
                missionOrders = orders;
                orderQueueCount.text = orders.Where(val => (int)val.status < (int)MissionStatus._________THRESHOLD_ISDONE_________).Count().ToString();
                missionOrdersUpdateIndex++;
                ////Remove nonexistent Entries
                //for (int i = 0; i < orderslist.Count; i++) {
                //    if (orders.Count(val => val.guid == orderslist[i].missionOrder.guid) == 0) {
                //        Destroy(orderslist[i].gameObject);
                //        orderslist.RemoveAt(i);
                //        i--;
                //    }
                //}
                //
                //
                ////AddNewOrders / update existing
                //for (int i = 0; i < orders.Count; i++) {
                //    var match = orderslist.FirstOrDefault(val => val.missionOrder.guid == orders[i].guid);
                //    if (match == null) {
                //        var current = Instantiate(orderInstancePrefab, listContainer);
                //        current.Initialize(orders[i]);
                //        orderslist.Add(current);
                //    } else {
                //        match.Initialize(orders[i]);
                //    }
                //}
                //
                ////Resort
                //for (int i = 0; i < orders.Count; i++) {
                //    orderslist.First(val => val.missionOrder.guid == orders[i].guid).transform.SetSiblingIndex(i);
                //}
                //
                //LayoutRebuilder.ForceRebuildLayoutImmediate(listContainer as RectTransform);
            });
        }
    }

    //public void Show(List<ModuleRealtimeInfo> realtimeInfos) {
    //    //realtimeControlls.Clear();
    //    //for (int i = 0; i < realtimeInfos.Count; i++) {
    //    //    realtimeControlls.Add(realtimeInfos[i].InstantiateRealtimeControll(this.transform as RectTransform));
    //    //}
    //}
    //
    //
    //public void Show(AgvInfo agvInfo) {
    //    mapView.ClearMap();
    //    autoMissionsToggle.isOn = agvInfo.autoMissions;
    //    for (int i = 0; i < laserPoints.childCount; i++) {
    //        laserPoints.GetChild(i).gameObject.SetActive(false);
    //    }
    //    for (int i = 0; i < pathPoints.childCount; i++) {
    //        pathPoints.GetChild(i).gameObject.SetActive(false);
    //    }
    //    gameObject.SetActive(true);
    //    currentAgv = agvInfo;
    //    updatePosition = true;
    //    StartCoroutine(UpdateRealtimeInfo());
    //}
    //
    //public void SaveChanges() {
    //    currentAgv.autoMissions = autoMissionsToggle.isOn;
    //    FleetClient.main.SaveAgv(currentAgv);
    //}
    //
    //public void StartEditAgvPosition() {
    //
    //    editAgvPosition.StartEditPosition(agvRect, currentAgv);
    //}
    //
    public IEnumerator UpdateRealtimeInfo() {
        while (true) {
           //yield return FleetClient.main.GetAgvRealtimeInfosAsync(delegate (List<AgvRealtimeInfo> realtimeInfos) {
           //    this.robotRealtimeInfos = realtimeInfos;
           //    for (int i = 0; i < realtimeInfos.Count; i++) {
           //        var realtimeInfo = realtimeInfos[i];
           //        var agvUI = FindObjectsOfType<AgvInstanceUI>().FirstOrDefault(val => val.info.id == realtimeInfo.id);
           //        if (agvUI != null) {
           //            agvUI.UpdateRealtimeInfo(realtimeInfo);
           //        }
           //
           //        var agvPreview = agvIcons;
           //        if(agvPreview != null) {
           //            agvPreview.SetRealtimeInfo(realtimeInfo);
           //        }
           //    }
           //});

            var realtimeInfo = AgvClient.main.realtimeInfo;
            var agvUI = FindObjectsOfType<AgvInstanceUI>().FirstOrDefault(val => val.info.id == realtimeInfo.id);
            if (agvUI != null) {
                agvUI.UpdateRealtimeInfo(realtimeInfo);
            }

            var agvPreview = agvIcons;
            if (agvPreview != null) {
                agvPreview.SetRealtimeInfo(realtimeInfo);
            }
            yield return new WaitForSecondsRealtime(1);

        }
        //while (true) {
        //
        //
        //    AgvRealtimeInfo realtimeInfo = null;
        //    yield return FleetClient.main.GetAgvRealtimeInfoAsync(currentAgv.id, delegate (AgvRealtimeInfo rInfo) {
        //        realtimeInfo = rInfo;
        //    });
        //    if (realtimeInfo == null || realtimeInfo.state == AgvState.Offline) {
        //        agvIcon.color = new Color(0.5f, 0.5f, 0.5f, 0.5f);
        //        stationIcon.enabled = false;
        //        footprint.sizeDelta = Vector2.zero;
        //    } else {
        //        Debug.Log(JsonUtility.ToJson(realtimeInfo));
        //
        //        agvIcon.color = Color.cyan;
        //        stationIcon.enabled = realtimeInfo.hasStation;
        //        footprint.sizeDelta = realtimeInfo.footprintRect.size;
        //        //footprint.anchoredPosition = realtimeInfo.footprintRect.center;
        //        if (mapView.loadedMap == null || realtimeInfo.mapId != mapView.loadedMap.info.id) {
        //            bool mapLoaded = false;
        //            mapView.LoadMap(realtimeInfo.mapId, delegate (Map map) {
        //                mapLoaded = true;
        //
        //                FleetClient.main.GetPositions(map.info.id, delegate (List<MapPosition> mapPositions) {
        //
        //                    for (int i = 0; i < mapPositions.Count; i++) {
        //                        var current = Instantiate(positionUIPrefab, mapView.origin);
        //                        current.Initialize(mapPositions[i]);
        //                        positions.Add(current);
        //                    }
        //                });
        //
        //                FleetClient.main.GetMarkers(map.info.id, delegate (List<MapMarker> mapMarkers) {
        //
        //                    for (int i = 0; i < mapMarkers.Count; i++) {
        //                        var current = Instantiate(markerUIPrefab, mapView.origin);
        //                        current.Initialize(mapMarkers[i]);
        //                        markers.Add(current);
        //                    }
        //                });
        //            });
        //
        //            while (!mapLoaded) {
        //                yield return new WaitForEndOfFrame();
        //            }
        //        }
        //        if (updatePosition) {
        //            agvRect.localPosition = realtimeInfo.mapPosition;
        //            agvRect.rotation = Quaternion.Euler(new Vector3(0, 0, realtimeInfo.mapRotation));
        //        }
        //
        //        for (int i = 0; i < realtimeInfo.laserData.Count; i++) {
        //            if (i >= laserPoints.childCount) {
        //                Instantiate(laserPoints.GetChild(0), laserPoints);
        //            }
        //            laserPoints.GetChild(i).gameObject.SetActive(true);
        //            laserPoints.GetChild(i).localPosition = realtimeInfo.laserData[i];
        //        }
        //
        //        for (int i = realtimeInfo.laserData.Count; i < laserPoints.childCount; i++) {
        //            laserPoints.GetChild(i).gameObject.SetActive(false);
        //
        //        }
        //
        //        for (int i = 0; i < realtimeInfo.navigationPath.Count; i++) {
        //            if (i >= pathPoints.childCount) {
        //                Instantiate(pathPoints.GetChild(0), pathPoints);
        //            }
        //            pathPoints.GetChild(i).gameObject.SetActive(true);
        //            pathPoints.GetChild(i).localPosition = realtimeInfo.navigationPath[i];
        //        }
        //
        //        for (int i = realtimeInfo.navigationPath.Count; i < pathPoints.childCount; i++) {
        //            pathPoints.GetChild(i).gameObject.SetActive(false);
        //        }
        //    }
        //}
    }
    //
    //public void Close() {
    //    StopAllCoroutines();
    //    gameObject.SetActive(false);
    //}
    //
    //
    //
    //
    //private void OnDisable() {
    //    mapView.Close();
    //    FindObjectOfType<EditPositionUI>(true).gameObject.SetActive(false);
    //
    //    for (int i = 0; i < positions.Count; i++) {
    //        Destroy(positions[i].gameObject);
    //    }
    //    positions.Clear();
    //
    //    for (int i = 0; i < markers.Count; i++) {
    //        Destroy(markers[i].gameObject);
    //    }
    //    markers.Clear();
    //}

    public ToggleGroup selectedAgvGroup;
    public void SelectedAgvChanged() {
        
    }

    private void Update() {
        Layout();

    }
    public bool _showLeftSplit;
    public bool showLeftSplit{ get { return _showLeftSplit; } set { _showLeftSplit = value; } }
    void Layout() {
        if(Screen.width > Screen.height) {
            rightSplitToggle.gameObject.SetActive(false);
            leftSplit.anchorMin = new Vector2(0.0f, 0.0f);
            leftSplit.anchorMax = new Vector2(0.7f, 1.0f);
            leftSplit.anchoredPosition = new Vector2(0, 0);

            rightSplit.anchorMin = new Vector2(0.7f, 0.0f);
            rightSplit.anchorMax = new Vector2(1.0f, 1.0f);
            rightSplit.anchoredPosition = new Vector2(0, 0);
            rightSplit.gameObject.SetActive(true);
        } else {
            rightSplitToggle.gameObject.SetActive(true);
            leftSplit.anchorMin = new Vector2(0.0f, 0.0f);
            leftSplit.anchorMax = new Vector2(1.0f, 1.0f);
            leftSplit.anchoredPosition = new Vector2(0, 0);

            if (showLeftSplit) {
                rightSplitToggle.transform.localRotation = Quaternion.Euler(0,0,180);
                if (Screen.width > Screen.height * 0.7f) {
                    rightSplit.anchorMin = new Vector2(0.4f, 0.0f);
                    rightSplit.anchorMax = new Vector2(1.0f, 1.0f);
                } else {
                    rightSplit.anchorMin = new Vector2(0.2f, 0.0f);
                     rightSplit.anchorMax = new Vector2(1.0f, 1.0f);
                }
            } else {
                rightSplitToggle.transform.localRotation = Quaternion.identity;
                rightSplit.anchorMin = new Vector2(0.99999f, 0.0f);
                rightSplit.anchorMax = new Vector2(2.0f, 1.0f);
            }

            rightSplit.anchoredPosition = new Vector2(0, 0);



        }
    }


    void OnEnable() {
        //string mapname = PlayerPrefs.GetString("DefaultMap");
        //if(!string.IsNullOrWhiteSpace(mapname)) {
        //    Debug.Log("Default mapname : " + mapname);
        //    mapDropdown.value = mapDropdown.options.Select(val => val.text).ToList().IndexOf(mapname);
        //} else {
        //    LoadMap("");
        //}
        updateQueueCoroutine = StartCoroutine(UpdateQueue());
       StartCoroutine(UpdateAgvInfos());
        updateAgvRealtimeInfoCoroutine = StartCoroutine(UpdateRealtimeInfo());


    }
    public AgvPreview agvIconPrefab;
    public AgvPreview agvIcons;
    public IEnumerator UpdateAgvInfos() {

        while (!AgvClient.main.initialized) {
            yield return null;
        }
        agvIcons = Instantiate(agvIconPrefab, mapView.origin);
        agvIcons.Initialize(AgvClient.main.agvInfo);
        
        //FleetClient.main.GetAgvInfos(delegate (List<AgvInfo> agvInfos) {
        //    this.agvInfos = agvInfos;
        //
        //    //for (int i = agvIcons.Count -1; i >= 0; i--) {
        //    //    Destroy(agvIcons[i].gameObject);
        //    //}
        //    //agvIcons.Clear();
        //   
        //    robotMenu.ToggleRobotView(agvInfos[0]);
        //
        //});
    }


    private void OnDisable() {
        StopCoroutine(updateQueueCoroutine);
        StopCoroutine(updateAgvRealtimeInfoCoroutine);

    }

    


    //public MapInfo currentMap;
    //public TMP_Dropdown mapDropdown;
    //public void MapDropdownChanged() {
    //   
    //    string mapname = "";
    //    if (mapDropdown.value == 0 ) {
    //
    //    } else {
    //        mapname = mapDropdown.options[mapDropdown.value].text;
    //    }
    //    LoadMap(mapname);
    //
    //
    //
    //
    //
    //}
    //
    //public void LoadMapById(string mapId) {
    //    Debug.LogError("Not implemented!");
    //    LoadMap(mapId);
    //}
    //
    //public void LoadMap(string mapname) {
    //    PlayerPrefs.SetString("DefaultMap", mapname);
    //    PlayerPrefs.Save();
    //
    //    if ((string.IsNullOrWhiteSpace(mapname) && (currentMap != null && currentMap.name != "")) ||
    //        (!string.IsNullOrWhiteSpace(mapname) && (currentMap == null || currentMap.name != mapname))) {
    //        
    //        if (string.IsNullOrEmpty(mapname)) {
    //            currentMap = null;
    //            Debug.Log("Unload Map");
    //            //Unload map 
    //
    //
    //            mapDropdown.value = 0;
    //        } else {
    //
    //            int index = mapDropdown.options.Select(val => val.text).ToList().IndexOf(mapname);
    //            if(index >=  0) {
    //
    //                currentMap = new MapInfo();
    //                currentMap.name = mapname; //Instead set mapinfo of list
    //                                           //Load map 
    //
    //                Debug.Log("Load Map: " + mapname);
    //
    //
    //                mapDropdown.value = index;
    //
    //            } else {
    //                LoadMap("");
    //            }
    //            
    //        }
    //    }
    //}


}
