using System.Security.Cryptography;
namespace TruOS.Auth.Server.Auth;
public static class PasswordHasher
{
    const int SaltBytes=16, HashBytes=32, Iterations=100_000;
    public static (string hash,string salt) Hash(string password){
        var salt=RandomNumberGenerator.GetBytes(SaltBytes);
        var hash=Derive(password,salt);
        return (Convert.ToBase64String(hash),Convert.ToBase64String(salt));
    }
    public static bool Verify(string password,string hash,string salt){
        if(string.IsNullOrEmpty(hash)||string.IsNullOrEmpty(salt))return false;
        var expected=Convert.FromBase64String(hash);
        var actual=Derive(password,Convert.FromBase64String(salt));
        return CryptographicOperations.FixedTimeEquals(expected,actual);
    }
    static byte[] Derive(string password,byte[] salt){
        using var k=new Rfc2898DeriveBytes(password,salt,Iterations,HashAlgorithmName.SHA256);
        return k.GetBytes(HashBytes);
    }
}
