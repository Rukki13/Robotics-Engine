using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class IORealtimeToggleUI : MonoBehaviour
{
    public TMPro.TMP_Text index;
    public Toggle toggle;
    public bool isDirty;
    public void SetState(bool active) {
        toggle.isOn = active;   
    }
    public void Initialize(int index) {
        this.index.text = index.ToString();
    }
   
    public void OnChange() {
        isDirty = true;
    }
}
