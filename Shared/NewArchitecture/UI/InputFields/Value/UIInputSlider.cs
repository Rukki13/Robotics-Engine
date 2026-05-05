using System;
using System.Collections;
using System.Collections.Generic;
using TruOS.Shared;
using UnityEngine;

public class UIInputSlider : UIValueInput {

    public UIInputSlider() {
        displayType = ValueDisplayType.Slider;
    }
    public override Type[] GetSupportedTypes() {
        return new Type[] { 
            typeof(sbyte), typeof(byte), typeof(short), typeof(ushort), typeof(int), typeof(uint), typeof(long), typeof(ulong),
            typeof(float), typeof(double), 
            typeof(PhoneNumber)//because fuck you (use is special cases)
        };
    }

    public override object GetValue() {
        throw new NotImplementedException();
    }

    public override void SetValue(object value) {
        throw new NotImplementedException();
    }
}
public class PhoneNumber {
    public byte region;
    public long phoneNumber;
}