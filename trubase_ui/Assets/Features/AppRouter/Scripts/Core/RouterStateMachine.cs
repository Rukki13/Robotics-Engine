using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using TruOS.Shared.Utilities.Logging;

namespace TruOS.TrubaseUI.Features.AppRouters
{
    /// <summary>
    /// Pure C# routing state machine. Contains all navigation logic, guard evaluation,
    /// middleware execution, and hierarchy resolution. Testable without Unity lifecycle.
    /// No screen knowledge — extensions hook in via AddTransitionHook.
    /// </summary>
    public class RouterStateMachine
    {
        public RouterStateMachine(MyLogger<RouterStateMachine> logger)
        {
            _logger = logger;
        }

        #region Public Properties
        /// <summary>The currently active route chain from root to leaf.</summary>
        public IReadOnlyList<Route> ActiveChain => _activeChain;

        /// <summary>The current leaf route, or null if no route is active.</summary>
        public Route CurrentRoute => _activeChain.Count > 0 ? _activeChain[^1] : null;
        #endregion

        #region Private Fields
        private MyLogger<RouterStateMachine> _logger;
        private const int MaxRedirects = 10;

        private readonly List<Route> _activeChain = new();
        private readonly Dictionary<string, object> _activePayloads = new();
        private readonly List<IRouteMiddleware> _middleware = new();
        private readonly List<Func<Route, CancellationToken, UniTask<GuardResult>>> _globalGuards = new();
        private readonly Dictionary<string, List<Func<object, CancellationToken, UniTask<GuardResult>>>> _enterGuards = new();
        private readonly List<ExitGuardEntry> _exitGuards = new();
        private readonly List<ISubscription> _subscriptions = new();
        private readonly List<HistoryEntry> _history = new();
        private readonly List<Func<RouteTransitionContext, CancellationToken, UniTask>> _transitionHooks = new();

        private int _maxHistoryDepth = 10;
        private CancellationTokenSource _navigationCts;
        private bool _isDispatching;
        private readonly List<Action> _pendingModifications = new();

        private static readonly Stack<ExitGuardEntry> _exitGuardPool = new();
        #endregion

        #region Public Methods
        /// <summary>Sets the maximum history stack depth.</summary>
        public void SetMaxHistoryDepth(int maxDepth) => _maxHistoryDepth = maxDepth;

        /// <summary>Registers a middleware. Middleware are sorted by Order on registration.</summary>
        public void UseMiddleware(IRouteMiddleware middleware)
        {
            _middleware.Add(middleware);
            _middleware.Sort((a, b) => a.Order.CompareTo(b.Order));
        }

        /// <summary>Returns the list of active middleware (for editor window queries).</summary>
        public IReadOnlyList<IRouteMiddleware> GetMiddleware() => _middleware;

        /// <summary>
        /// Adds a transition hook. Called during navigation with the full transition context.
        /// Extensions (screens, animations, etc.) use this to react to route changes.
        /// </summary>
        public void AddTransitionHook(Func<RouteTransitionContext, CancellationToken, UniTask> hook)
        {
            _transitionHooks.Add(hook);
        }

        /// <summary>Checks if a route is currently active (in the active chain).</summary>
        public bool IsActive(Route route)
        {
            for (int i = 0; i < _activeChain.Count; i++)
            {
                if (_activeChain[i].FullPath == route.FullPath)
                    return true;
            }
            return false;
        }

        /// <summary>Gets the current payload for a route in the active chain.</summary>
        public TPayload GetCurrentPayload<TPayload>(Route<TPayload> route) where TPayload : struct, IRoutePayload
        {
            if (_activePayloads.TryGetValue(route.FullPath, out var payload) && payload is TPayload typed)
                return typed;
            return default;
        }

        /// <summary>
        /// Executes a navigation to the target route with provided payloads.
        /// Cancels any in-flight navigation. Runs guards, middleware, then notifies subscribers.
        /// </summary>
        public async UniTask Navigate(Route target, Dictionary<string, object> payloads, bool isReplace = false, bool isPop = false)
        {
            _navigationCts?.Cancel();
            _navigationCts?.Dispose();
            _navigationCts = new CancellationTokenSource();
            var ct = _navigationCts.Token;

            try
            {
                await NavigateInternal(target, payloads, isReplace, isPop, ct);
            }
            catch (OperationCanceledException)
            {
                // Navigation was cancelled by a newer navigation — expected.
            }
        }

