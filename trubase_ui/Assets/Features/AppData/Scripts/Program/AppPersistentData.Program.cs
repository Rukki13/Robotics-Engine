using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using R3;
using UnityEngine;
using UnityEngine.Events;

namespace TruOS.Features.AppData
{
    public class Program : AppPersistentDataExtension<Program>
    {
        private static readonly IReadOnlyList<ProgramExportedComponent> EmptyComponents = Array.Empty<ProgramExportedComponent>();

        #region Private Fields
        private readonly ReactiveProperty<ProgramState> _state = new(ProgramState.Stopped);
        private readonly List<ProgramExportedComponent> _components = new();
        private ProgramGraph _graph;
        #endregion

        #region Public Properties
        public ReadOnlyReactiveProperty<ProgramState> State => _state;
        public IReadOnlyList<ProgramExportedComponent> Components => _components;
        public ProgramGraph Graph => _graph;
        #endregion

        #region Public Events
        public UnityAction<ProgramState> OnProgramStateRequested;
        public UnityAction<ProgramNode> OnNodeAdded;
        public UnityAction<ProgramNode> OnNodeRemoved;
        public UnityAction OnNodesReordered;
        public UnityAction OnNodesCleared;
        public UnityAction<IReadOnlyList<ProgramExportedComponent>> OnComponentListChanged;
        #endregion

        #region Extension
        protected override UniTask OnInitializeAsync()
        {
            _state.Value = ProgramState.Stopped;
            _graph = new ProgramGraph();
            return UniTask.CompletedTask;
        }

        protected override void OnCleanup()
        {
            _graph?.StopExecution();
            _graph = null;
            _components.Clear();
            _state.Dispose();
            OnProgramStateRequested = null;
            OnNodeAdded = null;
            OnNodeRemoved = null;
            OnNodesReordered = null;
            OnNodesCleared = null;
            OnComponentListChanged = null;
        }
        #endregion


        #region Exported Components
        public void AddToComponentList(IReadOnlyList<ProgramExportedComponent> components)
        {
            AssertInitialized();
            if (components == null)
                return;
            Debug.Log($"Adding {components?.Count ?? 0} components to program component list.");
            _components.AddRange(components);
            OnComponentListChanged?.Invoke(_components);
        }

        public void SetComponentList(IReadOnlyList<ProgramExportedComponent> components)
        {
            AssertInitialized();
            _components.Clear();
            if (components == null)
                return;
            _components.AddRange(components);
            OnComponentListChanged?.Invoke(_components);
        }

        public void RemoveFromComponentList(IReadOnlyList<ProgramExportedComponent> components)
        {
            AssertInitialized();
            if (components == null)
                return;
            foreach (var component in components)
                _components.Remove(component);
            OnComponentListChanged?.Invoke(_components);
        }

        public void ClearComponentList()
        {
            AssertInitialized();
            _components.Clear();
            OnComponentListChanged?.Invoke(_components);
        }
        #endregion

        #region Node Management
        public ProgramNode_CallMethod AddCallMethodNode(ProgramExportedMethod method)
        {
            AssertInitialized();
            var node = new ProgramNode_CallMethod { Method = method };
            if (!_graph.TryAddNode(node))
                return null;
            OnNodeAdded?.Invoke(node);
            return node;
        }

        public ProgramNode_AssignField AddAssignFieldNode(IProgramField field)
        {
            AssertInitialized();
            var node = new ProgramNode_AssignField { Field = field };
            if (!_graph.TryAddNode(node))
                return null;
            OnNodeAdded?.Invoke(node);
            return node;
        }

        public bool RemoveNode(ProgramNode node)
        {
            AssertInitialized();
            if (!_graph.TryRemoveNode(node))
                return false;
            OnNodeRemoved?.Invoke(node);
            return true;
        }
        #endregion

        public bool MoveNode(int fromIndex, int toIndex)
        {
            AssertInitialized();
            if (!_graph.TryMoveNode(fromIndex, toIndex))
                return false;
            OnNodesReordered?.Invoke();
            return true;
        }

        public void ClearNodes()
        {
            AssertInitialized();
            _graph.ClearNodes();
            OnNodesCleared?.Invoke();
        }

        /// <summary>
        /// Starts graph execution from the node with the given index. Returns when execution completes or fails.
        /// </summary>
        public UniTask Play(int startNodeIndex = 0)
        {
            AssertInitialized();
            SetState(ProgramState.Playing);
            return _graph.StartExecutionAt(startNodeIndex);
        }

        public void Pause()
        {
            AssertInitialized();
            _graph.PauseExecution();
            SetState(ProgramState.Paused);
        }

        public void Resume()
        {
            AssertInitialized();
            _graph.ResumeExecution();
            SetState(ProgramState.Playing);
        }

        public void Stop()
        {
            AssertInitialized();
            _graph.StopExecution();
            SetState(ProgramState.Stopped);
        }

        /// <summary>
        /// Fires <see cref="OnProgramStateRequested"/> so external listeners can decide whether to act on the transition.
        /// </summary>
        public void RequestState(ProgramState newState)
        {
            AssertInitialized();
            OnProgramStateRequested?.Invoke(newState);
        }

        public void SetState(ProgramState newState)
        {
            AssertInitialized();
            _state.Value = newState;
        }
    }

    // Static reference on AppPersistentData
    public partial class AppPersistentData : MonoBehaviour
    {
        [SerializeField] private Program _program;
        public static Program Program => Instance ? Instance._program : null;
    }
}
