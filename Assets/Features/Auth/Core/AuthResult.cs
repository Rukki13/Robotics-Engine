namespace TruOS.Features.Auth.Core
{
    public sealed class AuthResult
    {
        public bool Success { get; }
        public AuthError Code { get; }
        public string Message { get; }

        private AuthResult(bool success, AuthError code, string message)
        {
            Success = success;
            Code = code;
            Message = message;
        }

        public static AuthResult Ok() => new(true, AuthError.None, null);
        public static AuthResult Fail(AuthError code, string message) => new(false, code, message);
    }
}