        /// <summary>Navigates back to the previous route in the history stack. Does nothing if empty.</summary>
        public async UniTask Pop()
        {
            if (_history.Count == 0)
                return;

            var entry = _history[^1];
            _history.RemoveAt(_history.Count - 1);

            await Navigate(entry.LeafRoute, entry.Payloads, isPop: true);
        }

        #endregion

        #region Subscription Management

        /// <summary>Subscribes a handler to a route. Returns IDisposable for cleanup.</summary>
        public IDisposable Subscribe(Route route, RouteHandler handler, bool replayCurrent = false)
        {
            var sub = new UntypedSubscription(route.FullPath, handler, replayCurrent);
            DeferOrExecute(() => _subscriptions.Add(sub));

            if (replayCurrent && IsActive(route))
            {
                var payload = _activePayloads.GetValueOrDefault(route.FullPath);
                int depth = GetActiveDepth(route);
                sub.NotifyEnter(payload, depth);
            }

            return new DisposableAction(() => DeferOrExecute(() => _subscriptions.Remove(sub)));
        }

        /// <summary>Subscribes a typed handler to a route. Returns IDisposable for cleanup.</summary>
        public IDisposable Subscribe<TPayload>(Route<TPayload> route, RouteHandler<TPayload> handler, bool replayCurrent = false)
            where TPayload : struct, IRoutePayload
        {
            var sub = new TypedSubscription<TPayload>(route.FullPath, handler, replayCurrent);
            DeferOrExecute(() => _subscriptions.Add(sub));

            if (replayCurrent && IsActive(route))
            {
                var payload = _activePayloads.GetValueOrDefault(route.FullPath);
                int depth = GetActiveDepth(route);
                sub.NotifyEnter(payload, depth);
            }

            return new DisposableAction(() => DeferOrExecute(() => _subscriptions.Remove(sub)));
        }

        #endregion

        #region Guard Management

        /// <summary>Adds a global guard that runs on every navigation.</summary>
        public IDisposable AddGlobalGuard(Func<Route, CancellationToken, UniTask<GuardResult>> guard)
        {
            _globalGuards.Add(guard);
            return new DisposableAction(() => _globalGuards.Remove(guard));
        }

        /// <summary>Adds an enter guard for a specific route.</summary>
        public IDisposable AddGuard<TPayload>(Route<TPayload> route, Func<TPayload, CancellationToken, UniTask<GuardResult>> guard)
            where TPayload : struct, IRoutePayload
        {
            var path = route.FullPath;
            if (!_enterGuards.ContainsKey(path))
                _enterGuards[path] = new List<Func<object, CancellationToken, UniTask<GuardResult>>>();

            Func<object, CancellationToken, UniTask<GuardResult>> wrapper = (payload, ct) =>
            {
                if (payload is TPayload typed)
                    return guard(typed, ct);
                return UniTask.FromResult(GuardResult.Allow);
            };

            _enterGuards[path].Add(wrapper);
            return new DisposableAction(() =>
            {
                if (_enterGuards.TryGetValue(path, out var list))
                    list.Remove(wrapper);
            });
        }

        /// <summary>Adds a runtime-scoped exit guard for a route. Returns IDisposable for removal.</summary>
        public IDisposable AddExitGuard(Route route, Func<CancellationToken, UniTask<GuardResult>> guard)
        {
            var entry = RentExitGuard(route.FullPath, guard);
            _exitGuards.Add(entry);
            return new DisposableAction(() =>
            {
                _exitGuards.Remove(entry);
                ReturnExitGuard(entry);
            });
        }

        #endregion

        #region Events

        /// <summary>Fired when a navigation is blocked by a guard.</summary>
        public event Action<NavigationBlockContext> OnNavigationBlocked;

        /// <summary>Fired after a successful route change.</summary>
        public event Action<RouteContext> OnRouteChanged;

        #endregion

        #region Private Methods

