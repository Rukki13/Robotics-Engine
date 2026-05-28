using System;
using Cysharp.Threading.Tasks;

namespace TruOS.Features.AppData
{
    public class ProgramNode_AssignField : ProgramNode
    {
        public IProgramField Field { get; set; }
        public object Value { get; set; }
        public ProgramNode NextNode { get; set; }

        protected override UniTask<ExecutionResult> OnExecute(ProgramExecutionContext context)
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
