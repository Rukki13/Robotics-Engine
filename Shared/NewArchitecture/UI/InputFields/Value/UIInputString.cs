using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using UnityEngine;

public class UIInputString : UIValueInput
{
    public TMPro.TMP_InputField textField;
    public override Type[] GetSupportedTypes() {
        return new Type[] { typeof(string) };
    }
    public override object GetValue() {
        return textField.text;
    }
    public override void SetValue(object value) {
        if (!textField.isFocused) {
            textField.text = (string)value;
        }
    }
    public override void SetInteractible(bool interactible) {
        base.SetInteractible(interactible);
        textField.interactable = interactible;
    }
}
