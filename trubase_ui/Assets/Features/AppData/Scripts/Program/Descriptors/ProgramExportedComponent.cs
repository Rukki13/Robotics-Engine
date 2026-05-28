using System;
using System.Collections.Generic;
using UnityEngine;

namespace TruOS.Features.AppData
{
    public class ProgramExportedComponent
    {
        private static readonly IReadOnlyList<ProgramExportedField> EmptyFields = Array.Empty<ProgramExportedField>();
        private static readonly IReadOnlyList<ProgramExportedMethod> EmptyMethods = Array.Empty<ProgramExportedMethod>();

        public RobotBehaviour RobotBehaviour;
        public string Name => RobotBehaviour.Name;
        public Type Type { get; }
        public IReadOnlyList<ProgramExportedField> Fields { get; }
        public IReadOnlyList<ProgramExportedMethod> Methods { get; }

        public ProgramExportedComponent(
            RobotBehaviour robotBehaviour,
            Type type,
            IReadOnlyList<ProgramExportedField> fields,
            IReadOnlyList<ProgramExportedMethod> methods)
        {
            RobotBehaviour = robotBehaviour;
            Type = type;
            Fields = fields ?? EmptyFields;
            Methods = methods ?? EmptyMethods;
        }
    }
}
