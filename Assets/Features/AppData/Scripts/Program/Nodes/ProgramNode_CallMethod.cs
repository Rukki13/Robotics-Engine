using System;
using System.Reflection;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using TruOS.Features.Utilities.Logging;

namespace TruOS.Features.AppData
{
    public class ProgramNode_CallMethod : ProgramNode
    {
        public ProgramExportedMethod ExportedMethod { get; private set; }
        public object[] Arguments { get; set; } = Array.Empty<object>();
        public ProgramNode NextNode { get; set; }

        public ProgramNode_CallMethod(ProgramExportedMethod exportedMethod) : base()
        {
            ExportedMethod = exportedMethod;
            BuildDefaultArguments();
        }

        protected override async UniTask<ExecutionResult> OnExecute(ProgramExecutionContext context)
        {
            if (ExportedMethod == null)
            {
                CurrentState = State.Failed;
                return new ExecutionResult(false, null, "Method is not set");
            }

            CurrentState = State.Running;
            try
            {
                MyLogger<ProgramNode_CallMethod>.StaticLog(
                    $"Invoking method: {ExportedMethod.Name} with arguments: {string.Join(", ", Arguments)}"
                );
                var returnObj = ExportedMethod.MethodInfo.Invoke(ExportedMethod.Target, Arguments);
                await AwaitIfAsync(ExportedMethod.MethodInfo.ReturnType, returnObj);
                CancellationToken.ThrowIfCancellationRequested();
                CurrentState = State.Completed;
                return new ExecutionResult(true, NextNode);
            }
            catch (TargetInvocationException ex) when (ex.InnerException is OperationCanceledException oce)
            {
                throw oce;
            }
            catch (TargetInvocationException ex)
            {
                CurrentState = State.Failed;
                return new ExecutionResult(false, null, ex.InnerException?.Message ?? ex.Message);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                CurrentState = State.Failed;
                return new ExecutionResult(false, null, ex.Message);
            }
        }

        private void BuildDefaultArguments()
        {
            ParameterInfo[] parameters = ExportedMethod.Parameters;
            if (parameters.Length == 0)
                Arguments = Array.Empty<object>();

            Arguments = new object[parameters.Length];
            for (int i = 0; i < parameters.Length; i++)
            {
                var pType = parameters[i].ParameterType;
                Arguments[i] = pType.IsValueType ? Activator.CreateInstance(pType) : null;
            }
        }

        private static UniTask AwaitIfAsync(Type returnType, object returnObj)
        {
            if (returnObj == null || returnType == typeof(void))
                return UniTask.CompletedTask;

            if (returnObj is UniTask uniTask)
                return uniTask;

            if (returnObj is Task sysTask)
            {
                MyLogger<ProgramNode_CallMethod>.StaticLog($"Awaiting system Task returned by method. Task Status: {sysTask.Status}");
                return sysTask.AsUniTask();
            }

            if (returnType.IsGenericType)
            {
                var genericDef = returnType.GetGenericTypeDefinition();
                if (genericDef == typeof(UniTask<>) || genericDef == typeof(Task<>))
                {
                    var asTaskMethod = returnType.GetMethod("AsTask");
                    if (asTaskMethod != null)
                    {
                        var task = (Task)asTaskMethod.Invoke(returnObj, null);
                        return task.AsUniTask();
                    }
                }
            }

            return UniTask.CompletedTask;
        }
    }
}
