using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TruOS.Shared;
using UnityEngine;

public class UIInputEnum : UIValueInput {

    public TMPro.TMP_Dropdown dropdown;
    public override Type[] GetSupportedTypes() {
        return new Type[] { typeof(Enum) };
    }

    public List<object> enumValues = new List<object>();

    public override void Initialize(Type type, IUIFieldLabel label) {
        base.Initialize(type, label);

        dropdown.options.Clear();

        var valueArray = type.GetEnumValues();
        enumValues.Clear();
        for (int i = 0; i < valueArray.Length; i++) {
            enumValues.Add(valueArray.GetValue(i));
        }

        for (int i = 0; i < enumValues.Count; i++) {
            var enumValue = enumValues[i];
            var memInfo = type.GetMember(enumValue.ToString());
            var attribute = memInfo[0].GetCustomAttribute<DisplayAs>();
            string enumValueName = enumValue.ToString();
            if (attribute != null) {
                enumValueName = attribute.name;
            }
            dropdown.options.Add(new TMPro.TMP_Dropdown.OptionData(enumValueName));
        }
    }

    public override object GetValue() {
        return enumValues[dropdown.value];
    }

    public override void SetValue(object value) {
        dropdown.value = enumValues.IndexOf(value);
    }

    public override void SetInteractible(bool interactible) {
        base.SetInteractible(interactible);
        dropdown.interactable = interactible;
    }
}
