using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
public class AgvEditor : MonoBehaviour
{
    public static AgvEditor main;
    public MapView mapView;

    public AgvInfo currentAgv;

    public RectTransform footprint;
    public RectTransform agvRect;
    public Image agvIcon;
    public Image stationIcon;
    public RectTransform laserPoints;
    public RectTransform pathPoints;

    public EditAgvPosition editAgvPosition;
    public AgvManualMove manualMove;

    public Toggle autoMissionsToggle;
    public bool updatePosition = true;
    public PositionUI positionUIPrefab;
    public MarkerUI markerUIPrefab;
    public EditPositionPopup editPositionPopup;
    public EditMarkerPopup editMarkerPopup;

    public List<PositionUI> positions;
    public List<MarkerUI> markers;
    private void Awake() {
        main = this;
    }

    public void Show(List<ModuleRealtimeInfo> realtimeInfos) {
        //realtimeControlls.Clear();
        //for (int i = 0; i < realtimeInfos.Count; i++) {
        //    realtimeControlls.Add(realtimeInfos[i].InstantiateRealtimeControll(this.transform as RectTransform));
        //}
    }


    public void Show(AgvInfo agvInfo) {
        mapView.ClearMap();
        autoMissionsToggle.isOn = agvInfo.autoMissions;
        for (int i =0; i < laserPoints.childCount; i++) {
            laserPoints.GetChild(i).gameObject.SetActive(false);
        }
        for (int i = 0; i < pathPoints.childCount; i++) {
            pathPoints.GetChild(i).gameObject.SetActive(false);
        }
        gameObject.SetActive(true);
        currentAgv = agvInfo;
        updatePosition = true;
        StartCoroutine(UpdateRealtimeInfo());
    }

    public void SaveChanges() {
        currentAgv.autoMissions = autoMissionsToggle.isOn;
        //FleetClient.main.SaveAgv(currentAgv);
    }

    public void StartEditAgvPosition() {

        editAgvPosition.StartEditPosition(agvRect, currentAgv);
    }

    public IEnumerator UpdateRealtimeInfo() {
        while (true) {
            AgvRealtimeInfo realtimeInfo = null;
            yield return FleetClient.main.GetAgvRealtimeInfoAsync(currentAgv.id, delegate (AgvRealtimeInfo rInfo) {
                realtimeInfo = rInfo;
            });
            if (realtimeInfo == null || realtimeInfo.state == AgvState.Offline) {
                agvIcon.color = new Color(0.5f, 0.5f, 0.5f, 0.5f);
                stationIcon.enabled = false;
                footprint.sizeDelta = Vector2.zero;
            } else {
                Debug.Log(JsonUtility.ToJson(realtimeInfo));

                agvIcon.color = Color.cyan;
                stationIcon.enabled = realtimeInfo.hasStation;
                footprint.sizeDelta = realtimeInfo.footprintRect.size;
                //footprint.anchoredPosition = realtimeInfo.footprintRect.center;
                if (mapView.loadedMap == null || realtimeInfo.mapId != mapView.loadedMap.info.id) {
                    bool mapLoaded = false;
                    mapView.LoadMap(realtimeInfo.mapId, delegate (Map map) {
                        mapLoaded = true;

                        FleetClient.main.GetPositions(map.info.id, delegate (List<MapPosition> mapPositions) {

                            for (int i = 0; i < mapPositions.Count; i++) {
                                var current = Instantiate(positionUIPrefab, mapView.origin);
                                current.Initialize(mapPositions[i]);
                                positions.Add(current);
                            }
                        });

                        FleetClient.main.GetMarkers(map.info.id, delegate (List<MapMarker> mapMarkers) {

                            for (int i = 0; i < mapMarkers.Count; i++) {
                                var current = Instantiate(markerUIPrefab, mapView.origin);
                                current.Initialize(mapMarkers[i]);
                                markers.Add(current);
                            }
                        });
                    });

                    while (!mapLoaded) {
                        yield return new WaitForEndOfFrame();
                    }
                }
                if (updatePosition) {
                    agvRect.localPosition = realtimeInfo.mapPosition;
                    agvRect.rotation = Quaternion.Euler(new Vector3(0, 0, realtimeInfo.mapRotation));
                }

                for (int i = 0; i < realtimeInfo.laserData.Count; i++) {
                    if(i >= laserPoints.childCount) {
                        Instantiate(laserPoints.GetChild(0), laserPoints);
                    }
                    laserPoints.GetChild(i).gameObject.SetActive(true);
                    laserPoints.GetChild(i).localPosition = realtimeInfo.laserData[i];
                }

                for (int i = realtimeInfo.laserData.Count; i < laserPoints.childCount; i++) {
                    laserPoints.GetChild(i).gameObject.SetActive(false);

                }

                for (int i = 0; i < realtimeInfo.navigationPath.Count; i++) {
                    if (i >= pathPoints.childCount) {
                        Instantiate(pathPoints.GetChild(0), pathPoints);
                    }
                    pathPoints.GetChild(i).gameObject.SetActive(true);
                    pathPoints.GetChild(i).localPosition = realtimeInfo.navigationPath[i];
                }

                for (int i = realtimeInfo.navigationPath.Count; i < pathPoints.childCount; i++) {
                    pathPoints.GetChild(i).gameObject.SetActive(false);
                }
            }
        }
    }

    public void Close() {
        StopAllCoroutines();
        gameObject.SetActive(false);
    }

    public void StartManualMove() {
        manualMove.StartManualMove();
    }


    public void CreatePosition() {
        var position = new MapPosition();
        position.mapId = mapView.loadedMap.info.id;
        position.guid = System.Guid.NewGuid().ToString();
        position.name = "Position_" + position.guid.ToString().Replace("-", "");

        FleetClient.main.SavePosition(position, delegate (bool success) {

            var current = Instantiate(positionUIPrefab, mapView.origin);
            current.Initialize(position);
            positions.Add(current);
            editPositionPopup.StartEdit(current);
        });
    }

    public void CreateMarker(string markerType) {
        var marker = new MapMarker();
        marker.markerType = System.Enum.Parse<MapMarkerType>(markerType);
        marker.mapId = mapView.loadedMap.info.id;
        marker.guid = System.Guid.NewGuid().ToString();
        marker.name = "Marker_" + marker.guid.ToString().Replace("-", "");

        FleetClient.main.SaveMarker(marker, delegate (bool success) {

            var current = Instantiate(markerUIPrefab, mapView.origin);
            current.Initialize(marker);
            markers.Add(current);
            editMarkerPopup.StartEdit(current);
        });
    }
  

    private void OnDisable() {
        mapView.Close();
        FindObjectOfType<EditPositionUI>(true).gameObject.SetActive(false);

        for (int i = 0; i < positions.Count; i++) {
            Destroy(positions[i].gameObject);
        }
        positions.Clear();

        for (int i = 0; i < markers.Count; i++) {
            Destroy(markers[i].gameObject);
        }
        markers.Clear();
    }

}
