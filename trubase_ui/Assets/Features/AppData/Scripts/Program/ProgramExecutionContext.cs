using System.Threading;
using Cysharp.Threading.Tasks;
using R3;

namespace TruOS.Features.AppData
{
    public class ProgramExecutionContext
    {
        private readonly CancellationTokenSource _cts = new();
        private readonly ReactiveProperty<bool> _paused = new(false);
        private int _activeGraphCount;

        public CancellationToken CancellationToken => _cts.Token;
        public ReadOnlyReactiveProperty<bool> IsPaused => _paused;
        public bool IsCancelled => _cts.IsCancellationRequested;
        public int ActiveGraphCount => _activeGraphCount;

        public void Pause() => _paused.Value = true;
        public void Resume() => _paused.Value = false;
        public void Cancel() => _cts.Cancel();

        internal void IncrementActiveGraphs() => Interlocked.Increment(ref _activeGraphCount);
        internal void DecrementActiveGraphs() => Interlocked.Decrement(ref _activeGraphCount);

        public async UniTask WaitWhilePaused()
        {
            while (_paused.Value && !_cts.IsCancellationRequested)
            {
                await UniTask.Yield();
                _cts.Token.ThrowIfCancellationRequested();
            }
        }

        public void Dispose()
        {
            _cts.Dispose();
            _paused.Dispose();
        }
    }
}
