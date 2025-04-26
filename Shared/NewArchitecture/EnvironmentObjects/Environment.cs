using NUnit.Framework;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Experimental.AI;
public class RobotEnvironment : EnvironmentObject
{

    public override Vector3 Position { get { return Vector3.zero; } set { } }
    public override Quaternion Rotation { get { return Quaternion.identity; } set { } }

    public override void Initialize() {
        base.Initialize();
    }


    public static RobotEnvironment CreateDefault(EnvironmentInfo environmentInfo) {
        var environment = new GameObject().AddComponent<RobotEnvironment>();
        environment.id = environmentInfo.id;
        environment.ownerId = environmentInfo.owner;
        environment.name = environmentInfo.name;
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
        result.ownerId = OwnerShipManager.OwnershipId;
        result.name = name;
        result.Position = localPosition;
        result.Rotation = localRotation;
        var components = result.GetComponentsInChildren<RobotComponent>().OrderBy(val => val.initializationOrder).ToArray();//result.GetComponentsInChildren<RobotComponent>().OrderBy(val => val.GetType().GetMethod(nameof(RobotComponent.Initialize)).GetCustomAttribute<InitializationOrder>()?.order).ToArray();
        for (int i = 0; i < components.Length; i++) {
            var component = components[i];
            component.id = component.GetType().Name + Guid.NewGuid();
            component.Initialize();
        }

        EnvironmentManager.main.Save();
        return result;
    }
    public IEnumerator CreateEnvironmentObject(Type type, string name, EnvironmentObject parent, Vector3 position, Quaternion rotation, Action<EnvironmentObject> callback) {
        switch (ownership) {
            case Ownership.Undefined:
                break;
            case Ownership.Local:
                EnvironmentObject result = Instantiate(EnvironmentPrefabs.main.GetPrefab(type), parent.transform);
                var localPosition = parent.transform.InverseTransformPoint(position);
                localPosition.y = 0;
                var localRotation = Quaternion.Inverse(parent.transform.rotation) * rotation;
                result.ownerId = OwnerShipManager.OwnershipId;
                result.name = name;
                result.Position = localPosition;
                result.Rotation = localRotation;
                var components = result.GetComponentsInChildren<RobotComponent>().OrderBy(val => val.initializationOrder).ToArray();//result.GetComponentsInChildren<RobotComponent>().OrderBy(val => val.GetType().GetMethod(nameof(RobotComponent.Initialize)).GetCustomAttribute<InitializationOrder>()?.order).ToArray();
                for (int i = 0; i < components.Length; i++) {
                    var component = components[i];
                    component.id = component.GetType().Name + Guid.NewGuid();
                    component.Initialize();
                }

                EnvironmentManager.main.Save();
                callback.Invoke(result);
                break;
            case Ownership.Remote:

                break;
            default:
                callback.Invoke(null);
                yield return null;
                break;
        }
    }
    public IEnumerator DestroyEnvironmentObject(EnvironmentObject environmentObject, Action<bool> callback) {
        switch (environmentObject.ownership) {
            case Ownership.Local:
                Destroy(environmentObject);
                EnvironmentManager.main.Save();
                callback.Invoke(true);
                break;
            case Ownership.Remote:

                break;
            case Ownership.Undefined:
            default:
                callback.Invoke(false);
                yield return null;
                break;
        }
    }












}
