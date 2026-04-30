using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace TruOS.Shared.Features.AppData
{
    public class ProgramGraph
    {
        private readonly List<ProgramNode> _nodes = new();
        private readonly Dictionary<int, ProgramNode> _nodeMap = new();

        public IReadOnlyList<ProgramNode> Nodes => _nodes;
        public State CurrentState { get; private set; } = State.Idle;
        public ProgramNode.ExecutionResult LatestExecutionResult { get; private set; }

        private int _currentNodeIndex = -1;
        private CancellationTokenSource _cts;

        public ProgramGraph() { }

        public bool TryAddNode(ProgramNode node)
        {
            if (node == null || _nodeMap.ContainsKey(node.Index))
                return false;
            _nodes.Add(node);
            _nodeMap[node.Index] = node;
            return true;
        }

        public bool TryRemoveNode(ProgramNode node)
        {
            if (node == null || !_nodeMap.Remove(node.Index))
                return false;
            _nodes.Remove(node);
            return true;
        }

        public void ClearNodes()
        {
            _nodes.Clear();
            _nodeMap.Clear();
        }

        /// <summary>
        /// Starts execution from <paramref name="startNodeIndex"/>. Returns a task that completes when execution finishes.
        /// </summary>
        public UniTask StartExecutionAt(int startNodeIndex)
        {
            if (CurrentState != State.Idle && CurrentState != State.Completed && CurrentState != State.Failed)
                return UniTask.CompletedTask;

            return SetState_Running(startNodeIndex);
        }

        public void PauseExecution()
        {
            if (CurrentState != State.Running)
                return;

            SetState(State.Paused);
        }

        public void ResumeExecution()
        {
            if (CurrentState != State.Paused)
                return;

            SetState(State.Running);
        }

        public void StopExecution()
        {
            if (CurrentState == State.Idle)
                return;

            _cts?.Cancel();

            if (_currentNodeIndex >= 0 && _nodeMap.TryGetValue(_currentNodeIndex, out var currentNode))
                currentNode.Interrupt();

            _currentNodeIndex = -1;
            SetState(State.Idle);
        }

        private async UniTask SetState_Running(int startNodeIndex)
        {
            _cts?.Cancel();
            _cts = new CancellationTokenSource();
            SetState(State.Running);

            try
            {
                await ExecuteNodes(startNodeIndex, _cts.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (CurrentState == State.Running)
                SetState_Completed();
        }

        private async UniTask ExecuteNodes(int startNodeIndex, CancellationToken cancellationToken)
        {
            _currentNodeIndex = startNodeIndex;

            while (_nodeMap.TryGetValue(_currentNodeIndex, out var node))
            {
                cancellationToken.ThrowIfCancellationRequested();

                while (CurrentState == State.Paused)
                {
                    await UniTask.Yield();
                    cancellationToken.ThrowIfCancellationRequested();
                }

                cancellationToken.ThrowIfCancellationRequested();

                if (CurrentState != State.Running)
                    return;

                LatestExecutionResult = await node.Execute();

                if (!LatestExecutionResult.Success)
                {
                    SetState_Failed(LatestExecutionResult);
                    return;
                }

                _currentNodeIndex = LatestExecutionResult.NextNode == null
                    ? _currentNodeIndex + 1
                    : LatestExecutionResult.NextNode.Index;
            }
        }

        private void SetState_Failed(ProgramNode.ExecutionResult result)
        {
            LatestExecutionResult = result;
            SetState(State.Failed);
        }

        private void SetState_Completed()
        {
            _currentNodeIndex = -1;
            SetState(State.Completed);
        }

        private void SetState(State state)
        {
            CurrentState = state;
        }

        public enum State
        {
            Idle,
            /// <summary>The program is currently running.</summary>
            Running,
            /// <summary>Execution completed successfully. Reached the end of the graph.</summary>
            Completed,
            /// <summary>Execution paused; can be resumed.</summary>
            Paused,
            /// <summary>An error occurred; execution cannot continue.</summary>
            Failed
        }
    }
}
