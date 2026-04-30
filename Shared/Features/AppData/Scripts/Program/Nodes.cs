using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using TruOS.Shared.Utilities.Logging;

namespace TruOS.Shared.Features.AppData
{
    [Serializable]
    public abstract class ProgramNode
    {
        public int Index { get; private set; }
        public State CurrentState { get; protected set; } = State.NeverRan;

        protected CancellationTokenSource _cts;
        protected CancellationToken CancellationToken => _cts?.Token ?? CancellationToken.None;

        public ProgramNode(int id)
        {
            Index = id;
        }

        /// <summary>
        /// Executes the logic of this node.
        /// </summary>
        public abstract UniTask<ExecutionResult> Execute();

        /// <summary>
        /// Cancels any in-progress async work and marks the node interrupted.
        /// </summary>
        public virtual void Interrupt()
        {
            _cts?.Cancel();
            CurrentState = State.Interrupted;
        }

        public struct ExecutionResult
        {
            public ProgramNode NextNode;
            public bool Success;
            public string ErrorMessage;

            public ExecutionResult(bool success, ProgramNode nextNode, string errorMessage = null)
            {
                Success = success;
                NextNode = nextNode;
                ErrorMessage = errorMessage;
            }
        }

        public enum State
        {
            NeverRan,
            Running,
            Completed,
            Interrupted,
            Failed
        }
    }

    public class ProgramNode_If : ProgramNode
    {
        public ProgramNode TrueBranch { get; set; }
        public ProgramNode FalseBranch { get; set; }
        public Func<UniTask<bool>> Condition { get; set; }

        public ProgramNode_If(int id) : base(id) { }

        public override async UniTask<ExecutionResult> Execute()
        {
            if (Condition == null)
            {
                CurrentState = State.Failed;
                return new ExecutionResult(false, null, "Condition is not set");
            }

            CurrentState = State.Running;
            bool result = await Condition();
            CurrentState = State.Completed;
            return new ExecutionResult(true, result ? TrueBranch : FalseBranch);
        }
    }

    public class ProgramNode_CallMethod : ProgramNode
    {
        public object Target { get; set; }
        public ProgramExportedMethod Method { get; set; }
        public object[] Parameters { get; set; }
        public ProgramNode NextNode { get; set; }

        public ProgramNode_CallMethod(int id) : base(id) { }

        public override UniTask<ExecutionResult> Execute()
        {
            if (Method == null)
            {
                CurrentState = State.Failed;
                return UniTask.FromResult(new ExecutionResult(false, null, "Method is not set"));
            }

            CurrentState = State.Running;
            try
            {
                Method.MethodInfo.Invoke(Target, Parameters);
                CurrentState = State.Completed;
                return UniTask.FromResult(new ExecutionResult(true, NextNode));
            }
            catch (TargetInvocationException ex)
            {
                CurrentState = State.Failed;
                return UniTask.FromResult(new ExecutionResult(false, null, ex.InnerException?.Message ?? ex.Message));
            }
            catch (Exception ex)
            {
                CurrentState = State.Failed;
                return UniTask.FromResult(new ExecutionResult(false, null, ex.Message));
            }
        }
    }

    public class ProgramNode_CallMethodAsync : ProgramNode
    {
        public object Target { get; set; }
        public ProgramExportedMethod Method { get; set; }
        public object[] Parameters { get; set; }
        public ProgramNode NextNode { get; set; }

        public ProgramNode_CallMethodAsync(int id) : base(id) { }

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
                await AwaitReturnValue(Method.MethodInfo.ReturnType, returnObj);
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

        private static async UniTask AwaitReturnValue(Type returnType, object returnObj)
        {
            if (returnObj == null || returnType == typeof(void))
                return;

            if (returnObj is UniTask uniTask)
            {
                await uniTask;
                return;
            }

            if (returnObj is Task sysTask)
            {
                await sysTask.AsUniTask();
                return;
            }

            // Handle UniTask<T> and Task<T> via AsTask()
            if (returnType.IsGenericType)
            {
                var genericDef = returnType.GetGenericTypeDefinition();
                if (genericDef == typeof(UniTask<>) || genericDef == typeof(Task<>))
                {
                    var asTaskMethod = returnType.GetMethod("AsTask");
                    if (asTaskMethod != null)
                    {
                        var task = (Task)asTaskMethod.Invoke(returnObj, null);
                        await task.AsUniTask();
                    }
                }
            }
        }
    }

    public class ProgramNode_Wait : ProgramNode
    {
        public float DurationSeconds { get; set; }
        public ProgramNode NextNode { get; set; }

        public ProgramNode_Wait(int id) : base(id) { }

        public override async UniTask<ExecutionResult> Execute()
        {
            _cts = new CancellationTokenSource();
            CurrentState = State.Running;
            try
            {
                // await Cysharp.Threading.Tasks.UniTask.Delay(TimeSpan.FromSeconds(DurationSeconds), cancellationToken: _cts.Token);
                CurrentState = State.Completed;
                return new ExecutionResult(true, NextNode);
            }
            catch (OperationCanceledException)
            {
                return new ExecutionResult(false, null, "Wait was interrupted");
            }
        }

        public override void Interrupt()
        {
            CurrentState = State.Interrupted;
            _cts?.Cancel();
        }
    }

    public class ProgramNode_Log : ProgramNode
    {
        public string Message { get; set; }
        public LogType Type { get; set; }
        public ProgramNode NextNode { get; set; }

        public ProgramNode_Log(int id) : base(id) { }

        public override UniTask<ExecutionResult> Execute()
        {
            CurrentState = State.Running;
            switch (Type)
            {
                case LogType.Info:
                    MyLogger<ProgramNode_Log>.StaticLog(Message);
                    break;
                case LogType.Warning:
                    MyLogger<ProgramNode_Log>.StaticLogWarning(Message);
                    break;
                case LogType.Error:
                    MyLogger<ProgramNode_Log>.StaticLogError(Message);
                    break;
            }
            CurrentState = State.Completed;
            return UniTask.FromResult(new ExecutionResult(true, NextNode));
        }

        public enum LogType
        {
            Info,
            Warning,
            Error
        }
    }

    public class ProgramNode_AssignField : ProgramNode
    {
        public IProgramField Field { get; set; }
        public object Value { get; set; }
        public ProgramNode NextNode { get; set; }

        public ProgramNode_AssignField(int id) : base(id) { }

        public override UniTask<ExecutionResult> Execute()
        {
            if (Field == null)
            {
                CurrentState = State.Failed;
                return UniTask.FromResult(new ExecutionResult(false, null, "Field is not set"));
            }

            CurrentState = State.Running;
            try
            {
                Field.SetValue(Value);
                CurrentState = State.Completed;
                return UniTask.FromResult(new ExecutionResult(true, NextNode));
            }
            catch (Exception ex)
            {
                CurrentState = State.Failed;
                return UniTask.FromResult(new ExecutionResult(false, null, ex.Message));
            }
        }
    }
}
