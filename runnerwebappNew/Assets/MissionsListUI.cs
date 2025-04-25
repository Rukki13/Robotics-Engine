using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MissionsListUI : MonoBehaviour
{
    public static MissionsListUI main;
    public MissionInstanceUI missionInstancePrefab;
    public List<MissionInstanceUI> missionsList;

    public Transform listContainer;

    private void Awake() {
        main = this;
    }

    private void OnEnable() {

        StartCoroutine(AgvClient.main.GetMissionsList(delegate (bool success, List<string> misionNames) {
            Debug.Log("missions: " + string.Join(", ", misionNames));
            for (int i = 0; i < misionNames.Count; i++) {
                var current = Instantiate(missionInstancePrefab, listContainer);
                current.Initialize(misionNames[i]);
                missionsList.Add(current);
            }
            LayoutRebuilder.MarkLayoutForRebuild(GetComponent<RectTransform>());
        }));
        
    }
    private void OnDisable() {
        for (int i = 0; i < missionsList.Count; i++) {
            if(missionsList[i] != null) {
                Destroy(missionsList[i].gameObject);
            }
        }
        missionsList.Clear();
    }


    public void CreateNewMission() {
        FindObjectOfType<MissionCreatePopup>(true).gameObject.SetActive(true);
    }

    public void Update() {


    }
    
}
