using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;

namespace TruOS.Shared.Features.AppData
{
    public enum ProgramState
    {
        Playing,
        Paused,
        Stopped
    }

    public class Program : AppPersistentDataExtension<Program>
    {
        public ProgramState State { get; private set; } = ProgramState.Stopped;

        private UnityAction<ProgramState> _onStateChanged;
        private UnityAction<ProgramState> _onStateRequested;

        protected override void SetStaticReference() => AppPersistentData.program = this;
        protected override void ClearStaticReference() => AppPersistentData.program = null;

        protected override UniTask OnInitializeAsync()
        {
            State = ProgramState.Stopped;
            return UniTask.CompletedTask;
        }

        protected override void OnCleanup()
        {
            _onStateChanged = null;
            _onStateRequested = null;
        }

        public void RequestState(ProgramState newState)
        {
            AssertInitialized();
            _onStateRequested?.Invoke(newState);
        }

        public void SetState(ProgramState newState)
        {
            AssertInitialized();
            State = newState;
            _onStateChanged?.Invoke(newState);
        }

        public void SubscribeOnStateRequested(UnityAction<ProgramState> callback)
        {
            _onStateRequested += callback;
        }

        public void UnsubscribeOnStateRequested(UnityAction<ProgramState> callback)
        {
            _onStateRequested -= callback;
        }

        public void SubscribeOnStateChanged(UnityAction<ProgramState> callback)
        {
            _onStateChanged += callback;
            callback.Invoke(State);
        }

        public void UnsubscribeOnStateChanged(UnityAction<ProgramState> callback)
        {
            _onStateChanged -= callback;
        }
    }
    
    // Static reference on AppPersistentData
    public partial class AppPersistentData : MonoBehaviour
    {
        public static Program program;
    }
}
