namespace TruOS.Features.Auth
{
    /// <summary>Holds transient state shared across the multi-step auth flow
    /// (Register → Profile) and the change-password identifier.</summary>
    public static class AuthFlowController
    {
        public static string StagedEmail { get; private set; }
        public static string StagedPassword { get; private set; }
        public static string ChangePasswordIdentifier { get; set; }

        public static void StageCredentials(string email, string password)
        {
            StagedEmail = email;
            StagedPassword = password;
        }

        public static void ClearStaged()
        {
            StagedEmail = null;
            StagedPassword = null;
        }
    }
}
