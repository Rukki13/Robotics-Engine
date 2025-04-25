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
        textField.text = (string)value;
    }
}
