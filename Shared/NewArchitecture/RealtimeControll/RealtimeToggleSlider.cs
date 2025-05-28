using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public class RealtimeToggleSlider : UICompnentRealtimeControllField<bool> {

    public CustomToggle toggle;


    public void Update() {
        if (isRealtime) {
            toggle.isOn = (bool)fieldInfo.GetValue(component);
        }
    }

    public void OnToggleSendCommand() {
        bool value = toggle.isOn;
        if (realtimeAttribute.ask != null) {
            PopupManager.main.GetDefaultPopup().Show(title.text, realtimeAttribute.ask[Mathf.Clamp(value ? 1 : 0, 0, realtimeAttribute.ask.Length)], new List<DefaultPopup.PopupOption>{
                new DefaultPopup.PopupOption("Cancel",
                delegate () {
                    return true;
                },  OptionPopupType.Cancel),
                new DefaultPopup.PopupOption("Ok",
                delegate () {
                    StartCoroutine(SendCommand(value));
                    return true;
                }, OptionPopupType.Accept)
            });

        } else {
            StartCoroutine(SendCommand(value));
        }
    }

    public IEnumerator SendCommand(bool isOn) {
        yield return AgvClient.main.RealtimeCommand(new RealtimeControllCommand<bool>(component.id, fielName, isOn));
    }
}
