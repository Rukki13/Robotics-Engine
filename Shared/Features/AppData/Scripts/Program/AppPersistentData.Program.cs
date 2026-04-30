using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using R3;
using UnityEngine;
using UnityEngine.Events;

namespace TruOS.Shared.Features.AppData
{
    public class Program : AppPersistentDataExtension<Program>
    {
        private static readonly IReadOnlyList<ProgramExportedComponent> EmptyComponents = Array.Empty<ProgramExportedComponent>();

        #region Private Fields
        private readonly ReactiveProperty<ProgramState> _state = new(ProgramState.Stopped);
        private readonly ReactiveProperty<IReadOnlyList<ProgramExportedComponent>> _components = new(EmptyComponents);
        private ProgramGraph _graph;
        #endregion

        #region Public Properties
        public ReadOnlyReactiveProperty<ProgramState> State => _state;
        public ReadOnlyReactiveProperty<IReadOnlyList<ProgramExportedComponent>> Components => _components;
        public ProgramGraph Graph => _graph;
        #endregion

        #region Public Events
        public UnityAction<ProgramState> OnProgramStateRequested;
        public UnityAction<ProgramNode> OnNodeAdded;
        public UnityAction<ProgramNode> OnNodeRemoved;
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
            _components.Dispose();
            _state.Dispose();
            OnProgramStateRequested = null;
            OnNodeAdded = null;
            OnNodeRemoved = null;
        }
        #endregion

        public void SetAvailableComponents(IReadOnlyList<ProgramExportedComponent> components)
        {
            AssertInitialized();
            _components.Value = components ?? EmptyComponents;
        }

        public void ClearAvailableComponents()
        {
            AssertInitialized();
            _components.Value = EmptyComponents;
        }

        public bool AddNode(ProgramNode node)
        {
            AssertInitialized();
            if (!_graph.TryAddNode(node))
                return false;
            OnNodeAdded?.Invoke(node);
            return true;
        }

        public bool RemoveNode(ProgramNode node)
        {
            AssertInitialized();
            if (!_graph.TryRemoveNode(node))
                return false;
            OnNodeRemoved?.Invoke(node);
            return true;
        }

        public void ClearNodes()
        {
            AssertInitialized();
            _graph.ClearNodes();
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
