namespace TruOS.Features.Auth
{
    /// <summary>Static access point for the auth service (mirrors AppRouter/AppPersistentData).
    /// Assign a RestAuthService here in Phase 2.</summary>
    public static class Auth
    {
        private static IAuthService _service;
        public static IAuthService Service
        {
            get => _service ??= new LocalAuthService();
            set => _service = value;
        }
    }
}
