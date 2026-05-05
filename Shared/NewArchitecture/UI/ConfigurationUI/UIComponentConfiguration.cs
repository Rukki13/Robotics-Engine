using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TruOS.Shared;
using UnityEngine;
using UnityEngine.UI;

public class UIComponentConfiguration : MonoBehaviour, IUIFieldLabel {

    public UIFieldConfiguration fieldPrefab;

    public RobotObject robotObject;
    public RobotBehaviour component { get { return robotObject as RobotBehaviour; } }

    public List<UIFieldConfiguration> fields = new List<UIFieldConfiguration>();
    public List<UIFieldConfiguration> realtimeFields = new List<UIFieldConfiguration>();


    public TMPro.TMP_Text typeInput;
    public UIFieldConfiguration nameInput;

    public void Initalize(RobotObject robotObject, Configurable.PermissionLevel permissionLevel = Configurable.PermissionLevel.Admin) {
        this.robotObject = robotObject;
        Type type = robotObject.GetType();
        var varInfos = type.GetFields().Where(val => val.GetCustomAttribute<Configurable>() != null && val.GetCustomAttribute<Configurable>().permissionLevel == permissionLevel).Select(field => VarInfo.Create(field)).
            Concat(type.GetProperties().Where(val => val.GetCustomAttribute<Configurable>() != null && val.GetCustomAttribute<Configurable>().permissionLevel == permissionLevel).Select(field => VarInfo.Create(field))).ToList();


        if (typeInput != null) {
            typeInput.text = "(" + robotObject.GetType().Name + ")";
        }
        if (nameInput != null) { 
            var nameInfo = varInfos.FirstOrDefault(val => val.varName == nameof(RobotObject.name));
            if (nameInfo != null) {
                varInfos.Remove(nameInfo);
                nameInput.Initialize(nameInfo);
                fields.Add(nameInput);
            }
        }
        for (int i = 0; i < varInfos.Count; i++) {
            var field = Instantiate(fieldPrefab, transform);
            field.childPrefab = fieldPrefab;
            field.Initialize(varInfos[i]);
            fields.Add(field);
        }
        
        ReadValueFromSource(robotObject);
    }
    public void InitalizeInspector(RobotObject robotObject, Configurable.PermissionLevel permissionLevel = Configurable.PermissionLevel.Admin) {
        this.robotObject = robotObject;
        Type type = robotObject.GetType();

        var members = type.GetMembers().Where(val => (val.GetCustomAttribute<Configurable>() != null && val.GetCustomAttribute<Configurable>().permissionLevel == permissionLevel) ||
            val.GetCustomAttribute<Realtime>() != null ||
            val.GetCustomAttribute<RealtimeControll>() != null).ToArray();


        

        var varInfos = type.GetFields().Where(val => val.GetCustomAttribute<Configurable>() != null && val.GetCustomAttribute<Configurable>().permissionLevel == permissionLevel).Select(field => VarInfo.Create(field)).
            Concat(type.GetProperties().Where(val => val.GetCustomAttribute<Configurable>() != null && val.GetCustomAttribute<Configurable>().permissionLevel == permissionLevel).Select(field => VarInfo.Create(field))).ToList();


        varInfos = new List<VarInfo>();
        for (int i = 0; i < members.Length; i++) {
            var member = members[i];
            switch (member.MemberType) {
                case MemberTypes.Field:
                    varInfos.Add(VarInfo.Create((FieldInfo)member));
                    break;
                case MemberTypes.Property:
                    varInfos.Add(VarInfo.Create((PropertyInfo)member));
                    break;
            }
        }

        //var varInfosRealtime = type.GetFields().Where(val => val.GetCustomAttribute<Realtime>() != null).Select(field => VarInfo.Create(field)).
        //        Concat(type.GetProperties().Where(val => val.GetCustomAttribute<Realtime>() != null).Select(field => VarInfo.Create(field))).ToList();

        if (typeInput != null) {
            typeInput.text = "(" + robotObject.GetType().Name + ")";
        }
        if (nameInput != null) {
            var nameInfo = varInfos.FirstOrDefault(val => val.varName == nameof(RobotObject.name));
            if (nameInfo != null) {
                varInfos.Remove(nameInfo);
                nameInput.Initialize(nameInfo);
                fields.Add(nameInput);
            }
        }
        for (int i = 0; i < varInfos.Count; i++) {
            var field = Instantiate(fieldPrefab, transform);
            field.childPrefab = fieldPrefab;
            field.Initialize(varInfos[i]);
            fields.Add(field);
        }
        //for (int i = 0; i < varInfosRealtime.Count; i++) {
        //    var field = Instantiate(fieldPrefab, transform);
        //    field.childPrefab = fieldPrefab;
        //    field.Initialize(varInfosRealtime[i]);
        //    realtimeFields.Add(field);
        //
        //}
        ReadValueFromSource(robotObject);
    }

    void Update() {
        for (int i = 0; i < realtimeFields.Count; i++) {
            realtimeFields[i].ReadValueFromSource(robotObject);
        }
    }

    public void ApplyValueToTarget(object target) {
        for (int i = 0; i < fields.Count; i++) {
            fields[i].ApplyValueToTarget(robotObject);
        }
    }

  
    public void ReadValueFromSource(object source) {
        for (int i = 0; i < fields.Count; i++) {
            fields[i].ReadValueFromSource(robotObject);
        }
        for (int i = 0; i < realtimeFields.Count; i++) {
            realtimeFields[i].ReadValueFromSource(robotObject);
        }
    }
    public void WriteAndSetDirty() {
        ApplyValueToTarget(robotObject);
        robotObject.SetDirty();
    }

    public IUIFieldLabel InstantiateChild(VarInfo varInfo, Transform parent) {
        var child = Instantiate(fieldPrefab, parent);
        child.childPrefab = fieldPrefab;
        child.Initialize(varInfo);
        fields.Add(child);
        return child;
    }


    public void OnChange() {
    }
}
