using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ButtonAppMissionSelectionItem : MonoBehaviour {
    public TMPro.TMP_Text missionNameText;
    public Toggle enablemision;
    public InputField nameText;
    public MissionSetting mission;
    public void Initialize(MissionSetting mission) {
        this.mission = mission;
        nameText.text = mission.name;
        missionNameText.text = mission.missionName;
    }

    public MissionSetting GetSetting() {
        mission.name = nameText.text;
        return mission;
    }
}
