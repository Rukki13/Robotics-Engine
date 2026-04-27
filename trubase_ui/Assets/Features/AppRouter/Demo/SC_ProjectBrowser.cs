using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using TruOS.Shared.Utilities.Logging;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.AppRouters.Demo
{
    /// <summary>
    /// Project browser screen. Tests: no-payload route, basic enter/exit.
    /// </summary>
    public class SC_ProjectBrowser : MonoBehaviour, IScreen
    {
        #region Serialized Fields

        [Header("Logging")]
        [SerializeField] private MyLogger<SC_ProjectBrowser> _logger;

        [Header("Screen References")]
        [SerializeField] private GameObject _screen;

        #endregion

        #region Private Fields

        private IDisposable _screenRegistration;

        #endregion

        #region IScreen Implementation

        public UniTask OnScreenEnter(CancellationToken ct)
        {
            _logger.Log("OnScreenEnter");
            _screen.SetActive(true);
            return UniTask.CompletedTask;
        }

        public UniTask OnScreenExit(CancellationToken ct, bool isInitialHide = false)
        {
            if (!isInitialHide)
                _logger.Log("OnScreenExit");
            _screen.SetActive(false);
            return UniTask.CompletedTask;
        }

        #endregion

        #region Unity Lifecycle

        private void OnEnable()
        {
            _screenRegistration = AppRouter.RegisterScreen(AppRoutes.ProjectBrowser, this);
        }

        private void OnDisable()
        {
            _screenRegistration?.Dispose();
        }

        #endregion
    }
}
