using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using TruOS.Features.AppRouters;
using TruOS.Features.AppRouters.TruOS;
using TruOS.Shared.Utilities.Logging;

using UnityEngine;

namespace TruOS.Features.UI.Program
{
    public class SC_Program : MonoBehaviour, IScreen
    {
        #region Serialized Fields
        [SerializeField] private GameObject _screen;
        [SerializeField] private MyLogger<SC_Program> _logger;
        #endregion

        #region Private Fields
        private IDisposable _screenRegistration;
        #endregion

        #region Unity Lifecycle
        void Start()
        {
            _screenRegistration = AppRouter.RegisterScreen(AppRoutes.Program, this);
        }

        void OnDestroy()
        {
            _screenRegistration?.Dispose();
        }
        #endregion

        #region IScreen
        public UniTask OnScreenEnter(CancellationToken ct)
        {
            _logger.Log("Entering Program screen.");
            _screen.SetActive(true);
            return UniTask.CompletedTask;
        }

        public UniTask OnScreenExit(CancellationToken ct, bool isInitialHide = false)
        {
            _logger.Log("Exiting Program screen.");
            _screen.SetActive(false);
            return UniTask.CompletedTask;
        }
        #endregion
    }
}