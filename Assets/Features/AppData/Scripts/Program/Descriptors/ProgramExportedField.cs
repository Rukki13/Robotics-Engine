using System;
using System.Reflection;

namespace TruOS.Features.AppData
{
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
}
