using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class MapMenu : MonoBehaviour
{

    public static MapMenu main;
    public TMPro.TMP_Dropdown mapDropdown;
   // public Button waypointButton;
    public Button editButton;
    public List<MapInfo> mapInfoList = new List<MapInfo>();
    public Image lockIcon;
    public MapInfo currentMap;
    private void Awake() {
        main = this;
    }
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (mapDropdown.value == 0){
            //waypointButton.interactable = false;
            editButton.interactable = false;
        } else {

            //waypointButton.interactable = true;
            editButton.interactable = true;
        }
        if(DefaultHome.main.robotMenu.gameObject.activeSelf) {
            mapDropdown.interactable = false;
            lockIcon.enabled = true;
        } else {
            mapDropdown.interactable = true;
            lockIcon.enabled = false;
        }

        if (AgvClient.main.initialized) {
            if (currentMap == null || AgvClient.main.realtimeInfo.mapId != currentMap.id) {
                LoadMap(AgvClient.main.realtimeInfo.mapId);
            }
        }

    }

    private void OnEnable() {

        //UpdateMapsList();
    }
    //public void EditMap() {
    //
    //    if (mapDropdown.value != 0) {
    //        var mapInfo = mapInfoList.FirstOrDefault(val => val.name == mapDropdown.options[mapDropdown.value].text);
    //        if (mapInfo != null) {
    //            MapEditor.main.LoadMap(mapInfo.id);
    //            DefaultHome.main.gameObject.SetActive(false);
    //        }
    //    }
    //    
    //}
    //void UpdateMapsList() {
    //    currentMap = null;
    //    mapInfoList.Clear();
    //    mapDropdown.enabled = false;
    //    mapDropdown.options.Clear();
    //    mapDropdown.options.Add(new TMPro.TMP_Dropdown.OptionData("None"));
    //    //FleetClient.main.GetMapInfos(delegate (List<MapInfo> mapInfos) {
    //    //    mapInfoList = mapInfos;
    //    //    for (int i = 0; i < mapInfoList.Count; i++) {
    //    //        mapDropdown.options.Add(new TMPro.TMP_Dropdown.OptionData(mapInfoList[i].name));
    //    //    }
    //    //    mapDropdown.enabled = true;
    //    //    string defaultMapId = PlayerPrefs.GetString("DefaultMap");
    //    //    LoadMap(defaultMapId);
    //    //});
    //}

   //public void MapDropdownChanged() {
   //
   //    string mapId = "";
   //    if (mapDropdown.value != 0) {
   //        var mapInfo = mapInfoList.FirstOrDefault(val => val.name == mapDropdown.options[mapDropdown.value].text);
   //        if(mapInfo != null) {
   //            mapId = mapInfo.id;
   //        }
   //    }
   //    LoadMap(mapId);
   //
   //}

    public PositionUI positionUIPrefab;
    public MarkerUI markerUIPrefab;
    public List<PositionUI> positions;
    public List<MarkerUI> markers;
    public void LoadMap(string mapId) {
        //if(PlayerPrefs.GetString("DefaultMap") != mapId) {
        //    PlayerPrefs.SetString("DefaultMap", mapId);
        //    PlayerPrefs.Save();
        //}
        


        if ((string.IsNullOrWhiteSpace(mapId) && (currentMap != null && currentMap.id != "")) ||
            (!string.IsNullOrWhiteSpace(mapId) && (currentMap == null || currentMap.id != mapId))) {
            for (int i = 0; i < positions.Count; i++) {
                Destroy(positions[i].gameObject);
            }
            positions.Clear();
            for (int i = 0; i < markers.Count; i++) {
                Destroy(markers[i].gameObject);
            }
            markers.Clear();
            if (string.IsNullOrEmpty(mapId)) {
                currentMap = null;
                DefaultHome.main.mapView.ClearMap();

                Debug.Log("Unload Map");
                //Unload map 
                mapDropdown.value = 0;
            } else {

                int index = AgvClient.main.maps.Select(val => val.id).ToList().IndexOf(mapId);
                if (index >= 0) {

                    currentMap = AgvClient.main.maps[index];
                    mapDropdown.value = index +1;
                    Debug.Log("Load Map: " + currentMap.name);
                    DefaultHome.main.mapView.LoadMap(currentMap.id, delegate(Map map) {

                        List<MapPosition> mapPositions = AgvClient.main.mapPositions.Where(val => val.mapId == currentMap.id).ToList();
                        
                        for (int i = 0; i < mapPositions.Count; i++) {
                            var current = Instantiate(positionUIPrefab, DefaultHome.main.mapView.origin);
                            current.Initialize(mapPositions[i]);
                            positions.Add(current);
                        }
                        List<MapMarker> mapMarkers = AgvClient.main.mapMarkers.Where(val => val.mapId == currentMap.id).ToList();
                        for (int i = 0; i < mapMarkers.Count; i++) {
                            var current = Instantiate(markerUIPrefab, DefaultHome.main.mapView.origin);
                            current.Initialize(mapMarkers[i]);
                            markers.Add(current);
                        }
                      
                    });
                } else {
                    LoadMap("");
                }

            }
        }
    }

}
