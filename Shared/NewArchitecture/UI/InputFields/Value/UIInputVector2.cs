using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UIInputVector2 : UIValueInput {

    public UIInputDecimal xInput;
    public UIInputDecimal yInput;
    public override Type[] GetSupportedTypes() {
        return new Type[] { typeof(Vector2) };
    }

    public override void Initialize(Type type, IUIFieldLabel label) {
        base.Initialize(type, label);
        xInput.Initialize(typeof(float), null);
        yInput.Initialize(typeof(float), null);
    }
    

    public override object GetValue() {
        return new Vector2((float)xInput.GetValue(), (float)xInput.GetValue());
    }
    public override void SetValue(object value) {
        Vector2 val = (Vector2)value;
        xInput.SetValue(val.x);
        yInput.SetValue(val.y);
    }
}
