using System.Text.RegularExpressions;

namespace TruOS.Features.Auth.Core
{
    public static class AuthValidation
    {
        public const int MinPasswordLength = 8;

        private static readonly Regex EmailRegex =
            new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

        public static bool IsValidEmail(string email)
            => !string.IsNullOrWhiteSpace(email) && EmailRegex.IsMatch(email);

        public static bool IsStrongEnough(string password)
            => !string.IsNullOrEmpty(password) && password.Length >= MinPasswordLength;
    }
}
