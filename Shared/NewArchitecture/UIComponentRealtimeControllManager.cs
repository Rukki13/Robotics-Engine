using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

public class UIComponentRealtimeControllManager : MonoBehaviour
{
    private static UIComponentRealtimeControllManager _main;
    public static UIComponentRealtimeControllManager main {
        get {
            if (_main == null) {
                _main = FindObjectOfType<UIComponentRealtimeControllManager>();
            }

            return _main;
        }
    }

    public UIRealtimeControllMenu realtimeControllHolderPrefab;
    public List<UICompnentRealtimeControllField> realtimeControllPrefabs = new List<UICompnentRealtimeControllField>();
    public RectTransform container;


    public IEnumerator Initialize() {
        RobotConrigurationRoot configurationRoot = GameObject.FindObjectOfType<RobotConrigurationRoot>();
        var components = configurationRoot.GetComponentsInChildren<RobotComponent>().Where(val => val.controllable == true).ToArray();
        for (int i = 0; i < components.Length; i++) {
            var component = components[i];
            Instantiate(realtimeControllHolderPrefab, container).Initialize(component);
        }
        yield return null;
    }

   
}
