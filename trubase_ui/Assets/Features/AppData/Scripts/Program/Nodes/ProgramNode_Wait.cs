using System;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;

namespace TruOS.Features.AppData
{
    public class ProgramNode_Wait : ProgramNode
    {
        public float DurationSeconds { get; set; }
        public ProgramNode NextNode { get; set; }

        public override async UniTask<ExecutionResult> Execute()
        {
            _cts = new CancellationTokenSource();
            CurrentState = State.Running;
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(DurationSeconds), cancellationToken: _cts.Token);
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
}