        private async UniTask NavigateInternal(Route target, Dictionary<string, object> payloads, bool isReplace, bool isPop, CancellationToken ct)
        {
            var targetChain = target.GetChain();

            var resolvedPayloads = ResolvePayloads(targetChain, payloads);
            if (resolvedPayloads == null) return;

            var context = new NavigationContext(
                target,
                targetChain,
                CurrentRoute,
                new List<Route>(_activeChain),
                resolvedPayloads
            );

            // Guards with redirect loop protection
            var visitedRoutes = new HashSet<string>();
            var redirectCount = 0;

            while (true)
            {
                ct.ThrowIfCancellationRequested();

                if (!visitedRoutes.Add(target.FullPath))
                {
                    _logger.LogError(
                        $"Redirect loop detected: {target.FullPath} was already visited in this navigation chain.");
                    return;
                }

                if (++redirectCount > MaxRedirects)
                {
                    _logger.LogError(
                        $"Max redirects ({MaxRedirects}) exceeded. Aborting navigation.");
                    return;
                }

                var guardResult = await RunGuards(target, targetChain, resolvedPayloads, ct);

                if (guardResult.IsBlock)
                {
                    OnNavigationBlocked?.Invoke(new NavigationBlockContext(target, resolvedPayloads, guardResult.BlockReason));
                    return;
                }

                if (guardResult.IsRedirect)
                {
                    target = guardResult.RedirectTarget;
                    targetChain = target.GetChain();
                    resolvedPayloads = ResolvePayloads(targetChain, new Dictionary<string, object>());
                    if (resolvedPayloads == null) return;
                    if (guardResult.RedirectPayload != null)
                        resolvedPayloads[target.FullPath] = guardResult.RedirectPayload;

                    context = new NavigationContext(target, targetChain, CurrentRoute, new List<Route>(_activeChain), resolvedPayloads);
                    continue;
                }

                break;
            }

            // Middleware pipeline
            foreach (var mw in _middleware)
            {
                ct.ThrowIfCancellationRequested();
                var result = await mw.Process(context, ct);
                if (result == MiddlewareResult.Block)
                {
                    _logger.Log($"Navigation to {target.FullPath} blocked by middleware {mw.GetType().Name}.");
                    return;
                }
            }

            ct.ThrowIfCancellationRequested();

            // Resolve hierarchy
            int sharedCount = FindSharedAncestorCount(_activeChain, targetChain);

            // Push history before exit (unless Replace or Pop)
            if (!isReplace && !isPop && _activeChain.Count > 0)
                PushHistory();

            // Build transition context: collect exiting and entering routes
            var exitingRoutes = new List<Route>();
            for (int i = _activeChain.Count - 1; i >= sharedCount; i--)
                exitingRoutes.Add(_activeChain[i]);

            // Check shared ancestors with changed payloads — they exit and re-enter
            var reenteringRoutes = new List<int>(); // indices into targetChain
            for (int i = 0; i < sharedCount; i++)
            {
                var sharedRoute = targetChain[i];
                if (resolvedPayloads.TryGetValue(sharedRoute.FullPath, out var newPayload))
                {
                    var currentPayload = _activePayloads.GetValueOrDefault(sharedRoute.FullPath);
                    if (!Equals(newPayload, currentPayload))
                    {
                        exitingRoutes.Add(sharedRoute);
                        reenteringRoutes.Add(i);
                    }
                }
            }

            var enteringRoutes = new List<RouteTransitionContext.RouteEntry>();

            // Re-entering shared ancestors with changed payloads
            foreach (int i in reenteringRoutes)
            {
                var route = targetChain[i];
                int depth = targetChain.Count - 1 - i;
                var payload = resolvedPayloads.GetValueOrDefault(route.FullPath);
                enteringRoutes.Add(new RouteTransitionContext.RouteEntry(route, payload, depth));
            }

            // New routes entering
            for (int i = sharedCount; i < targetChain.Count; i++)
            {
                var route = targetChain[i];
                int depth = targetChain.Count - 1 - i;
                var payload = resolvedPayloads.GetValueOrDefault(route.FullPath);
                enteringRoutes.Add(new RouteTransitionContext.RouteEntry(route, payload, depth));
            }

            // Fire transition hooks
            var transitionContext = new RouteTransitionContext(exitingRoutes, enteringRoutes, isPop);
            foreach (var hook in _transitionHooks)
            {
                ct.ThrowIfCancellationRequested();
                await hook(transitionContext, ct);
            }

            // Notify subscribers: exit (leaf-to-root)
            foreach (var route in exitingRoutes)
                NotifySubscribersExit(route);

            // Update active state
            _activeChain.Clear();
            _activeChain.AddRange(targetChain);

            // Update payloads
            foreach (var kvp in resolvedPayloads)
                _activePayloads[kvp.Key] = kvp.Value;

            // Remove stale payload entries
            var activePathSet = new HashSet<string>();
            foreach (var route in _activeChain)
                activePathSet.Add(route.FullPath);
            var staleKeys = new List<string>();
            foreach (var key in _activePayloads.Keys)
            {
                if (!activePathSet.Contains(key))
                    staleKeys.Add(key);
            }
            foreach (var key in staleKeys)
                _activePayloads.Remove(key);

            // Notify subscribers: enter (root-to-leaf)
            foreach (var entry in enteringRoutes)
                NotifySubscribersEnter(entry.Route, entry.Payload, entry.Depth);

            // Notify global route changed
            OnRouteChanged?.Invoke(new RouteContext(
                CurrentRoute,
                new List<Route>(_activeChain),
                new Dictionary<string, object>(_activePayloads)
            ));
        }

