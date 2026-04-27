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
        private static readonly IReadOnlyList<ProgramVariableReference> EmptyVariables = Array.Empty<ProgramVariableReference>();
        private static readonly IReadOnlyList<ProgramFunctionEntry> EmptyFunctions = Array.Empty<ProgramFunctionEntry>();

        #region Private Fields
        private UnityAction<ProgramState> _onStateRequested;
        private readonly ReactiveProperty<ProgramState> _state = new(ProgramState.Stopped);
        private readonly ReactiveProperty<IReadOnlyList<ProgramVariableReference>> _variables = new(EmptyVariables);
        private readonly ReactiveProperty<IReadOnlyList<ProgramFunctionEntry>> _functions = new(EmptyFunctions);
        #endregion

        #region Public Properties
        public ReadOnlyReactiveProperty<ProgramState> State => _state;
        public ReadOnlyReactiveProperty<IReadOnlyList<ProgramVariableReference>> Variables => _variables;
        public ReadOnlyReactiveProperty<IReadOnlyList<ProgramFunctionEntry>> Functions => _functions;
        #endregion

        protected override UniTask OnInitializeAsync()
        {
            _state.Value = ProgramState.Stopped;
            return UniTask.CompletedTask;
        }

        protected override void OnCleanup()
        {
            _onStateRequested = null;
            _variables.Dispose();
            _functions.Dispose();
        }

        public void SetConfiguration(
            IReadOnlyList<ProgramVariableReference> variables,
            IReadOnlyList<ProgramFunctionEntry> functions)
        {
            AssertInitialized();
            _variables.Value = variables ?? EmptyVariables;
            _functions.Value = functions ?? EmptyFunctions;
        }

        public void ClearConfiguration()
        {
            AssertInitialized();
            _variables.Value = EmptyVariables;
            _functions.Value = EmptyFunctions;
        }

        public void RequestState(ProgramState newState)
        {
            AssertInitialized();
            _onStateRequested?.Invoke(newState);
        }

        public void SetState(ProgramState newState)
        {
            AssertInitialized();
            _state.Value = newState;
        }

        public void SubscribeOnStateRequested(UnityAction<ProgramState> callback)
        {
            _onStateRequested += callback;
        }

        public void UnsubscribeOnStateRequested(UnityAction<ProgramState> callback)
        {
            _onStateRequested -= callback;
        }
    }

    // Static reference on AppPersistentData
    public partial class AppPersistentData : MonoBehaviour
    {
        [SerializeField] private Program _program;
        public static Program Program => Instance._program;
    }

    public enum ProgramState
    {
        Playing,
        Paused,
        Stopped
    }

    public class ProgramFunctionEntry
    {
        public string ComponentName { get; }
        public Type ComponentType { get; }
        public MethodInfo Method { get; }

        public ProgramFunctionEntry(string componentName, Type componentType, MethodInfo method)
        {
            ComponentName = componentName;
            ComponentType = componentType;
            Method = method;
        }
    }
}
