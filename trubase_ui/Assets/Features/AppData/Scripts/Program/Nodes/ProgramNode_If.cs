using System;
using Cysharp.Threading.Tasks;

namespace TruOS.Features.AppData
{
    public class ProgramNode_If : ProgramNode
    {
        public ProgramNode TrueBranch { get; set; }
        public ProgramNode FalseBranch { get; set; }
        public Func<UniTask<bool>> Condition { get; set; }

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
}
