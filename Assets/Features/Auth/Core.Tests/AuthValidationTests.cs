using NUnit.Framework;
using TruOS.Features.Auth.Core;

namespace TruOS.Features.Auth.Core.Tests
{
    public class AuthValidationTests
    {
        [TestCase("info@truphysics.com", true)]
        [TestCase("a@b.co", true)]
        [TestCase("not-an-email", false)]
        [TestCase("missing@dot", false)]
        [TestCase("", false)]
        public void IsValidEmail_Cases(string email, bool expected)
            => Assert.AreEqual(expected, AuthValidation.IsValidEmail(email));

        [TestCase("12345678", true)]
        [TestCase("1234567", false)]
        [TestCase("", false)]
        public void IsStrongEnough_Cases(string pw, bool expected)
            => Assert.AreEqual(expected, AuthValidation.IsStrongEnough(pw));
    }
}
