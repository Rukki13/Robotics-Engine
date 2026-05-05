using System;
using System.Reflection;
using TruOS.Shared;
using UnityEngine;

public abstract class UIInput : MonoBehaviour
{
    public Type type;
    public IUIFieldLabel label;


    public virtual void Initialize(Type type, IUIFieldLabel label)
    {
        this.type = type;
        this.label = label;
    }


    public void AddRecursiveChangeListener(Action<string[], UIValueInput> callback)
    {
        //TODO used of realtime controll for example in io toggle. returns path (for example {"IODevice", "outputs", [0]})
    }

    public abstract object GetValue();
    public abstract void SetValue(object value);
    public virtual void SetInteractible(bool interactible) {

    }

    public virtual void ApplyValueTo(VarInfo varInfo, object target)
    {
        varInfo.SetValue(target, GetValue());
    }
    public virtual void ReadValueFrom(VarInfo varInfo, object source)
    {
        SetValue(varInfo.GetValue(source));
    }


    public void OnChange() {
        label.OnChange();
    }
}

public abstract class UIValueInput : UIInput
{
    public ValueDisplayType displayType;
    public abstract Type[] GetSupportedTypes();
}

public abstract class VarInfo
{
    public static VarInfo Create(FieldInfo fieldInfo)
    {
        return new VarFieldInfo(fieldInfo);
    }
    public static VarInfo Create(PropertyInfo propertyInfo)
    {
        return new VarPropertyInfo(propertyInfo);
    }
    public static VarInfo Create(Type type, string varName, BindingFlags bindingFlags = BindingFlags.Public | BindingFlags.Instance)
    {
        var field = type.GetField(varName, bindingFlags);
        if (field != null)
        {
            return Create(field);
        }
        else
        {
            var prop = type.GetProperty(varName, bindingFlags);
            if (prop != null)
            {
                return Create(prop);
            }
            else
            {
                return null;
            }
        }

    }

    public abstract string varName { get; }
    public abstract Type varType { get; }
    public abstract T GetCustomAttribute<T>() where T : Attribute;
    public abstract object GetValue(object obj);
    public abstract void SetValue(object obj, object value);
}

public class VarFieldInfo : VarInfo
{
    public FieldInfo fieldInfo;
    public VarFieldInfo(FieldInfo fieldInfo)
    {
        this.fieldInfo = fieldInfo;
    }
    public override string varName { get { return fieldInfo.Name; } }
    public override Type varType { get { return fieldInfo.FieldType; } }

    public override T GetCustomAttribute<T>()
    {
        return fieldInfo.GetCustomAttribute<T>();
    }

    public override object GetValue(object obj)
    {
        return fieldInfo.GetValue(obj);
    }
    public override void SetValue(object obj, object value)
    {
        fieldInfo.SetValue(obj, value);
    }
}
public class VarPropertyInfo : VarInfo
{
    public PropertyInfo propertyInfo;
    public VarPropertyInfo(PropertyInfo propertyInfo)
    {
        this.propertyInfo = propertyInfo;
    }
    public override string varName { get { return propertyInfo.Name; } }
    public override Type varType { get { return propertyInfo.PropertyType; } }
    public override T GetCustomAttribute<T>()
    {
        return propertyInfo.GetCustomAttribute<T>();
    }
    public override object GetValue(object obj)
    {
        if (propertyInfo.CanRead) {
            return propertyInfo.GetValue(obj);
        } else {
            if (propertyInfo.PropertyType.IsClass) {
                return null;
            }
            return Activator.CreateInstance(propertyInfo.PropertyType);
        }
    }
    public override void SetValue(object obj, object value)
    {
        if (propertyInfo.CanWrite) {
            propertyInfo.SetValue(obj, value);
        } 
    }
}