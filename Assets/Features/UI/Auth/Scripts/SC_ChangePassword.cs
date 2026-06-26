using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using TruOS.Features.AppRouters;
using TruOS.Features.AppRouters.TruOS;
using TruOS.Features.Auth;
using TruOS.Features.Auth.Core;
using TruOS.Features.Utilities.Logging;
using TruOS.Features.Utilities.R3;
using UnityEngine;
using UnityEngine.UI;

namespace TruOS.Features.Auth.UI
{
    /// <summary>Change/Set password (Figma 212-126). Reached from Forgot/Change Password.</summary>
    public class SC_ChangePassword : MonoBehaviourR3, IScreen
    {
        [Header("Screen References")]
        [SerializeField] private GameObject _screen;
        [SerializeField] private TMP_InputField _userNameField;
        [SerializeField] private WC_PasswordField _newPasswordField;
        [SerializeField] private WC_PasswordField _repeatPasswordField;
        [SerializeField] private Button _setButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private TMP_Text _errorText;

        [Header("Logging")]
        [SerializeField] private MyLogger<SC_ChangePassword> _logger;

        private IDisposable _screenRegistration;
        private CancellationTokenSource _cts;

        protected override void Initialize()
        {
            _screenRegistration = AppRouter.RegisterScreen(AppRoutes.ChangePassword, this);
            _setButton.onClick.AddListener(OnSet);
            _closeButton.onClick.AddListener(OnClose);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _screenRegistration?.Dispose();
            _setButton.onClick.RemoveListener(OnSet);
            _closeButton.onClick.RemoveListener(OnClose);
            _cts?.Cancel();
            _cts?.Dispose();
        }

        public UniTask OnScreenEnter(CancellationToken ct)
        {
            _screen.SetActive(true);
            _errorText.text = string.Empty;
            string identifier = AuthFlowController.ChangePasswordIdentifier;
            _userNameField.SetTextWithoutNotify(identifier);
            // Editable only when arriving without a known identifier (forgot-password, empty email).
            _userNameField.interactable = string.IsNullOrEmpty(identifier);
            return UniTask.CompletedTask;
        }

        public UniTask OnScreenExit(CancellationToken ct, bool isInitialHide = false)
        {
            _screen.SetActive(false);
            return UniTask.CompletedTask;
        }

        private void OnSet() => SetAsync().Forget();

        private async UniTaskVoid SetAsync()
        {
            _errorText.text = string.Empty;
            if (_newPasswordField.Text != _repeatPasswordField.Text)
            {
                _errorText.text = "Passwords do not match.";
                return;
            }
            SetBusy(true);
            _cts = new CancellationTokenSource();
            try
            {
                var result = await Auth.Service.ChangePasswordAsync(
                    _userNameField.text, _newPasswordField.Text, _cts.Token);
                if (result.Success)
                    AppRouter.Push(AppRoutes.SignIn).Execute();
                else
                    _errorText.text = result.Message;
            }
            catch (OperationCanceledException) { }
            finally { SetBusy(false); }
        }

        private void OnClose() => AppRouter.Push(AppRoutes.SignIn).Execute();

        private void SetBusy(bool busy)
        {
            _setButton.interactable = !busy;
            _newPasswordField.SetInteractable(!busy);
            _repeatPasswordField.SetInteractable(!busy);
        }
    }
}
