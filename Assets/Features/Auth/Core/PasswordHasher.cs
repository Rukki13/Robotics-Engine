using System;
using System.Security.Cryptography;

namespace TruOS.Features.Auth.Core
{
    /// <summary>
    /// PBKDF2 password hashing. NOTE: local stand-in only — real credential
    /// security arrives with the REST backend (Phase 2). Do not treat this as
    /// production-grade protection.
    /// </summary>
    public static class PasswordHasher
    {
        private const int SaltBytes = 16;
        private const int HashBytes = 32;
        private const int Iterations = 100_000;

        public static (string hash, string salt) Hash(string password)
        {
            byte[] salt = new byte[SaltBytes];
            using (var rng = RandomNumberGenerator.Create())
                rng.GetBytes(salt);
            byte[] hash = Derive(password, salt);
            return (Convert.ToBase64String(hash), Convert.ToBase64String(salt));
        }

        public static bool Verify(string password, string hash, string salt)
        {
            if (string.IsNullOrEmpty(hash) || string.IsNullOrEmpty(salt)) return false;
            byte[] saltBytes = Convert.FromBase64String(salt);
            byte[] expected = Convert.FromBase64String(hash);
            byte[] actual = Derive(password, saltBytes);
            return CryptographicOperations.FixedTimeEquals(expected, actual);
        }

        private static byte[] Derive(string password, byte[] salt)
        {
            using var pbkdf2 = new Rfc2898DeriveBytes(
                password, salt, Iterations, HashAlgorithmName.SHA256);
            return pbkdf2.GetBytes(HashBytes);
        }
    }
}
