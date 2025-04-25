using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class OrderInstanceUI : MonoBehaviour
{
    public TMPro.TMP_Text nametext;
    public TMPro.TMP_Text priority;
    public TMPro.TMP_Text status;
    public  Button resetButton;
    public MissionEntry missionOrder;
    public TMPro.TMP_Text errorInfo;
    public RectTransform errorContainer;
    public TMPro.TMP_Text statusInfo;
    public RectTransform statusContainer;
    public bool inProgress;
    public void Initialize(MissionEntry order) {
        
        missionOrder = order;
        nametext.text = order.missionName;
        priority.text = order.priority.ToString();
        status.text = order.status.ToString();
        resetButton.gameObject.SetActive(order.status == MissionStatus.Error);
        if(order.status == MissionStatus.Error) {
            errorInfo.text = order.errorInfo;
            if (errorContainer != null) { errorContainer.gameObject.SetActive(true); }
        } else {
            if (errorContainer != null) { errorContainer.gameObject.SetActive(false); }
        }

        if (!string.IsNullOrEmpty(order.statusInfo)) {
            statusInfo.text = order.statusInfo;
            if (statusContainer != null) { statusContainer.gameObject.SetActive(true); }
        } else {
            if (statusContainer != null) { statusContainer.gameObject.SetActive(false); }
        }
        inProgress = order.status == MissionStatus.Executing;


    }
    public void Cancel() {
        AgvClient.main.StartCoroutine(AgvClient.main.CancelOrder(missionOrder.guid, null));
    }
    
    public void Pause() {

    }
    public void ResetError() {
        AgvClient.main.StartCoroutine(AgvClient.main.ResetMissionError(missionOrder.guid, null));
    }


}
