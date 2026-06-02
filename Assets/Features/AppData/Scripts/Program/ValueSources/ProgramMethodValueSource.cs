using System;
using System.Reflection;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;

namespace TruOS.Features.AppData
{
    public class ProgramMethodValueSource : IProgramValueSource
    {
        public ProgramExportedMethod Method { get; }
        public string DisplayName => Method.Name + "()";
        public Type ValueType { get; }

        public ProgramMethodValueSource(ProgramExportedMethod method)
        {
            Method = method ?? throw new ArgumentNullException(nameof(method));
            ValueType = UnwrapAsyncReturnType(method.ReturnType);
        }

        public async UniTask<object> Resolve(ProgramExecutionContext context)
        {
            var args = BuildDefaultArgs();
            var returnObj = Method.MethodInfo.Invoke(Method.Target, args);
            return await ExtractValue(Method.ReturnType, returnObj);
        }

        public static bool HasReturnValue(ProgramExportedMethod method)
        {
            var rt = method.ReturnType;
            if (rt == typeof(void) || rt == typeof(UniTask) || rt == typeof(Task))
                return false;
            return true;
        }

        public static Type UnwrapAsyncReturnType(Type returnType)
        {
            if (returnType.IsGenericType)
            {
                var def = returnType.GetGenericTypeDefinition();
                if (def == typeof(UniTask<>) || def == typeof(Task<>))
                    return returnType.GetGenericArguments()[0];
            }
            return returnType;
        }

        private object[] BuildDefaultArgs()
        {
            var parameters = Method.Parameters;
            if (parameters.Length == 0) return Array.Empty<object>();
            var args = new object[parameters.Length];
            for (int i = 0; i < parameters.Length; i++)
            {
                var pType = parameters[i].ParameterType;
                args[i] = pType.IsValueType ? Activator.CreateInstance(pType) : null;
            }
            return args;
        }

        private static async UniTask<object> ExtractValue(Type returnType, object returnObj)
        {
            if (returnObj == null)
                return null;

            if (returnObj is Task task)
            {
                await task;
                var resultProp = returnType.GetProperty("Result");
                return resultProp?.GetValue(task);
            }

            if (returnType.IsGenericType
                && returnType.GetGenericTypeDefinition() == typeof(UniTask<>))
            {
                var asTaskMethod = returnType.GetMethod("AsTask");
                if (asTaskMethod != null)
                {
                    var taskObj = (Task)asTaskMethod.Invoke(returnObj, null);
                    await taskObj;
                    var resultProp = taskObj.GetType().GetProperty("Result");
                    return resultProp?.GetValue(taskObj);
                }
            }

            return returnObj;
        }
    }
}
