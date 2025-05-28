using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

public class UIComponentConfiguration : MonoBehaviour, IUIFieldLabel {

    public UIFieldConfiguration fieldPrefab;
    public RobotBehaviour component;

    public List<UIFieldConfiguration> fields = new List<UIFieldConfiguration>();
    public void Initalize(RobotBehaviour component) {
        this.component = component;
        Type type = component.GetType();
        var varInfos = type.GetFields().Where(val => val.GetCustomAttribute<Configurable>() != null).Select(field => VarInfo.Create(field)).
            Concat(type.GetProperties().Where(val => val.GetCustomAttribute<Configurable>() != null).Select(field => VarInfo.Create(field))).ToArray();
        for (int i = 0; i < varInfos.Length; i++) {
            var field = Instantiate(fieldPrefab, transform);
            field.childPrefab = fieldPrefab;
            field.Initialize(varInfos[i]);
            fields.Add(field);
        }
        ReadValueFromSource(component);
    }
    public void ApplyValueToTarget(object target) {
        for (int i = 0; i < fields.Count; i++) {
            fields[i].ApplyValueToTarget(component);
        }
    }

  
    public void ReadValueFromSource(object source) {
        for (int i = 0; i < fields.Count; i++) {
            fields[i].ReadValueFromSource(component);
        }
    }

    public IUIFieldLabel InstantiateChild(VarInfo varInfo, Transform parent) {
        var child = Instantiate(fieldPrefab, parent);
        child.childPrefab = fieldPrefab;
        child.Initialize(varInfo);
        fields.Add(child);
        return child;
    }
}
