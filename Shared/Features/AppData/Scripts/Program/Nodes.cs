using Cysharp.Threading.Tasks;

namespace TruOS.Shared.Features.AppData
{
    public class ProgramNode_If : ProgramNode
    {
        public ProgramNode TrueBranch { get; set; }
        public ProgramNode FalseBranch { get; set; }
        public Func<UniTask<bool>> Condition { get; set; }

        public override async UniTask<ExecutionResult> Execute()
        {
            bool result = await Condition();
            return new ExecutionResult(true, result ? TrueBranch : FalseBranch);
        }
    }

    public class ProgramNode_CallMethod : ProgramNode
    {
        public ProgramExportedMethod Method { get; set; }
        public object[] Parameters;

        public override async UniTask<ExecutionResult> Execute()
        {
            //bool success = await Method.Invoke(Parameters);
            return new ExecutionResult(true, null);
        }
    }
    public class ProgramNode_Wait : ProgramNode
    {
        public float DurationSeconds { get; set; }

        public override async UniTask<ExecutionResult> Execute()
        {
            await UniTask.Delay(TimeSpan.FromSeconds(DurationSeconds));
            return new ExecutionResult(true, null);
        }
    }

    public class ProgramNode_Log : ProgramNode
    {
        public string Message { get; set; }

        public override async UniTask<ExecutionResult> Execute()
        {
            Debug.Log(Message);
            return new ExecutionResult(true, null);
        }
    }

    public class ProgramNode_CallMethodAsync : ProgramNode
    {
        public ProgramNode_CallMethodAsync(int id) : base(id)
        {
        }

        public ProgramExportedMethod Method { get; set; }
        public object[] Parameters { get; set; }

        public override async UniTask<ExecutionResult> Execute()
        {
            //bool success = Method.Invoke(Parameters);
            return new ExecutionResult(true, null);
        }

        public override void Interrupt()
        {
        }
    }

    public class ProgramNode_AssignField : ProgramNode
    {
        public override UniTask<ExecutionResult> Execute()
        {
            return new();
        }

        public override void Interrupt()
        {
            throw new System.NotImplementedException();
        }
    }
}