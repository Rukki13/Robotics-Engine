using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;
using TruOS.Auth.Server.Auth;
using TruOS.Auth.Server.Contracts;
using TruOS.Auth.Server.Data;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<AuthDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Sqlite") ?? "Data Source=auth.db"));
builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddScoped<AuthService>();
var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? new[]{"http://localhost:8080"};
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod()));
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Secret"]!));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
    o.TokenValidationParameters = new TokenValidationParameters{
        ValidateIssuer=false, ValidateAudience=false, ValidateLifetime=true, IssuerSigningKey=key });
builder.Services.AddAuthorization();

var app = builder.Build();
using (var scope = app.Services.CreateScope()) scope.ServiceProvider.GetRequiredService<AuthDbContext>().Database.Migrate();
app.UseCors(); app.UseAuthentication(); app.UseAuthorization();

static IResult Err(AuthError e) => e switch {
    AuthError.InvalidCredentials => Results.Json(new ErrorResponse("InvalidCredentials","Incorrect e-mail or password."), statusCode:401),
    AuthError.EmailInUse        => Results.Json(new ErrorResponse("EmailInUse","An account with this e-mail already exists."), statusCode:409),
    AuthError.EmailInvalid      => Results.Json(new ErrorResponse("EmailInvalid","Please enter a valid e-mail address."), statusCode:400),
    AuthError.WeakPassword      => Results.Json(new ErrorResponse("WeakPassword","Password must be at least 8 characters."), statusCode:400),
    AuthError.AccountNotFound   => Results.Json(new ErrorResponse("AccountNotFound","No account found."), statusCode:404),
    _                           => Results.Json(new ErrorResponse("Unknown","Unexpected error."), statusCode:500)
};

var g = app.MapGroup("/auth");
g.MapGet("/health", () => Results.Ok("ok")).AllowAnonymous();
g.MapPost("/signin", async (SignInRequest r, AuthService s) => { var (e,t)=await s.SignInAsync(r); return e==AuthError.None? Results.Ok(t): Err(e); });
g.MapPost("/register/precheck", async (RegisterRequest r, AuthService s) => { var e=await s.PreCheckAsync(r); return e==AuthError.None? Results.Ok(): Err(e); });
g.MapPost("/register/complete", async (CompleteRequest r, AuthService s) => { var (e,t)=await s.CompleteAsync(r); return e==AuthError.None? Results.Ok(t): Err(e); });
g.MapPost("/refresh", async (RefreshRequest r, AuthService s) => { var (e,t)=await s.RefreshAsync(r.RefreshToken); return e==AuthError.None? Results.Ok(t): Err(e); });
g.MapPost("/change-password", async (ChangePasswordRequest r, AuthService s, ClaimsPrincipal u) => {
    var uid=u.FindFirstValue("sub") ?? u.FindFirstValue(ClaimTypes.NameIdentifier); if(uid==null) return Results.Unauthorized();
    var e=await s.ChangePasswordAsync(uid, r.NewPassword); return e==AuthError.None? Results.Ok(): Err(e);
}).RequireAuthorization();
g.MapPost("/signout", async (RefreshRequest r, AuthService s) => { await s.SignOutAsync(r.RefreshToken); return Results.Ok(); }).RequireAuthorization();

app.Run();
public partial class Program { }
