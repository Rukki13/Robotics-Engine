using System;
using System.Reflection;

namespace TruOS.Features.AppData
{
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

        public object Target { get; private set; }

        public ProgramExportedMethod(MethodInfo methodInfo, Access access, object target = null)
        {
            MethodInfo = methodInfo;
            Access = access;
            Target = target;
            _parameters = null;
        }
    }
}
