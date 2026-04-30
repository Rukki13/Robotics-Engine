namespace TruOS.Shared.Features.AppData
{
    public class ProgramGraph
    {
        public readonly List<ProgramNode> Nodes = new();
        public State CurrentState { get; private set; } = State.Idle;
        private int _currentIndex = -1;
        public ProgramNode.ExecutionResult LatestExecutionResult { get; private set; }

        public ProgramGraph()
        {
        }

        public async UniTask PauseExecution()
        {
            if (CurrentState != State.Running)
            {
                return;
            }

            SetState_Paused();
        }

        public async UniTask ResumeExecution()
        {
            if (CurrentState != State.Paused && CurrentState != State.Idle)
            {
                return;
            }

            SetState_Running(_currentIndex);
        }

        public async UniTask StartExecutionAt(int startNodeIndex)
        {
            if (CurrentState != State.Paused && CurrentState != State.Idle)
            {
                return;
            }

            SetState_Running(startNodeIndex);
        }

        private void SetState_Paused()
        {
            SetState(State.Paused);
        }

        private void SetState_Failed(ProgramNode.ExecutionResult result)
        {
            LatestExecutionResult = result;
            SetState(State.Failed);
        }

        private void SetState_Completed()
        {
            _currentIndex = -1;
            SetState(State.Completed);
        }

        private async void SetState_Running(int startNodeIndex)
        {
            SetState(State.Running);
            await ExecuteNodes(startNodeIndex);
            SetState_Completed();
        }

        private async void ExecuteNodes(int startNodeIndex)
        {
            _currentIndex = startNodeIndex;
            while (_currentIndex < Nodes.Count && _currentIndex >= 0)
            {
                LatestExecutionResult = await Nodes[_currentIndex].Execute();
                if (!LatestExecutionResult.Success)
                {
                    SetState_Failed(LatestExecutionResult);
                    break;
                }
                if (LatestExecutionResult.NextNode == null)
                {
                    _currentIndex++;
                }
                else
                {
                    _currentIndex = LatestExecutionResult.NextNode.Index;
                }
            }
        }

        private void SetState(State state)
        {
            CurrentState = state;
        }

        public enum State
        {
            Idle,
            /// <summary> The program is currently running. </summary>
            Running,
            /// <summary>  Execution completed successfully. The program has reached the end of its logic and is in a valid final state. </summary>
            Completed,
            /// <summary> Execution was paused (e.g. by user pausing or stopping the program), but the program is still in a valid state and can be resumed or restarted. </summary>
            Paused,
            /// <summary> An error occurred during execution, and the program cannot continue. </summary>
            Failed
        }
    }

    [System.Serializable]
    public abstract class ProgramNode
    {
        public int Index { get; private set; }
        public State CurrentState { get; protected set; } = State.NeverRan;

        public ProgramNode(int id)
        {
            Index = id;
        }

        /// <summary>
        /// Executes the logic of this node.
        /// </summary>
        public abstract UniTask<ExecutionResult> Execute();
        /// <summary>
        /// Stops the execution of this node.
        /// </summary>
        public abstract void Interrupt();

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