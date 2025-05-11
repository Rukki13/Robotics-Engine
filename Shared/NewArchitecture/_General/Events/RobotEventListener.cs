using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

[Serializable]
public class RobotEventListenerBase {
    public RobotComponent target;
    public string methodName;

    public  void Invoke() {
        try {

            if (target == null || string.IsNullOrEmpty(methodName)) return;

            MethodInfo method = target.GetType().GetMethod(methodName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            if (method != null && method.GetParameters().Length == 0) {
                method.Invoke(target, null);
            }
        } catch (Exception e) {
            Debug.LogException(e);
        }
    }

    public  void Invoke(object arg) {
        try {
            if (target == null || string.IsNullOrEmpty(methodName)) return;

            MethodInfo method = target.GetType().GetMethod(methodName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            var parameters = method?.GetParameters();
            if (method != null && parameters.Length == 1 && parameters[0].ParameterType.IsInstanceOfType(arg)) {
                method.Invoke(target, new object[] { arg });
            }
        } catch(Exception e) {
            Debug.LogException(e);
        }
    }
}

[Serializable]
public class RobotEventBase {
    public virtual void Invoke() { }
    public virtual void Invoke(object arg) { }
}


[Serializable]
public class RobotEvent : RobotEventBase {
    public List<RobotEventListenerBase> listeners = new();

    public override void Invoke() {
        foreach (var l in listeners) {
            l.Invoke();
        }
    }
}

[Serializable]
public class RobotEvent<T> : RobotEventBase {
    public List<RobotEventListenerBase> listeners = new();

    public override void Invoke(object arg) {
        foreach (var l in listeners) {
            l.Invoke(arg);
        }
    }
}

