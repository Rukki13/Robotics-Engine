using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TruOS.Shared;
using UnityEngine;

public class UIComponentRealtimeControllManager : MonoBehaviour
{
    private static UIComponentRealtimeControllManager _main;
    public static UIComponentRealtimeControllManager main
    {
        get
        {
            if (_main == null)
            {
                _main = FindAnyObjectByType<UIComponentRealtimeControllManager>();
            }

            return _main;
        }
    }

    public UIRealtimeControllMenu realtimeControllHolderPrefab;
    public List<UIRealtimeControllMenu> customRealtimeControllPrefabs = new List<UIRealtimeControllMenu>();
    public List<UICompnentRealtimeControllField> realtimeControllFieldPrefabs = new List<UICompnentRealtimeControllField>();
    public RectTransform container;
    public RectTransform containerDash;



    public IEnumerator Initialize()
    {
        RobotConrigurationRoot configurationRoot = FindAnyObjectByType<RobotConrigurationRoot>();
        RobotBehaviour[] components = configurationRoot.GetComponentsInChildren<RobotBehaviour>().Where(val => val.Controllable == true).ToArray();
        for (int i = 0; i < components.Length; i++)
        {
            RobotBehaviour component = components[i];
            UICompnentRealtimeControllField customController = realtimeControllFieldPrefabs.FirstOrDefault(val => val.GetType().BaseType.GenericTypeArguments[0] == component.GetType());
            if (customController != null)
            {

            }
            else
            {
                Instantiate(realtimeControllHolderPrefab, container).Initialize(component);
                if (component is DifferentialDriveControler)
                {
                    Instantiate(realtimeControllHolderPrefab, containerDash).Initialize(component);
                }
            }
        }
        yield return null;
    }

    public UICompnentRealtimeControllField GetRealtimeControllPrefab(Type type, ValueDisplayType displayType)
    {
        //return realtimeControllPrefabs.FirstOrDefault(val => val.fieldType.BaseType.GenericTypeArguments[0] == type && val.displayType == displayType);
        return realtimeControllFieldPrefabs.FirstOrDefault(val =>
        {
            Type realtimeControllType = val.GetType();
            while (!realtimeControllType.IsGenericType && realtimeControllType != null)
            {
                realtimeControllType = realtimeControllType.BaseType;
            }
            if (realtimeControllType != null)
            {
                return realtimeControllType.GenericTypeArguments[0] == type && val.displayType == displayType;
            }
            return false;
        });
    }


}
