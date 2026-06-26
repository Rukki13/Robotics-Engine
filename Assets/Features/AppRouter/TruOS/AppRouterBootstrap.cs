using TruOS.Features.Auth;
using TruOS.Features.Utilities.Logging;
using UnityEngine;

namespace TruOS.Features.AppRouters.TruOS
{
    public class AppRouterBootstrap : MonoBehaviour
    {
        [Header("Logging")]
        [SerializeField] private RouteRef _startRoute;
        [SerializeField] private MyLogger<AppRouterBootstrap> _logger;

        private void Start()
        {
            AppRouter.SubscribeOnReady(OnAppRouterReady);
        }

        private void OnAppRouterReady()
        {
            Route route = AuthGate.ResolveStartRoute();
#if UNITY_EDITOR
            // Optional dev override: if _startRoute is set in the scene, honor it.
            Route dev = _startRoute.Resolve();
            if (dev != null) route = dev;
#endif
            AppRouter.Push(route).Execute();
            _logger.Log($"Navigated to start route '{route.FullPath}'.");
        }
    }
}