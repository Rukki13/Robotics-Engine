using System.Threading;
using Cysharp.Threading.Tasks;
using R3;
using TruOS.Features.Auth.Core;

namespace TruOS.Features.Auth
{
    public interface IAuthService
    {
        AuthSession CurrentSession { get; }
        bool IsSignedIn { get; }
        Observable<AuthSession> OnSessionChanged { get; }

        void RestoreSession();
        UniTask<AuthResult> SignInAsync(string email, string password, CancellationToken ct);
        UniTask<AuthResult> PreCheckRegistrationAsync(string email, string password, CancellationToken ct);
        UniTask<AuthResult> CompleteRegistrationAsync(string email, string password, UserProfile profile, CancellationToken ct);
        UniTask<AuthResult> ChangePasswordAsync(string identifier, string newPassword, CancellationToken ct);
        UniTask SignOutAsync();
    }
}
