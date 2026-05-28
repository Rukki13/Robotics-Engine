using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace TruOS.Features.AppData
{
    [Serializable]
    public abstract class ProgramNode
    {
        public int Id { get; internal set; } = -1;
        public State CurrentState { get; protected set; } = State.NeverRan;

        protected CancellationTokenSource _cts;
        protected CancellationToken CancellationToken => _cts?.Token ?? CancellationToken.None;

        public async UniTask<ExecutionResult> Execute(ProgramExecutionContext context)
        {
            _cts?.Dispose();
            _cts = CancellationTokenSource.CreateLinkedTokenSource(context.CancellationToken);
            CurrentState = State.NeverRan;
            try
            {
                return await OnExecute(context);
            }
            catch (OperationCanceledException)
            {
                CurrentState = State.Interrupted;
                throw;
            }
        }

        protected abstract UniTask<ExecutionResult> OnExecute(ProgramExecutionContext context);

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
}
