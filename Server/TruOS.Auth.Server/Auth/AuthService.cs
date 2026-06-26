using Microsoft.EntityFrameworkCore;
using TruOS.Auth.Server.Contracts;
using TruOS.Auth.Server.Data;
namespace TruOS.Auth.Server.Auth;
public class AuthService
{
    readonly AuthDbContext _db; readonly JwtTokenService _jwt;
    public AuthService(AuthDbContext db, JwtTokenService jwt){ _db=db; _jwt=jwt; }

    public async Task<(AuthError err, TokenResponse? tok)> SignInAsync(SignInRequest r){
        var u=await _db.Users.FirstOrDefaultAsync(x=>x.Email==r.Email);
        if(u==null||!PasswordHasher.Verify(r.Password,u.PasswordHash,u.Salt)) return (AuthError.InvalidCredentials,null);
        return (AuthError.None, await IssueAsync(u));
    }
    public async Task<AuthError> PreCheckAsync(RegisterRequest r){
        if(!AuthValidation.IsValidEmail(r.Email)) return AuthError.EmailInvalid;
        if(!AuthValidation.IsStrongEnough(r.Password)) return AuthError.WeakPassword;
        if(await _db.Users.AnyAsync(x=>x.Email==r.Email)) return AuthError.EmailInUse;
        return AuthError.None;
    }
    public async Task<(AuthError err,TokenResponse? tok)> CompleteAsync(CompleteRequest r){
        var pre=await PreCheckAsync(new(r.Email,r.Password)); if(pre!=AuthError.None) return (pre,null);
        var (hash,salt)=PasswordHasher.Hash(r.Password);
        var p=r.Profile;
        var u=new UserEntity{ Id=Guid.NewGuid().ToString("N"), Email=r.Email, PasswordHash=hash, Salt=salt,
            UserName=p.UserName, CompanyName=p.CompanyName, BusinessType=p.BusinessType, Street=p.Street, City=p.City,
            Postcode=p.Postcode, Country=p.Country, Phone=p.Phone, WebUrl=p.WebUrl, AvatarPath=p.AvatarPath, CreatedUtc=DateTime.UtcNow };
        _db.Users.Add(u); await _db.SaveChangesAsync();
        return (AuthError.None, await IssueAsync(u));
    }
    public async Task<AuthError> ChangePasswordAsync(string userId,string newPassword){
        if(!AuthValidation.IsStrongEnough(newPassword)) return AuthError.WeakPassword;
        var u=await _db.Users.FirstOrDefaultAsync(x=>x.Id==userId); if(u==null) return AuthError.AccountNotFound;
        (u.PasswordHash,u.Salt)=PasswordHasher.Hash(newPassword); await _db.SaveChangesAsync(); return AuthError.None;
    }
    public async Task<(AuthError err,TokenResponse? tok)> RefreshAsync(string refreshToken){
        var hash=_jwt.HashRefreshToken(refreshToken);
        var rt=await _db.RefreshTokens.FirstOrDefaultAsync(x=>x.TokenHash==hash);
        if(rt==null||rt.RevokedUtc!=null||rt.ExpiresUtc<DateTime.UtcNow) return (AuthError.InvalidCredentials,null);
        rt.RevokedUtc=DateTime.UtcNow;                                   // rotate
        var u=await _db.Users.FirstAsync(x=>x.Id==rt.UserId);
        var tok=await IssueAsync(u); return (AuthError.None,tok);
    }
    public async Task SignOutAsync(string refreshToken){
        var hash=_jwt.HashRefreshToken(refreshToken);
        var rt=await _db.RefreshTokens.FirstOrDefaultAsync(x=>x.TokenHash==hash);
        if(rt!=null && rt.RevokedUtc==null){ rt.RevokedUtc=DateTime.UtcNow; await _db.SaveChangesAsync(); }
    }
    async Task<TokenResponse> IssueAsync(UserEntity u){
        var access=_jwt.CreateAccessToken(u.Id,u.Email);
        var (raw,h,exp)=_jwt.CreateRefreshToken();
        _db.RefreshTokens.Add(new RefreshTokenEntity{ Id=Guid.NewGuid().ToString("N"), UserId=u.Id, TokenHash=h, ExpiresUtc=exp });
        await _db.SaveChangesAsync();
        return new TokenResponse(access,raw,u.Id,u.Email);
    }
}
