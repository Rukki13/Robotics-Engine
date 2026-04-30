using System;
using System.Collections.Generic;
using System.Reflection;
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
        private ProgramGraph _programPage;
        #endregion

        #region Public Properties
        public ReadOnlyReactiveProperty<ProgramState> State => _state;
        public ReadOnlyReactiveProperty<IReadOnlyList<ProgramExportedComponent>> Components => _components;
        #endregion

        #region Public Events
        public UnityAction<ProgramState> OnProgramStateRequested;
        public UnityAction<ProgramGraph> OnProgramFieldAdded;
        public UnityAction<ProgramGraph> OnProgramFieldRemoved;
        public UnityAction<ProgramGraph> OnProgramFieldUpdated;
        #endregion

        #region Extension
        protected override UniTask OnInitializeAsync()
        {
            _state.Value = ProgramState.Stopped;
            _programPage = new ProgramGraph();
            return UniTask.CompletedTask;
        }

        protected override void OnCleanup()
        {
            _components.Dispose();
            _state.Dispose();
            _programPage = null;
            // Events
            OnProgramStateRequested = null;
            OnProgramFieldAdded = null;
            OnProgramFieldRemoved = null;
            OnProgramFieldUpdated = null;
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
