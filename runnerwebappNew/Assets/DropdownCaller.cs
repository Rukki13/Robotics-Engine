using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class DropdownCaller : MonoBehaviour
{
    public TMPro.TMP_Dropdown dropdown;
    public void OnChanged() {
        if (dropdown.value != 0) {
            OnChange.Invoke(dropdown.options[dropdown.value].text);
            dropdown.value = 0;
            dropdown.Hide();
        }
    }

    public UnityEvent<string> OnChange;
}
