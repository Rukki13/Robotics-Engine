using System;

namespace TruOS.Features.AppData
{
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
}
