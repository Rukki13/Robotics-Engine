using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

public class ButtonAppButton : MonoBehaviour
{

    public TMPro.TMP_Text nameText;
    public UnityEngine.UI.Button button;
    public bool isVariable;
    public VariableSetting variable;
    public MissionSetting mission;
    public void Initialize(MissionSetting mission) {
        isVariable = false;
        this.mission = mission;
        nameText.text = mission.name;
    }
    public void Initialize(VariableSetting variable) {
        isVariable = true;
        nameText.text = variable.name;
        this.variable = variable;
    }
    public  void Post() {
        StartCoroutine(PostOrder());
    }

    public IEnumerator PostOrder() {
        button.interactable = false;
        if (isVariable) {
            yield return AgvClient.main.SetVariable(variable.name, variable.variableValue, delegate (bool netSuc, bool success) {
                if (success) {
                    GeneralPopup.main.Show("Order is queued!", "Successfully queued mission '" + variable.variableName + "' and will be executed shortly.", 5);
                } else {
                    GeneralPopup.main.Show("Failed to queue order!", "Please contact the systemadministrator if this happens again.", 5);
                }
            });
            //using (UnityWebRequest webRequest = UnityWebRequest.Get($"{FleetClient.main.serverUrl}/SetVariable?name={variable.variableName}&value={variable.variableValue}")) {
            //    webRequest.timeout = 5;
            //    yield return webRequest.SendWebRequest();
            //    switch (webRequest.result) {
            //        case UnityWebRequest.Result.ConnectionError:
            //        case UnityWebRequest.Result.DataProcessingError:
            //        case UnityWebRequest.Result.ProtocolError:
            //            break;
            //        case UnityWebRequest.Result.Success:
            //            break;
            //    }
            //}
        } else { 
            yield return AgvClient.main.AddOrder(mission.missionName, delegate (bool sucNet, bool success) {
                
                if (success) {
                    GeneralPopup.main.Show("Order is queued!", "Successfully queued mission '" + nameText.text + "' and will be executed shortly.", 5);
                } else {
                    GeneralPopup.main.Show("Failed to queue order!", "Please contact the systemadministrator if this happens again.", 5);
                }
            });
        }
        button.interactable = true;
    }
    
}
