using System;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using R3;
using TruOS.Features.Auth.Core;
using UnityEngine.Networking;

namespace TruOS.Features.Auth
{
    /// <summary>IAuthService backed by the REST auth server (UnityWebRequest, WebGL-safe).</summary>
    public sealed class RestAuthService : IAuthService
    {
        private readonly SO_AuthServerConfig _cfg;
        private readonly Subject<AuthSession> _sessionChanged = new();
        private string _accessToken;
        private string _refreshToken;

        public AuthSession CurrentSession { get; private set; }
        public bool IsSignedIn => CurrentSession != null;
        public Observable<AuthSession> OnSessionChanged => _sessionChanged;

        public RestAuthService(SO_AuthServerConfig cfg) => _cfg = cfg;

        public void RestoreSession()
        {
            _refreshToken = SessionStore.LoadRefreshToken();
            CurrentSession = SessionStore.Load();
            _accessToken = CurrentSession?.Token;
            _sessionChanged.OnNext(CurrentSession);
        }

        public async UniTask<AuthResult> SignInAsync(string email, string password, CancellationToken ct)
            => await PostTokenAsync("/auth/signin", new { email, password }, ct);

        public async UniTask<AuthResult> PreCheckRegistrationAsync(string email, string password, CancellationToken ct)
            => await PostOkAsync("/auth/register/precheck", new { email, password }, requireAuth: false, ct);

        public async UniTask<AuthResult> CompleteRegistrationAsync(string email, string password, UserProfile p, CancellationToken ct)
            => await PostTokenAsync("/auth/register/complete", new {
                email, password,
                profile = new { userName=p.UserName, companyName=p.CompanyName, businessType=p.BusinessType,
                    street=p.Street, city=p.City, postcode=p.Postcode, country=p.Country, phone=p.Phone, webUrl=p.WebUrl, avatarPath=p.AvatarPath }
            }, ct);

        // identifier ignored: server changes the authenticated user's password
        public async UniTask<AuthResult> ChangePasswordAsync(string identifier, string newPassword, CancellationToken ct)
            => await PostOkAsync("/auth/change-password", new { newPassword }, requireAuth: true, ct);

        public async UniTask SignOutAsync()
        {
            if (!string.IsNullOrEmpty(_refreshToken))
                await PostOkAsync("/auth/signout", new { refreshToken = _refreshToken }, requireAuth: true, CancellationToken.None);
            CurrentSession = null; _accessToken = null; _refreshToken = null;
            SessionStore.Clear(); _sessionChanged.OnNext(null);
        }

        // ---- helpers ----
        private async UniTask<AuthResult> PostTokenAsync(string path, object body, CancellationToken ct)
        {
            var (ok, status, json) = await SendAsync(path, body, requireAuth:false, ct);
            if (ok) { ApplyToken(json); return AuthResult.Ok(); }
            return MapError(status, json);
        }

        private async UniTask<AuthResult> PostOkAsync(string path, object body, bool requireAuth, CancellationToken ct)
        {
            var (ok, status, json) = await SendAsync(path, body, requireAuth, ct);
            if (ok) return AuthResult.Ok();
            if (status == 401 && requireAuth && await TryRefreshAsync(ct))
            {
                (ok, status, json) = await SendAsync(path, body, requireAuth, ct);
                if (ok) return AuthResult.Ok();
            }
            return MapError(status, json);
        }

        private async UniTask<bool> TryRefreshAsync(CancellationToken ct)
        {
            if (string.IsNullOrEmpty(_refreshToken)) return false;
            var (ok, _, json) = await SendAsync("/auth/refresh", new { refreshToken = _refreshToken }, requireAuth:false, ct);
            if (ok) { ApplyToken(json); return true; }
            return false;
        }

        private void ApplyToken(string json)
        {
            var t = JsonConvert.DeserializeObject<TokenDto>(json);
            _accessToken = t.accessToken; _refreshToken = t.refreshToken;
            CurrentSession = new AuthSession { Token = t.accessToken, UserId = t.userId, Email = t.email };
            SessionStore.SaveTokens(CurrentSession, _refreshToken);
            _sessionChanged.OnNext(CurrentSession);
        }

        private AuthResult MapError(long status, string json)
        {
            if (status == 0) return AuthResult.Fail(AuthError.NetworkError, "Network error. Check your connection.");
            try {
                var e = JsonConvert.DeserializeObject<ErrorDto>(json);
                if (e != null && !string.IsNullOrEmpty(e.code) && Enum.TryParse<AuthError>(e.code, out var code))
                    return AuthResult.Fail(code, e.message);
            } catch { }
            return AuthResult.Fail(AuthError.Unknown, "Unexpected error (" + status + ").");
        }

        private async UniTask<(bool ok, long status, string json)> SendAsync(string path, object body, bool requireAuth, CancellationToken ct)
        {
            using var req = new UnityWebRequest(_cfg.BaseUrl.TrimEnd('/') + path, "POST");
            byte[] payload = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(body));
            req.uploadHandler = new UploadHandlerRaw(payload);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            if (requireAuth && !string.IsNullOrEmpty(_accessToken)) req.SetRequestHeader("Authorization", "Bearer " + _accessToken);
            req.timeout = _cfg.TimeoutSeconds;
            var tcs = new UniTaskCompletionSource();
            req.SendWebRequest().completed += _ => tcs.TrySetResult();
            await tcs.Task;
            bool ok = req.result == UnityWebRequest.Result.Success;
            return (ok, req.responseCode, req.downloadHandler.text);
        }

        [Serializable] private class TokenDto { public string accessToken; public string refreshToken; public string userId; public string email; }
        [Serializable] private class ErrorDto { public string code; public string message; }
    }
}
