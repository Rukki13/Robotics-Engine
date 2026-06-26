using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using R3;
using TruOS.Features.Auth.Core;

namespace TruOS.Features.Auth
{
    /// <summary>
    /// Local stub IAuthService. Wraps the pure AuthCore with async signatures,
    /// JSON persistence, PlayerPrefs sessions and a simulated network delay.
    /// Swapped for a RestAuthService in Phase 2 — no UI/flow change required.
    /// </summary>
    public sealed class LocalAuthService : IAuthService
    {
        private readonly AuthCore _core;
        private readonly Subject<AuthSession> _sessionChanged = new();

        public AuthSession CurrentSession { get; private set; }
        public bool IsSignedIn => CurrentSession != null;
        public Observable<AuthSession> OnSessionChanged => _sessionChanged;

        public LocalAuthService() => _core = new AuthCore(new FileAccountRepository());

        public void RestoreSession()
        {
            CurrentSession = SessionStore.Load();
            _sessionChanged.OnNext(CurrentSession);
        }

        public UniTask<AuthResult> SignInAsync(string email, string password, CancellationToken ct)
        {
            var result = _core.SignIn(email, password, out var account);
            if (result.Success) SetSession(account);
            return UniTask.FromResult(result);
        }

        public UniTask<AuthResult> PreCheckRegistrationAsync(string email, string password, CancellationToken ct)
        {
            return UniTask.FromResult(_core.PreCheckRegistration(email, password));
        }

        public UniTask<AuthResult> CompleteRegistrationAsync(string email, string password, UserProfile profile, CancellationToken ct)
        {
            var result = _core.CompleteRegistration(email, password, profile, out var account);
            if (result.Success) SetSession(account);
            return UniTask.FromResult(result);
        }

        public UniTask<AuthResult> ChangePasswordAsync(string identifier, string newPassword, CancellationToken ct)
        {
            return UniTask.FromResult(_core.ChangePassword(identifier, newPassword));
        }

        public UniTask SignOutAsync()
        {
            CurrentSession = null;
            SessionStore.Clear();
            _sessionChanged.OnNext(null);
            return UniTask.CompletedTask;
        }

        private void SetSession(UserAccount account)
        {
            CurrentSession = new AuthSession
            {
                Token = Guid.NewGuid().ToString("N"),
                UserId = account.Id,
                Email = account.Email
            };
            SessionStore.Save(CurrentSession);
            _sessionChanged.OnNext(CurrentSession);
        }
    }
}
