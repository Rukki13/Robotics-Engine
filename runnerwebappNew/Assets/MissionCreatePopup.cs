using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;

public class MissionCreatePopup : MonoBehaviour
{
    public TMP_InputField missionName;
    List<string> missionNames = new List<string>();
    //public List<string> availableModules = new List<string>();
    //public RectTransform moduleToggleContainer;
    //public List<UnityEngine.UI.Toggle> toggles = new List<UnityEngine.UI.Toggle>();
    //public UnityEngine.UI.Toggle togglePrefab;
    private void OnEnable() {


        missionName.text = "";
        AgvClient.main.GetMissionsList(delegate (bool success, List<string> misionNames) {
            this.missionNames = misionNames;
        });
        //availableModules.Clear();
        //toggles.Clear();
        //availableModules = typeof(Module).Assembly.GetTypes().Where(val => typeof(Module).IsAssignableFrom(val) && val.GetCustomAttribute(typeof(ModuleName)) != null).Select(val => val.GetCustomAttribute< ModuleName>().name).ToList();
        //for (int i = 0; i < availableModules.Count; i++) {
        //    var toggle = Instantiate(togglePrefab, moduleToggleContainer);
        //    toggle.gameObject.GetComponentInChildren<UnityEngine.UI.Text>().text = availableModules[i];
        //    toggle.isOn = false;
        //    toggles.Add(toggle);
        //}
    }



    public void Create() {
        
        if (missionName.text == "") { return; }
        if (missionNames.Contains(missionName.text)) { return; }
        List<string> usedModules =  AgvClient.main.realtimeInfo.modules.ToList();
        MissionEditor.main.NewMission(missionName.text, usedModules);
        gameObject.SetActive(false);
    }
    private void OnDisable() {
        //for (int i = 0; i < toggles.Count; i++) {
        //    Destroy(toggles[i].gameObject);
        //}
        //toggles.Clear();
        //availableModules.Clear();

    }
}
