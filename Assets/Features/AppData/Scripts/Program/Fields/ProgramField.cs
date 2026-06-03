using System;
using TruOS.Features.Utilities.Logging;

namespace TruOS.Features.AppData
{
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
}
