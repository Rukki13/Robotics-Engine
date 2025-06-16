#if UNITY_EDITOR

using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using System;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;

[CustomPropertyDrawer(typeof(RobotEventBase), true)]
public class RobotEventDrawer : PropertyDrawer {
    private Dictionary<string, ReorderableList> _lists = new();

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label) {
        var listProp = property.FindPropertyRelative("listeners");
        return GetList(property).GetHeight() + EditorGUIUtility.singleLineHeight;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
        EditorGUI.LabelField(new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight), label);
        position.y += EditorGUIUtility.singleLineHeight;
        GetList(property).DoList(position);
    }

    private ReorderableList GetList(SerializedProperty property) {
        string key = property.propertyPath;

        if (_lists.ContainsKey(key))
            return _lists[key];

        var listProp = property.FindPropertyRelative("listeners");
        var list = new ReorderableList(property.serializedObject, listProp, true, true, true, true);

        list.drawHeaderCallback = rect => EditorGUI.LabelField(rect, "Listeners");

        list.elementHeightCallback = index => EditorGUIUtility.singleLineHeight * 2.5f;

        list.drawElementCallback = (rect, index, isActive, isFocused) => {
            SerializedProperty element = listProp.GetArrayElementAtIndex(index);
            SerializedProperty targetProp = element.FindPropertyRelative("target");
            SerializedProperty methodProp = element.FindPropertyRelative("methodName");

            rect.height = EditorGUIUtility.singleLineHeight;
            EditorGUI.PropertyField(new Rect(rect.x, rect.y, rect.width, rect.height), targetProp, new GUIContent("Target"));

            rect.y += EditorGUIUtility.singleLineHeight + 2;

            MonoBehaviour target = targetProp.objectReferenceValue as MonoBehaviour;
            if (target == null) {
                EditorGUI.LabelField(rect, "Assign a MonoBehaviour target.");
                return;
            }

            // Determine expected param type from RobotEvent<T>
            object targetObj = GetTargetObjectOfProperty(property);
            Type eventType = targetObj.GetType();
            Type expectedParamType = null;

            if (eventType.IsGenericType && eventType.GetGenericTypeDefinition() == typeof(RobotEvent<>)) {
                expectedParamType = eventType.GetGenericArguments()[0];
            }


            var methods = target.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            List<(string displayName, string methodName)> methodEntries = methods.Where(m =>
            {
                var p = m.GetParameters();
                if (expectedParamType != null)
                    return p.Length == 1 && p[0].ParameterType == expectedParamType;
                return p.Length == 0;
            }).Select(m =>
            {
                string signature = $"{m.Name}(" + string.Join(", ", m.GetParameters().Select(p => p.ParameterType.Name)) + ")";
                return (signature, m.Name);
            }).Distinct().ToList();

            methodEntries.Insert(0, ("None", string.Empty));

            string[] displayNames = methodEntries.Select(e => e.displayName).ToArray();

          



            if (methodEntries.Count > 1) {
                int selectedIndex = Mathf.Max(methodEntries.FindIndex(e => e.methodName == methodProp.stringValue), 0);
                selectedIndex = EditorGUI.Popup(rect, "Method", selectedIndex, displayNames);
                methodProp.stringValue = methodEntries[selectedIndex].methodName;
            } else {
                EditorGUI.LabelField(rect, "No matching methods found.");
            }

        };

        _lists[key] = list;
        return list;
    }

    private object GetTargetObjectOfProperty(SerializedProperty prop) {
        string[] path = prop.propertyPath.Replace(".Array.data[", "[").Split('.');
        object obj = prop.serializedObject.targetObject;
        foreach (var part in path) {
            if (part.Contains("[")) {
                string fieldName = part.Substring(0, part.IndexOf("["));
                int index = Convert.ToInt32(part.Substring(part.IndexOf("[")).Replace("[", "").Replace("]", ""));
                obj = GetField(obj, fieldName, index);
            } else {
                obj = GetField(obj, part);
            }
        }
        return obj;
    }

    private object GetField(object source, string name) {
        if (source == null) return null;
        var type = source.GetType();
        FieldInfo f = null;
        while (type != null) {
            f = type.GetField(name, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            if (f != null) return f.GetValue(source);
            type = type.BaseType;
        }
        return null;
    }

    private object GetField(object source, string name, int index) {
        var enumerable = GetField(source, name) as System.Collections.IEnumerable;
        if (enumerable == null) return null;
        var enm = enumerable.GetEnumerator();
        for (int i = 0; i <= index; i++) enm.MoveNext();
        return enm.Current;
    }
}
#endif