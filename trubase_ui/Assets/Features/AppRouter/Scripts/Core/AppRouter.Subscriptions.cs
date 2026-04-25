using System;

namespace TruOS.TrubaseUI.Features.AppRouters
{
    /// <summary>
    /// AppRouter partial: subscription management and events.
    /// </summary>
    public partial class AppRouter
    {
        #region Events

        /// <summary>Fired after a successful route change.</summary>
        public static event Action<RouteContext> OnRouteChanged
        {
            add { if (_stateMachine != null) _stateMachine.OnRouteChanged += value; }
            remove { if (_stateMachine != null) _stateMachine.OnRouteChanged -= value; }
        }

        /// <summary>Fired when a guard blocks navigation.</summary>
        public static event Action<NavigationBlockContext> OnNavigationBlocked
        {
            add { if (_stateMachine != null) _stateMachine.OnNavigationBlocked += value; }
            remove { if (_stateMachine != null) _stateMachine.OnNavigationBlocked -= value; }
        }

        #endregion

        #region Public Methods

        /// <summary>Subscribes a handler (no payload) to a route. Returns IDisposable.</summary>
        public static IDisposable Subscribe(Route route, RouteHandler handler, bool replayCurrent = false)
        {
            if (!EnsureInitialized()) return new DisposableAction(() => { });
            return _stateMachine.Subscribe(route, handler, replayCurrent);
        }

        /// <summary>Subscribes a typed handler to a route. Returns IDisposable.</summary>
        public static IDisposable Subscribe<TPayload>(Route<TPayload> route, RouteHandler<TPayload> handler, bool replayCurrent = false)
            where TPayload : struct, IRoutePayload
        {
            if (!EnsureInitialized()) return new DisposableAction(() => { });
            return _stateMachine.Subscribe(route, handler, replayCurrent);
        }

        #endregion
    }
}
