using System;
using System.Collections.Concurrent;
using TruOS.Features.Utilities.Logging;

namespace TruOS.Features.AppData
{
    public static class ProgramFieldFactory
    {
        private static readonly ConcurrentDictionary<Type, Type> _genericTypeCache = new();

        public static IProgramField Create(ProgramExportedField exportedField, object initialVal = null)
        {
            Type fieldType = exportedField.Type;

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

            Type underlyingType = Nullable.GetUnderlyingType(targetType);
            if (underlyingType != null)
                return Convert.ChangeType(value, underlyingType);

            if (targetType.IsEnum)
                return Enum.ToObject(targetType, Convert.ChangeType(value, Enum.GetUnderlyingType(targetType)));

            try
            {
                return Convert.ChangeType(value, targetType);
            }
            catch (InvalidCastException)
            {
                var converter = System.ComponentModel.TypeDescriptor.GetConverter(targetType);
                if (converter.CanConvertFrom(value.GetType()))
                    return converter.ConvertFrom(value);
                throw;
            }
        }
    }
}
