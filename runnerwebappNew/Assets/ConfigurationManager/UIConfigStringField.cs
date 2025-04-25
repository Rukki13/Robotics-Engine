using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UIConfigStringField : UIConfigField<string> {

    public TMPro.TMP_InputField inputField;

    public override string GetValue() {
        return inputField.text;
    }

    public override void OnInitialize() {
        
    }

    public override void SetValue(string value) {
        inputField.text = value;
    }

}
