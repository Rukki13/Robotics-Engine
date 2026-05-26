using System.Linq;
using System.Reflection;
using TruOS.Shared;
using UnityEngine;

public class UIRealtimeControllMenu : MonoBehaviour
{
    public TMPro.TMP_Text componentName;
    public RobotBehaviour component;
    public RectTransform functionsContainer;
    public RectTransform expandInicator;

    public virtual void Initialize(RobotBehaviour component)
    {
        this.component = component;
        componentName.text = component.Name;

        VarInfo[] fields = component.GetType()
            .GetFields()
            .Where(val => val.GetCustomAttribute<RealtimeControll>() != null)
            .Select(field => VarInfo.Create(field))
            .Concat(
                component.GetType()
                .GetProperties()
                .Where(val => val.GetCustomAttribute<RealtimeControll>() != null)
                .Select(field => VarInfo.Create(field)))
            .ToArray();


        int fieldsCount = 0;
        for (int i = 0; i < fields.Length; i++)
        {
            VarInfo field = fields[i];
            RealtimeControll attr = field.GetCustomAttribute<RealtimeControll>();
            if (attr.displayType != ValueDisplayType.None)
            {
                UICompnentRealtimeControllField prefab = UIComponentRealtimeControllManager.main.GetRealtimeControllPrefab(field.varType, attr.displayType);
                if (prefab == null)
                {
                    Debug.LogError($"Could not find prefab for realtime controll for {attr.name}/{attr.displayType} " +
                        $"(RobotBehaviour: {component.Name}/{component.gameObject.name}");
                    continue;
                }
                fieldsCount++;
                Instantiate(prefab, functionsContainer).Initialize(component, field);
            }
        }

        if (fieldsCount == 0)
        {
            gameObject.SetActive(false);
        }
    }

    public void ToggleExpand()
    {
        functionsContainer.gameObject.gameObject.SetActive(!functionsContainer.gameObject.gameObject.activeSelf);
        if (functionsContainer.gameObject.gameObject.activeSelf)
        {
            expandInicator.rotation = Quaternion.Euler(0, 0, -90);
        }
        else
        {
            expandInicator.rotation = Quaternion.Euler(0, 0, 0);
        }
    }
}


public abstract class CustomUIRealtimeControllMenu<T> : UIRealtimeControllMenu
{


}