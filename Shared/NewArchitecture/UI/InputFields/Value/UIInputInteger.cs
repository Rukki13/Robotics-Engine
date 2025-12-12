using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Windows;

public class UIInputInteger : UIValueInput {
    public TMPro.TMP_InputField textField;
    string lastValidInput = "0";

    public override Type[] GetSupportedTypes() {
        return new Type[] { typeof(sbyte), typeof(byte), typeof(short), typeof(ushort), typeof(int), typeof(uint), typeof(long), typeof(ulong) };
    }
    public void OnValueChanged(string input) {
        string verifiedValue = GetValue().ToString();
        if (verifiedValue != input) {
            textField.text = lastValidInput;
        } else {
            lastValidInput = verifiedValue;
        }
    }

    public override object GetValue() {
        object value;
        decimal.TryParse(textField.text, out decimal result);
        if (type == typeof(sbyte)) {
            value = ((sbyte)result);
        } else if (type == typeof(byte)) {
            value = ((byte)result);
        } else if (type == typeof(short)) {
            value = ((short)result);
        } else if (type == typeof(ushort)) {
            value = ((ushort)result);
        } else if (type == typeof(int)) {
            value = ((int)result);
        } else if (type == typeof(uint)) {
            value = ((uint)result);
        } else if (type == typeof(long)) {
            value = ((long)result);
        } else if (type == typeof(ulong)) {
            value = ((ulong)result);
        } else {
            throw new Exception("Type cant be converted to Integer Number!");
        }
        return value;
    }
    public override void SetValue(object value) {
        lastValidInput = value.ToString();
        if (!textField.isFocused) {

            textField.text = lastValidInput;
        }
    }
    public override void SetInteractible(bool interactible) {
        base.SetInteractible(interactible);
        textField.interactable = interactible;
    }
}
