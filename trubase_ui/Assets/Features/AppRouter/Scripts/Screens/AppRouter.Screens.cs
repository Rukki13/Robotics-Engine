using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using TruOS.Shared.Utilities.Logging;

namespace TruOS.TrubaseUI.Features.AppRouters
{
    /// <summary>
    /// AppRouter partial: screen registration and lifecycle.
    /// Hooks into the state machine's transition hook to manage screen enter/exit.
    /// </summary>
    public partial class AppRouter
    {
        #region Private Fields

        private static readonly Dictionary<string, IScreen> _registeredScreens = new();

        #endregion

        #region Public Methods

        /// <summary>
        /// Registers a screen for a route. Only one IScreen per route.
        /// Returns IDisposable for cleanup in OnDisable.
        /// If the route is not currently active, calls OnScreenExit(isInitialHide: true) immediately.
        /// </summary>
        public static IDisposable RegisterScreen(Route route, IScreen screen)
        {
            var path = route.FullPath;
            if (_registeredScreens.ContainsKey(path))
            {
                MyLogger<AppRouter>.StaticLogError(
                    $"Screen already registered for route '{path}'. Only one IScreen per route.");
                return new DisposableAction(() => { });
            }

            _registeredScreens[path] = screen;

            // If route is not currently active, hide the screen immediately
            if (_stateMachine == null || !_stateMachine.IsActive(route))
                screen.OnScreenExit(default, isInitialHide: true).Forget();

            return new DisposableAction(() => _registeredScreens.Remove(path));
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Wires the screen extension into the state machine's transition hook.
        /// Called during AppRouter initialization.
        /// </summary>
        private static void InitializeScreenExtension()
        {
            _stateMachine.AddTransitionHook(HandleTransition);
        }

        private static async UniTask HandleTransition(RouteTransitionContext ctx, CancellationToken ct)
        {
            // Exit screens: iterate exiting routes
            foreach (var route in ctx.Exiting)
            {
                if (_registeredScreens.TryGetValue(route.FullPath, out var screen))
                    await screen.OnScreenExit(ct);
            }

            // Enter screens: iterate entering routes
            foreach (var entry in ctx.Entering)
            {
                if (_registeredScreens.TryGetValue(entry.Route.FullPath, out var screen))
                {
                    screen.ReceivePayload(entry.Payload);

                    if (ctx.IsPop)
                        await ((IScreen)screen).OnScreenResume(ct);
                    else
                        await screen.OnScreenEnter(ct);
                }
            }
        }

        private static void ResetScreenStatics()
        {
            _registeredScreens.Clear();
        }

        #endregion
    }
}
