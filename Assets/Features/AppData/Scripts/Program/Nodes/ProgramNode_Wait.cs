using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using TruOS.Features.Utilities.Logging;

namespace TruOS.Features.AppData
{
    public class ProgramNode_Wait : ProgramNode
    {
        public float DurationSeconds { get; set; }
        public ProgramNode NextNode { get; set; }

        protected override async UniTask<ExecutionResult> OnExecute(ProgramExecutionContext context)
        {
            CurrentState = State.Running;
            MyLogger<ProgramNode_Wait>.StaticLog($"Waiting for {DurationSeconds} seconds...");
            await Task.Delay(TimeSpan.FromSeconds(DurationSeconds), cancellationToken: CancellationToken);
            MyLogger<ProgramNode_Wait>.StaticLog($"Finished waiting for {DurationSeconds} seconds");
            CurrentState = State.Completed;
            return new ExecutionResult(true, NextNode);
        }
    }
}
