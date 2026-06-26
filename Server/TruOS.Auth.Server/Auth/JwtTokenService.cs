using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
namespace TruOS.Auth.Server.Auth;
public class JwtTokenService
{
    readonly byte[] _key; readonly int _accessMin, _refreshDays;
    public JwtTokenService(IConfiguration cfg){
        _key=Encoding.UTF8.GetBytes(cfg["Jwt:Secret"] ?? throw new InvalidOperationException("Jwt:Secret missing"));
        _accessMin=int.Parse(cfg["Jwt:AccessMinutes"] ?? "15");
        _refreshDays=int.Parse(cfg["Jwt:RefreshDays"] ?? "14");
    }
    public string CreateAccessToken(string userId,string email){
        var creds=new SigningCredentials(new SymmetricSecurityKey(_key),SecurityAlgorithms.HmacSha256);
        var token=new JwtSecurityToken(
            claims:new[]{ new Claim(JwtRegisteredClaimNames.Sub,userId), new Claim(JwtRegisteredClaimNames.Email,email) },
            expires:DateTime.UtcNow.AddMinutes(_accessMin), signingCredentials:creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
    public (string token,string hash,DateTime expiresUtc) CreateRefreshToken(){
        var raw=Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        return (raw,HashRefreshToken(raw),DateTime.UtcNow.AddDays(_refreshDays));
    }
    public string HashRefreshToken(string token)=>Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    public bool TryValidateAccess(string token,out string userId){
        userId=""; var handler=new JwtSecurityTokenHandler();
        try{
            var p=handler.ValidateToken(token,new TokenValidationParameters{
                ValidateIssuer=false,ValidateAudience=false,ValidateLifetime=true,
                IssuerSigningKey=new SymmetricSecurityKey(_key)},out _);
            userId=p.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? p.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            return !string.IsNullOrEmpty(userId);
        }catch{ return false; }
    }
}
