using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;

namespace TruOS.Features.AppData
{
    public class ProgramNode_Wait : ProgramNode
    {
        public float DurationSeconds { get; set; }
        public ProgramNode NextNode { get; set; }

        protected override async UniTask<ExecutionResult> OnExecute(ProgramExecutionContext context)
        {
            CurrentState = State.Running;
            await Task.Delay(TimeSpan.FromSeconds(DurationSeconds), cancellationToken: CancellationToken);
            CurrentState = State.Completed;
            return new ExecutionResult(true, NextNode);
        }
    }
}
