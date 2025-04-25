using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

public class ChangeMapPopup : MonoBehaviour {
    public TMPro.TMP_Dropdown mapDropdown;
   
    public void Show() {
        mapId = "";
        UpdateMapsList();
        gameObject.SetActive(true);
    }

    public void OnExecute() {
        //if (!string.IsNullOrEmpty(mapId)) {
        //    RobotMenu.main.ChangeMap(mapId);
        //}
        var mission = new Mission() { name = "ChangeMap", modules = new List<string>() { typeof(AgvModule).GetCustomAttribute<ModuleName>().name }, commiands = new List<MissionCommand> { new AgvModule.ChangeMapCommand() { mapId = mapId } } };
        string serialized = mission.Serialize();
        Debug.Log(serialized);
        AgvClient.main.StartCoroutine(AgvClient.main.AddCustomOrder(mission, null));
        //StartCoroutine(HandleButtonRequest($"SaveMission?name={mission.name}&missionserialized={System.Web.HttpUtility.UrlEncode(serialized)}", delegate (bool success) {
        //    if (success) {
        //        AddOrderToAGV("ChangeMap", realtimeInfo.id);
        //    } else {
        //        GeneralPopup.main.Show($"Error", $"Failed to post mission '{mission.name}'");
        //    }
        //
        //}));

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
        mapDropdown.options.Add(new TMPro.TMP_Dropdown.OptionData("None"));
        mapInfoList = AgvClient.main.maps.ToList();
        for (int i = 0; i < mapInfoList.Count; i++) {
            mapDropdown.options.Add(new TMPro.TMP_Dropdown.OptionData(mapInfoList[i].name));
        }

        mapDropdown.value = mapInfoList.FindIndex(val => val.id == AgvClient.main.realtimeInfo.mapId)+1;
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
