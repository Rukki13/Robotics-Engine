using System;
using System.Collections.Generic;
using System.Linq;

namespace TruOS.Features.Auth.Core
{
    /// <summary>
    /// Pure authentication logic over an IAccountRepository. No Unity/UniTask deps
    /// so it is fully unit-testable. The async/persistence/session glue lives in
    /// LocalAuthService (Assembly-CSharp).
    /// </summary>
    public sealed class AuthCore
    {
        private readonly IAccountRepository _repo;

        public AuthCore(IAccountRepository repo) => _repo = repo;

        public AuthResult SignIn(string email, string password, out UserAccount account)
        {
            account = null;
            var found = Find(email);
            if (found == null || !PasswordHasher.Verify(password, found.PasswordHash, found.Salt))
                return AuthResult.Fail(AuthError.InvalidCredentials, "Incorrect e-mail or password.");
            account = found;
            return AuthResult.Ok();
        }

        public AuthResult PreCheckRegistration(string email, string password)
        {
            if (!AuthValidation.IsValidEmail(email))
                return AuthResult.Fail(AuthError.EmailInvalid, "Please enter a valid e-mail address.");
            if (!AuthValidation.IsStrongEnough(password))
                return AuthResult.Fail(AuthError.WeakPassword,
                    $"Password must be at least {AuthValidation.MinPasswordLength} characters.");
            if (Find(email) != null)
                return AuthResult.Fail(AuthError.EmailInUse, "An account with this e-mail already exists.");
            return AuthResult.Ok();
        }

        public AuthResult CompleteRegistration(string email, string password, UserProfile profile,
            out UserAccount account)
        {
            account = null;
            var pre = PreCheckRegistration(email, password);
            if (!pre.Success) return pre;

            var (hash, salt) = PasswordHasher.Hash(password);
            profile ??= new UserProfile();
            profile.Email = email;
            account = new UserAccount
            {
                Id = Guid.NewGuid().ToString("N"),
                Email = email,
                PasswordHash = hash,
                Salt = salt,
                Profile = profile
            };
            var all = _repo.LoadAll().ToList();
            all.Add(account);
            _repo.SaveAll(all);
            return AuthResult.Ok();
        }

        public AuthResult ChangePassword(string identifier, string newPassword)
        {
            if (!AuthValidation.IsStrongEnough(newPassword))
                return AuthResult.Fail(AuthError.WeakPassword,
                    $"Password must be at least {AuthValidation.MinPasswordLength} characters.");
            var all = _repo.LoadAll().ToList();
            var account = all.FirstOrDefault(a => Matches(a, identifier));
            if (account == null)
                return AuthResult.Fail(AuthError.AccountNotFound, "No account found for that user.");
            var (hash, salt) = PasswordHasher.Hash(newPassword);
            account.PasswordHash = hash;
            account.Salt = salt;
            _repo.SaveAll(all);
            return AuthResult.Ok();
        }

        private UserAccount Find(string email) =>
            _repo.LoadAll().FirstOrDefault(a =>
                string.Equals(a.Email, email, StringComparison.OrdinalIgnoreCase));

        private static bool Matches(UserAccount a, string identifier) =>
            string.Equals(a.Email, identifier, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(a.Profile?.UserName, identifier, StringComparison.OrdinalIgnoreCase);
    }
}
