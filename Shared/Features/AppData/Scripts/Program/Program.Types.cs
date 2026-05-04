using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using R3;
using TruOS.Shared.Utilities.Logging;
using UnityEngine;
using UnityEngine.Events;

namespace TruOS.Shared.Features.AppData
{
    public enum ProgramState
    {
        Playing,
        Paused,
        Stopped
    }

    public class ProgramExportedComponent
    {
        private static readonly IReadOnlyList<ProgramExportedField> EmptyFields = Array.Empty<ProgramExportedField>();
        private static readonly IReadOnlyList<ProgramExportedMethod> EmptyMethods = Array.Empty<ProgramExportedMethod>();

        public string Name { get; }
        public Type Type { get; }
        public IReadOnlyList<ProgramExportedField> Fields { get; }
        public IReadOnlyList<ProgramExportedMethod> Methods { get; }

        public ProgramExportedComponent(
            string name,
            Type type,
            IReadOnlyList<ProgramExportedField> fields,
            IReadOnlyList<ProgramExportedMethod> methods)
        {
            Name = name;
            Type = type;
            Fields = fields ?? EmptyFields;
            Methods = methods ?? EmptyMethods;
        }
    }

    #region Program Exports
    [Serializable]
    public class ProgramExportedMethod
    {
        private static readonly ParameterInfo[] EmptyParameters = Array.Empty<ParameterInfo>();

        public Access Access { get; private set; }
        public MethodInfo MethodInfo { get; private set; }
        public string Name => MethodInfo.Name;
        public Type ReturnType => MethodInfo.ReturnType;
        public ParameterInfo[] Parameters
        {
            get
            {
                if (_parameters == null)
                {
                    _parameters = MethodInfo.GetParameters();
                    _parameters ??= EmptyParameters;
                }
                return _parameters;
            }
        }

        private ParameterInfo[] _parameters = null;

        public ProgramExportedMethod(MethodInfo methodInfo, Access access)
        {
            MethodInfo = methodInfo;
            Access = access;
            _parameters = null;
        }
    }

    [Serializable]
    public class ProgramExportedField
    {
        public FieldInfo FieldInfo { get; private set; }
        public Access Access { get; private set; }
        public string Name => FieldInfo.Name;
        public Type Type => FieldInfo.FieldType;

        public ProgramExportedField(FieldInfo fieldInfo, Access access)
        {
            FieldInfo = fieldInfo;
            Access = access;
        }
    }

    public static class ProgramFieldFactory
    {
        private static readonly ConcurrentDictionary<Type, Type> _genericTypeCache = new();

        public static IProgramField Create(ProgramExportedField exportedField, object initialVal = null)
        {
            Type fieldType = exportedField.Type;

            // Convert initialVal to proper type
            if (initialVal != null && !fieldType.IsInstanceOfType(initialVal))
            {
                try
                {
                    initialVal = ConvertValue(initialVal, fieldType);
                }
                catch (Exception ex)
                {
                    MyLogger<IProgramField>.StaticLogError($"Cannot convert value of type {initialVal.GetType()} to field type {fieldType}, will use default value. Exception: {ex.Message}");
                }
            }

            Type programFieldType = GetGenericType(fieldType);
            try
            {
                return (IProgramField)Activator.CreateInstance(programFieldType, exportedField, initialVal);
            }
            catch (Exception ex)
            {
                MyLogger<IProgramField>.StaticLogError($"Failed to create ProgramField of type {programFieldType} for field {exportedField.Name}: {ex.Message}");
                return null;
            }
        }

        public static IProgramField Create<T>(ProgramExportedField exportedField, T initialVal = default)
        {
            // Validate type match at compile time
            if (exportedField.Type != typeof(T))
            {
                MyLogger<IProgramField>.StaticLogError($"Field type mismatch for field {exportedField.Name}: Expected {exportedField.Type.Name}, got {typeof(T).Name}");
            }

            return new ProgramField<T>(exportedField, initialVal);
        }

        private static Type GetGenericType(Type fieldType)
        {
            return _genericTypeCache.GetOrAdd(fieldType,
                t => typeof(ProgramField<>).MakeGenericType(t));
        }

        private static object ConvertValue(object value, Type targetType)
        {
            if (value == null)
                return targetType.IsValueType ? Activator.CreateInstance(targetType) : null;

            if (targetType.IsInstanceOfType(value))
                return value;

            // Handle nullable types
            Type underlyingType = Nullable.GetUnderlyingType(targetType);
            if (underlyingType != null)
            {
                return Convert.ChangeType(value, underlyingType);
            }

            // Handle enums
            if (targetType.IsEnum)
            {
                return Enum.ToObject(targetType, Convert.ChangeType(value, Enum.GetUnderlyingType(targetType)));
            }

            // Handle common conversions
            try
            {
                return Convert.ChangeType(value, targetType);
            }
            catch (InvalidCastException)
            {
                // Try using TypeConverter as fallback
                var converter = System.ComponentModel.TypeDescriptor.GetConverter(targetType);
                if (converter.CanConvertFrom(value.GetType()))
                {
                    return converter.ConvertFrom(value);
                }
                throw;
            }
        }
    }

    public interface IProgramField
    {
        public ProgramExportedField ExportedField { get; }
        public void SetValue(object value);
        public object GetValue();

        public string Name => ExportedField.Name;
        public Type Type => ExportedField.Type;
        public Access Access => ExportedField.Access;

        public T GetValueOrDefault<T>(T defaultValue = default)
        {
            return TryGetValue<T>(out var value) ? value : defaultValue;
        }

        public bool TryGetValue<T>(out T value)
        {
            if (this is ProgramField<T> typedField)
            {
                value = typedField.Value;
                return true;
            }

            if (Type == typeof(T) && GetValue() is T boxedValue)
            {
                value = boxedValue;
                return true;
            }

            value = default;
            return false;
        }
    }

    public class ProgramField<T> : IProgramField
    {
        public ProgramExportedField ExportedField { get; }
        public T Value { get; private set; }

        public ProgramField(ProgramExportedField exportedField, T initialVal = default)
        {
            ExportedField = exportedField ?? throw new ArgumentNullException(nameof(exportedField));
            Value = initialVal;
        }

        public object GetValue() => Value;

        public void SetValue(object value)
        {
            if (!ExportedField.Access.Writable)
            {
                MyLogger<ProgramField<T>>.StaticLogWarning($"Attempted to set value of non-writable field {ExportedField.Name}");
                return;
            }

            if (value is T typedValue)
            {
                Value = typedValue;
            }
            else if (value == null && !typeof(T).IsValueType)
            {
                Value = default;
            }
            else
            {
                try
                {
                    Value = (T)Convert.ChangeType(value, typeof(T));
                }
                catch (Exception ex)
                {
                    throw new ArgumentException($"Cannot set value of type {value?.GetType()} to field of type {typeof(T)}", ex);
                }
            }
        }

        public override string ToString() => $"{ExportedField.Name}: {Value}";
    }
    #endregion

    #region Shared Types
    [Serializable]
    public struct Access
    {
        public bool Readable;
        public bool Writable;

        public Access(bool readable, bool writeable)
        {
            Readable = readable;
            Writable = writeable;
        }
    }
    #endregion
}
