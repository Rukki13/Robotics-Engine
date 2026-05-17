using System;
using System.Reflection;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;

namespace TruOS.Features.AppData
{
    public class ProgramNode_CallMethod : ProgramNode
    {
        public object Target { get; set; }
        public ProgramExportedMethod Method { get; set; }
        public object[] Parameters { get; set; }
        public ProgramNode NextNode { get; set; }

        public override async UniTask<ExecutionResult> Execute()
        {
            if (Method == null)
            {
                CurrentState = State.Failed;
                return new ExecutionResult(false, null, "Method is not set");
            }

            CurrentState = State.Running;
            try
            {
                var returnObj = Method.MethodInfo.Invoke(Target, Parameters);
                await AwaitIfAsync(Method.MethodInfo.ReturnType, returnObj);
                CurrentState = State.Completed;
                return new ExecutionResult(true, NextNode);
            }
            catch (TargetInvocationException ex)
            {
                CurrentState = State.Failed;
                return new ExecutionResult(false, null, ex.InnerException?.Message ?? ex.Message);
            }
            catch (Exception ex)
            {
                CurrentState = State.Failed;
                return new ExecutionResult(false, null, ex.Message);
            }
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