        private Dictionary<string, object> ResolvePayloads(List<Route> targetChain, Dictionary<string, object> explicitPayloads)
        {
            var resolved = new Dictionary<string, object>();
            foreach (var route in targetChain)
            {
                var path = route.FullPath;
                if (explicitPayloads.TryGetValue(path, out var explicit_))
                {
                    resolved[path] = explicit_;
                }
                else if (_activePayloads.TryGetValue(path, out var inherited))
                {
                    resolved[path] = inherited;
                }
                else if (route.HasPayloadType)
                {
                    _logger.LogError(
                        $"Navigation aborted: missing payload for route '{path}' (type: {route.PayloadType.Name}). " +
                        "No explicit payload provided and no active ancestor to inherit from.");
                    return null;
                }
            }
            return resolved;
        }

        private async UniTask<GuardResult> RunGuards(Route target, List<Route> targetChain, Dictionary<string, object> payloads, CancellationToken ct)
        {
            // Global guards
            foreach (var guard in _globalGuards)
            {
                ct.ThrowIfCancellationRequested();
                var result = await guard(target, ct);
                if (!result.IsAllow)
                    return result;
            }

            // Exit guards (current route)
            _logger.Log($"Checking {_exitGuards.Count} exit guard(s)...");
            foreach (var exitGuard in _exitGuards)
            {
                bool active = IsActive(exitGuard.RoutePath);
                _logger.Log($"  Exit guard for '{exitGuard.RoutePath}' — active: {active}");
                if (active)
                {
                    ct.ThrowIfCancellationRequested();
                    var result = await exitGuard.Guard(ct);
                    _logger.Log($"  Exit guard result: {result.Type}");
                    if (!result.IsAllow)
                        return result;
                }
            }

            // Enter guards (target route chain)
            foreach (var route in targetChain)
            {
                if (_enterGuards.TryGetValue(route.FullPath, out var guards))
                {
                    var payload = payloads.GetValueOrDefault(route.FullPath);
                    foreach (var guard in guards)
                    {
                        ct.ThrowIfCancellationRequested();
                        var result = await guard(payload, ct);
                        if (!result.IsAllow)
                            return result;
                    }
                }
            }

            return GuardResult.Allow;
        }

        private bool IsActive(string routePath)
        {
            for (int i = 0; i < _activeChain.Count; i++)
            {
                if (_activeChain[i].FullPath == routePath)
                    return true;
            }
            return false;
        }

        private int FindSharedAncestorCount(List<Route> current, List<Route> target)
        {
            int minLen = Math.Min(current.Count, target.Count);
            int shared = 0;
            for (int i = 0; i < minLen; i++)
            {
                if (current[i].FullPath == target[i].FullPath)
                    shared++;
                else
                    break;
            }
            return shared;
        }

        private int GetActiveDepth(Route route)
        {
            for (int i = 0; i < _activeChain.Count; i++)
            {
                if (_activeChain[i].FullPath == route.FullPath)
                    return _activeChain.Count - 1 - i;
            }
            return -1;
        }

