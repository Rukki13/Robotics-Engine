using NUnit.Framework;
using TruOS.Features.Auth.Core;

namespace TruOS.Features.Auth.Core.Tests
{
    public class PasswordHasherTests
    {
        [Test]
        public void Hash_ProducesNonPlaintextHashAndSalt()
        {
            var (hash, salt) = PasswordHasher.Hash("hunter2pass");
            Assert.IsNotEmpty(hash);
            Assert.IsNotEmpty(salt);
            Assert.AreNotEqual("hunter2pass", hash);
        }

        [Test]
        public void Verify_TrueForCorrectPassword()
        {
            var (hash, salt) = PasswordHasher.Hash("hunter2pass");
            Assert.IsTrue(PasswordHasher.Verify("hunter2pass", hash, salt));
        }

        [Test]
        public void Verify_FalseForWrongPassword()
        {
            var (hash, salt) = PasswordHasher.Hash("hunter2pass");
            Assert.IsFalse(PasswordHasher.Verify("wrongpass", hash, salt));
        }

        [Test]
        public void Hash_DifferentSaltsProduceDifferentHashes()
        {
            var a = PasswordHasher.Hash("samePassword1");
            var b = PasswordHasher.Hash("samePassword1");
            Assert.AreNotEqual(a.salt, b.salt);
            Assert.AreNotEqual(a.hash, b.hash);
        }
    }
}
