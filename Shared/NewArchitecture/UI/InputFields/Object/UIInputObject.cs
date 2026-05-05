using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Reflection;
using TruOS.Shared;
public class UIInputObject : UIInput {

    public List<VarFieldInfo> varInfos = new List<VarFieldInfo>();

    public RectTransform fieldsContainer;

    public List<IUIFieldLabel> fields = new List<IUIFieldLabel>();

    public override void Initialize(Type type, IUIFieldLabel label) {
        base.Initialize(type, label);
        if (typeof(RobotObject).IsAssignableFrom(type)) {
            Debug.Log("TODO Object reference field");
            return;
        }
        var fieldInfos = type.GetFields(BindingFlags.Public | BindingFlags.Instance);

        for (int i = 0; i < fieldInfos.Length; i++) {
            var childVarInfo = new VarFieldInfo(fieldInfos[i]);
            varInfos.Add(childVarInfo);

            ValueDisplayType displayType = ValueDisplayType.Default;
            var displayAttr = childVarInfo.GetCustomAttribute<DisplayAs>();
            if (displayAttr != null) {
                displayType = displayAttr.displayType;
            }

            fields.Add(label.InstantiateChild(childVarInfo, fieldsContainer));

            //var childField = Instantiate(UIInputFields.main.GetFieldPrefab(displayType, childVarInfo.varType), fieldsContainer);
            //childField.Initialize(childVarInfo.varType, childVarInfo);
        }
    }


    public override object GetValue() {
        throw new InvalidOperationException();
    }
    public override void SetValue(object value) {
        for (int i = 0; i < fields.Count; i++) {
            fields[i].ReadValueFromSource(value);
        }
    }


    public override void ApplyValueTo(VarInfo varInfo, object target) {
        var childTarget = varInfo.GetValue(target);
        for (int i = 0; i < fields.Count; i++) {
            fields[i].ApplyValueToTarget(childTarget);
        }
        varInfo.SetValue(target, childTarget);
    }
    public override void ReadValueFrom(VarInfo varInfo, object source) {
        var childSource = varInfo.GetValue(source);
        for (int i = 0; i < fields.Count; i++) {
            fields[i].ReadValueFromSource(childSource);
        }
    }

}