        private void NotifySubscribersEnter(Route route, object payload, int depth)
        {
            _isDispatching = true;
            for (int i = 0; i < _subscriptions.Count; i++)
            {
                if (_subscriptions[i].RoutePath == route.FullPath)
                    _subscriptions[i].NotifyEnter(payload, depth);
            }
            _isDispatching = false;
            FlushPendingModifications();
        }

        private void NotifySubscribersExit(Route route)
        {
            _isDispatching = true;
            for (int i = 0; i < _subscriptions.Count; i++)
            {
                if (_subscriptions[i].RoutePath == route.FullPath)
                    _subscriptions[i].NotifyExit();
            }
            _isDispatching = false;
            FlushPendingModifications();
        }

        private void DeferOrExecute(Action modification)
        {
            if (_isDispatching)
                _pendingModifications.Add(modification);
            else
                modification();
        }

        private void FlushPendingModifications()
        {
            for (int i = 0; i < _pendingModifications.Count; i++)
                _pendingModifications[i]();
            _pendingModifications.Clear();
        }

        private void PushHistory()
        {
            if (_activeChain.Count == 0) return;

            var payloadsCopy = new Dictionary<string, object>(_activePayloads);
            var leafRoute = _activeChain[^1];
            _history.Add(new HistoryEntry(leafRoute, payloadsCopy));

            while (_history.Count > _maxHistoryDepth)
                _history.RemoveAt(0);
        }

        private static ExitGuardEntry RentExitGuard(string routePath, Func<CancellationToken, UniTask<GuardResult>> guard)
        {
            ExitGuardEntry entry;
            if (_exitGuardPool.Count > 0)
            {
                entry = _exitGuardPool.Pop();
                entry.RoutePath = routePath;
                entry.Guard = guard;
            }
            else
            {
                entry = new ExitGuardEntry(routePath, guard);
            }
            return entry;
        }

        private static void ReturnExitGuard(ExitGuardEntry entry)
        {
            entry.RoutePath = null;
            entry.Guard = null;
            _exitGuardPool.Push(entry);
        }

        #endregion

        #region Internal Methods

        /// <summary>Resets all state. Called during domain reload cleanup.</summary>
        internal void Reset()
        {
            _navigationCts?.Cancel();
            _navigationCts?.Dispose();
            _navigationCts = null;
            _activeChain.Clear();
            _activePayloads.Clear();
            _middleware.Clear();
            _globalGuards.Clear();
            _enterGuards.Clear();
            _exitGuards.Clear();
            _subscriptions.Clear();
            _history.Clear();
            _transitionHooks.Clear();
            _pendingModifications.Clear();
            _isDispatching = false;
            OnNavigationBlocked = null;
            OnRouteChanged = null;
        }

        #endregion

        #region Nested Types

        private class ExitGuardEntry
        {
            public string RoutePath;
            public Func<CancellationToken, UniTask<GuardResult>> Guard;

            public ExitGuardEntry(string routePath, Func<CancellationToken, UniTask<GuardResult>> guard)
            {
                RoutePath = routePath;
                Guard = guard;
            }
        }

        private readonly struct HistoryEntry
        {
            public Route LeafRoute { get; }
            public Dictionary<string, object> Payloads { get; }

            public HistoryEntry(Route leafRoute, Dictionary<string, object> payloads)
            {
                LeafRoute = leafRoute;
                Payloads = payloads;
            }
        }

        #endregion
    }

    /// <summary>
    /// Context provided to OnRouteChanged subscribers.
    /// </summary>
    public class RouteContext
    {
        public Route CurrentRoute { get; }
        public IReadOnlyList<Route> ActiveChain { get; }
        public string Path => CurrentRoute?.FullPath;

        private readonly Dictionary<string, object> _payloads;

        public RouteContext(Route currentRoute, List<Route> activeChain, Dictionary<string, object> payloads)
        {
            CurrentRoute = currentRoute;
            ActiveChain = activeChain;
            _payloads = payloads;
        }

        public TPayload GetPayload<TPayload>(Route<TPayload> route) where TPayload : struct, IRoutePayload
        {
            if (_payloads.TryGetValue(route.FullPath, out var payload) && payload is TPayload typed)
                return typed;
            return default;
        }
    }
}
