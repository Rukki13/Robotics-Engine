using NUnit.Framework;
using TruOS.Features.Auth.Core;

namespace TruOS.Features.Auth.Core.Tests
{
    public class AuthCoreTests
    {
        private AuthCore NewCore() => new(new InMemoryAccountRepository());

        private static UserProfile Profile(string email) => new() { Email = email, UserName = "Test" };

        [Test]
        public void Register_ThenSignIn_Succeeds()
        {
            var core = NewCore();
            Assert.IsTrue(core.PreCheckRegistration("info@truphysics.com", "password1").Success);
            Assert.IsTrue(core.CompleteRegistration("info@truphysics.com", "password1",
                Profile("info@truphysics.com"), out _).Success);

            var result = core.SignIn("info@truphysics.com", "password1", out var account);
            Assert.IsTrue(result.Success);
            Assert.AreEqual("info@truphysics.com", account.Email);
        }

        [Test]
        public void SignIn_WrongPassword_InvalidCredentials()
        {
            var core = NewCore();
            core.CompleteRegistration("a@b.co", "password1", Profile("a@b.co"), out _);
            var result = core.SignIn("a@b.co", "nope", out var account);
            Assert.IsFalse(result.Success);
            Assert.AreEqual(AuthError.InvalidCredentials, result.Code);
            Assert.IsNull(account);
        }

        [Test]
        public void SignIn_UnknownEmail_InvalidCredentials()
        {
            var core = NewCore();
            var result = core.SignIn("ghost@b.co", "password1", out _);
            Assert.AreEqual(AuthError.InvalidCredentials, result.Code);
        }

        [Test]
        public void PreCheckRegistration_DuplicateEmail_EmailInUse()
        {
            var core = NewCore();
            core.CompleteRegistration("a@b.co", "password1", Profile("a@b.co"), out _);
            var result = core.PreCheckRegistration("a@b.co", "password1");
            Assert.AreEqual(AuthError.EmailInUse, result.Code);
        }

        [Test]
        public void PreCheckRegistration_BadEmail_EmailInvalid()
            => Assert.AreEqual(AuthError.EmailInvalid,
                NewCore().PreCheckRegistration("nope", "password1").Code);

        [Test]
        public void PreCheckRegistration_WeakPassword_WeakPassword()
            => Assert.AreEqual(AuthError.WeakPassword,
                NewCore().PreCheckRegistration("a@b.co", "short").Code);

        [Test]
        public void ChangePassword_ThenSignInWithNew_Succeeds()
        {
            var core = NewCore();
            core.CompleteRegistration("a@b.co", "password1", Profile("a@b.co"), out _);
            Assert.IsTrue(core.ChangePassword("a@b.co", "newpassword2").Success);
            Assert.IsFalse(core.SignIn("a@b.co", "password1", out _).Success);
            Assert.IsTrue(core.SignIn("a@b.co", "newpassword2", out _).Success);
        }

        [Test]
        public void ChangePassword_UnknownAccount_AccountNotFound()
            => Assert.AreEqual(AuthError.AccountNotFound,
                NewCore().ChangePassword("ghost@b.co", "newpassword2").Code);

        [Test]
        public void Accounts_PersistThroughRepository()
        {
            var repo = new InMemoryAccountRepository();
            new AuthCore(repo).CompleteRegistration("a@b.co", "password1", Profile("a@b.co"), out _);
            // A fresh core over the same repo can sign the user in.
            Assert.IsTrue(new AuthCore(repo).SignIn("a@b.co", "password1", out _).Success);
        }
    }
}
