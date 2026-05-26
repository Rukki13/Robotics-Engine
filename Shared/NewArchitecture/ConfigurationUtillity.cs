using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using TruOS.Shared;
using UnityEngine;



[Serializable]
public class SerializedField
{
    public string name;
    public string serializedValue;
    public object value;
    public SerializeType serializeType;

    public List<SerializedField> childFields = new List<SerializedField>();


    public enum SerializeType
    {
        valueType,
        objectType,
        reference,
        array,
    }

    public SerializedField(string name, SerializeType serializeType)
    {
        this.name = name;
        this.serializeType = serializeType;
    }
    public SerializedField(string name)
    {
        this.name = name;
    }

    public SerializedField(string name, string serializedValue)
    {
        this.name = name;
        this.serializedValue = serializedValue;
    }

    public SerializedField(string name, JsonReader reader)
    {
        this.name = name;


        switch (reader.TokenType)
        {

            case JsonToken.Null:
            case JsonToken.String:
                serializeType = SerializeType.valueType;
                serializedValue = reader.Value as string;
                break;
            case JsonToken.Raw:
                break;
            case JsonToken.Integer:
                break;
            case JsonToken.Float:
                break;
            case JsonToken.Boolean:
                break;
            case JsonToken.Date:
                break;
            case JsonToken.Bytes:
                break;


            case JsonToken.StartObject:
                serializeType = SerializeType.objectType;
                reader.Read();
                while (reader.TokenType != JsonToken.EndObject && reader.TokenType != JsonToken.None)
                {
                    if (reader.TokenType != JsonToken.PropertyName)
                    {
                        throw new Exception("Expected PropertyName got " + reader.TokenType);
                    }

                    var n = reader.Value as string;
                    reader.Read();
                    childFields.Add(new SerializedField(n, reader));

                }

                break;
            case JsonToken.StartArray:
                serializeType = SerializeType.array;
                reader.Read();

                while (reader.TokenType != JsonToken.EndArray && reader.TokenType != JsonToken.None)
                {
                    childFields.Add(new SerializedField(null, reader));
                }

                break;


            case JsonToken.Comment:
                break;


            case JsonToken.StartConstructor:
            case JsonToken.PropertyName:

            case JsonToken.None:
            case JsonToken.Undefined:
            case JsonToken.EndObject:
            case JsonToken.EndArray:
            case JsonToken.EndConstructor:
            default:
                break;
        }
        reader.Read();



    }


    static Dictionary<Type, TypeSerializationInfo> typeInfos = new Dictionary<Type, TypeSerializationInfo>();


    class TypeSerializationInfo
    {
        public MethodInfo parseMethod;
        public FieldInfo[] fields;
        public TypeSerializationInfo(Type type)
        {
            parseMethod = type.GetMethod("Parse",
                  BindingFlags.Static | BindingFlags.Public,
                  null,
                  new Type[] { typeof(string) },
                  null);
            if (parseMethod == null)
            {
                fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance);
            }
        }

    }

    public SerializedField(string name, object value, Type type)
    {
        this.name = name;
        this.value = value;

        if (!typeInfos.TryGetValue(type, out var typeInfo))
        {
            typeInfo = new TypeSerializationInfo(type);
            typeInfos.Add(type, typeInfo);
        }

        if (typeof(RobotObject).IsAssignableFrom(type))
        {
            serializeType = SerializeType.reference;

            var reference = value as RobotObject;
            serializedValue = reference != null ? reference.Id : null;

        }
        else if (typeInfo.parseMethod != null)
        {
            serializeType = SerializeType.valueType;
            serializedValue = value.ToString();
        }
        else
        {


            var typeTests = new Dictionary<Type, Func<object, string>>();

            typeTests[typeof(Texture2D)] = (object s) => SerializationUtility.SerializedTexture2D((Texture2D)s);
            typeTests[typeof(List<Vector2>)] = (object s) => SerializationUtility.SerializeListVector2((List<Vector2>)s);
            typeTests[typeof(Vector4)] = (object s) => SerializationUtility.SerializeVector4((Vector4)s);
            typeTests[typeof(Mesh)] = (object s) => SerializationUtility.SerializeMesh((Mesh)s);
            typeTests[typeof(Rect)] = (object s) => SerializationUtility.SerializeRect((Rect)s);
            typeTests[typeof(string)] = (object s) => (string)s;


            if (typeTests.TryGetValue(type, out Func<object, string> v))
            {
                serializeType = SerializedField.SerializeType.valueType;
                serializedValue = v(value);
            }
            else if (type.IsArray || type.IsGenericType && (type.GetGenericTypeDefinition() == typeof(List<>)))
            {
                serializeType = SerializedField.SerializeType.array;
                var array = value as IList;
                var baseType = type.IsArray ? type.GetElementType() : type.GenericTypeArguments[0];

                if (array != null)
                {
                    for (int i = 0; i < array.Count; i++)
                    {
                        childFields.Add(new SerializedField(null, array[i], baseType));
                    }
                }

            }
            else
            {

                {
                    serializeType = SerializeType.objectType;
                    //var typeFields = type.GetFields(BindingFlags.Public | BindingFlags.Instance);

                    var typeFields = typeInfo.fields;
                    for (int i = 0; i < typeFields.Length; i++)
                    {
                        var typeField = typeFields[i];
                        try
                        {
                            childFields.Add(new SerializedField(typeField.Name, typeField.GetValue(value), typeField.FieldType));
                        }
                        catch (Exception e)
                        {
                            Debug.LogException(e);
                        }
                    }

                }
            }
        }


    }


    public object UnpackField(Type type, Dictionary<string, RobotObject> referenceLookup)
    {
        try
        {

            if (typeof(RobotObject).IsAssignableFrom(type))
            {
                serializeType = SerializeType.reference;
                if (!string.IsNullOrEmpty(serializedValue))
                {
                    value = referenceLookup[serializedValue];
                }
            }
            else if (type.GetMethod("Parse",
                      BindingFlags.Static | BindingFlags.Public,
                      null,
                      new Type[] { typeof(string) },
                      null) != null)
            {
                serializeType = SerializeType.valueType;

                value = type.GetMethod("Parse",
                      BindingFlags.Static | BindingFlags.Public,
                      null,
                      new Type[] { typeof(string) },
                      null).Invoke(null, new object[] { serializedValue });
            }
            else
            {


                var typeTests = new Dictionary<Type, Func<string, object>>();

                typeTests[typeof(Vector4)] = (string s) => SerializationUtility.ParseVector4(s);
                typeTests[typeof(Mesh)] = (string s) => SerializationUtility.DeserializeMesh(s);
                typeTests[typeof(Rect)] = (string s) => SerializationUtility.ParseRect(s);
                typeTests[typeof(string)] = (string s) => (string)s;
                typeTests[typeof(List<Vector2>)] = (string s) => SerializationUtility.DeerializeListVector2(s);
                typeTests[typeof(Texture2D)] = (string s) => SerializationUtility.DeserializeTexture2D(s);

                if (typeTests.TryGetValue(type, out Func<string, object> v))
                {
                    value = v.Invoke(serializedValue);
                }
                else if (type.IsArray || type.IsGenericType && (type.GetGenericTypeDefinition() == typeof(List<>)))
                {
                    serializeType = SerializedField.SerializeType.array;

                    if (type.IsArray)
                    {
                        value = Activator.CreateInstance(type, childFields.Count);
                    }
                    else
                    {
                        value = Activator.CreateInstance(type);
                    }

                    var array = value as IList;
                    var baseType = type.IsArray ? type.GetElementType() : type.GenericTypeArguments[0];

                    if (array != null)
                    {
                        for (int i = 0; i < childFields.Count; i++)
                        {
                            try
                            {
                                var val = childFields[i].UnpackField(baseType, referenceLookup);

                                if (type.IsArray)
                                {
                                    array[i] = val;
                                }
                                else
                                {
                                    array.Add(val);
                                }
                            }
                            catch (Exception e)
                            {
                                Debug.LogException(e);
                            }

                        }

                    }
                }
                else
                {
                    {
                        try
                        {
                            value = Activator.CreateInstance(type);

                            for (int i = 0; i < childFields.Count; i++)
                            {
                                var childField = childFields[i];
                                var fieldInfo = type.GetField(childField.name);
                                try
                                {
                                    fieldInfo.SetValue(value, childField.UnpackField(fieldInfo.FieldType, referenceLookup));
                                }
                                catch (Exception e)
                                {
                                    Debug.LogException(e);
                                }
                            }
                        }
                        catch (Exception e)
                        {
                            Debug.LogException(e);
                        }
                    }
                }
            }

        }
        catch (Exception e)
        {
            Debug.LogException(e);
            Debug.LogError($"Could not unpack field {name} of type {type.FullName}");
        }
        return value;
    }

    public void Write(JsonTextWriter writer)
    {
        try
        {
            if (name != null)
            {
                writer.WritePropertyName(name);
            }

            switch (serializeType)
            {
                case SerializedField.SerializeType.valueType:
                case SerializedField.SerializeType.reference:
                    writer.WriteValue(serializedValue);
                    break;
                case SerializedField.SerializeType.objectType:
                    writer.WriteStartObject();
                    for (int i = 0; i < childFields.Count; i++)
                    {
                        childFields[i].Write(writer);
                    }
                    writer.WriteEndObject();


                    break;
                case SerializedField.SerializeType.array:
                    writer.WriteStartArray();
                    for (int i = 0; i < childFields.Count; i++)
                    {
                        childFields[i].Write(writer);
                    }
                    writer.WriteEndArray();
                    break;
                default:
                    writer.WriteValue("");
                    break;
            }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }
}

