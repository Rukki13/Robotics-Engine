using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UIInputVector3 : UIValueInput {

    public UIInputDecimal xInput;
    public UIInputDecimal yInput;
    public UIInputDecimal zInput;
    public override Type[] GetSupportedTypes() {
        return new Type[] { typeof(Vector3) };
    }

    public override void Initialize(Type type, IUIFieldLabel label) {
        base.Initialize(type, label);
        xInput.Initialize(typeof(float), null);
        yInput.Initialize(typeof(float), null);
        zInput.Initialize(typeof(float), null);
    }


    public override object GetValue() {
        return new Vector3((float)xInput.GetValue(), (float)yInput.GetValue(), (float)zInput.GetValue());
    }
    public override void SetValue(object value) {
        Vector3 val = (Vector3)value;
        xInput.SetValue(val.x);
        yInput.SetValue(val.y);
        zInput.SetValue(val.z);
    }

    public override void SetInteractible(bool interactible) {
        base.SetInteractible(interactible);
        xInput.SetInteractible(interactible);
        yInput.SetInteractible(interactible);
        zInput.SetInteractible(interactible);
    }
}
