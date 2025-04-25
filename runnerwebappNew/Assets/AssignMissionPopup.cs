using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
public class AssignMissionPopup : MonoBehaviour
{
    public TMPro.TMP_Text missionNameText;
    public TMPro.TMP_Dropdown agvDropdown;
    public List<AgvInfo> agvs;
    public string missionName;
    public void Show(string missionName) {
        this.missionName = missionName;
        missionNameText.text = "\"" + missionName + "\"";
        FleetClient.main.GetAgvInfos(delegate (List<AgvInfo> agvInfos) {
            agvs = agvInfos;
            agvDropdown.options.Clear();
            agvDropdown.options = agvInfos.Select(val => new TMPro.TMP_Dropdown.OptionData(val.name)).ToList();
        });
        gameObject.SetActive(true);
    }

    public void OnExecute() {
        FleetClient.main.AddOrderToAGV(missionName, agvs[agvDropdown.value].id);
        gameObject.SetActive(false);
    }

    public void OnCancel() {
        gameObject.SetActive(false);
       
    }
    private void OnDisable() {
        missionName = "";
        agvDropdown.options.Clear();
        agvs.Clear();
        missionNameText.text = "";
    }
}
