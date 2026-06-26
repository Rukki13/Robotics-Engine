using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using TruOS.Auth.Server.Contracts;
using Xunit;
public class AuthFlowTests : IClassFixture<WebApplicationFactory<Program>>
{
    readonly HttpClient _c;
    public AuthFlowTests(WebApplicationFactory<Program> f){ _c=f.CreateClient(); }
    static CompleteRequest Reg(string email)=>new(email,"password1",new(null,null,null,null,null,null,null,null,null,null));

    [Fact] public async Task FullFlow(){
        var email=$"u{Guid.NewGuid():N}@b.co";
        var reg=await _c.PostAsJsonAsync("/auth/register/complete", Reg(email));
        reg.EnsureSuccessStatusCode();
        var tok=await reg.Content.ReadFromJsonAsync<TokenResponse>();
        Assert.NotNull(tok);
        // authenticated change-password
        _c.DefaultRequestHeaders.Authorization=new("Bearer",tok!.AccessToken);
        var cp=await _c.PostAsJsonAsync("/auth/change-password", new ChangePasswordRequest("newpassword2"));
        cp.EnsureSuccessStatusCode();
        // sign in with new password
        var si=await _c.PostAsJsonAsync("/auth/signin", new SignInRequest(email,"newpassword2"));
        si.EnsureSuccessStatusCode();
    }
    [Fact] public async Task ChangePassword_RequiresAuth(){
        var r=await _c.PostAsJsonAsync("/auth/change-password", new ChangePasswordRequest("newpassword2"));
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
    }
    [Fact] public async Task SignIn_BadCreds_401(){
        var r=await _c.PostAsJsonAsync("/auth/signin", new SignInRequest("ghost@b.co","password1"));
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
    }
}
