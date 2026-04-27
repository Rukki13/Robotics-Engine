using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using TruOS.Shared.Utilities.Logging;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.AppRouters
{
    /// <summary>
    /// Core AppRouter MonoBehaviour. Thin wrapper over RouterStateMachine.
    /// Place this prefab in your scene — it persists across scene loads via DontDestroyOnLoad.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public partial class AppRouter : MonoBehaviour
    {
        #region Serialized Fields
        [Header("Settings")]
        [SerializeField] private int _maxHistoryDepth = 10;

        [Header("Logging")]
        [SerializeField] private MyLogger<AppRouter> _logger;
        [SerializeField] private MyLogger<RouterStateMachine> _stateMachineLogger;
        #endregion

        #region Private Fields

        private static AppRouter _instance;
        private static RouterStateMachine _stateMachine;
        private static event Action _onRouterReady;
        private static bool _isReady;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                _logger.LogWarning("Duplicate AppRouter detected. Destroying this instance.");
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            _stateMachine = new RouterStateMachine(_stateMachineLogger);
            _stateMachine.SetMaxHistoryDepth(_maxHistoryDepth);

            InitializeScreenExtension();
        }

        private void Start()
        {
            _isReady = true;
            _onRouterReady?.Invoke();
            _onRouterReady = null;
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _stateMachine?.Reset();
                _stateMachine = null;
                _instance = null;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
            _stateMachine = null;
            _onRouterReady = null;
            _isReady = false;
            ResetScreenStatics();
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Starts a navigation to a route. Always returns a NavigationBuilder.
        /// For single-payload: AppRouter.Push(route).With(route, payload).Execute()
        /// For no-payload: AppRouter.Push(route).Execute()
        /// For hierarchy: AppRouter.Push(route).With(...).With(...).Execute()
        /// </summary>
        public static NavigationBuilder Push(Route route)
        {
            return new NavigationBuilder(route, (target, payloads) =>
            {
                if (!EnsureInitialized()) return;
                _stateMachine.Navigate(target, payloads).Forget();
            });
        }

        /// <summary>
        /// Replaces the current route without adding to history. Returns a NavigationBuilder.
        /// </summary>
        public static NavigationBuilder Replace(Route route)
        {
            return new NavigationBuilder(route, (target, payloads) =>
            {
                if (!EnsureInitialized()) return;
                _stateMachine.Navigate(target, payloads, isReplace: true).Forget();
            });
        }

        /// <summary>Navigates back. Does nothing if history is empty.</summary>
        public static void Pop()
        {
            if (!EnsureInitialized()) return;
            _stateMachine.Pop().Forget();
        }

        /// <summary>Checks if a route is currently active.</summary>
        public static bool IsActive(Route route)
        {
            return _stateMachine?.IsActive(route) ?? false;
        }

        /// <summary>Gets the current payload for an active route.</summary>
        public static TPayload GetCurrentPayload<TPayload>(Route<TPayload> route)
            where TPayload : struct, IRoutePayload
        {
            return _stateMachine != null ? _stateMachine.GetCurrentPayload(route) : default;
        }

        /// <summary>
        /// Registers a callback that fires when the router is fully ready (after Start).
        /// If the router is already ready, fires immediately.
        /// Use this to navigate to an initial route.
        /// </summary>
        public static void SubscribeOnReady(Action callback)
        {
            if (_isReady)
                callback?.Invoke();
            else
                _onRouterReady += callback;
        }

        /// <summary>Registers a middleware. Sorted by Order.</summary>
        public static void UseMiddleware(IRouteMiddleware middleware)
        {
            if (!EnsureInitialized()) return;
            _stateMachine.UseMiddleware(middleware);
        }

        /// <summary>Returns active middleware list.</summary>
        public static IReadOnlyList<IRouteMiddleware> GetMiddleware()
        {
            return _stateMachine?.GetMiddleware();
        }

        #endregion

        #region Private Methods

        private static bool EnsureInitialized()
        {
            if (_instance != null && _stateMachine != null) return true;

            MyLogger<AppRouter>.StaticLogError(
                "AppRouter is not initialized. Ensure the AppRouter prefab is placed in the scene.");
            return false;
        }

        #endregion
    }
}
