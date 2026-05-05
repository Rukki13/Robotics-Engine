using System;
using System.Collections;
using System.Collections.Generic;
using TruOS.Shared;
using UnityEngine;

public class UIInputJoystick2D : UIValueInput {
    public UIInputJoystick2D() {
        displayType = ValueDisplayType.Joystick;
    }
    public Joystick joystick;
    public override Type[] GetSupportedTypes() {
        return new Type[] { typeof(Vector2) };
    }

    public override object GetValue() {
        return joystick.inputValue;
    }

    public override void SetValue(object value) {
        
    }
}
