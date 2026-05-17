using System;
using System.Collections.Generic;

namespace TruOS.Features.AppData
{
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
}
