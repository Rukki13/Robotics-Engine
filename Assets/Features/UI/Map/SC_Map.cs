using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using TruOS.Features.AppRouters;
using TruOS.Features.AppRouters.TruOS;
using TruOS.Features.Utilities.Logging;
using TruOS.Features.Input;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TruOS.Features.UI.Map
{
    public class SC_Map : MonoBehaviour, IScreen
    {
        #region Serialized Fields
        [SerializeField] private GameObject _popUpPrefab;
        [Header("Logging")]
        [SerializeField] private MyLogger<SC_Map> _logger;

        [Header("Screen References")]

        [SerializeField] private GameObject _screen;
        #endregion

        #region Private Fields
        private readonly InputListener _listener = new();
        private IDisposable _screenRegistration;
        private static readonly AppInput _shiftA = new("Shift+A", new KeyChord(Key.Q, shift: true));
       

        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            _listener.Subscribe(_shiftA, OnShiftA);
        }

        private void Start()
        {
            _screenRegistration = AppRouter.RegisterScreen(AppRoutes.Map, this);
        }

        private void OnDestroy()
        {
            _screenRegistration?.Dispose();
        }
        #endregion

        #region Input Handlers
        private void OnShiftA()
        {
            _logger.Log("Pressed Shift A");
            _popUpPrefab.SetActive(true);

        }
        
        #endregion

        #region IScreen 
        public UniTask OnScreenEnter(CancellationToken ct)
        {
            _logger.Log("Entering Map Screen!");
            _screen.SetActive(true);
            if (InputManager.Instance)
                InputManager.Instance.SetInputListener(_listener);
            return UniTask.CompletedTask;
        }

        public UniTask OnScreenExit(CancellationToken ct, bool isInitialHide = false)
        {
            _logger.Log("Exited Map Screen!");
            _screen.SetActive(false);
            if (!isInitialHide)
                if (InputManager.Instance)
                    InputManager.Instance.ClearInputListener(_listener);
            return UniTask.CompletedTask;
        }
        #endregion


    }
}
