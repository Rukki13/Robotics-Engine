using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UIInputSliderToggle : UIValueInput {

    public UIInputSliderToggle() {
        displayType = ValueDisplayType.Slider;
    }
    public override Type[] GetSupportedTypes() {
        return new Type[] { typeof(bool) };
    }

    public override object GetValue() {
        throw new NotImplementedException();
    }

    public override void SetValue(object value) {
        throw new NotImplementedException();
    }
}
