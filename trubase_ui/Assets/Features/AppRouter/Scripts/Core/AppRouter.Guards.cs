using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace TruOS.TrubaseUI.Features.AppRouters
{
    /// <summary>
    /// AppRouter partial: guard management.
    /// </summary>
    public partial class AppRouter
    {
        #region Public Methods

        /// <summary>Adds a global guard that runs on every navigation. Returns IDisposable.</summary>
        public static IDisposable AddGlobalGuard(Func<Route, CancellationToken, UniTask<GuardResult>> guard)
        {
            if (!EnsureInitialized()) return new DisposableAction(() => { });
            return _stateMachine.AddGlobalGuard(guard);
        }

        /// <summary>Adds an enter guard for a specific typed route. Returns IDisposable.</summary>
        public static IDisposable AddGuard<TPayload>(Route<TPayload> route, Func<TPayload, CancellationToken, UniTask<GuardResult>> guard)
            where TPayload : struct, IRoutePayload
        {
            if (!EnsureInitialized()) return new DisposableAction(() => { });
            return _stateMachine.AddGuard(route, guard);
        }

        /// <summary>
        /// Adds a runtime-scoped exit guard. Returns IDisposable for removal.
        /// Typically added in OnScreenEnter, disposed in OnScreenExit.
        /// </summary>
        public static IDisposable AddExitGuard(Route route, Func<CancellationToken, UniTask<GuardResult>> guard)
        {
            if (!EnsureInitialized()) return new DisposableAction(() => { });
            return _stateMachine.AddExitGuard(route, guard);
        }

        #endregion
    }
}
