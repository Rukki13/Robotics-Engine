using Microsoft.Extensions.Configuration;
using TruOS.Auth.Server.Auth;
using Xunit;
public class JwtTokenServiceTests
{
    static JwtTokenService Svc(){
        var cfg=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{
            ["Jwt:Secret"]="TEST-SECRET-AT-LEAST-32-CHARS-LONG-1234",["Jwt:AccessMinutes"]="15",["Jwt:RefreshDays"]="14"}).Build();
        return new JwtTokenService(cfg);
    }
    [Fact] public void Access_RoundTrips(){ var s=Svc(); var t=s.CreateAccessToken("u1","a@b.co"); Assert.True(s.TryValidateAccess(t,out var uid)); Assert.Equal("u1",uid); }
    [Fact] public void Access_RejectsGarbage(){ var s=Svc(); Assert.False(s.TryValidateAccess("not.a.jwt",out _)); }
    [Fact] public void Refresh_HashIsStableAndOpaque(){ var s=Svc(); var r=s.CreateRefreshToken(); Assert.Equal(r.hash,s.HashRefreshToken(r.token)); Assert.NotEqual(r.token,r.hash); }
}
