using Cysharp.Threading.Tasks;
using TruOS.Features.Utilities.Logging;

namespace TruOS.Features.AppData
{
    public class ProgramNode_Log : ProgramNode
    {
        public string Message { get; set; }
        public LogType Type { get; set; }
        public ProgramNode NextNode { get; set; }

        protected override UniTask<ExecutionResult> OnExecute(ProgramExecutionContext context)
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
}