[Serializable]

public class SerializedComponent
{
    public Type type;
    public string id;
    public string ownerId;
    public bool controllable;
    public bool configurable;
    public string parentId;

    public List<SerializedField> fields = new();

    public RobotObject instance;

    public SerializedComponent() { }

    public void Instantiate(Transform parent, Dictionary<string, RobotObject> referenceLookup)
    {
        instance = parent.gameObject.AddComponent(type) as RobotObject;
        instance.Id = id;
        instance.OwnerId = ownerId;
        instance.Controllable = controllable;
        instance.Configurable = configurable;
        referenceLookup.Add(id, instance);
    }

    public void InstantiateV2(Dictionary<string, RobotObject> referenceLookup, bool onlyOverrideFields = false)
    {
        try
        {

            if (!referenceLookup.TryGetValue(id, out instance))
            {
                if (!onlyOverrideFields)
                {
                    if (type == typeof(RobotTransform))
                    {
                        instance = new GameObject(id).AddComponent<RobotTransform>();
                    }
                    else
                    {
                        instance = referenceLookup[parentId].gameObject.AddComponent(type) as RobotObject;
                    }
                    referenceLookup.Add(id, instance);
                }
            }
            if (!onlyOverrideFields)
            {
                instance.Id = id;
                instance.OwnerId = ownerId;
                instance.Controllable = controllable;
                instance.Configurable = configurable;
            }
        }
        catch (Exception e)
        {
            Debug.LogError("asdfadfs " + id);
            Debug.LogException(e);
        }
    }

