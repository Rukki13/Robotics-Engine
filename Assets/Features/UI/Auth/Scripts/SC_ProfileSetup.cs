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
    /// <summary>Register step 2 (Figma 179-178): full profile → create account + sign in.</summary>
    public class SC_ProfileSetup : MonoBehaviourR3, IScreen
    {
        [Header("Screen References")]
        [SerializeField] private GameObject _screen;
        [SerializeField] private TMP_InputField _userNameField;
        [SerializeField] private TMP_InputField _emailField;
        [SerializeField] private WC_PasswordField _passwordField;
        [SerializeField] private Button _changePasswordButton;
        [SerializeField] private TMP_InputField _companyNameField;
        [SerializeField] private TMP_InputField _businessTypeField;
        [SerializeField] private TMP_InputField _streetField;
        [SerializeField] private TMP_InputField _cityField;
        [SerializeField] private TMP_InputField _postcodeField;
        [SerializeField] private TMP_InputField _countryField;
        [SerializeField] private TMP_InputField _phoneField;
        [SerializeField] private TMP_InputField _webUrlField;
        [SerializeField] private Button _completeButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private TMP_Text _errorText;

        [Header("Logging")]
        [SerializeField] private MyLogger<SC_ProfileSetup> _logger;

        private IDisposable _screenRegistration;
        private CancellationTokenSource _cts;

        protected override void Initialize()
        {
            _screenRegistration = AppRouter.RegisterScreen(AppRoutes.ProfileSetup, this);
            _completeButton.onClick.AddListener(OnComplete);
            _changePasswordButton.onClick.AddListener(OnChangePassword);
            _closeButton.onClick.AddListener(OnClose);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _screenRegistration?.Dispose();
            _completeButton.onClick.RemoveListener(OnComplete);
            _changePasswordButton.onClick.RemoveListener(OnChangePassword);
            _closeButton.onClick.RemoveListener(OnClose);
            _cts?.Cancel();
            _cts?.Dispose();
        }

        public UniTask OnScreenEnter(CancellationToken ct)
        {
            _screen.SetActive(true);
            _errorText.text = string.Empty;
            // Prefill from the staged Register step.
            _emailField.SetTextWithoutNotify(AuthFlowController.StagedEmail);
            _passwordField.Text = AuthFlowController.StagedPassword;
            return UniTask.CompletedTask;
        }

        public UniTask OnScreenExit(CancellationToken ct, bool isInitialHide = false)
        {
            _screen.SetActive(false);
            return UniTask.CompletedTask;
        }

        private void OnComplete() => CompleteAsync().Forget();

        private async UniTaskVoid CompleteAsync()
        {
            _errorText.text = string.Empty;
            SetBusy(true);
            _cts = new CancellationTokenSource();
            try
            {
                var profile = new UserProfile
                {
                    UserName = _userNameField.text,
                    Email = _emailField.text,
                    CompanyName = _companyNameField.text,
                    BusinessType = _businessTypeField.text,
                    Street = _streetField.text,
                    City = _cityField.text,
                    Postcode = _postcodeField.text,
                    Country = _countryField.text,
                    Phone = _phoneField.text,
                    WebUrl = _webUrlField.text
                };
                var result = await Auth.Service.CompleteRegistrationAsync(
                    _emailField.text, _passwordField.Text, profile, _cts.Token);
                if (result.Success)
                {
                    AuthFlowController.ClearStaged();
                    AppRouter.Push(AppRoutes.ProjectBrowser).Execute();
                }
                else _errorText.text = result.Message;
            }
            catch (OperationCanceledException) { }
            finally { SetBusy(false); }
        }

        private void OnChangePassword()
        {
            AuthFlowController.ChangePasswordIdentifier = _emailField.text;
            AppRouter.Push(AppRoutes.ChangePassword).Execute();
        }

        private void OnClose() => AppRouter.Push(AppRoutes.SignIn).Execute();

        private void SetBusy(bool busy) => _completeButton.interactable = !busy;
    }
}
