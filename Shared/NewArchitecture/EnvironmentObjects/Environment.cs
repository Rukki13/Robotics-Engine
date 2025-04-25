using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Experimental.AI;
public class RobotEnvironment : EnvironmentObject
{
   


    public static RobotEnvironment CreateDefault() {
        var environment = new GameObject().AddComponent<RobotEnvironment>();
        environment.name = "Default";
        var defaultMap = EnvironmentMap.CreateDefault();
        defaultMap.transform.parent = environment.transform;
        return environment;
    }



    public RobotComponent FindComponentById(string id) {
        return GetComponentsInChildren<RobotComponent>().FirstOrDefault(val => val.id == id);
    }
    public EnvironmentObject FindEnvironmentObjectById(string id) {
        return GetComponentsInChildren<EnvironmentObject>().FirstOrDefault(val => val.id == id);
    }

    public EnvironmentObject CreateEnvironmentObject(Type type, string name, EnvironmentObject parent, Vector3 position, Quaternion rotation) {
        EnvironmentObject result = Instantiate(EnvironmentPrefabs.main.GetPrefab(type), parent.transform);
        var localPosition = parent.transform.InverseTransformPoint(position);
        localPosition.y = 0;
        var localRotation = Quaternion.Inverse(parent.transform.rotation) * rotation;
        result.name = name;
        result.position = localPosition;
        result.rotation = localRotation.eulerAngles;
        var components = result.GetComponentsInChildren<RobotComponent>().OrderBy(val => val.initializationOrder).ToArray();//result.GetComponentsInChildren<RobotComponent>().OrderBy(val => val.GetType().GetMethod(nameof(RobotComponent.Initialize)).GetCustomAttribute<InitializationOrder>()?.order).ToArray();
        for (int i = 0; i < components.Length; i++) {
            var component = components[i];
            component.id = component.GetType().Name + Guid.NewGuid();
            component.Initialize();
        }
        
        EnvironmentManager.main.Save();
        return result;
    }
}
