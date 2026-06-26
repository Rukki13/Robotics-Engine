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
    /// <summary>Register step 1 (Figma 179-75): email + password → ProfileSetup.</summary>
    public class SC_Register : MonoBehaviourR3, IScreen
    {
        [Header("Screen References")]
        [SerializeField] private GameObject _screen;
        [SerializeField] private TMP_InputField _emailField;
        [SerializeField] private WC_PasswordField _passwordField;
        [SerializeField] private Button _continueButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private TMP_Text _errorText;

        [Header("Logging")]
        [SerializeField] private MyLogger<SC_Register> _logger;

        private IDisposable _screenRegistration;
        private CancellationTokenSource _cts;

        protected override void Initialize()
        {
            _screenRegistration = AppRouter.RegisterScreen(AppRoutes.Register, this);
            _continueButton.onClick.AddListener(OnContinue);
            _closeButton.onClick.AddListener(OnClose);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _screenRegistration?.Dispose();
            _continueButton.onClick.RemoveListener(OnContinue);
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

        private void OnContinue() => ContinueAsync().Forget();

        private async UniTaskVoid ContinueAsync()
        {
            _errorText.text = string.Empty;
            SetBusy(true);
            _cts = new CancellationTokenSource();
            try
            {
                var result = await Auth.Service.PreCheckRegistrationAsync(
                    _emailField.text, _passwordField.Text, _cts.Token);
                if (result.Success)
                {
                    AuthFlowController.StageCredentials(_emailField.text, _passwordField.Text);
                    AppRouter.Push(AppRoutes.ProfileSetup).Execute();
                }
                else _errorText.text = result.Message;
            }
            catch (OperationCanceledException) { }
            finally { SetBusy(false); }
        }

        private void OnClose() => AppRouter.Push(AppRoutes.SignIn).Execute();

        private void SetBusy(bool busy)
        {
            _continueButton.interactable = !busy;
            _emailField.interactable = !busy;
            _passwordField.SetInteractable(!busy);
        }
    }
}
