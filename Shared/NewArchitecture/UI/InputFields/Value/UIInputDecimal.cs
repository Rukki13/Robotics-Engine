using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UIInputDecimal : UIValueInput {
    public TMPro.TMP_InputField textField;
    string lastValidInput = "0";

    public bool selectedDebug;
    public bool selectedDebug2;

    private void Update() {
        selectedDebug = textField.isFocused;
        
    }

    private void Awake() {
        textField.onSelect.AddListener(delegate (string a) { selectedDebug2 = true; });
        textField.onDeselect.AddListener(delegate (string a) { selectedDebug2 = false; });
    }
    public override Type[] GetSupportedTypes() {
        return new Type[] { typeof(float), typeof(double) };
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
        string input = textField.text;
        bool prependZero = false;
        bool appedZero = false;
        if (input.StartsWith('.')) {
            input = "0" + input;
            prependZero = true;
        }
        if (input.EndsWith('.')) {
            input =  input + "0";
            appedZero = true;
        }
        decimal.TryParse(textField.text, out decimal result);

        if (type == typeof(float)) {
            value = ((float)result);
        } else if (type == typeof(double)) {
            value = ((double)result);
        } else {
            throw new Exception($"Type '{type}' cant be converted to Decimal Number!");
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
