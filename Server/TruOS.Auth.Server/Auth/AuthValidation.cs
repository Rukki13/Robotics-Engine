using System.Text.RegularExpressions;
namespace TruOS.Auth.Server.Auth;
public static class AuthValidation
{
    public const int MinPasswordLength=8;
    static readonly Regex EmailRegex=new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$",RegexOptions.Compiled);
    public static bool IsValidEmail(string e)=>!string.IsNullOrWhiteSpace(e)&&EmailRegex.IsMatch(e);
    public static bool IsStrongEnough(string p)=>!string.IsNullOrEmpty(p)&&p.Length>=MinPasswordLength;
}
