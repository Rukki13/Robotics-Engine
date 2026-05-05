using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TruOS.Shared;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

public interface IUIFieldLabel {

    public IUIFieldLabel InstantiateChild(VarInfo varInfo, Transform parent);

    public void ApplyValueToTarget(object target);

    public void ReadValueFromSource(object source);

    public void OnChange();
}

public class UIInputs : MonoBehaviour
{
    private static UIInputs _main;
    public static UIInputs main {
        get {
            if (_main == null) {
                _main = FindObjectOfType<UIInputs>(true);
            }
            return _main;
        }
    }
    
    [SerializeField]
    private List<UIValueInput> valueFields = new List<UIValueInput>();
    [SerializeField]
    private UIInputEnum enumField;
    [SerializeField]
    private UIInputObject objectField;
    [SerializeField]
    private UIInputArray arrayField;
    [SerializeField]
    private UIInputList listField;
    [SerializeField]
    private UIInputComponentReference componentReferenceField;

    Dictionary<ValueDisplayType, Dictionary<Type, UIValueInput>> displayTypeDict = new Dictionary<ValueDisplayType, Dictionary<Type, UIValueInput>>();


    public void Awake() {
#if UNITY_EDITOR
        valueFields = valueFields.Distinct().ToList();
#endif
        for (int i = 0; i < valueFields.Count; i++) {
            var valueField = valueFields[i];

            if (!displayTypeDict.TryGetValue(valueField.displayType, out var valueTypeDict)) {
                valueTypeDict = new Dictionary<Type, UIValueInput>();
                displayTypeDict.Add(valueField.displayType, valueTypeDict);
            }

            var supportedTypes = valueField.GetSupportedTypes(); 
            for (int j = 0; j < supportedTypes.Length; j++) {
                valueTypeDict.Add(supportedTypes[j], valueField);
            }
        }
    }


    public UIInput InstantiateInput(Type type, Transform parent, IUIFieldLabel label, ValueDisplayType displayType = ValueDisplayType.Default) {
        var input = Instantiate(GetInputPrefab(type, displayType), parent);
        input.Initialize(type, label);
        return input;
    }

    public UIInput GetInputPrefab(Type type, ValueDisplayType displayType) {
        UIInput result = null;
        if (typeof(RobotBehaviour).IsAssignableFrom(type)) {
            result = componentReferenceField;
        } else if (type.IsArray) {
            result = arrayField;
        } else if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>)) {
            result = listField;
        } else if (type.IsEnum) {
            result = enumField;
        } else if (displayTypeDict.TryGetValue(displayType, out var valueTypeDict)) {
            if (valueTypeDict.TryGetValue(type, out var valueField)) {
                result = valueField;
            }
        }
        if(result == null) {
            result = objectField;
        }
        return result;
    }

}
