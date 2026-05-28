using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TruOS.Shared;
using UnityEngine;
using static ProgramEditor;

public class UIComponentMenu : MonoBehaviour
{
    public TMPro.TMP_Text componentName;
    //public SerializedComponent component;
    public RectTransform functionsContainer;
    public List<UIComponentFunctionMenu> componentFunctions;
    public UIComponentFunctionMenu functionMenuPrefab;
    public RectTransform expandInicator;

    //public void Initialize(SerializedComponent component) {
    //    this.component = component;
    //    componentName.text = component.id;
    //    var methods = component.type.GetMethods(BindingFlags.Public | BindingFlags.Instance).Where(val => val.GetCustomAttribute(typeof(ExportFunction)) != null).ToList();
    //    methods = methods.OrderBy(val => val.GetCustomAttribute<ExportFunction>().order).ToList();
    //
    //    if (methods.Count > 0) {
    //        for (int i = 0; i < methods.Count; i++) {
    //            var currentFunction = Instantiate(functionMenuPrefab, functionsContainer);
    //            currentFunction.Initialize(component.id, methods[i]);
    //            componentFunctions.Add(currentFunction);
    //        }
    //    }
    //
    //    if (componentFunctions.Count == 0) {
    //        gameObject.SetActive(false);
    //    }
    //}

    public void Initialize(Type type, string componentName) {
        this.componentName.text = componentName;
        var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance).Where(val => val.GetCustomAttribute(typeof(ExportFunction)) != null).ToList();
        methods = methods.OrderBy(val => val.GetCustomAttribute<ExportFunction>().Order).ToList();

        if (methods.Count > 0) {
            for (int i = 0; i < methods.Count; i++) {
                var currentFunction = Instantiate(functionMenuPrefab, functionsContainer);
                currentFunction.Initialize(componentName, methods[i]);
                componentFunctions.Add(currentFunction);
            }
        }

        if (componentFunctions.Count == 0) {
            gameObject.SetActive(false);
        }
    }

    public void ToggleExpand() {
        functionsContainer.gameObject.gameObject.SetActive(!functionsContainer.gameObject.gameObject.activeSelf);
        if (functionsContainer.gameObject.gameObject.activeSelf) {
            expandInicator.rotation = Quaternion.Euler(0, 0, -90);
        } else {
            expandInicator.rotation = Quaternion.Euler(0, 0, 0);
        }
    }

}
