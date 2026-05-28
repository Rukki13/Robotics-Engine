using System;
using System.Reflection;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;

namespace TruOS.Features.AppData
{
    public class ProgramNode_CallMethod : ProgramNode
    {
        public ProgramExportedMethod Method { get; set; }
        public ProgramNode NextNode { get; set; }

        protected override async UniTask<ExecutionResult> OnExecute(ProgramExecutionContext context)
        {
            if (Method == null)
            {
                CurrentState = State.Failed;
                return new ExecutionResult(false, null, "Method is not set");
            }

            CurrentState = State.Running;
            try
            {
                var args = BuildDefaultArgs();
                var returnObj = Method.MethodInfo.Invoke(Method.Target, args);
                await AwaitIfAsync(Method.MethodInfo.ReturnType, returnObj);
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

        private static UniTask AwaitIfAsync(Type returnType, object returnObj)
        {
            if (returnObj == null || returnType == typeof(void))
                return UniTask.CompletedTask;

            if (returnObj is UniTask uniTask)
                return uniTask;

            if (returnObj is Task sysTask)
                return sysTask.AsUniTask();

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
