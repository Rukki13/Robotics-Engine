using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using static UnityEngine.UI.Image;

public class RecordMap : MonoBehaviour
{
    public AgvManualMove manualMove;
    public AgvRealtimeInfo agvRealtimeInfo;
    public string mapId;
    public TMPro.TMP_Text statusField;
    public TMPro.TMP_Text mapingStatusField;

    public RectTransform footprint;
    public RectTransform agvRect;
    public RectTransform laserPoints;
    public MapView mapView;

    private void OnEnable() {
        mapView.origin.localScale = new Vector3(10, 10, 0);

    }
    public void StartMapRecording(Map map) {
        manualMove.StartManualMove();
        gameObject.SetActive(true);
        mapId = map.info.id;
        StartCoroutine(UpdateRealtimeInfo());
        //UnityWebRequest webRequest = UnityWebRequest.Get("http://" + agvInfo.ip + $"/StartMapRecording?mapId={map.info.id}&mapname={map.info.name}");
        //webRequest.SendWebRequest();
        AgvClient.main.StartCoroutine(AgvClient.main.StartMapRecording(map.info.id, map.info.name, null));
        mapView.origin.localScale = new Vector3(10, 10, 0);
    }
    public void TryContinueRecording() {
        gameObject.SetActive(true);
        StartCoroutine(StartContinueMapRecording());
    }
    private IEnumerator StartContinueMapRecording() {
        string recordingMapId = "";
        using (new WaitingPopupHandle("Retrieving mappinginformation...")) {
            yield return AgvClient.main.GetRecordingMapId(delegate (bool success, string mapId) {
                if (success) {
                    recordingMapId = mapId;
                }
            });
            //Debug.Log("http://" + agvInfo.ip + $"/GetRecordingMapId");
            //using (UnityWebRequest webRequest = UnityWebRequest.Get("http://" + agvInfo.ip + $"/GetRecordingMapId")) {
            //    // Request and wait for the desired page.
            //    yield return webRequest.SendWebRequest();
            //
            //    switch (webRequest.result) {
            //        case UnityWebRequest.Result.Success:
            //            recordingMapId = JsonUtility.FromJson<HttpResponse<string>>(webRequest.downloadHandler.text).result;
            //            break;
            //        case UnityWebRequest.Result.ConnectionError:
            //        case UnityWebRequest.Result.DataProcessingError:
            //        case UnityWebRequest.Result.ProtocolError:
            //            Debug.LogError(": HTTP Error: " + webRequest.error);
            //            break;
            //    }
            //}
            if (!string.IsNullOrEmpty(recordingMapId)) {
                manualMove.StartManualMove();

                StartCoroutine(UpdateRealtimeInfo());
            } else {
                gameObject.SetActive(false);
            }
        }

    }

    private void Update() {

        mapView.origin.localPosition = (Vector3)(-(Vector2)agvRect.localPosition * mapView.origin.localScale);
    }


    public void StopRecording() {
        //UnityWebRequest webRequest = UnityWebRequest.Get("http://" + agvInfo.ip + $"/StopMapRecording");
        //webRequest.SendWebRequest();
        AgvClient.main.StartCoroutine(AgvClient.main.StopMapRecording(null));

        StartCoroutine(WaitForMap());
    }



    public Dictionary<Vector2Int, MappingTile> mappingTiles = new Dictionary<Vector2Int, MappingTile>();
    public int mapTileGridSize = 256;
    public float mapTileTexelSize = 0.05f;
    public RawImage mapTilePrefab;
    public class MappingTile {
        public Texture2D tex;
        public UnityEngine.UI.RawImage image;
        public bool needsUpdate;
    }


