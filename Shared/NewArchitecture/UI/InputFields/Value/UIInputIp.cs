using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using UnityEngine;

public class UIInputIp : UIValueInput {
    public TMPro.TMP_InputField byte0;
    public TMPro.TMP_InputField byte1;
    public TMPro.TMP_InputField byte2;
    public TMPro.TMP_InputField byte3;
    public override Type[] GetSupportedTypes() {
        return new Type[] { typeof(IPAddress) };
    }

    public override object GetValue() {
        throw new System.NotImplementedException();
    }

    public override void SetValue(object value) {
        throw new System.NotImplementedException();
    }

    public override void SetInteractible(bool interactible) {
        base.SetInteractible(interactible);
        byte0.interactable = interactible;
        byte1.interactable = interactible;
        byte2.interactable = interactible;
        byte3.interactable = interactible;
    }


}
