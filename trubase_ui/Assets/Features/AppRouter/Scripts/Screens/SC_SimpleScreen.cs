using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.AppRouters
{
    /// <summary>
    /// A simple IScreen implementation that just toggles a GameObject's active state on enter/exit.
    /// Useful for static screens without complex logic or payloads.
    /// </summary>
    public class SC_SimpleScreen : MonoBehaviour, IScreen
    {
        [Header("Simple Screen")]
        [UnityEngine.Tooltip("The route this screen corresponds to.")]
        [SerializeField] private RouteRef _routeRef;
        [UnityEngine.Tooltip("The GameObject to toggle on/off when entering/exiting the screen.")]
        [SerializeField] private GameObject _screen;
        private IDisposable _screenRegistration;
        private Route _route;

        #region Unity Lifecycle
        void Start()
        {
            _route = _routeRef.Resolve();
            if (_route != null)
                _screenRegistration = AppRouter.RegisterScreen(_route, this);
        }

        void OnDestroy()
        {
            _screenRegistration?.Dispose();
        }
        #endregion

        #region IScreen
        public UniTask OnScreenEnter(CancellationToken ct)
        {
            _screen.SetActive(true);
            return UniTask.CompletedTask;
        }

        public UniTask OnScreenExit(CancellationToken ct, bool isInitialHide = false)
        {
            _screen.SetActive(false);
            return UniTask.CompletedTask;
        }
        #endregion
    }
}
