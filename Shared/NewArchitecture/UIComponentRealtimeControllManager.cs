using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

public class UIComponentRealtimeControllManager : MonoBehaviour
{
    public static UIComponentRealtimeControllManager main;
    public UIRealtimeControllMenu realtimeControllHolderPrefab;
    public List<UICompnentRealtimeControllField> realtimeControllPrefabs = new List<UICompnentRealtimeControllField>();
    public RectTransform container;


    private void Awake() {
        main = this;
    }


    public void Initialize(RobotConrigurationRoot configurationRoot) {
        var components = configurationRoot.GetComponentsInChildren<RobotComponent>().Where(val => val.controllable == true).ToArray();
        for (int i = 0; i < components.Length; i++) {
            var component = components[i];
            Instantiate(realtimeControllHolderPrefab, container).Initialize(component);
        }
    }
}
