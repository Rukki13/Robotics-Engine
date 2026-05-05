using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TruOS.Shared;
using UnityEngine;

public class EnumDropdown : MonoBehaviour
{
    public TMPro.TMP_Dropdown dropdown;

    public List<object> enumValues = new List<object>();
    public void Initialize(Type enumType) {
        dropdown.options.Clear();

        var valueArray = enumType.GetEnumValues();
        enumValues.Clear();
        for (int i = 0; i < valueArray.Length; i++) {
            enumValues.Add(valueArray.GetValue(i));
        }

        for (int i = 0; i < enumValues.Count; i++) {
            var enumValue = enumValues[i];
            var memInfo = enumType.GetMember(enumValue.ToString());
            var attribute = memInfo[0].GetCustomAttribute<DisplayAs>();
            string enumValueName = enumValue.ToString();
            if (attribute != null) {
                enumValueName = attribute.name; 
            }
            dropdown.options.Add(new TMPro.TMP_Dropdown.OptionData(enumValueName));
        }
    }

    public void SetValue(object value) {
        dropdown.value = enumValues.IndexOf(value);
    }

    public object GetValue() {
        return enumValues[dropdown.value];
    }


    
}