    public void UnpackParent(Dictionary<string, RobotObject> referenceLookup)
    {
        if (type == typeof(RobotTransform))
        {
            if (!string.IsNullOrEmpty(parentId))
            {
                if (referenceLookup.TryGetValue(parentId, out var parent))
                {
                    instance.transform.parent = parent.transform;
                    ((RobotTransform)instance).parent = ((RobotTransform)parent);
                }
            }
        }
        else
        {
            if (!string.IsNullOrEmpty(parentId))
            {
                if (referenceLookup.TryGetValue(parentId, out var parent))
                {
                    var parentTransform = (RobotTransform)parent;
                    if (parentTransform == null)
                    {
                        Debug.LogError("RobotTransform is null!");
                    }
                    instance._robotTransform = (RobotTransform)parent;
                }
            }
        }
    }
    public void UnpackFieldsV2(Dictionary<string, RobotObject> referenceLookup)
    {

        if (instance == null)
        {
            referenceLookup.TryGetValue(id, out instance);
        }


        for (int i = 0; i < fields.Count; i++)
        {
            var field = fields[i];
            var fieldInfo = type.GetField(field.name);
            if (fieldInfo != null)
            {
                try
                {
                    fieldInfo.SetValue(instance, field.UnpackField(fieldInfo.FieldType, referenceLookup));
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
            else
            {
                var propertyInfo = type.GetProperty(field.name);

                if (propertyInfo != null)
                {
                    try
                    {
                        propertyInfo.SetValue(instance, field.UnpackField(propertyInfo.PropertyType, referenceLookup));
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e);
                    }
                }

            }

        }

        if (type == typeof(RobotTransform))
        {
            instance.gameObject.name = instance.Name;
        }

    }

    public void UnpackFields(Dictionary<string, RobotObject> referenceLookup)
    {

        if (instance == null)
        {
            referenceLookup.TryGetValue(id, out instance);
        }
        for (int i = 0; i < fields.Count; i++)
        {
            var field = fields[i];
            var fieldInfo = type.GetField(field.name);
            try
            {
                fieldInfo.SetValue(instance, field.UnpackField(fieldInfo.FieldType, referenceLookup));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }
    }
    public SerializedComponent(RobotObject component, Type filter)
    {
        id = component.Id;
        type = component.GetType();
        controllable = component.Controllable;
        ownerId = component.OwnerId;
        configurable = component.Configurable;
        instance = component;


        var typeFields = component.GetType().GetFields().Where(val => val.GetCustomAttribute(filter) != null).ToArray();
        if (filter == typeof(Realtime))
        {
            typeFields = typeFields.Where(val => val.GetCustomAttribute<Realtime>().level != Realtime.RealtimeLevel.OnChange).ToArray();
        }
        for (int i = 0; i < typeFields.Length; i++)
        {
            var field = typeFields[i];
            fields.Add(new SerializedField(field.Name, field.GetValue(component), field.FieldType));
        }
    }


    public SerializedComponent(JsonReader reader)
    {
        if (reader.TokenType != JsonToken.StartObject)
        {
            throw new Exception("Expected StartObject got " + reader.TokenType);
        }
        reader.Read();


        while (reader.TokenType != JsonToken.EndObject && reader.TokenType != JsonToken.None)
        {
            string fieldName = reader.Value as string;
            reader.Read();
            switch (fieldName)
            {
                case "type":
                    type = typeof(RobotObject).Assembly.GetType(reader.Value as string);
                    if (type == null)
                    {
                        Debug.LogError($"could not find type '{reader.Value as string}'");
                    }
                    break;
                case "ownerId":
                    ownerId = reader.Value as string;
                    break;
                case "id":
                    id = reader.Value as string;
                    break;
                case "controllable":
                    controllable = (bool)reader.Value;
                    break;
                case "configurable":
                    configurable = (bool)reader.Value;
                    break;
                case "fields":
                    if (reader.TokenType != JsonToken.StartObject)
                    {
                        throw new Exception("Expected StartObject got " + reader.TokenType);
                    }
                    reader.Read();
                    while (reader.TokenType != JsonToken.EndObject && reader.TokenType != JsonToken.None)
                    {
                        if (reader.TokenType != JsonToken.PropertyName)
                        {
                            throw new Exception("Expected PropertyName got " + reader.TokenType);
                        }


                        //fields.Add(componentFieldName, componentFieldValue);
                        var n = reader.Value as string;
                        reader.Read();
                        fields.Add(new SerializedField(n, reader));

                    }

                    break;
            }
            reader.Read();
        }
    }

    public void Write(JsonTextWriter writer, Type filter)
    {
        writer.WriteStartObject();
        writer.WritePropertyName("type");
        writer.WriteValue(type.FullName);
        writer.WritePropertyName("ownerId");
        writer.WriteValue(ownerId);
        writer.WritePropertyName("id");
        writer.WriteValue(id);
        if (filter != typeof(Realtime))
        {
            writer.WritePropertyName("controllable");
            writer.WriteValue(controllable);
            writer.WritePropertyName("configurable");
            writer.WriteValue(configurable);
        }

        writer.WritePropertyName("fields");
        writer.WriteStartObject();
        for (int i = 0; i < fields.Count; i++)
        {
            var field = fields[i];
            field.Write(writer);
        }
        writer.WriteEndObject();
        writer.WriteEndObject();

    }

    public string ToJson(Type filter)
    {
        using (System.IO.TextWriter twriter = new System.IO.StringWriter())
        {
            using (JsonTextWriter writer = new JsonTextWriter(twriter))
            {
                ToJson(writer, filter);
            }
            return twriter.ToString();
        }
    }
    public void ToJson(JsonTextWriter writer, Type filter)
    {
        writer.WriteStartObject();
        writer.WritePropertyName("type");
        writer.WriteValue(type.FullName);
        writer.WritePropertyName("ownerId");
        writer.WriteValue(ownerId);
        writer.WritePropertyName("id");
        writer.WriteValue(id);
        writer.WritePropertyName("parent");
        writer.WriteValue(parentId);
        if (filter != typeof(Realtime))
        {
            writer.WritePropertyName("controllable");
            writer.WriteValue(controllable);
            writer.WritePropertyName("configurable");
            writer.WriteValue(configurable);
        }

        writer.WritePropertyName("fields");
        writer.WriteStartObject();
        for (int i = 0; i < fields.Count; i++)
        {
            var field = fields[i];
            field.Write(writer);
        }
        writer.WriteEndObject();
        writer.WriteEndObject();

    }

    public static SerializedComponent FromJson(JsonTextReader reader)
    {
        SerializedComponent result = new SerializedComponent();
        result.FromJson_(reader);
        return result;
    }
    public void FromJson_(JsonTextReader reader)
    {
        if (reader.TokenType != JsonToken.StartObject)
        {
            throw new Exception("Expected StartObject got " + reader.TokenType);
        }
        reader.Read();

        while (reader.TokenType != JsonToken.EndObject && reader.TokenType != JsonToken.None)
        {
            string fieldName = reader.Value as string;
            reader.Read();
            switch (fieldName)
            {
                case "type":
                    type = SerializationUtility.FindType(reader.Value as string);// typeof(RobotComponent).Assembly.GetType(reader.Value as string);
                    if (type == null)
                    {
                        Debug.LogError($"could not find type '{reader.Value as string}'");
                    }
                    break;
                case "ownerId":
                    ownerId = reader.Value as string;
                    break;
                case "id":
                    id = reader.Value as string;
                    break;
                case "parent":
                    parentId = reader.Value as string;
                    break;
                case "controllable":
                    controllable = (bool)reader.Value;
                    break;
                case "configurable":
                    configurable = (bool)reader.Value;
                    break;
                case "fields":
                    if (reader.TokenType != JsonToken.StartObject)
                    {
                        throw new Exception("Expected StartObject got " + reader.TokenType);
                    }
                    reader.Read();
                    while (reader.TokenType != JsonToken.EndObject && reader.TokenType != JsonToken.None)
                    {
                        if (reader.TokenType != JsonToken.PropertyName)
                        {
                            throw new Exception("Expected PropertyName got " + reader.TokenType);
                        }

                        var n = reader.Value as string;
                        reader.Read();
                        fields.Add(new SerializedField(n, reader));
                    }

                    break;
            }
            reader.Read();
        }
    }
}

[Serializable]
public class SerializedTransform
{

    public string name;
    public Vector3 localPosition;
    public Quaternion localRotation;

    public List<SerializedComponent> components = new List<SerializedComponent>();
    public List<SerializedTransform> children = new List<SerializedTransform>();



    public Transform instance;
    public SerializedTransform() { }
    public SerializedTransform(Transform transform, Type filter, bool onlyEnvironmentObjects = false)
    {

        name = transform.gameObject.name;
        localPosition = transform.localPosition;
        localRotation = transform.localRotation;
        var _components = transform.GetComponents(typeof(RobotObject));
        for (int i = 0; i < _components.Length; i++)
        {
            components.Add(new SerializedComponent(_components[i] as RobotObject, filter));
        }
        for (int i = 0; i < transform.childCount; i++)
        {
            var currentChild = transform.GetChild(i);
            if (currentChild.gameObject.name.StartsWith("_"))
            {
                continue;
            }
            if (onlyEnvironmentObjects && currentChild.GetComponents<RobotObject>().FirstOrDefault(val => !typeof(EnvironmentObject).IsAssignableFrom(val.GetType()) && !typeof(RobotModel).IsAssignableFrom(val.GetType())) != null)
            {
                continue;
            }
            children.Add(new SerializedTransform(currentChild, filter, onlyEnvironmentObjects));

        }
    }
    public List<SerializedComponent> GatherComponents()
    {
        var results = new List<SerializedComponent>();
        GatherComponents(results);
        return results;
    }

    protected void GatherComponents(List<SerializedComponent> comps)
    {
        comps.AddRange(components);
        for (int i = 0; i < children.Count; i++)
        {
            children[i].GatherComponents(comps);
        }
    }
    public Transform Instantiate(Transform parent)
    {

        Dictionary<string, RobotObject> referenceLookup = new Dictionary<string, RobotObject>();

        Instantiate(parent, referenceLookup);
        UnpackFields(referenceLookup);
        return instance;
    }
    public Transform Override(Transform original)
    {

        Dictionary<string, RobotObject> referenceLookup = new Dictionary<string, RobotObject>();
        var components = original.GetComponentsInChildren<RobotObject>();
        for (int i = 0; i < components.Length; i++)
        {
            referenceLookup.Add(components[i].Id, components[i]);
        }
        UnpackFields(referenceLookup);
        return instance;
    }
    private void Instantiate(Transform parent, Dictionary<string, RobotObject> referenceLookup)
    {
        instance = new GameObject(name).transform;
        instance.parent = parent;
        instance.localPosition = localPosition;
        instance.localRotation = localRotation;
        for (int i = 0; i < components.Count; i++)
        {
            components[i].Instantiate(instance, referenceLookup);
        }
        for (int i = 0; i < children.Count; i++)
        {
            children[i].Instantiate(instance, referenceLookup);
        }
    }
    private void UnpackFields(Dictionary<string, RobotObject> referenceLookup)
    {

        for (int i = 0; i < components.Count; i++)
        {
            components[i].UnpackFields(referenceLookup);
        }
        for (int i = 0; i < children.Count; i++)
        {
            children[i].UnpackFields(referenceLookup);
        }
    }


    public void Write(JsonTextWriter writer, Type filter)
    {
        writer.WriteStartObject();
        if (filter != typeof(Realtime))
        {
            writer.WritePropertyName("name");
            writer.WriteValue(name);

            writer.WritePropertyName("localPosition");
            writer.WriteValue(SerializationUtility.SerializeVector3(localPosition));

            writer.WritePropertyName("localRotation");
            writer.WriteValue(SerializationUtility.SerializeQuaternion(localRotation));
        }
        writer.WritePropertyName("components");
        writer.WriteStartArray();
        for (int i = 0; i < components.Count; i++)
        {
            components[i].Write(writer, filter);
        }
        writer.WriteEndArray();

        writer.WritePropertyName("children");
        writer.WriteStartArray();
        for (int i = 0; i < children.Count; i++)
        {
            children[i].Write(writer, filter);
        }
        writer.WriteEndArray();
        writer.WriteEndObject();

    }
    public SerializedTransform(SerializedTransform parent, JsonReader reader)
    {
        if (reader.TokenType != JsonToken.StartObject)
        {
            throw new Exception("Expected StartObject got " + reader.TokenType);
        }
        reader.Read();

        while (reader.TokenType != JsonToken.EndObject && reader.TokenType != JsonToken.None)
        {
            string fieldName = reader.Value as string;
            reader.Read();
            switch (fieldName)
            {
                case "name":
                    name = reader.Value as string;
                    break;
                case "localPosition":
                    localPosition = SerializationUtility.ParseVector3(reader.Value as string);
                    break;
                case "localRotation":
                    localRotation = SerializationUtility.ParseQuaternion(reader.Value as string);
                    break;
                case "components":
                    if (reader.TokenType != JsonToken.StartArray)
                    {
                        throw new Exception("Expected StartArray got " + reader.TokenType);
                    }
                    reader.Read();
                    while (reader.TokenType != JsonToken.EndArray && reader.TokenType != JsonToken.None)
                    {
                        components.Add(new SerializedComponent(reader));
                        reader.Read();
                    }

                    break;
                case "children":
                    if (reader.TokenType != JsonToken.StartArray)
                    {
                        throw new Exception("Expected StartArray got " + reader.TokenType);
                    }
                    reader.Read();
                    while (reader.TokenType != JsonToken.EndArray && reader.TokenType != JsonToken.None)
                    {
                        children.Add(new SerializedTransform(this, reader));
                        reader.Read();
                    }

                    break;
            }
            reader.Read();
        }

    }




}

public static class ConfigurationUtillity
{



    public static void InitializeComponents(Transform root)
    {
        var objects = root.GetComponentsInChildren<RobotObject>();
        objects = objects.OrderBy(val => val.InitializationOrder).ToArray();// .OrderBy(val => val.GetType().GetMethod(nameof(RobotComponent.Initialize)).GetCustomAttribute<InitializationOrder>()?.order).ToArray();
        var components = objects.Select(val => (val as RobotBehaviour)).Where(val => val != null).ToArray();

        for (int i = 0; i < components.Length; i++)
        {
            try
            {
                var currentComponent = components[i];
                currentComponent._robotTransform = currentComponent.GetComponent<RobotTransform>();
                currentComponent._robotTransform._AddRobotComponent(currentComponent);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }
        for (int i = 0; i < objects.Length; i++)
        {
            try
            {
                var currentComponent = objects[i];
                currentComponent.Initialize();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }
    }
    public static SerializedTransform DeserializeConfiguration(string s)
    {
        List<SerializedComponent> serializedComponents = new List<SerializedComponent>();
        using (System.IO.TextReader treader = new System.IO.StringReader(s))
        {
            using (JsonTextReader reader = new JsonTextReader(treader))
            {
                reader.Read();

                return new SerializedTransform(null, reader);
            }
        }
    }


    public static string SerializeConfiguration(Transform configuration, Type filter, out SerializedTransform serializedConfiguration, bool onlyEnvironmentObjects = false)
    {
        serializedConfiguration = new SerializedTransform(configuration, filter, onlyEnvironmentObjects);

        using (System.IO.TextWriter twriter = new System.IO.StringWriter())
        {
            using (JsonTextWriter writer = new JsonTextWriter(twriter))
            {
                serializedConfiguration.Write(writer, filter);
            }
            return twriter.ToString();
        }
    }


    public static SerializedComponent[] SerializeConfigurationV2(RobotTransform root, Type filter, bool onlyEnvironmentObjects = false)
    {

        var robotTransforms = root.GetComponentsInChildren<RobotTransform>(true);
        var robotBehaviours = root.GetComponentsInChildren<RobotBehaviour>(true);

        SerializedComponent[] result = new SerializedComponent[robotTransforms.Length + robotBehaviours.Length];

        int componentIndex = 0;

        for (int i = 0; i < robotTransforms.Length; i++, componentIndex++)
        {
            result[componentIndex] = SerializeComponentV2(robotTransforms[i], filter);
        }
        for (int i = 0; i < robotBehaviours.Length; i++, componentIndex++)
        {
            result[componentIndex] = SerializeComponentV2(robotBehaviours[i], filter);
        }


        if (filter == typeof(Realtime))
        {
            return result.Where(val => val.fields.Count > 0).ToArray();
        }
        else
        {
            return result;

        }
    }

    public static List<SerializedComponent> SerializeConfigurationV2(List<RobotObject> components, Type filter, bool onlyEnvironmentObjects = false)
    {

        List<RobotObject> robotTransforms = new List<RobotObject>();
        List<RobotObject> robotBehaviours = new List<RobotObject>();

        for (int i = 0; i < components.Count; i++)
        {
            var current = components[i];
            if (current.GetType() == typeof(RobotTransform))
            {
                robotTransforms.Add(current);
            }
            else
            {
                robotBehaviours.Add(current);
            }
        }


        List<SerializedComponent> result = new List<SerializedComponent>();// [robotTransforms.Count + robotBehaviours.Count];

        int componentIndex = 0;
        for (int i = 0; i < robotTransforms.Count; i++, componentIndex++)
        {
            result.Add(SerializeComponentV2(robotTransforms[i], filter));
        }
        for (int i = 0; i < robotBehaviours.Count; i++, componentIndex++)
        {
            result.Add(SerializeComponentV2(robotBehaviours[i], filter));
        }

        return result;
    }




    static Dictionary<Type, ClassInfo> filterClasses = new Dictionary<Type, ClassInfo>();

    class ClassInfo
    {
        public Dictionary<Type, FieldInfo[]> typeFields = new Dictionary<Type, FieldInfo[]>();
        public Dictionary<Type, PropertyInfo[]> typeProps = new Dictionary<Type, PropertyInfo[]>();
    }

    public static SerializedComponent[] SerializeConfigurationV3(RobotTransform root, Type filter, bool onlyEnvironmentObjects = false)
    {

        var robotTransforms = root.GetComponentsInChildren<RobotTransform>(true);
        var robotBehaviours = root.GetComponentsInChildren<RobotBehaviour>(true);

        SerializedComponent[] result = new SerializedComponent[robotTransforms.Length + robotBehaviours.Length];

        int componentIndex = 0;

        for (int i = 0; i < robotTransforms.Length; i++, componentIndex++)
        {
            result[componentIndex] = SerializeComponentV3(robotTransforms[i], filter);
        }
        for (int i = 0; i < robotBehaviours.Length; i++, componentIndex++)
        {
            result[componentIndex] = SerializeComponentV3(robotBehaviours[i], filter);
        }


        if (filter == typeof(Realtime))
        {
            return result.Where(val => val.fields.Count > 0).ToArray();

        }
        else
        {
            return result;

        }
    }
    public static SerializedComponent SerializeComponentV3(RobotObject component, Type filter)
    {

        var result = new SerializedComponent();
        if (component.GetType() == typeof(RobotTransform))
        {
            var robotTransform = component as RobotTransform;
            result.parentId = robotTransform.parent?.Id;
        }
        else
        {
            var robotTransform = component.GetComponent<RobotTransform>();
            if (robotTransform == null)
            {
                throw new Exception($"Component needs a {nameof(RobotTransform)} attached to it!");
            }
            result.parentId = component.GetComponent<RobotTransform>().Id;
        }

        result.id = component.Id;
        result.type = component.GetType();
        result.controllable = component.Controllable;
        result.ownerId = component.OwnerId;
        result.configurable = component.Configurable;
        result.instance = component;


        if (!filterClasses.TryGetValue(filter, out ClassInfo filterClass))
        {
            filterClass = new ClassInfo();
            filterClasses.Add(filter, filterClass);
        }
        var compType = component.GetType();
        if (!filterClass.typeFields.TryGetValue(compType, out var typeFields))
        {
            typeFields = compType.GetFields().Where(val => val.GetCustomAttribute(filter) != null).Where(val => val.GetCustomAttribute<Realtime>().level != Realtime.RealtimeLevel.OnChange).ToArray();
            filterClass.typeFields.Add(compType, typeFields);
        }
        if (!filterClass.typeProps.TryGetValue(compType, out var typeProperties))
        {
            typeProperties = compType.GetProperties().Where(val => val.GetCustomAttribute(filter) != null).Where(val => val.GetCustomAttribute<Realtime>().level != Realtime.RealtimeLevel.OnChange).ToArray();
            filterClass.typeProps.Add(compType, typeProperties);
        }


        //var typeFields = component.GetType().GetFields().Where(val => val.GetCustomAttribute(filter) != null).ToArray();
        //if (filter == typeof(Realtime)) {
        //    typeFields = typeFields.Where(val => val.GetCustomAttribute<Realtime>().level != Realtime.RealtimeLevel.OnChange).ToArray();
        //}
        for (int i = 0; i < typeFields.Length; i++)
        {
            var field = typeFields[i];
            result.fields.Add(new SerializedField(field.Name, field.GetValue(component), field.FieldType));
        }

        //var typeProperties = component.GetType().GetProperties().Where(val => val.GetCustomAttribute(filter) != null).ToArray();
        //if (filter == typeof(Realtime)) {
        //    typeProperties = typeProperties.Where(val => val.GetCustomAttribute<Realtime>().level != Realtime.RealtimeLevel.OnChange).ToArray();
        //}
        for (int i = 0; i < typeProperties.Length; i++)
        {
            var property = typeProperties[i];
            result.fields.Add(new SerializedField(property.Name, property.GetValue(component), property.PropertyType));
        }




        return result;
    }

    public static SerializedComponent SerializeComponentV2(RobotObject component, Type filter)
    {

        var result = new SerializedComponent();
        if (component.GetType() == typeof(RobotTransform))
        {
            var robotTransform = component as RobotTransform;
            result.parentId = robotTransform.parent?.Id;
        }
        else
        {
            var robotTransform = component.GetComponent<RobotTransform>();
            if (robotTransform == null)
            {
                throw new Exception($"Component needs a {nameof(RobotTransform)} attached to it!");
            }
            result.parentId = component.GetComponent<RobotTransform>().Id;
        }

        result.id = component.Id;
        result.type = component.GetType();
        result.controllable = component.Controllable;
        result.ownerId = component.OwnerId;
        result.configurable = component.Configurable;
        result.instance = component;


        var typeFields = component.GetType().GetFields().Where(val => val.GetCustomAttribute(filter) != null).ToArray();
        if (filter == typeof(Realtime))
        {
            typeFields = typeFields.Where(val => val.GetCustomAttribute<Realtime>().level != Realtime.RealtimeLevel.OnChange).ToArray();
        }
        for (int i = 0; i < typeFields.Length; i++)
        {
            var field = typeFields[i];
            result.fields.Add(new SerializedField(field.Name, field.GetValue(component), field.FieldType));
        }

        var typeProperties = component.GetType().GetProperties().Where(val => val.GetCustomAttribute(filter) != null).ToArray();
        if (filter == typeof(Realtime))
        {
            typeProperties = typeProperties.Where(val => val.GetCustomAttribute<Realtime>().level != Realtime.RealtimeLevel.OnChange).ToArray();
        }
        for (int i = 0; i < typeProperties.Length; i++)
        {
            var property = typeProperties[i];
            result.fields.Add(new SerializedField(property.Name, property.GetValue(component), property.PropertyType));
        }




        return result;
    }



    public static string ToJson(SerializedComponent[] components, Type filter)
    {

        using (System.IO.TextWriter twriter = new System.IO.StringWriter())
        {
            using (JsonTextWriter writer = new JsonTextWriter(twriter))
            {
                writer.WriteStartObject();
                writer.WritePropertyName("components");
                writer.WriteStartArray();
                for (int i = 0; i < components.Length; i++)
                {
                    components[i].ToJson(writer, filter);

                }
                writer.WriteEndArray();
                writer.WriteEndObject();
            }
            return twriter.ToString();
        }

    }



    public static List<SerializedComponent> DeserializeConfigurationV2(string s)
    {
        List<SerializedComponent> serializedComponents = new List<SerializedComponent>();
        using (System.IO.TextReader treader = new System.IO.StringReader(s))
        {
            using (JsonTextReader reader = new JsonTextReader(treader))
            {
                reader.Read();
                if (reader.TokenType != JsonToken.StartObject) { throw new Exception("Expected StartObject"); }
                reader.Read();
                SerializationUtility.ReadArray("components", reader, delegate ()
                {
                    serializedComponents.Add(DeserializeComponentV2(reader));
                    reader.Read();
                });

                if (reader.TokenType != JsonToken.EndObject) { throw new Exception("Expected EndObject"); }
                reader.Read();

                return serializedComponents;
            }
        }
    }

    public static SerializedComponent DeserializeComponentV2(string json)
    {
        using (System.IO.TextReader treader = new System.IO.StringReader(json))
        {
            using (JsonTextReader reader = new JsonTextReader(treader))
            {
                reader.Read();
                return DeserializeComponentV2(reader);
            }
        }
    }

    public static SerializedComponent DeserializeComponentV2(JsonReader reader)
    {
        if (reader.TokenType != JsonToken.StartObject)
        {
            throw new Exception("Expected StartObject got " + reader.TokenType);
        }
        reader.Read();
        SerializedComponent result = new SerializedComponent();

        while (reader.TokenType != JsonToken.EndObject && reader.TokenType != JsonToken.None)
        {
            string fieldName = reader.Value as string;
            reader.Read();
            switch (fieldName)
            {
                case "type":
                    result.type = SerializationUtility.FindType(reader.Value as string);// typeof(RobotComponent).Assembly.GetType(reader.Value as string);
                    if (result.type == null)
                    {
                        Debug.LogError($"could not find type '{reader.Value as string}'");
                    }
                    break;
                case "ownerId":
                    result.ownerId = reader.Value as string;
                    break;
                case "id":
                    result.id = reader.Value as string;
                    break;
                case "parent":
                    result.parentId = reader.Value as string;
                    break;
                case "controllable":
                    result.controllable = (bool)reader.Value;
                    break;
                case "configurable":
                    result.configurable = (bool)reader.Value;
                    break;
                case "fields":
                    if (reader.TokenType != JsonToken.StartObject)
                    {
                        throw new Exception("Expected StartObject got " + reader.TokenType);
                    }
                    reader.Read();
                    while (reader.TokenType != JsonToken.EndObject && reader.TokenType != JsonToken.None)
                    {
                        if (reader.TokenType != JsonToken.PropertyName)
                        {
                            throw new Exception("Expected PropertyName got " + reader.TokenType);
                        }

                        var n = reader.Value as string;
                        reader.Read();
                        result.fields.Add(new SerializedField(n, reader));
                    }

                    break;
            }
            reader.Read();
        }

        return result;
    }

    public static RobotObject InstantiateConfigurationV2(List<SerializedComponent> serializedComponents, Dictionary<string, RobotObject> referenceLookup, bool onlyOverrideFields = false)
    {

        if (serializedComponents.Count == 0)
        {
            return null;
        }

        List<SerializedComponent> transforms = new List<SerializedComponent>();
        List<SerializedComponent> components = new List<SerializedComponent>();

        for (int i = 0; i < serializedComponents.Count; i++)
        {
            var current = serializedComponents[i];
            if (current.type == typeof(RobotTransform))
            {
                transforms.Add(current);
            }
            else
            {
                components.Add(current);
            }
        }

        for (int i = 0; i < transforms.Count; i++)
        {
            transforms[i].InstantiateV2(referenceLookup, onlyOverrideFields);
        }
        for (int i = 0; i < transforms.Count; i++)
        {
            transforms[i].UnpackParent(referenceLookup);
        }
        for (int i = 0; i < components.Count; i++)
        {
            components[i].InstantiateV2(referenceLookup, onlyOverrideFields);
        }
        for (int i = 0; i < components.Count; i++)
        {
            components[i].UnpackParent(referenceLookup);
        }
        for (int i = 0; i < serializedComponents.Count; i++)
        {
            serializedComponents[i].UnpackFieldsV2(referenceLookup);
        }

        return serializedComponents[0].instance;
    }



    //public static string SerializeConfiguration(Transform configuration, Type filter, out SerializedTransform serializedConfiguration, bool onlyEnvironmentObjects = false) {
    //    serializedConfiguration = new SerializedTransform(configuration, filter, onlyEnvironmentObjects);
    //
    //    using (System.IO.TextWriter twriter = new System.IO.StringWriter()) {
    //        using (JsonTextWriter writer = new JsonTextWriter(twriter)) {
    //            serializedConfiguration.Write(writer, filter);
    //        }
    //        return twriter.ToString();
    //    }
    //}




}

public static class SerializationUtility
{

    public static Dictionary<string, Type> typemap = new Dictionary<string, Type>();
    public static Type FindType(string name)
    {
        if (!typemap.TryGetValue(name, out Type type))
        {
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                type = assemblies[i].GetType(name);
                if (type != null)
                {
                    typemap.Add(name, type);
                    break;
                }
            }
        }
        return type;
    }


    public static void ReadPropertyName(string name, JsonTextReader reader)
    {
        if (reader.TokenType != JsonToken.PropertyName) { throw new Exception("Expected PropertyName"); }
        if ((string)reader.Value != name) { throw new Exception($"Expected '{name}'"); }
        reader.Read();
    }
    public static bool TryReadReadPropertyName(string name, JsonTextReader reader)
    {
        if (reader.TokenType != JsonToken.PropertyName) { throw new Exception("Expected PropertyName"); }
        if ((string)reader.Value == name)
        {
            return true;
        }
        else
        {
            return false;
        }
    }

    public static T ReadProperty<T>(string name, JsonTextReader reader)
    {
        if (reader.TokenType != JsonToken.PropertyName) { throw new Exception("Expected PropertyName"); }
        if ((string)reader.Value != name) { throw new Exception($"Expected '{name}'"); }
        reader.Read();
        T value;
        if (typeof(T).IsEnum)
        {
            value = (T)Enum.ToObject(typeof(T), reader.Value);
        }
        else
        {
            value = (T)reader.Value;
        }
        reader.Read();
        return value;
    }
    public static object ReadProperty(string name, Type type, JsonTextReader reader)
    {
        if (reader.TokenType != JsonToken.PropertyName) { throw new Exception("Expected PropertyName"); }
        if ((string)reader.Value != name) { throw new Exception($"Expected '{name}'"); }
        reader.Read();
        object value;
        if (type.IsEnum)
        {
            value = Enum.ToObject(type, reader.Value);
        }
        else
        {
            value = reader.Value;
        }
        reader.Read();
        return value;
    }
    public static void ReadArray(string name, JsonTextReader reader, Action foreachElement)
    {
        if (reader.TokenType != JsonToken.PropertyName) { throw new Exception("Expected PropertyName"); }
        if ((string)reader.Value != name) { throw new Exception($"Expected '{name}'"); }
        reader.Read();
        if (reader.TokenType != JsonToken.StartArray) { throw new Exception("Expected StartArray"); }
        reader.Read();
        while (reader.TokenType != JsonToken.EndArray)
        {
            foreachElement.Invoke();
        }
        reader.Read();
    }



    public static string SerializeListVector2(List<Vector2> val)
    {
        var floats = val.SelectMany(val => new float[] { val.x, val.y }).ToArray();
        var byteArray = new byte[floats.Length * 4];
        Buffer.BlockCopy(floats, 0, byteArray, 0, byteArray.Length);
        return Convert.ToBase64String(byteArray);
        StringBuilder hex = new StringBuilder(byteArray.Length * 2);
        foreach (byte b in byteArray)
            hex.AppendFormat("{0:x2}", b);
        return hex.ToString();
    }
    public static List<Vector2> DeerializeListVector2(string val)
    {

        //int NumberChars = val.Length;
        //byte[] bytes = new byte[NumberChars / 2];
        //for (int i = 0; i < NumberChars; i += 2) {
        //    bytes[i / 2] = Convert.ToByte(val.Substring(i, 2), 16);
        //}
        byte[] bytes = Convert.FromBase64String(val);

        var floatArray2 = new float[bytes.Length / 4];
        Buffer.BlockCopy(bytes, 0, floatArray2, 0, bytes.Length);
        List<Vector2> result = new List<Vector2>();
        for (int i = 0; i < floatArray2.Length; i += 2)
        {
            result.Add(new Vector2(floatArray2[i], floatArray2[i + 1]));
        }
        return result;
    }
    public static string SerializeVector3(Vector3 val)
    {
        return val.x + "|" + val.y + "|" + val.z;
    }
    public static string SerializeVector4(Vector4 val)
    {
        return val.x + "|" + val.y + "|" + val.z + "|" + val.w;
    }

    public static string SerializedTexture2D(Texture2D texture)
    {
        if (texture == null)
        {
            return "";
        }
        var byteArray = texture.EncodeToPNG();

        //int base64Length = Base64.GetMaxEncodedToUtf8Length(byteArray.Length);
        //Span<byte> base64Bytes = stackalloc byte[base64Length];
        //
        //Base64.EncodeToUtf8(byteArray, base64Bytes, out int bytesConsumed, out int bytesWritten);
        //
        //string base64String = Encoding.UTF8.GetString(base64Bytes[..bytesWritten]);
        return Convert.ToBase64String(byteArray);
    }

    public static Texture2D DeserializeTexture2D(string encoded)
    {
        if (string.IsNullOrEmpty(encoded))
        {
            return null;
        }
        //ReadOnlySpan<byte> base64Bytes = Encoding.UTF8.GetBytes(encoded);
        //
        //int decodedLength = base64Bytes.Length * 3 / 4; 
        //byte[] decodedBytes = new byte[decodedLength];
        //
        //Base64.DecodeFromUtf8(base64Bytes, decodedBytes, out int bytesConsumed, out int bytesWritten);

        byte[] decodedBytes = Convert.FromBase64String(encoded);
        Texture2D tex = new Texture2D(1, 1);
        tex.LoadImage(decodedBytes);
        return tex;
    }

    public static string SerializeMesh(Mesh mesh)
    {
        if (mesh == null)
        {
            return "";
        }
        Vector3[] verts = mesh.vertices;
        Color32[] cols = mesh.colors32;
        if (cols.Length != verts.Length)
        {
            cols = Enumerable.Repeat((Color32)Color.white, verts.Length).ToArray();
        }
        int[] tris = mesh.triangles;
        int count = verts.Length;

        var floats = verts.SelectMany(val => new float[] { val.x, val.y, val.z }).ToArray();
        var vertBytes = new byte[floats.Length * 4];
        Buffer.BlockCopy(floats, 0, vertBytes, 0, vertBytes.Length);
        var colBytes = cols.SelectMany(val => new byte[] { val.r, val.g, val.b, val.a });
        var trisBytes = new byte[tris.Length * 4];
        Buffer.BlockCopy(tris, 0, trisBytes, 0, trisBytes.Length);
        var countBytes = new byte[4];
        Buffer.BlockCopy(new int[] { count }, 0, countBytes, 0, countBytes.Length);


        var resultBytes = countBytes.Concat(vertBytes).Concat(colBytes).Concat(trisBytes).ToArray();

        StringBuilder hex = new StringBuilder(resultBytes.Length * 2);
        foreach (byte b in resultBytes)
            hex.AppendFormat("{0:x2}", b);
        return hex.ToString();
    }
    public static Mesh DeserializeMesh(string hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
        {
            return null;
        }

        int byteLength = hex.Length / 2;
        byte[] bytes = new byte[byteLength];
        for (int i = 0; i < byteLength; i++)
        {
            bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
        }

        int offset = 0;

        // Read vertex count
        int count = BitConverter.ToInt32(bytes, offset);
        offset += 4;

        // Read vertices
        int vertFloatCount = count * 3;
        float[] vertFloats = new float[vertFloatCount];
        Buffer.BlockCopy(bytes, offset, vertFloats, 0, vertFloatCount * 4);
        offset += vertFloatCount * 4;

        Vector3[] vertices = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            vertices[i] = new Vector3(
                vertFloats[i * 3],
                vertFloats[i * 3 + 1],
                vertFloats[i * 3 + 2]
            );
        }

        // Read colors (4 bytes per color)
        Color32[] colors = new Color32[count];
        for (int i = 0; i < count; i++)
        {
            colors[i] = new Color32(
                bytes[offset++],
                bytes[offset++],
                bytes[offset++],
                bytes[offset++]
            );
        }

        // Read triangles (remaining bytes, 4 bytes per int)
        int triCount = (bytes.Length - offset) / 4;
        int[] triangles = new int[triCount];
        Buffer.BlockCopy(bytes, offset, triangles, 0, triCount * 4);

        Mesh mesh = new Mesh();
        mesh.vertices = vertices;
        mesh.colors32 = colors;
        mesh.triangles = triangles;

        return mesh;
    }



    public static string SerializeRect(Rect val)
    {
        return val.x + "|" + val.y + "|" + val.width + "|" + val.height;
    }
    public static string SerializeQuaternion(Quaternion val)
    {
        return val.x + "|" + val.y + "|" + val.z + "|" + val.w;
    }
    public static Vector3 ParseVector3(string val)
    {
        float[] values = val.Split("|").Select(val => float.Parse(val)).ToArray();
        return new Vector3(values[0], values[1], values[2]);
    }
    public static Vector4 ParseVector4(string val)
    {
        float[] values = val.Split("|").Select(val => float.Parse(val)).ToArray();
        return new Vector4(values[0], values[1], values[2], values[3]);
    }
    public static Rect ParseRect(string val)
    {
        float[] values = val.Split("|").Select(val => float.Parse(val)).ToArray();
        return new Rect(values[0], values[1], values[2], values[3]);
    }
    public static Quaternion ParseQuaternion(string val)
    {
        float[] values = val.Split("|").Select(val => float.Parse(val)).ToArray();
        return new Quaternion(values[0], values[1], values[2], values[3]);
    }


}