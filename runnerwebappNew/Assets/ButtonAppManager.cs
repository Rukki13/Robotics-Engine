using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Experimental.AI;
using UnityEngine.Networking;
using UnityEngine.UI;

[System.Serializable]
public class MissionSetting {
    public string name;
    public string missionName;

    public MissionSetting() {
    }

    public MissionSetting(string name, string missionName) {
        this.name = name;
        this.missionName = missionName;
    }
}
[System.Serializable]
public class VariableSetting {
    public string name;
    public string variableName;
    public string variableValue;

    public VariableSetting() {
    }

    public VariableSetting(string name, string variableName, string variableValue) {
        this.name = name;
        this.variableName = variableName;
        this.variableValue = variableValue;
    }
}
public class ButtonAppManager : MonoBehaviour
{
    public static ButtonAppManager main;
    public ButtonAppSettings settings;
    [System.Serializable]
    public class ButtonAppSettings {
        public bool allowCancel;
        public List<VariableSetting> variables = new List<VariableSetting>();
        public List<MissionSetting> missions = new List<MissionSetting>();
    }
 

    public ButtonAppButton buttonPrefab;
    public RectTransform buttonContainer;
    public List<ButtonAppButton> buttons = new List<ButtonAppButton>();
    public Button cancelButton;

    public OrderInstanceUI orderInstanceUI;

    public ErrorPopupInstruction errorInstructionPopup;

    // Start is called before the first frame update
    void Awake()
    {
        main = this;
        settings = JsonUtility.FromJson<ButtonAppSettings>(PlayerPrefs.GetString("ButtonAppSettings", ""));
        if(settings == null) {
            settings = new ButtonAppSettings();
        }
        if(settings.missions == null) {
            settings.missions = new List<MissionSetting>();
        }
        if (settings.variables == null) {
            settings.variables = new List<VariableSetting>();
        }
        Initialize();
        StartCoroutine(BatteryCheck());
    }


    public TMPro.TMP_Text bateryPercentage;
    public Image batteryImage;
    public Image chargingImage;
    public RectTransform batteryInfo;
    public AgvRealtimeInfo realtimeInfo;
    IEnumerator BatteryCheck() {
        AgvInfo activeAgv = null;
        while (!AgvClient.main.initialized) {
            yield return null;
        }
        activeAgv = AgvClient.main.agvInfo;
        //FleetClient.main.GetAgvInfos(delegate(List<AgvInfo> agvs) {
        //    activeAgv = agvs[0];
        //});
        while (activeAgv == null) {
            yield return new WaitForSecondsRealtime(1);
        }
        batteryInfo.gameObject.SetActive(true);
        while (true) {
            this.realtimeInfo = AgvClient.main.realtimeInfo;


            yield return AgvClient.main.GetOrders(delegate (bool success, List<MissionEntry> orders) {
                try {
                    orders = orders.Where(val => (int)val.status < (int)MissionStatus._________THRESHOLD_ISDONE_________).ToList();
                    if (orders.Count > 0) {
                        orderInstanceUI.gameObject.SetActive(true);
                        orderInstanceUI.Initialize(orders[0]);
                        errorInstructionPopup.PopUpdate(orders[0]);
                    } else {
                        orderInstanceUI.gameObject.SetActive(false);
                        errorInstructionPopup.gameObject.SetActive(false);
                    }
                }catch(System.Exception e) {
                    Debug.LogException(e);
                }
            });


            yield return new WaitForSecondsRealtime(1);
        }
        
    }
    private void Update() {
        if (realtimeInfo.state == AgvState.Offline) {
            batteryImage.fillAmount = 0;
            bateryPercentage.text = "?";
        } else {
            bateryPercentage.text = realtimeInfo.batteryPercentage + "%";
            batteryImage.color = realtimeInfo.batteryPercentage > 50 ? Color.green : realtimeInfo.batteryPercentage > 20 ? Color.yellow : Color.red;
            batteryImage.fillAmount = Mathf.Max(0.2f, realtimeInfo.batteryPercentage * 0.01f);
            chargingImage.enabled = realtimeInfo.charging;
            if (realtimeInfo.charging) {
                batteryImage.fillAmount = Mathf.Lerp(batteryImage.fillAmount - 0.1f, 1, (Time.time % 2) / 2);
            }
        }
    }

    public void Save(List<MissionSetting> newMissions, List<VariableSetting> variables, bool allowCancel) {
        settings.missions = newMissions;
        settings.variables = variables;
        settings.allowCancel = allowCancel;
        PlayerPrefs.SetString("ButtonAppSettings", JsonUtility.ToJson(settings));
    }

    public void Initialize() {
        for (int i = 0; i < buttons.Count; i++) {
            Destroy(buttons[i].gameObject);
        }
        buttons.Clear();
        for (int i = 0; i < settings.missions.Count; i++) {
            var button = Instantiate(buttonPrefab, buttonContainer);
            buttons.Add(button);
            button.Initialize(settings.missions[i]);
        }
        for (int i = 0; i < settings.variables.Count; i++) {
            var button = Instantiate(buttonPrefab, buttonContainer);
            buttons.Add(button);
            button.Initialize(settings.variables[i]);
        }
        cancelButton.gameObject.SetActive(settings.allowCancel);


    }

    public void CancelAll() {
        AgvClient.main.StartCoroutine(AgvClient.main.CancelAllOrders(null));
    }


}
