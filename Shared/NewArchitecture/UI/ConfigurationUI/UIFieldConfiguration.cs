using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;

public class UIFieldConfiguration : MonoBehaviour, IUIFieldLabel {
    public TMP_Text fieldLabel;
    public RectTransform container;
    public string tooltip;
    public UIFieldConfiguration childPrefab;

    public List<UIFieldConfiguration> children = new List<UIFieldConfiguration>();
    public VarInfo varInfo;

    public UIInput input;
    public void Initialize(VarInfo varInfo = null) {
        this.varInfo = varInfo;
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

        input = UIInputs.main.InstantiateInput(varInfo.varType, container, this);
    }

    public void ApplyValueToTarget(object target) {
        input.ApplyValueTo(varInfo, target);
    }
    public void ReadValueFromSource(object source) {
        input.ReadValueFrom(varInfo, source);
    }

  

    public IUIFieldLabel InstantiateChild(VarInfo varInfo, Transform parent) {
        var child = Instantiate(childPrefab, parent);
        child.childPrefab = childPrefab;
        child.Initialize(varInfo);
        children.Add(child);
        return child;
    }
}
