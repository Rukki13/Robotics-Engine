using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
public abstract class UICompnentRealtimeControllField : MonoBehaviour {
    public TMPro.TMP_Text title;
    public ValueDisplayType displayType;
    public VarInfo fieldInfo;
    public RobotBehaviour component;
    public Type fieldType;
    public string fielName;
    public bool isRealtime;
    public Realtime realtimeAttribute;
    public virtual void Initialize(RobotBehaviour component, VarInfo field) {
        this.component = component;
        this.fieldInfo = field;
        this.fieldType = field.varType;
        title.text = fieldInfo.GetCustomAttribute<RealtimeControll>().name;
        fielName = field.varName;
        realtimeAttribute = field.GetCustomAttribute<Realtime>();
        isRealtime = realtimeAttribute != null;
    }
}
public abstract class UICompnentRealtimeControllField<T> : UICompnentRealtimeControllField {
    
    public override void Initialize(RobotBehaviour component, VarInfo field) {
        base.Initialize(component, field);
        if(fieldType != typeof(T)) {
            Debug.LogError($"Wrong type for realtime controll {component.id} {component.GetType().FullName} expected type {nameof(T)} got {fieldType}");
            gameObject.SetActive(false);
        }
    }
}
