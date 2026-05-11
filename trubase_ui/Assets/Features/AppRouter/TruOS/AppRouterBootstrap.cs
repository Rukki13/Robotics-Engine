using TruOS.Shared.Utilities.Logging;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.AppRouters.TruOS
{
    public class AppRouterBootstrap : MonoBehaviour
    {
        [Header("Logging")]
        [SerializeField] private MyLogger<AppRouterBootstrap> _logger;

        private void Start()
        {
            AppRouter.SubscribeOnReady(OnAppRouterReady);
        }

        private void OnAppRouterReady()
        {
            AppRouter.Push(AppRoutes.ProjectBrowser).Execute();
            _logger.Log("Navigated to ProjectBrowser on startup.");
        }
    }
}