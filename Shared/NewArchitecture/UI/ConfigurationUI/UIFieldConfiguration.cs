using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class UIFieldConfiguration : MonoBehaviour, IUIFieldLabel {
    public TMP_Text fieldLabel;
    public RectTransform container;
    public string tooltip;
    public UIFieldConfiguration childPrefab;

    public List<UIFieldConfiguration> children = new List<UIFieldConfiguration>();
    public void Initialize(VarInfo varInfo = null) {
        string name = varInfo.varName;
        if (varInfo != null) {
            var nameAttr = varInfo.GetCustomAttribute<DisplayAs>();
            if (nameAttr != null) {
                name = nameAttr.name;
            }
            var tooltipAttr = varInfo.GetCustomAttribute<Tooltip>();
            if (tooltipAttr != null) {
                tooltip = tooltipAttr.tooltip;
            }
        }
        fieldLabel.text = name;

        UIInputs.main.InstantiateInput(varInfo.varType, container, this);
    }

    public void ApplyValueToTarget(object target) {
        throw new System.NotImplementedException();
    }
    public void ReadValueFromSource(object source) {
        throw new System.NotImplementedException();
    }


    public IUIFieldLabel InstantiateChild(VarInfo varInfo, Transform parent) {
        var child = Instantiate(childPrefab, parent);
        child.childPrefab = childPrefab;
        child.Initialize(varInfo);
        children.Add(child);
        return child;
    }
}
