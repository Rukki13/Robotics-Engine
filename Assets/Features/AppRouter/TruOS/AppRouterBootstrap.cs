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
            Route route = AppRoutes.Map;
#if UNITY_EDITOR
            route = _startRoute.Resolve();
#endif
            AppRouter.Push(route).Execute();
            _logger.Log("Navigated to ProjectBrowser on startup.");
        }
    }
}