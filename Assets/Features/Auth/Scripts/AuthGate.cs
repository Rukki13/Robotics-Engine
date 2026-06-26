using TruOS.Features.AppRouters;
using TruOS.Features.AppRouters.TruOS;

namespace TruOS.Features.Auth
{
    /// <summary>Decides the startup route based on platform and stored session.</summary>
    public static class AuthGate
    {
        public static Route ResolveStartRoute()
        {
            Auth.Service.RestoreSession();
            if (Auth.Service.IsSignedIn)
                return AppRoutes.ProjectBrowser;   // auto-login
            return AppRoutes.SignIn;
        }

        /// <summary>True when sign-in cannot be skipped (WebGL player build).</summary>
        public static bool IsSignInRequired
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            get => true;
#else
            get => false;
#endif
        }
    }
}
