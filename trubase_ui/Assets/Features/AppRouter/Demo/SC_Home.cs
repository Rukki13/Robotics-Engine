using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using TruOS.Shared.Utilities.Logging;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.AppRouters.Demo
{
    /// <summary>
    /// Home screen. Tests: payload reception, basic navigation, Pop/Resume.
    /// </summary>
    public class SC_Home : MonoBehaviour, IScreen<HomePayload>
    {
        #region Serialized Fields

        [Header("Logging")]
        [SerializeField] private MyLogger<SC_Home> _logger;

        [Header("Screen References")]
        [SerializeField] private GameObject _screen;

        #endregion

        #region Private Fields

        private IDisposable _screenRegistration;

        #endregion

        #region IScreen Implementation

        public HomePayload Payload { get; set; }

        public UniTask OnScreenEnter(CancellationToken ct)
        {
            _logger.Log($"OnScreenEnter — Username: {Payload.Username}");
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

        public UniTask OnScreenResume(CancellationToken ct)
        {
            _logger.Log($"OnScreenResume (Pop) — Username: {Payload.Username}");
            _screen.SetActive(true);
            return UniTask.CompletedTask;
        }

        #endregion

        #region Unity Lifecycle

        private void OnEnable()
        {
            _screenRegistration = AppRouter.RegisterScreen(AppRoutes.Home, this);
        }

        private void OnDisable()
        {
            _screenRegistration?.Dispose();
        }

        #endregion
    }
}
