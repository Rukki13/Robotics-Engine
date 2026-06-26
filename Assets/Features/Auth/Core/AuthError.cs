namespace TruOS.Features.Auth.Core
{
    public enum AuthError
    {
        None = 0,
        InvalidCredentials,
        EmailInUse,
        EmailInvalid,
        WeakPassword,
        PasswordMismatch,
        AccountNotFound,
        NetworkError,
        Unknown
    }
}
