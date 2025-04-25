using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class ButtonAppSettingsPopup : MonoBehaviour
{
    // Start is called before the first frame update
    public ButtonAppMissionSelectionItem missionSelectionPrefab;
    public ButtonAppVariableSelectionItem variableSelectionPrefab;
    public RectTransform container;
    public RectTransform variableContainer;
    public List<ButtonAppMissionSelectionItem> missionItems = new List<ButtonAppMissionSelectionItem>();
    public List<ButtonAppVariableSelectionItem> variableItems = new List<ButtonAppVariableSelectionItem>();
    public Toggle allowCancel;
    public UnityEngine.UI.InputField pin;
    public void Show()
    {
        gameObject.SetActive(true);
        AgvClient.main.StartCoroutine(AgvClient.main.GetMissionsList(delegate (bool netSuc, List<string> missionNames) {
            for (int i = 0; i < missionNames.Count; i++) {
                var currentName = missionNames[i];


                MissionSetting missionSetting;
                var savedMission = ButtonAppManager.main.settings.missions.FirstOrDefault(val => val.missionName == currentName);
                if (savedMission != null) {
                    missionSetting = new MissionSetting(savedMission.name, savedMission.missionName);
                } else {
                    missionSetting = new MissionSetting(currentName, currentName);
                }
                var missionItem = Instantiate(missionSelectionPrefab, container);
                missionItem.enablemision.isOn = savedMission != null;
                missionItem.Initialize(missionSetting);
                missionItems.Add(missionItem);
            }
        }));
        AgvClient.main.StartCoroutine(AgvClient.main.GetVariables(delegate (bool netSuc, List<Variable> variables) {
            for (int i = 0; i < variables.Count; i++) {
                var variable = variables[i];
                var currentName = variables[i].name;

                VariableSetting variableSetting;
                var savedVar = ButtonAppManager.main.settings.variables.FirstOrDefault(val => val.variableName == variables[i].name);
                if(savedVar != null) {
                    variableSetting = new VariableSetting(savedVar.name, savedVar.variableName, savedVar.variableValue);
                } else {
                    variableSetting = new VariableSetting(variable.name, variable.name, variable.value);
                }
                var variableItem = Instantiate(variableSelectionPrefab, variableContainer);
                variableItem.enableVariable.isOn = savedVar != null;
                variableItem.Initialize(variableSetting);
                variableItems.Add(variableItem);
            }
        }));

        allowCancel.isOn = ButtonAppManager.main.settings.allowCancel;
    }

    public void Save() {

        StartCoroutine(AgvClient.main.CheckPassword(pin.text, delegate (bool netSuc, bool success) {
            Debug.Log("verify" + success);
            if (success) {
                pin.text = "";
                ButtonAppManager.main.Save(missionItems.Where(val => val.enablemision.isOn).Select(val => val.GetSetting()).ToList(),
                                            variableItems.Where(val => val.enableVariable.isOn).Select(val => val.GetSetting()).ToList(), allowCancel.isOn);
                ButtonAppManager.main.Initialize();
                gameObject.SetActive(false);
            } else {
                GeneralPopup.main.Show("Password is wrong", "Permission not granted");
            }
        }));
        
    }

    
    public void Cancel() {
        gameObject.SetActive(false);
    }
    private void OnDisable() {
        for (int i = 0; i < missionItems.Count; i++) {
            Destroy(missionItems[i].gameObject);
        }
        for (int i = 0; i < variableItems.Count; i++) {
            Destroy(variableItems[i].gameObject);
        }
        missionItems.Clear();
        variableItems.Clear();
    }

}
