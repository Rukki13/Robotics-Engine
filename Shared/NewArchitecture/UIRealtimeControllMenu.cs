using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

public class UIRealtimeControllMenu : MonoBehaviour
{
    public TMPro.TMP_Text componentName;
    public RobotComponent component;
    public RectTransform functionsContainer;
    public RectTransform expandInicator;

    public void Initialize(RobotComponent component) {
        this.component = component;
        componentName.text = component.id;


        var fields = component.GetType().GetFields().Where(val => val.GetCustomAttribute<RealtimeControll>() != null).ToArray();
        for (int i = 0; i < fields.Length; i++) {
            var field = fields[i];
            var attr = field.GetCustomAttribute<RealtimeControll>();
            var prefab = UIComponentRealtimeControllManager.main.realtimeControllPrefabs.FirstOrDefault(val => val.displayType == attr.displayType);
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
