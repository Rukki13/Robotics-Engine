using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MissionInstanceUI : MonoBehaviour
{
    public TMPro.TMP_Text nametext;

    public void Initialize(string name) {
        nametext.text = name;
    }

    public void StartEdit() {
        StartCoroutine(AgvClient.main.GetMission(nametext.text, delegate (bool success, Mission mission) {
            MissionEditor.main.LoadMission(mission);
            LayoutRebuilder.MarkLayoutForRebuild(GetComponent<RectTransform>());
        }));
    }

    public void Execute() {
        StartCoroutine(AgvClient.main.AddOrder(nametext.text, null));
    }

    public void Assign() {
        FindObjectOfType<AssignMissionPopup>(true).Show(nametext.text);
    }

    public void Delete() {
        StartCoroutine(AgvClient.main.DeleteMission(nametext.text, null));

        MissionsListUI.main.missionsList.Remove(this);
        Destroy(gameObject);
    }


}
