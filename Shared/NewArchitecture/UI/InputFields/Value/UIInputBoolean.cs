using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

public class UIInputBoolean : UIValueInput {

    public Toggle toggle;

    public override Type[] GetSupportedTypes() {
        return new Type[] { typeof(bool) };
    }

    public override object GetValue() {
        return toggle.isOn;
    }
    public override void SetValue(object value) {
        toggle.isOn = (bool)value;
    }
}
