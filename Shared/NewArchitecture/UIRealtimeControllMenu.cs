using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

public class UIRealtimeControllMenu : MonoBehaviour
{
    public TMPro.TMP_Text componentName;
    public RobotBehaviour component;
    public RectTransform functionsContainer;
    public RectTransform expandInicator;

    public virtual void Initialize(RobotBehaviour component) {
        this.component = component;
        componentName.text = component.name;


        var fields = component.GetType().GetFields().Where(val => val.GetCustomAttribute<RealtimeControll>() != null).Select(field => VarInfo.Create(field)).Concat(
            component.GetType().GetProperties().Where(val => val.GetCustomAttribute<RealtimeControll>() != null).Select(field => VarInfo.Create(field))).ToArray();


        for (int i = 0; i < fields.Length; i++) {
            var field = fields[i];
            var attr = field.GetCustomAttribute<RealtimeControll>();
            var prefab = UIComponentRealtimeControllManager.main.GetRealtimeControllPrefab(field.varType, attr.displayType);
            if (prefab == null) {
                Debug.LogError("Could not find prefab for realtime controll for " + attr.displayType.ToString());
                continue;
            }

            Instantiate(prefab, functionsContainer).Initialize(component, field);
        }
        
        if (fields.Length == 0) {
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


public abstract class CustomUIRealtimeControllMenu<T> : UIRealtimeControllMenu {
    
   
}