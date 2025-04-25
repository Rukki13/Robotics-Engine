using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class InteractionPopups : MonoBehaviour
{

    public static InteractionPopups main;
    public List<InteractionPopup> popups = new List<InteractionPopup>();
    private void Awake() {
        main = this;
    }
    public void ShowInteractionPopup(AgvInstanceUI agv, string interactionMessage) {
        for (int i = 0; i < popups.Count; i++) {
            if (interactionMessage.Contains(popups[i].gameObject.name)) {
                popups[i].Show(agv, interactionMessage);
                break;
            }
        }
    }
}

public abstract class InteractionPopup : MonoBehaviour {

    public AgvInstanceUI agv;
    public string interactionMessage;
    public virtual void Show(AgvInstanceUI agv, string interactionMessage) {
        this.agv = agv;
        this.interactionMessage = interactionMessage;
        gameObject.SetActive(true);
    }
}
