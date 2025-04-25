using UnityEngine;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Linq;

public static class ObjectSerializer {
    [Serializable]
    private class SerializableGameObject {
        public string name;
        public int instanceID;
        public List<SerializableComponent> components = new List<SerializableComponent>();
        public SerializableTransform transform;
    }

    [Serializable]
    private class SerializableComponent {
        public string typeName;
        public List<SerializableField> fields = new List<SerializableField>();
    }

    [Serializable]
    private class SerializableField {
        public string name;
        public string typeName;
        public string value;
        public bool isReference;
    }

    [Serializable]
    private class SerializableTransform {
        public Vector3 position;
        public Quaternion rotation;
        public Vector3 localScale;
    }

    private static Dictionary<int, GameObject> idToGameObject = new Dictionary<int, GameObject>();
    private static Dictionary<int, Component> idToComponent = new Dictionary<int, Component>();

    public static void SerializeGameObject(GameObject obj, string filePath) {
        SerializableGameObject sgo = ConvertToSerializable(obj);
        string json = JsonUtility.ToJson(sgo, true);
        File.WriteAllText(filePath, json);
    }

    public static GameObject DeserializeGameObject(string filePath) {
        string json = File.ReadAllText(filePath);
        SerializableGameObject sgo = JsonUtility.FromJson<SerializableGameObject>(json);
        return ConvertToGameObject(sgo);
    }

    private static SerializableGameObject ConvertToSerializable(GameObject obj) {
        SerializableGameObject sgo = new SerializableGameObject {
            name = obj.name,
            instanceID = obj.GetInstanceID(),
            transform = new SerializableTransform {
                position = obj.transform.position,
                rotation = obj.transform.rotation,
                localScale = obj.transform.localScale
            }
        };

        foreach (Component component in obj.GetComponents<Component>()) {
            if (!(component is Transform)) {
                sgo.components.Add(SerializeComponent(component));
            }
        }

        return sgo;
    }

    private static SerializableComponent SerializeComponent(Component component) {
        SerializableComponent sc = new SerializableComponent {
            typeName = component.GetType().AssemblyQualifiedName
        };

        FieldInfo[] fields = component.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

        foreach (FieldInfo field in fields) {
            if (field.IsNotSerialized || field.GetCustomAttribute<NonSerializedAttribute>() != null)
                continue;

            object value = field.GetValue(component);
            if (value == null)
                continue;

            bool isReference = typeof(UnityEngine.Object).IsAssignableFrom(field.FieldType);

            SerializableField sf = new SerializableField {
                name = field.Name,
                typeName = field.FieldType.AssemblyQualifiedName,
                value = SerializeFieldValue(value, isReference),
                isReference = isReference
            };

            sc.fields.Add(sf);
        }

        return sc;
    }

    private static string SerializeFieldValue(object value, bool isReference) {
        if (isReference) {
            return ((UnityEngine.Object)value).GetInstanceID().ToString();
        } else if (value is bool boolValue) {
            return boolValue ? "true" : "false";
        } else if (value is int intValue) {
            return intValue.ToString();
        } else if (value is Vector2 || value is Vector3 || value is Vector4 ||
                   value is Quaternion || value is Color || value is Rect) {
            return JsonUtility.ToJson(value);
        } else if (value.GetType().IsArray) {
            return SerializeArray((Array)value);
        } else {
            return JsonUtility.ToJson(value);
        }
    }

    private static string SerializeArray(Array array) {
        List<string> serializedElements = new List<string>();
        foreach (var element in array) {
            serializedElements.Add(SerializeFieldValue(element, element is UnityEngine.Object));
        }
        return JsonUtility.ToJson(new ArrayWrapper { array = serializedElements });
    }

    private static GameObject ConvertToGameObject(SerializableGameObject sgo) {
        GameObject obj = new GameObject(sgo.name);
        idToGameObject[sgo.instanceID] = obj;

        obj.transform.position = sgo.transform.position;
        obj.transform.rotation = sgo.transform.rotation;
        obj.transform.localScale = sgo.transform.localScale;

        foreach (SerializableComponent sc in sgo.components) {
            Type componentType = Type.GetType(sc.typeName);
            if (componentType != null && typeof(Component).IsAssignableFrom(componentType)) {
                Component component = obj.AddComponent(componentType);
                idToComponent[component.GetInstanceID()] = component;
                DeserializeComponent(component, sc);
            }
        }

        return obj;
    }

