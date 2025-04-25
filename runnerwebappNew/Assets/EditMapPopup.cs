using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class EditMapPopup : MonoBehaviour {
    public TMPro.TMP_Dropdown mapDropdown;
    
    public void Show() {
        mapId = "";
        UpdateMapsList();
        gameObject.SetActive(true);
    }

    public void OnExecute() {
        if (!string.IsNullOrEmpty(mapId)) {
            MapEditor.main.LoadMap(mapId);
            DefaultHome.main.gameObject.SetActive(false);
        }
        gameObject.SetActive(false);
    }

    public void OnCancel() {
        gameObject.SetActive(false);

    }

    public List<MapInfo> mapInfoList;
    void UpdateMapsList() {
        mapDropdown.onValueChanged.RemoveAllListeners();
        mapInfoList.Clear();
        mapDropdown.options.Clear();
        mapDropdown.options.Add(new TMPro.TMP_Dropdown.OptionData("Select Map"));
        mapInfoList = AgvClient.main.maps.ToList();
        for (int i = 0; i < mapInfoList.Count; i++) {
            mapDropdown.options.Add(new TMPro.TMP_Dropdown.OptionData(mapInfoList[i].name));
        }
        mapId = AgvClient.main.realtimeInfo.mapId;
        mapDropdown.value = mapInfoList.FindIndex(val => val.id == mapId) + 1;
        mapDropdown.onValueChanged.AddListener(delegate (int index) { MapDropdownChanged(); });
    }
    public string mapId;
    public void MapDropdownChanged() {

        if (mapDropdown.value != 0) {
            var mapInfo = mapInfoList.FirstOrDefault(val => val.name == mapDropdown.options[mapDropdown.value].text);
            if (mapInfo != null) {
                mapId = mapInfo.id;
            }
        } else {
            mapId = "";
        }

    }
}