    public IEnumerator UpdateRealtimeInfo() {
        float tileSize = (mapTileGridSize * mapTileTexelSize);


        for (int i = 0; i < mappingTiles.Count; i++) {
            var tile = mappingTiles.ElementAt(i).Value;
            Destroy(tile.image.gameObject);
            Destroy(tile.tex);
        }
        mappingTiles.Clear();
        int numRecording = 0;
        while (true) {
            try {
                var realtimeInfo = AgvClient.main.realtimeInfo;
                agvRealtimeInfo = realtimeInfo;
                statusField.text = realtimeInfo.state.ToString();
                mapingStatusField.text = realtimeInfo.mappingStatus.ToString();
                agvRect.localPosition = realtimeInfo.mapPosition;
                agvRect.rotation = Quaternion.Euler(new Vector3(0, 0, realtimeInfo.mapRotation));
                if (numRecording > 3) {
                    for (int i = 0; i < realtimeInfo.laserData.Count; i++) {
                        var point = realtimeInfo.mapPosition + (Vector2)(Quaternion.Euler(new Vector3(0, 0, realtimeInfo.mapRotation)) * (Vector3)realtimeInfo.laserData[i]);

                        Vector2Int tileIndex = new Vector2Int(Mathf.FloorToInt(point.x / tileSize), Mathf.FloorToInt(point.y / tileSize));
                        if (!mappingTiles.TryGetValue(tileIndex, out var mappingTile)) {
                            mappingTile = new MappingTile();
                            mappingTile.tex = new Texture2D(mapTileGridSize, mapTileGridSize);
                            mappingTile.tex.filterMode = FilterMode.Point;
                            mappingTile.image = Instantiate(mapTilePrefab, mapView.origin);
                            mappingTile.image.texture = mappingTile.tex;
                            mappingTile.image.transform.localPosition = new Vector3(tileIndex.x * tileSize, tileIndex.y * tileSize, 0);
                            mappingTiles.Add(tileIndex, mappingTile);
                        }
                        Vector2Int gridIndex = new Vector2Int(Mathf.Clamp(Mathf.RoundToInt(point.x / mapTileTexelSize) - (tileIndex.x * mapTileGridSize), 0, mapTileGridSize - 1),
                                                                Mathf.Clamp(Mathf.RoundToInt(point.y / mapTileTexelSize) - (tileIndex.y * mapTileGridSize), 0, mapTileGridSize - 1));
                        mappingTile.needsUpdate = true;
                        mappingTile.tex.SetPixel(gridIndex.x, gridIndex.y, Color.white);
                    }
                }
                if (numRecording > 3) {

                    for (int i = 0; i < mappingTiles.Count; i++) {
                        var tile = mappingTiles.ElementAt(i).Value;
                        if (tile.needsUpdate) {
                            tile.tex.Apply();
                        }
                    }
                }

                if (agvRealtimeInfo.mappingStatus == MappingStatus.Recording) {
                    numRecording++;
                }
            } catch (Exception e) {
                Debug.LogException(e);
            }

            yield return new WaitForSecondsRealtime(1);
        }

    }


    public IEnumerator WaitForMap() {

        using (new WaitingPopupHandle("Processing Map...")) {
            while (agvRealtimeInfo.mappingStatus != MappingStatus.Done && agvRealtimeInfo.mappingStatus != MappingStatus.Failed) {
                yield return new WaitForEndOfFrame();
            }
        }

        if (agvRealtimeInfo.mappingStatus == MappingStatus.Failed) {
            GeneralPopup.main.Show("Mapping failed!", "Please contact the system administrator!");
        } else {

            Map newMap = null;

            //using (new WaitingPopupHandle("Downloading Map...")) {
            //
            //
            //    while (map == null) {
            //
            //
            //        using (UnityWebRequest webRequest = UnityWebRequest.Get("http://" + agvInfo.ip + $"/GetRecordedMap")) {
            //            // Request and wait for the desired page.
            //            yield return webRequest.SendWebRequest();
            //
            //
            //            switch (webRequest.result) {
            //                case UnityWebRequest.Result.ConnectionError:
            //                case UnityWebRequest.Result.DataProcessingError:
            //                    Debug.LogError(": Error: " + webRequest.error);
            //                    break;
            //                case UnityWebRequest.Result.ProtocolError:
            //                    Debug.LogError(": HTTP Error: " + webRequest.error);
            //                    break;
            //                case UnityWebRequest.Result.Success:
            //                    Debug.Log("Received map " + webRequest.downloadHandler.text);
            //
            //                    map = JsonUtility.FromJson<HttpResponse<Map>>(webRequest.downloadHandler.text).result;
            //
            //                    Debug.Log("RecordedMap " + webRequest.downloadHandler.text);
            //                    break;
            //            }
            //        }
            //
            //        //FleetClient.main.GetMapFullInfo(mapId, delegate (Map newMap) {
            //        //    if (newMap != null && newMap.info != null && newMap.info.id == mapId) {
            //        //        map = newMap;
            //        //    }
            //        //});
            //        //
            //        //yield return new WaitForSecondsRealtime(4);
            //    }
            //}
            yield return AgvClient.main.GetMap(mapId, delegate(bool success, Map map) {
                newMap = map;
            });

            yield return AgvClient.main.GetMapInfos(delegate (bool success, List<MapInfo> mapInfos) {
                AgvClient.main.maps = mapInfos;
            });
            if (DefaultHome.main != null) {
                DefaultHome.main.enabled = false;
                DefaultHome.main.enabled = true;

            }
            FindObjectOfType<MapEditor>(true).LoadMap(newMap);
        }
        gameObject.SetActive(false);

    }
    public void CancelRecording() {
        AgvClient.main.StartCoroutine(AgvClient.main.CancelMapRecording(delegate (bool success, bool canceled) {

        }));
        gameObject.SetActive(false);
    }

    private void OnDisable() {
        StopAllCoroutines();
    }




}