    private static void DeserializeComponent(Component component, SerializableComponent sc) {
        foreach (SerializableField sf in sc.fields) {
            FieldInfo field = component.GetType().GetField(sf.name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (field != null) {
                Type fieldType = Type.GetType(sf.typeName);
                try {
                    if (sf.isReference) {
                        int referenceId = int.Parse(sf.value);
                        pendingReferences.Add((component, field, referenceId));
                    } else {
                        object value = DeserializeFieldValue(sf.value, fieldType);
                        field.SetValue(component, value);
                    }
                } catch (Exception e) {
                    Debug.LogError($"Error deserializing field {sf.name} of type {fieldType} in component {component.GetType()}. Value: {sf.value}. Error: {e.Message}");
                }
            } else {
                Debug.LogWarning($"Field {sf.name} not found in component {component.GetType()}");
            }
        }
    }

    private static List<(Component component, FieldInfo field, int referenceId)> pendingReferences = new List<(Component, FieldInfo, int)>();

    private static object DeserializeFieldValue(string value, Type type) {
        if (string.IsNullOrEmpty(value) || value == "{}") {
            return type.IsValueType ? Activator.CreateInstance(type) : null;
        }

        if (type == typeof(int)) {
            return int.Parse(value);
        } else if (type == typeof(float)) {
            return float.Parse(value);
        } else if (type == typeof(bool)) {
            return value.ToLower() == "true";
        } else if (type == typeof(string)) {
            return value;
        } else if (type == typeof(Vector2) || type == typeof(Vector3) || type == typeof(Vector4) ||
                   type == typeof(Quaternion) || type == typeof(Color) || type == typeof(Rect)) {
            return JsonUtility.FromJson(value, type);
        } else if (type.IsArray) {
            return DeserializeArray(value, type);
        } else {
            try {
                return JsonUtility.FromJson(value, type);
            } catch (ArgumentException) {
                Debug.LogWarning($"Could not deserialize type {type}. Returning default value.");
                return type.IsValueType ? Activator.CreateInstance(type) : null;
            }
        }
    }

    private static object DeserializeArray(string value, Type arrayType) {
        Type elementType = arrayType.GetElementType();
        var arrayData = JsonUtility.FromJson<ArrayWrapper>("{\"array\":" + value + "}");
        Array array = Array.CreateInstance(elementType, arrayData.array.Count);

        for (int i = 0; i < arrayData.array.Count; i++) {
            array.SetValue(DeserializeFieldValue(arrayData.array[i], elementType), i);
        }

        return array;
    }

    [Serializable]
    private class ArrayWrapper {
        public List<string> array;
    }

    public static void ResolveReferences() {
        foreach (var (component, field, referenceId) in pendingReferences) {
            UnityEngine.Object referencedObject = null;
            if (typeof(GameObject).IsAssignableFrom(field.FieldType)) {
                idToGameObject.TryGetValue(referenceId, out GameObject go);
                referencedObject = go;
            } else if (typeof(Component).IsAssignableFrom(field.FieldType)) {
                idToComponent.TryGetValue(referenceId, out Component comp);
                referencedObject = comp;
            }

            if (referencedObject != null) {
                field.SetValue(component, referencedObject);
            } else {
                Debug.LogWarning($"Could not resolve reference for {field.FieldType} with ID {referenceId}");
            }
        }

        // Clear the list after resolving references
        pendingReferences.Clear();
    }

    private static void ResolveComponentReferences(Component component) {
        FieldInfo[] fields = component.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        foreach (FieldInfo field in fields) {
            if (typeof(UnityEngine.Object).IsAssignableFrom(field.FieldType)) {
                object fieldValue = field.GetValue(component);
                if (fieldValue is int referenceId) {
                    UnityEngine.Object referencedObject = null;
                    if (typeof(GameObject).IsAssignableFrom(field.FieldType)) {
                        idToGameObject.TryGetValue(referenceId, out GameObject go);
                        referencedObject = go;
                    } else if (typeof(Component).IsAssignableFrom(field.FieldType)) {
                        idToComponent.TryGetValue(referenceId, out Component comp);
                        referencedObject = comp;
                    }

                    if (referencedObject != null) {
                        field.SetValue(component, referencedObject);
                    } else {
                        Debug.LogWarning($"Could not resolve reference for {field.FieldType} with ID {referenceId}");
                    }
                }
            }
        }
    }
}