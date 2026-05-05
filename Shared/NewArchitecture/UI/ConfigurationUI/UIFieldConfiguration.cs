using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using TruOS.Shared;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;

public class UIFieldConfiguration : MonoBehaviour, IUIFieldLabel {

    public bool debugBreak;

    public TMP_Text fieldLabel;
    public RectTransform container;
    public string tooltip;
    public UIFieldConfiguration childPrefab;

    public List<UIFieldConfiguration> children = new List<UIFieldConfiguration>();
    public VarInfo varInfo;

    public UIInput input;


    public bool configurable;
    public bool realtime;
    public bool realtimeControll;
    public UIComponentConfiguration componentUI;
    public UIFieldConfiguration parent;
    public UIFieldConfiguration rootField;

    public void Initialize(VarInfo varInfo = null) {
        this.varInfo = varInfo;
        string name = varInfo.varName;
        componentUI = GetComponentInParent<UIComponentConfiguration>();
        parent = transform.parent.GetComponentInParent<UIFieldConfiguration>();
        if (varInfo != null) {
            var nameAttr = varInfo.GetCustomAttribute<DisplayAs>();
            if (nameAttr != null) {
                name = nameAttr.name;
            }
            var tooltipAttr = varInfo.GetCustomAttribute<Tooltip>();
            if (tooltipAttr != null) {
                tooltip = tooltipAttr.tooltip;
            }

            if(parent == null) {
                configurable = varInfo.GetCustomAttribute<Configurable>() != null;
                realtime = varInfo.GetCustomAttribute<Realtime>() != null;
                realtimeControll = varInfo.GetCustomAttribute<RealtimeControll>() != null;
                rootField = this;
            } else {
                rootField = parent.rootField;
                configurable = parent.configurable;
                realtime = parent.realtime;
                realtimeControll = parent.realtimeControll;
            }
            
        }
        fieldLabel.text = name;

        input = UIInputs.main.InstantiateInput(varInfo.varType, container, this);


    }

    public object GetValue() {
        return input.GetValue();
    }

    public void ApplyValueToTarget(object target) {
        input.ApplyValueTo(varInfo, target);
    }
    public void ReadValueFromSource(object source) {
        if (debugBreak) {
            debugBreak = false;
        }
        input.ReadValueFrom(varInfo, source);
    }

   
    public IUIFieldLabel InstantiateChild(VarInfo varInfo, Transform parent) {
        var child = Instantiate(childPrefab, parent);
        child.childPrefab = childPrefab;
        child.Initialize(varInfo);
        children.Add(child);
        return child;
    }

    public void OnChange() {
        if (configurable) {
            rootField.ApplyValueToTarget(componentUI.robotObject);
            componentUI.robotObject.SetDirty();
        }

        if (realtimeControll) {
            var realtimeType = typeof(RealtimeControllCommand<>).MakeGenericType(new Type[]{ rootField.varInfo.varType });
            
            var realtimecmd = (RealtimeControllCommand)Activator.CreateInstance(realtimeType, componentUI.robotObject.id, rootField.varInfo.varName, rootField.GetValue());//string componentId, string fieldName, T value
            Cluster.main.StartCoroutine(Cluster.main.RealtimeCommand(realtimecmd));
        }

    }
}
