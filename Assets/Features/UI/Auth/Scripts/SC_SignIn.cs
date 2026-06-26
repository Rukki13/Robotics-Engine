using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using TruOS.Features.AppRouters;
using TruOS.Features.AppRouters.TruOS;
using TruOS.Features.Auth;
using TruOS.Features.Utilities.Logging;
using TruOS.Features.Utilities.R3;
using UnityEngine;
using UnityEngine.UI;

namespace TruOS.Features.Auth.UI
{
    /// <summary>Sign In screen (Figma 175-128). Entry point of the auth gate.</summary>
    public class SC_SignIn : MonoBehaviourR3, IScreen
    {
        [Header("Screen References")]
        [SerializeField] private GameObject _screen;
        [SerializeField] private TMP_InputField _emailField;
        [SerializeField] private WC_PasswordField _passwordField;
        [SerializeField] private Button _signInButton;
        [SerializeField] private Button _registerButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private TMP_Text _errorText;

        [Header("Logging")]
        [SerializeField] private MyLogger<SC_SignIn> _logger;

        private IDisposable _screenRegistration;
        private CancellationTokenSource _cts;

        protected override void Initialize()
        {
            _screenRegistration = AppRouter.RegisterScreen(AppRoutes.SignIn, this);
            _signInButton.onClick.AddListener(OnSignIn);
            _registerButton.onClick.AddListener(OnRegister);
            _closeButton.onClick.AddListener(OnClose);
            // WebGL: cannot skip the gate.
            _closeButton.gameObject.SetActive(!AuthGate.IsSignInRequired);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _screenRegistration?.Dispose();
            _signInButton.onClick.RemoveListener(OnSignIn);
            _registerButton.onClick.RemoveListener(OnRegister);
            _closeButton.onClick.RemoveListener(OnClose);
            _cts?.Cancel();
            _cts?.Dispose();
        }

        public UniTask OnScreenEnter(CancellationToken ct)
        {
            _screen.SetActive(true);
            _errorText.text = string.Empty;
            return UniTask.CompletedTask;
        }

        public UniTask OnScreenExit(CancellationToken ct, bool isInitialHide = false)
        {
            _screen.SetActive(false);
            return UniTask.CompletedTask;
        }

        private void OnSignIn() => SignInAsync().Forget();

        private async UniTaskVoid SignInAsync()
        {
            _errorText.text = string.Empty;
            SetBusy(true);
            _cts = new CancellationTokenSource();
            try
            {
                var result = await Auth.Service.SignInAsync(_emailField.text, _passwordField.Text, _cts.Token);
                if (result.Success)
                    AppRouter.Push(AppRoutes.ProjectBrowser).Execute();
                else
                    _errorText.text = result.Message;
            }
            catch (OperationCanceledException) { }
            finally { SetBusy(false); }
        }

        private void OnRegister() => AppRouter.Push(AppRoutes.Register).Execute();

        private void OnClose() => AppRouter.Push(AppRoutes.ProjectBrowser).Execute(); // desktop skip

        private void SetBusy(bool busy)
        {
            _signInButton.interactable = !busy;
            _emailField.interactable = !busy;
            _passwordField.SetInteractable(!busy);
        }
    }
}
