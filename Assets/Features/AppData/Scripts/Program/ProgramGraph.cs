using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using TruOS.Features.Utilities.Logging;

namespace TruOS.Features.AppData
{
    public class ProgramGraph
    {
        private readonly List<ProgramNode> _nodes = new();
        private readonly Dictionary<int, ProgramNode> _nodeMap = new();
        private int _nextId;

        public IReadOnlyList<ProgramNode> Nodes => _nodes;
        public State CurrentState { get; private set; } = State.Idle;
        public ProgramNode.ExecutionResult LatestExecutionResult { get; private set; }

        private ProgramExecutionContext _context;

        public bool TryAddNode(ProgramNode node)
        {
            if (node == null) return false;

            node.Id = _nextId;
            _nodes.Add(node);
            _nodeMap[node.Id] = node;
            _nextId++;
            return true;
        }

        public bool TryRemoveNode(ProgramNode node)
        {
            if (node == null || !_nodeMap.Remove(node.Id))
                return false;
            _nodes.Remove(node);
            return true;
        }

        public bool TryMoveNode(int fromPosition, int toPosition)
        {
            if (fromPosition < 0 || fromPosition >= _nodes.Count) return false;
            if (toPosition < 0 || toPosition >= _nodes.Count) return false;
            if (fromPosition == toPosition) return false;

            var node = _nodes[fromPosition];
            _nodes.RemoveAt(fromPosition);
            _nodes.Insert(toPosition, node);
            return true;
        }

        public ProgramNode GetNodeById(int id)
        {
            return _nodeMap.TryGetValue(id, out var node) ? node : null;
        }

        public void ClearNodes()
        {
            _nodes.Clear();
            _nodeMap.Clear();
            _nextId = 0;
        }

        public UniTask StartExecution(ProgramExecutionContext context, int startPosition = 0)
        {
            if (CurrentState == State.Running)
                return UniTask.CompletedTask;

            MyLogger<ProgramGraph>.StaticLog($"Starting execution of program graph.");
            _context = context;
            return RunExecution(startPosition);
        }

        private async UniTask RunExecution(int startPosition)
        {
            _context.IncrementActiveGraphs();
            SetState(State.Running);
            try
            {
                await ExecuteNodes(startPosition);
            }
            catch (System.OperationCanceledException)
            {
                SetState(State.Idle);
                return;
            }
            finally
            {
                _context.DecrementActiveGraphs();
            }

            if (CurrentState == State.Running)
                SetState(State.Completed);
        }

        private async UniTask ExecuteNodes(int startPosition)
        {
            var ct = _context.CancellationToken;
            int position = startPosition;

            while (position >= 0 && position < _nodes.Count)
            {
                ct.ThrowIfCancellationRequested();
                await _context.WaitWhilePaused();
                ct.ThrowIfCancellationRequested();

                var node = _nodes[position];
                LatestExecutionResult = await node.Execute(_context);

                if (!LatestExecutionResult.Success)
                {
                    SetState(State.Failed);
                    return;
                }

                if (LatestExecutionResult.NextNode != null)
                {
                    // Jump by node ID — find its current list position
                    int jumpPos = _nodes.IndexOf(LatestExecutionResult.NextNode);
                    position = jumpPos >= 0 ? jumpPos : -1;
                }
                else
                {
                    position++;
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
            Running,
            Completed,
            Failed
        }
    }
}
