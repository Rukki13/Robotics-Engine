using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Timeline;
using UnityEngine.UI;
public class MapEditor : MonoBehaviour
{
    private static MapEditor _main;
    public static MapEditor main {
        get {
            if(_main == null) {
                _main = FindObjectOfType<MapEditor>(true);
            }
            return _main;
        }
    }
    public MapView mapView;



    public PositionUI positionUIPrefab;
    public MarkerUI markerUIPrefab;
    public PathUI pathUIPrefab;

    
    public List<PositionUI> positions;
    public List<MarkerUI> markers;
    public List<PathUI> paths;

    public int clicksSinceLastSave = 0;

    public EditPositionPopup editPositionPopup;
    public EditMarkerPopup editMarkerPopup;
    public EditMapWallsMenu editWallsMenu;

    public RectTransform positionsContainer;
    private void Awake() {
        _main = this;

    }
    private void OnEnable() {
        clicksSinceLastSave = 0;
    }
    public void Save() {
        clicksSinceLastSave = 0;
        RenderTexture.active = mapView.mapTexture;
        mapView.mapTex.ReadPixels(new Rect(0,0, mapView.mapTex.width, mapView.mapTex.height), 0,0);
        mapView.mapTex.Apply();
        RenderTexture.active = null;
        mapView.loadedMap.SetMapTexture(mapView.mapTex);
        AgvClient.main.StartCoroutine(AgvClient.main.SaveMap(mapView.loadedMap, delegate (bool success) {
            if (success) {
                GeneralPopup.main.Show($"Saved", $"Saved map '{mapView.loadedMap.info.name}' successfully");
            } else {
                GeneralPopup.main.Show($"Error", $"Failed to save map '{mapView.loadedMap.info.name}'");
            }
        }));

    }

    private void Update() {
        if (Input.GetMouseButtonUp(0)) {
            clicksSinceLastSave++;
        }
    }

    public void LoadMap(string mapId) {
        gameObject.SetActive(true);
        mapView.LoadMap(mapId, delegate (Map map) {

            for (int i = 0; i < AgvClient.main.mapPositions.Count; i++) {
                var current = Instantiate(positionUIPrefab, positionsContainer);
                current.Initialize(AgvClient.main.mapPositions[i]);
                positions.Add(current);
            }
            for (int i = 0; i < AgvClient.main.mapPaths.Count; i++) {
                var current = Instantiate(pathUIPrefab, mapView.origin);
                current.path = AgvClient.main.mapPaths[i];
                current.Initialize(positions);
                paths.Add(current);
            }
            for (int i = 0; i < AgvClient.main.mapMarkers.Count; i++) {
                var current = Instantiate(markerUIPrefab, positionsContainer);
                current.Initialize(AgvClient.main.mapMarkers[i]);
                markers.Add(current);
            }

           

        });
    }

    public void LoadMap(Map map) {
        gameObject.SetActive(true);
        mapView.LoadMap(map);
    }



    public void CreatePosition() {
        var position = new MapPosition();
        position.mapId = mapView.loadedMap.info.id;
        position.guid = System.Guid.NewGuid().ToString();
        position.name = "Position_" + position.guid.ToString().Replace("-", "");
        position.x = mapView.viewCenter.x;
        position.y = mapView.viewCenter.y;
        AgvClient.main.StartCoroutine(AgvClient.main.SavePosition(position, delegate (bool success, bool suc) {

            var current = Instantiate(positionUIPrefab, positionsContainer);
            current.Initialize(position);
            positions.Add(current);
            editPositionPopup.StartEdit(current);
        }));
    }


    //public void CreateMarker() {
    //    var marker = new MapMarker();
    //    marker.mapId = mapView.loadedMap.info.id;
    //    marker.guid = System.Guid.NewGuid().ToString();
    //    marker.name = "Marker_" + marker.guid.ToString().Replace("-", "");
    //
    //    FleetClient.main.SaveMarker(marker, delegate (bool success) {
    //
    //        var current = Instantiate(markerUIPrefab, positionsContainer);
    //        current.Initialize(marker);
    //        markers.Add(current);
    //        editMarkerPopup.StartEdit(current);
    //    });
    //}
    public void CreateMarker(string markerType) {
        var marker = new MapMarker();
        marker.markerType = System.Enum.Parse<MapMarkerType>(markerType);
        marker.mapId = mapView.loadedMap.info.id;
        marker.guid = System.Guid.NewGuid().ToString();
        marker.name = "Marker_" + marker.guid.ToString().Replace("-", "");
        marker.x = mapView.viewCenter.x;
        marker.y = mapView.viewCenter.y;
        AgvClient.main.StartCoroutine(AgvClient.main.SaveMarker(marker, delegate (bool success, bool successCreate) {

            var current = Instantiate(markerUIPrefab, positionsContainer);
            current.Initialize(marker);
            markers.Add(current);
            editMarkerPopup.StartEdit(current);
        }));
    }

    public void StartEditWalls() {
        editWallsMenu.StartEdit();
    }

    public void Exit() {
        //if (clicksSinceLastSave >= 3) {
        //    GeneralPopup.main.Show("Exit without saving?", "All unsaved changes will be lost", delegate () {
        //        gameObject.SetActive(false);
        //        DefaultHome.main.gameObject.SetActive(true);
        //    });
        //} else {
            gameObject.SetActive(false);
            DefaultHome.main.gameObject.SetActive(true);
        //}
    }


    private void OnDisable() {
        mapView.Close();
        for (int i = 0; i < positions.Count; i++) {
            Destroy(positions[i].gameObject);
        }
        positions.Clear();

        for (int i = 0; i < markers.Count; i++) {
            Destroy(markers[i].gameObject);
        }
        markers.Clear();
        for (int i = 0; i < paths.Count; i++) {
            try {
                Destroy(paths[i].gameObject);
            }catch(System.Exception e) {

            }
        }
        paths.Clear();
        FindObjectOfType<EditPositionUI>(true).gameObject.SetActive(false);
        bool asdf = FindObjectOfType<DefaultHome>(true).gameObject.activeSelf;
        FindObjectOfType<DefaultHome>(true).gameObject.SetActive(false);
        FindObjectOfType<DefaultHome>(true).gameObject.SetActive(asdf);
    }




}
