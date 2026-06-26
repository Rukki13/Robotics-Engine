using UnityEngine;

namespace TruOS.Features.Auth
{
    /// <summary>Stores the active session in PlayerPrefs (works on WebGL).</summary>
    public static class SessionStore
    {
        private const string KToken = "auth.token";
        private const string KUserId = "auth.userId";
        private const string KEmail = "auth.email";
        private const string KRefresh = "auth.refresh";

        public static void Save(AuthSession session)
        {
            PlayerPrefs.SetString(KToken, session.Token);
            PlayerPrefs.SetString(KUserId, session.UserId);
            PlayerPrefs.SetString(KEmail, session.Email);
            PlayerPrefs.Save();
        }

        public static AuthSession Load()
        {
            string token = PlayerPrefs.GetString(KToken, null);
            if (string.IsNullOrEmpty(token)) return null;
            return new AuthSession
            {
                Token = token,
                UserId = PlayerPrefs.GetString(KUserId, null),
                Email = PlayerPrefs.GetString(KEmail, null)
            };
        }

        public static void SaveTokens(AuthSession session, string refreshToken)
        {
            Save(session);
            PlayerPrefs.SetString(KRefresh, refreshToken ?? string.Empty);
            PlayerPrefs.Save();
        }

        public static string LoadRefreshToken() => PlayerPrefs.GetString(KRefresh, null);

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(KToken);
            PlayerPrefs.DeleteKey(KUserId);
            PlayerPrefs.DeleteKey(KEmail);
            PlayerPrefs.DeleteKey(KRefresh);
            PlayerPrefs.Save();
        }
    }
}
