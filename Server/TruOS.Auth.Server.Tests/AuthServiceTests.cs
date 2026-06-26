using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using TruOS.Auth.Server.Auth;
using TruOS.Auth.Server.Contracts;
using TruOS.Auth.Server.Data;
using Xunit;
public class AuthServiceTests
{
    static (AuthService svc, AuthDbContext db) New(){
        var conn=new SqliteConnection("DataSource=:memory:"); conn.Open();
        var db=new AuthDbContext(new DbContextOptionsBuilder<AuthDbContext>().UseSqlite(conn).Options);
        db.Database.EnsureCreated();
        var cfg=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{
            ["Jwt:Secret"]="TEST-SECRET-AT-LEAST-32-CHARS-LONG-1234"}).Build();
        return (new AuthService(db,new JwtTokenService(cfg)), db);
    }
    static ProfileDto P()=>new("Tester",null,null,null,null,null,null,null,null,null);

    [Fact] public async Task Register_Then_SignIn(){
        var (s,_)=New();
        Assert.Equal(AuthError.None, await s.PreCheckAsync(new("a@b.co","password1")));
        var (e,tok)=await s.CompleteAsync(new("a@b.co","password1",P()));
        Assert.Equal(AuthError.None,e); Assert.NotNull(tok);
        var (e2,tok2)=await s.SignInAsync(new("a@b.co","password1"));
        Assert.Equal(AuthError.None,e2); Assert.Equal("a@b.co",tok2!.Email);
    }
    [Fact] public async Task SignIn_WrongPassword(){
        var (s,_)=New(); await s.CompleteAsync(new("a@b.co","password1",P()));
        var (e,_)=await s.SignInAsync(new("a@b.co","nope")); Assert.Equal(AuthError.InvalidCredentials,e);
    }
    [Fact] public async Task PreCheck_Duplicate(){
        var (s,_)=New(); await s.CompleteAsync(new("a@b.co","password1",P()));
        Assert.Equal(AuthError.EmailInUse, await s.PreCheckAsync(new("a@b.co","password1")));
    }
    [Fact] public async Task PreCheck_BadEmail_WeakPw(){
        var (s,_)=New();
        Assert.Equal(AuthError.EmailInvalid, await s.PreCheckAsync(new("nope","password1")));
        Assert.Equal(AuthError.WeakPassword, await s.PreCheckAsync(new("a@b.co","short")));
    }
    [Fact] public async Task ChangePassword_Then_SignInNew(){
        var (s,_)=New(); var (_,tok)=await s.CompleteAsync(new("a@b.co","password1",P()));
        Assert.Equal(AuthError.None, await s.ChangePasswordAsync(tok!.UserId,"newpassword2"));
        Assert.Equal(AuthError.InvalidCredentials,(await s.SignInAsync(new("a@b.co","password1"))).err);
        Assert.Equal(AuthError.None,(await s.SignInAsync(new("a@b.co","newpassword2"))).err);
    }
    [Fact] public async Task Refresh_RotatesAndRevokes(){
        var (s,_)=New(); var (_,tok)=await s.CompleteAsync(new("a@b.co","password1",P()));
        var (e,fresh)=await s.RefreshAsync(tok!.RefreshToken);
        Assert.Equal(AuthError.None,e); Assert.NotNull(fresh);
        // old refresh now revoked
        Assert.Equal(AuthError.InvalidCredentials,(await s.RefreshAsync(tok.RefreshToken)).err);
    }
}
