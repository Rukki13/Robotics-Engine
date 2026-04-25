using System;

namespace TruOS.TrubaseUI.Features.AppRouters
{
    /// <summary>
    /// Internal interface for type-erased subscription dispatch.
    /// Wraps both RouteHandler and RouteHandler&lt;T&gt; at subscription time.
    /// </summary>
    internal interface ISubscription
    {
        string RoutePath { get; }
        bool ReplayCurrent { get; }
        void NotifyEnter(object payload, int depth);
        void NotifyExit();
    }

    /// <summary>
    /// Wraps a RouteHandler (no payload) into a type-erased subscription.
    /// </summary>
    internal class UntypedSubscription : ISubscription
    {
        private readonly RouteHandler _handler;

        public string RoutePath { get; }
        public bool ReplayCurrent { get; }

        public UntypedSubscription(string routePath, RouteHandler handler, bool replayCurrent)
        {
            RoutePath = routePath;
            _handler = handler;
            ReplayCurrent = replayCurrent;
        }

        public void NotifyEnter(object payload, int depth) => _handler.OnEnter?.Invoke();
        public void NotifyExit() => _handler.OnExit?.Invoke();
    }

    /// <summary>
    /// Wraps a RouteHandler&lt;T&gt; into a type-erased subscription.
    /// Type casting is captured at subscription time.
    /// </summary>
    internal class TypedSubscription<TPayload> : ISubscription where TPayload : struct, IRoutePayload
    {
        private readonly RouteHandler<TPayload> _handler;

        public string RoutePath { get; }
        public bool ReplayCurrent { get; }

        public TypedSubscription(string routePath, RouteHandler<TPayload> handler, bool replayCurrent)
        {
            RoutePath = routePath;
            _handler = handler;
            ReplayCurrent = replayCurrent;
        }

        public void NotifyEnter(object payload, int depth)
        {
            if (payload is TPayload typed)
                _handler.OnEnter?.Invoke(typed, depth);
        }

        public void NotifyExit() => _handler.OnExit?.Invoke();
    }

    /// <summary>
    /// Disposable token returned from Subscribe/RegisterScreen/AddGuard.
    /// Invokes a cleanup action on Dispose.
    /// </summary>
    internal class DisposableAction : IDisposable
    {
        private Action _onDispose;

        public DisposableAction(Action onDispose)
        {
            _onDispose = onDispose;
        }

        public void Dispose()
        {
            _onDispose?.Invoke();
            _onDispose = null;
        }
    }
}
