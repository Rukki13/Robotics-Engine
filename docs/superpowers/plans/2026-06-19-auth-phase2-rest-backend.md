# Auth Phase 2 — REST Backend + RestAuthService Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a standalone ASP.NET Core (.NET 8) auth API (`Server/`) with EF Core/SQLite + JWT, and a Unity `RestAuthService : IAuthService` that talks to it, swapping in behind the existing Phase 1 `IAuthService` seam.

**Architecture:** Minimal API + lightweight custom auth (no ASP.NET Identity). `User`/`RefreshToken` EF entities in SQLite; PBKDF2 hashing + validation ported from Phase 1 `Auth.Core`; JWT access (short) + refresh (revocable, DB-stored hashed). Six endpoints mapping 1:1 to `IAuthService`. Unity adapter uses `UnityWebRequest` (WebGL-safe), persists tokens, auto-refreshes on 401, selected via a `SO_AuthServerConfig.UseRestBackend` flag (local stub stays default).

**Tech Stack:** .NET 8 (SDK installed at `~/.dotnet`; ensure `export PATH="$HOME/.dotnet:$PATH"` and `export DOTNET_ROOT="$HOME/.dotnet"`), ASP.NET Core Minimal API, EF Core 8 + `Microsoft.EntityFrameworkCore.Sqlite`, `Microsoft.AspNetCore.Authentication.JwtBearer`, xUnit + `Microsoft.AspNetCore.Mvc.Testing`. Unity side: UnityWebRequest + Newtonsoft JSON.

## Global Constraints

- Server lives in `Server/TruOS.Auth.Server/`; tests in `Server/TruOS.Auth.Server.Tests/`; a solution at `Server/TruOS.Auth.sln`. Do NOT put server code under `Assets/`.
- PBKDF2 params MUST match Phase 1 exactly: SaltBytes=16, HashBytes=32, Iterations=100_000, `HashAlgorithmName.SHA256`, base64 hash+salt, `FixedTimeEquals` verify. (Hashes stay compatible.)
- Email regex `^[^@\s]+@[^@\s]+\.[^@\s]+$`; password min length 8.
- Error responses: HTTP status + JSON `{ "code": "<AuthError>", "message": "<text>" }` where code ∈ {InvalidCredentials, EmailInUse, EmailInvalid, WeakPassword, AccountNotFound, Unknown}. Token success: `{ "accessToken","refreshToken","userId","email" }`.
- Endpoints: `POST /auth/signin`, `POST /auth/register/precheck`, `POST /auth/register/complete`, `POST /auth/change-password` (Bearer required), `POST /auth/refresh`, `POST /auth/signout` (Bearer). NO forgot/reset endpoint (Forgot Password removed).
- JWT secret + token lifetimes + allowed CORS origins come from config (`appsettings.json` / env); secret never hardcoded/committed. Refresh tokens stored HASHED, revocable, rotated on use.
- Unity adapter is WebGL-safe: `UnityWebRequest` only (never `System.Net.Http.HttpClient`). Implements the exact Phase 1 `IAuthService` surface; `ChangePasswordAsync(identifier,newPassword)` ignores `identifier` and changes the authenticated user.
- No git commits (user commits manually) — end each task by leaving changes in the working tree, NOT committing. (Steps below show `git` only as the logical boundary; skip the actual commit.)
- Run server tests with `dotnet test`; check build with `dotnet build`. The Unity adapter compiles in `Assembly-CSharp` (verify via Unity MCP `read_console`).

## File Structure

```
Server/
  TruOS.Auth.sln
  TruOS.Auth.Server/
    TruOS.Auth.Server.csproj
    Program.cs                         host: EF, JWT, CORS, DI, endpoint mapping
    appsettings.json                   Jwt:Secret/AccessMinutes/RefreshDays, Cors:AllowedOrigins, ConnectionStrings:Sqlite
    appsettings.Development.json
    Dockerfile
    Data/AuthDbContext.cs
    Data/UserEntity.cs
    Data/RefreshTokenEntity.cs
    Auth/PasswordHasher.cs             ported from Phase 1
    Auth/AuthValidation.cs             ported from Phase 1
    Auth/JwtTokenService.cs
    Auth/AuthService.cs                core app logic over DbContext
    Auth/AuthError.cs                  enum (mirrors Phase 1 names)
    Contracts/Dtos.cs                  request/response records
    Migrations/                        EF migrations (generated)
  TruOS.Auth.Server.Tests/
    TruOS.Auth.Server.Tests.csproj
    PasswordHasherTests.cs
    AuthFlowTests.cs                   integration (WebApplicationFactory + SQLite)
Assets/Features/Auth/Scripts/
    SO_AuthServerConfig.cs             ScriptableObject (baseUrl, timeout, useRestBackend)
    RestAuthService.cs                 IAuthService over UnityWebRequest
    SessionStore.cs                    MODIFY: add refresh-token persistence
    AuthBootstrapInstaller.cs          picks Rest vs Local at startup
```

---

### Task 1: Scaffold server solution + EF entities + DbContext

**Files:** Create `Server/TruOS.Auth.sln`, `Server/TruOS.Auth.Server/TruOS.Auth.Server.csproj`, `Program.cs` (minimal), `Data/AuthDbContext.cs`, `Data/UserEntity.cs`, `Data/RefreshTokenEntity.cs`, `appsettings.json`.

**Interfaces:**
- Produces: `AuthDbContext` (`DbSet<UserEntity> Users`, `DbSet<RefreshTokenEntity> RefreshTokens`); `UserEntity` (Id string PK, Email unique, PasswordHash, Salt, profile fields, CreatedUtc); `RefreshTokenEntity` (Id, UserId FK, TokenHash, ExpiresUtc, RevokedUtc?).

- [ ] **Step 1: Create solution + projects + packages**
```bash
cd Server && export PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet"
dotnet new sln -n TruOS.Auth
dotnet new web -n TruOS.Auth.Server -f net8.0
dotnet sln add TruOS.Auth.Server
cd TruOS.Auth.Server
dotnet add package Microsoft.EntityFrameworkCore.Sqlite -v 8.*
dotnet add package Microsoft.EntityFrameworkCore.Design -v 8.*
dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer -v 8.*
```
Expected: projects restore with no errors.

- [ ] **Step 2: `Data/UserEntity.cs`**
```csharp
namespace TruOS.Auth.Server.Data;
public class UserEntity
{
    public string Id { get; set; } = default!;
    public string Email { get; set; } = default!;
    public string PasswordHash { get; set; } = default!;
    public string Salt { get; set; } = default!;
    public string? UserName { get; set; }
    public string? CompanyName { get; set; }
    public string? BusinessType { get; set; }
    public string? Street { get; set; }
    public string? City { get; set; }
    public string? Postcode { get; set; }
    public string? Country { get; set; }
    public string? Phone { get; set; }
    public string? WebUrl { get; set; }
    public string? AvatarPath { get; set; }
    public DateTime CreatedUtc { get; set; }
}
```

- [ ] **Step 3: `Data/RefreshTokenEntity.cs`**
```csharp
namespace TruOS.Auth.Server.Data;
public class RefreshTokenEntity
{
    public string Id { get; set; } = default!;
    public string UserId { get; set; } = default!;
    public string TokenHash { get; set; } = default!;   // SHA-256 of the refresh token
    public DateTime ExpiresUtc { get; set; }
    public DateTime? RevokedUtc { get; set; }
}
```

- [ ] **Step 4: `Data/AuthDbContext.cs`**
```csharp
using Microsoft.EntityFrameworkCore;
namespace TruOS.Auth.Server.Data;
public class AuthDbContext : DbContext
{
    public AuthDbContext(DbContextOptions<AuthDbContext> options) : base(options) { }
    public DbSet<UserEntity> Users => Set<UserEntity>();
    public DbSet<RefreshTokenEntity> RefreshTokens => Set<RefreshTokenEntity>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<UserEntity>().HasIndex(u => u.Email).IsUnique();
        b.Entity<RefreshTokenEntity>().HasIndex(r => r.TokenHash);
    }
}
```

- [ ] **Step 5: minimal `Program.cs` + `appsettings.json`** (just enough to build + register the DbContext)
```csharp
using Microsoft.EntityFrameworkCore;
using TruOS.Auth.Server.Data;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<AuthDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Sqlite") ?? "Data Source=auth.db"));
var app = builder.Build();
app.MapGet("/health", () => Results.Ok("ok"));
app.Run();

public partial class Program { }   // for WebApplicationFactory in tests
```
`appsettings.json`:
```json
{
  "ConnectionStrings": { "Sqlite": "Data Source=auth.db" },
  "Jwt": { "Secret": "DEV-ONLY-CHANGE-ME-32+characters-long-secret", "AccessMinutes": 15, "RefreshDays": 14 },
  "Cors": { "AllowedOrigins": [ "http://localhost:8080" ] }
}
```

- [ ] **Step 6: Create the initial migration + verify build**
```bash
export PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet"
dotnet tool install --global dotnet-ef --version 8.* 2>/dev/null; export PATH="$HOME/.dotnet/tools:$PATH"
cd Server/TruOS.Auth.Server
dotnet ef migrations add InitialCreate
dotnet build
```
Expected: build succeeds; `Migrations/` created.

- [ ] **Step 7: leave in working tree** (no commit). Logical boundary: `Server/` scaffold + entities + context + initial migration.

---

### Task 2: Port PasswordHasher + AuthValidation + AuthError (TDD)

**Files:** Create `Auth/PasswordHasher.cs`, `Auth/AuthValidation.cs`, `Auth/AuthError.cs`; create test project `Server/TruOS.Auth.Server.Tests/` + `PasswordHasherTests.cs`.

**Interfaces:**
- Produces: `PasswordHasher.Hash(string) -> (string hash, string salt)`, `PasswordHasher.Verify(string,string,string) -> bool`; `AuthValidation.IsValidEmail(string)`, `IsStrongEnough(string)`, `MinPasswordLength=8`; `enum AuthError { None, InvalidCredentials, EmailInUse, EmailInvalid, WeakPassword, AccountNotFound, Unknown }`.

- [ ] **Step 1: create test project**
```bash
cd Server && export PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet"
dotnet new xunit -n TruOS.Auth.Server.Tests -f net8.0
dotnet sln add TruOS.Auth.Server.Tests
cd TruOS.Auth.Server.Tests
dotnet add reference ../TruOS.Auth.Server
dotnet add package Microsoft.AspNetCore.Mvc.Testing -v 8.*
dotnet add package Microsoft.EntityFrameworkCore.Sqlite -v 8.*
```

- [ ] **Step 2: `AuthError.cs`**
```csharp
namespace TruOS.Auth.Server.Auth;
public enum AuthError { None, InvalidCredentials, EmailInUse, EmailInvalid, WeakPassword, AccountNotFound, Unknown }
```

- [ ] **Step 3: failing `PasswordHasherTests.cs`**
```csharp
using TruOS.Auth.Server.Auth;
using Xunit;
public class PasswordHasherTests
{
    [Fact] public void Verify_TrueForCorrect() { var (h,s)=PasswordHasher.Hash("password1"); Assert.True(PasswordHasher.Verify("password1",h,s)); }
    [Fact] public void Verify_FalseForWrong() { var (h,s)=PasswordHasher.Hash("password1"); Assert.False(PasswordHasher.Verify("nope",h,s)); }
    [Fact] public void Hash_NotPlaintext_DifferentSalts() { var a=PasswordHasher.Hash("password1"); var b=PasswordHasher.Hash("password1"); Assert.NotEqual("password1",a.hash); Assert.NotEqual(a.salt,b.salt); }
    [Theory]
    [InlineData("a@b.co",true)][InlineData("nope",false)][InlineData("",false)]
    public void Email(string e,bool ok)=>Assert.Equal(ok,AuthValidation.IsValidEmail(e));
    [Theory][InlineData("12345678",true)][InlineData("short",false)]
    public void Pw(string p,bool ok)=>Assert.Equal(ok,AuthValidation.IsStrongEnough(p));
}
```

- [ ] **Step 4: run — verify FAIL** `dotnet test --filter PasswordHasherTests` → fails to compile (types missing).

- [ ] **Step 5: `Auth/PasswordHasher.cs`** (ported, identical params)
```csharp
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
```

- [ ] **Step 6: `Auth/AuthValidation.cs`**
```csharp
using System.Text.RegularExpressions;
namespace TruOS.Auth.Server.Auth;
public static class AuthValidation
{
    public const int MinPasswordLength=8;
    static readonly Regex EmailRegex=new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$",RegexOptions.Compiled);
    public static bool IsValidEmail(string e)=>!string.IsNullOrWhiteSpace(e)&&EmailRegex.IsMatch(e);
    public static bool IsStrongEnough(string p)=>!string.IsNullOrEmpty(p)&&p.Length>=MinPasswordLength;
}
```

- [ ] **Step 7: run — verify PASS** `dotnet test --filter PasswordHasherTests` → all pass. Leave in working tree.

---

### Task 3: JwtTokenService (TDD)

**Files:** Create `Auth/JwtTokenService.cs`; `Server/TruOS.Auth.Server.Tests/JwtTokenServiceTests.cs`.

**Interfaces:**
- Produces: `JwtTokenService(IConfiguration)` with `string CreateAccessToken(string userId,string email)`, `(string token,string hash,DateTime expiresUtc) CreateRefreshToken()`, `string HashRefreshToken(string token)`, `bool TryValidateAccess(string token, out string userId)`.

- [ ] **Step 1: failing test `JwtTokenServiceTests.cs`**
```csharp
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
```

- [ ] **Step 2: run — verify FAIL.** `dotnet test --filter JwtTokenServiceTests`.

- [ ] **Step 3: `Auth/JwtTokenService.cs`**
```csharp
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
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
```

- [ ] **Step 4: run — verify PASS.** Leave in working tree.

---

### Task 4: AuthService — core flows over DbContext (TDD)

**Files:** Create `Auth/AuthService.cs`, `Contracts/Dtos.cs`; `Server/TruOS.Auth.Server.Tests/AuthServiceTests.cs`.

**Interfaces:**
- Consumes: `AuthDbContext`, `PasswordHasher`, `AuthValidation`, `JwtTokenService`, `AuthError`.
- Produces (records in `Contracts/Dtos.cs`): `record SignInRequest(string Email,string Password)`, `record RegisterRequest(string Email,string Password)`, `record ProfileDto(string? UserName,string? CompanyName,string? BusinessType,string? Street,string? City,string? Postcode,string? Country,string? Phone,string? WebUrl,string? AvatarPath)`, `record CompleteRequest(string Email,string Password,ProfileDto Profile)`, `record ChangePasswordRequest(string NewPassword)`, `record RefreshRequest(string RefreshToken)`, `record TokenResponse(string AccessToken,string RefreshToken,string UserId,string Email)`, `record ErrorResponse(string Code,string Message)`.
- Produces (`AuthService`): `Task<(AuthError err, TokenResponse? tok)> SignInAsync(SignInRequest)`, `Task<AuthError> PreCheckAsync(RegisterRequest)`, `Task<(AuthError,TokenResponse?)> CompleteAsync(CompleteRequest)`, `Task<AuthError> ChangePasswordAsync(string userId,string newPassword)`, `Task<(AuthError,TokenResponse?)> RefreshAsync(string refreshToken)`, `Task SignOutAsync(string refreshToken)`.

- [ ] **Step 1: `Contracts/Dtos.cs`** (the records above — write them all out)
```csharp
namespace TruOS.Auth.Server.Contracts;
public record SignInRequest(string Email, string Password);
public record RegisterRequest(string Email, string Password);
public record ProfileDto(string? UserName,string? CompanyName,string? BusinessType,string? Street,string? City,string? Postcode,string? Country,string? Phone,string? WebUrl,string? AvatarPath);
public record CompleteRequest(string Email, string Password, ProfileDto Profile);
public record ChangePasswordRequest(string NewPassword);
public record RefreshRequest(string RefreshToken);
public record TokenResponse(string AccessToken, string RefreshToken, string UserId, string Email);
public record ErrorResponse(string Code, string Message);
```

- [ ] **Step 2: failing `AuthServiceTests.cs`** (in-memory SQLite)
```csharp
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
```

- [ ] **Step 3: run — verify FAIL.** `dotnet test --filter AuthServiceTests`.

- [ ] **Step 4: `Auth/AuthService.cs`**
```csharp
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
    public async Task<(AuthError,TokenResponse?)> CompleteAsync(CompleteRequest r){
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
    public async Task<(AuthError,TokenResponse?)> RefreshAsync(string refreshToken){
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
```

- [ ] **Step 5: run — verify PASS.** `dotnet test --filter AuthServiceTests`. Leave in working tree.

---

### Task 5: Endpoints + JWT auth + CORS + error mapping + integration tests

**Files:** Modify `Program.cs`; create `Server/TruOS.Auth.Server.Tests/AuthFlowTests.cs`.

**Interfaces:**
- Consumes: `AuthService`, `JwtTokenService`, all DTOs, `AuthError`.
- Produces: the 6 HTTP endpoints + `{code,message}` error contract; DI registration of `AuthService`/`JwtTokenService`; CORS policy; JWT bearer auth for protected endpoints.

- [ ] **Step 1: full `Program.cs`**
```csharp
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
```

- [ ] **Step 2: failing integration test `AuthFlowTests.cs`**
```csharp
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
```
Note: `WebApplicationFactory` uses the configured SQLite file; tests run against a real migrated DB (use a unique email per run as above). Expected FAIL before Program.cs endpoints exist.

- [ ] **Step 3: run — verify FAIL then implement (Step 1 already has the impl) → run PASS.**
`dotnet test` → all server tests pass. Leave in working tree.

---

### Task 6: Dockerfile + README + manual run check

**Files:** Create `Server/TruOS.Auth.Server/Dockerfile`, `Server/README.md`.

- [ ] **Step 1: `Dockerfile`**
```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish TruOS.Auth.Server/TruOS.Auth.Server.csproj -c Release -o /app
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet","TruOS.Auth.Server.dll"]
```

- [ ] **Step 2: `Server/README.md`** — how to run (`dotnet run`), config (Jwt:Secret via env `Jwt__Secret`), CORS origins, the endpoint list, and the security note (set a real secret, run behind HTTPS).

- [ ] **Step 3: manual smoke run**
```bash
export PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet"
cd Server/TruOS.Auth.Server && dotnet run &  # starts on :5xxx or configured
curl -s localhost:8080/auth/health || curl -s http://localhost:5000/auth/health
```
Expected: `ok`. Stop the process. Leave in working tree.

---

### Task 7: Unity — SO_AuthServerConfig + SessionStore refresh token

**Files:** Create `Assets/Features/Auth/Scripts/SO_AuthServerConfig.cs`; Modify `Assets/Features/Auth/Scripts/SessionStore.cs`.

**Interfaces:**
- Produces: `SO_AuthServerConfig : ScriptableObject` with `string BaseUrl`, `int TimeoutSeconds`, `bool UseRestBackend`; `SessionStore.SaveTokens(AuthSession session, string refreshToken)`, `SessionStore.LoadRefreshToken() -> string`, and `Clear()` also clears the refresh key.

- [ ] **Step 1: `SO_AuthServerConfig.cs`**
```csharp
using UnityEngine;
namespace TruOS.Features.Auth
{
    [CreateAssetMenu(menuName = "TruOS/Auth Server Config", fileName = "AuthServerConfig")]
    public class SO_AuthServerConfig : ScriptableObject
    {
        [Tooltip("Base URL of the REST auth server, e.g. https://auth.example.com")]
        public string BaseUrl = "http://127.0.0.1:8080";
        public int TimeoutSeconds = 15;
        [Tooltip("When true, the app uses RestAuthService; otherwise the local stub.")]
        public bool UseRestBackend = false;
    }
}
```

- [ ] **Step 2: extend `SessionStore.cs`** — add a refresh-token key + methods (keep existing API):
```csharp
        private const string KRefresh = "auth.refresh";
        public static void SaveTokens(AuthSession session, string refreshToken)
        {
            Save(session);
            PlayerPrefs.SetString(KRefresh, refreshToken ?? string.Empty);
            PlayerPrefs.Save();
        }
        public static string LoadRefreshToken() => PlayerPrefs.GetString(KRefresh, null);
```
And in `Clear()` add `PlayerPrefs.DeleteKey(KRefresh);`.

- [ ] **Step 3: verify compile** via Unity MCP `refresh_unity` + `read_console` (errors) → none. Leave in working tree.

---

### Task 8: Unity — RestAuthService + bootstrap mode switch

**Files:** Create `Assets/Features/Auth/Scripts/RestAuthService.cs`, `Assets/Features/Auth/Scripts/AuthBootstrapInstaller.cs`.

**Interfaces:**
- Consumes: `IAuthService`, `AuthSession`, `AuthResult`, `AuthError` (Phase 1), `UserProfile`, `SessionStore`, `SO_AuthServerConfig`, R3, UniTask, Newtonsoft, `UnityWebRequest`.
- Produces: `RestAuthService : IAuthService` (ctor takes `SO_AuthServerConfig`); `AuthBootstrapInstaller : MonoBehaviour` with a serialized `SO_AuthServerConfig _config` that, in `Awake`, sets `Auth.Service = _config != null && _config.UseRestBackend && !string.IsNullOrEmpty(_config.BaseUrl) ? new RestAuthService(_config) : Auth.Service`.

- [ ] **Step 1: `RestAuthService.cs`** — full implementation
```csharp
using System;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using R3;
using TruOS.Features.Auth.Core;
using UnityEngine.Networking;

namespace TruOS.Features.Auth
{
    /// <summary>IAuthService backed by the REST auth server (UnityWebRequest, WebGL-safe).</summary>
    public sealed class RestAuthService : IAuthService
    {
        private readonly SO_AuthServerConfig _cfg;
        private readonly Subject<AuthSession> _sessionChanged = new();
        private string _accessToken;
        private string _refreshToken;

        public AuthSession CurrentSession { get; private set; }
        public bool IsSignedIn => CurrentSession != null;
        public Observable<AuthSession> OnSessionChanged => _sessionChanged;

        public RestAuthService(SO_AuthServerConfig cfg) => _cfg = cfg;

        public void RestoreSession()
        {
            _refreshToken = SessionStore.LoadRefreshToken();
            CurrentSession = SessionStore.Load();
            _accessToken = CurrentSession?.Token;
            _sessionChanged.OnNext(CurrentSession);
        }

        public async UniTask<AuthResult> SignInAsync(string email, string password, CancellationToken ct)
            => await PostTokenAsync("/auth/signin", new { email, password }, ct);

        public async UniTask<AuthResult> PreCheckRegistrationAsync(string email, string password, CancellationToken ct)
            => await PostOkAsync("/auth/register/precheck", new { email, password }, requireAuth: false, ct);

        public async UniTask<AuthResult> CompleteRegistrationAsync(string email, string password, UserProfile p, CancellationToken ct)
            => await PostTokenAsync("/auth/register/complete", new {
                email, password,
                profile = new { userName=p.UserName, companyName=p.CompanyName, businessType=p.BusinessType,
                    street=p.Street, city=p.City, postcode=p.Postcode, country=p.Country, phone=p.Phone, webUrl=p.WebUrl, avatarPath=p.AvatarPath }
            }, ct);

        // identifier ignored: server changes the authenticated user's password
        public async UniTask<AuthResult> ChangePasswordAsync(string identifier, string newPassword, CancellationToken ct)
            => await PostOkAsync("/auth/change-password", new { newPassword }, requireAuth: true, ct);

        public async UniTask SignOutAsync()
        {
            if (!string.IsNullOrEmpty(_refreshToken))
                await PostOkAsync("/auth/signout", new { refreshToken = _refreshToken }, requireAuth: true, CancellationToken.None);
            CurrentSession = null; _accessToken = null; _refreshToken = null;
            SessionStore.Clear(); _sessionChanged.OnNext(null);
        }

        // ---- helpers ----
        private async UniTask<AuthResult> PostTokenAsync(string path, object body, CancellationToken ct)
        {
            var (ok, status, json) = await SendAsync(path, body, requireAuth:false, ct);
            if (ok) { ApplyToken(json); return AuthResult.Ok(); }
            return MapError(status, json);
        }

        private async UniTask<AuthResult> PostOkAsync(string path, object body, bool requireAuth, CancellationToken ct)
        {
            var (ok, status, json) = await SendAsync(path, body, requireAuth, ct);
            if (ok) return AuthResult.Ok();
            if (status == 401 && requireAuth && await TryRefreshAsync(ct))
            {
                (ok, status, json) = await SendAsync(path, body, requireAuth, ct);
                if (ok) return AuthResult.Ok();
            }
            return MapError(status, json);
        }

        private async UniTask<bool> TryRefreshAsync(CancellationToken ct)
        {
            if (string.IsNullOrEmpty(_refreshToken)) return false;
            var (ok, _, json) = await SendAsync("/auth/refresh", new { refreshToken = _refreshToken }, requireAuth:false, ct);
            if (ok) { ApplyToken(json); return true; }
            return false;
        }

        private void ApplyToken(string json)
        {
            var t = JsonConvert.DeserializeObject<TokenDto>(json);
            _accessToken = t.accessToken; _refreshToken = t.refreshToken;
            CurrentSession = new AuthSession { Token = t.accessToken, UserId = t.userId, Email = t.email };
            SessionStore.SaveTokens(CurrentSession, _refreshToken);
            _sessionChanged.OnNext(CurrentSession);
        }

        private AuthResult MapError(long status, string json)
        {
            try {
                var e = JsonConvert.DeserializeObject<ErrorDto>(json);
                if (e != null && !string.IsNullOrEmpty(e.code) && Enum.TryParse<AuthError>(e.code, out var code))
                    return AuthResult.Fail(code, e.message);
            } catch { }
            if (status == 0) return AuthResult.Fail(AuthError.NetworkError, "Network error. Check your connection.");
            return AuthResult.Fail(AuthError.Unknown, "Unexpected error (" + status + ").");
        }

        private async UniTask<(bool ok, long status, string json)> SendAsync(string path, object body, bool requireAuth, CancellationToken ct)
        {
            using var req = new UnityWebRequest(_cfg.BaseUrl.TrimEnd('/') + path, "POST");
            byte[] payload = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(body));
            req.uploadHandler = new UploadHandlerRaw(payload);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            if (requireAuth && !string.IsNullOrEmpty(_accessToken)) req.SetRequestHeader("Authorization", "Bearer " + _accessToken);
            req.timeout = _cfg.TimeoutSeconds;
            try { await req.SendWebRequest().WithCancellation(ct); } catch (UnityWebRequestException) { }
            bool ok = req.result == UnityWebRequest.Result.Success;
            return (ok, req.responseCode, req.downloadHandler != null ? req.downloadHandler.text : "");
        }

        [Serializable] private class TokenDto { public string accessToken; public string refreshToken; public string userId; public string email; }
        [Serializable] private class ErrorDto { public string code; public string message; }
    }
}
```

- [ ] **Step 2: `AuthBootstrapInstaller.cs`**
```csharp
using UnityEngine;
namespace TruOS.Features.Auth
{
    /// <summary>Selects the auth backend at startup: REST when configured, else the local stub.</summary>
    public class AuthBootstrapInstaller : MonoBehaviour
    {
        [SerializeField] private SO_AuthServerConfig _config;
        private void Awake()
        {
            if (_config != null && _config.UseRestBackend && !string.IsNullOrEmpty(_config.BaseUrl))
                Auth.Service = new RestAuthService(_config);
            // else: leave Auth.Service as the default LocalAuthService stub
        }
    }
}
```

- [ ] **Step 3: verify compile** via Unity MCP `refresh_unity` + `read_console` (errors). Confirm `UnityWebRequestException`, `R3`, `Newtonsoft`, UniTask resolve. (Note: `AuthError.NetworkError` already exists in Phase 1.) Leave in working tree.

- [ ] **Step 4: manual end-to-end (when a server is running)** — create an `AuthServerConfig` asset (`UseRestBackend=true`, `BaseUrl` of the running server), put an `AuthBootstrapInstaller` referencing it in `Home.unity`, run the server (`dotnet run`), enter Play, register → sign in → verify the account row appears in `auth.db` and a session persists. (This is manual; UnityWebRequest isn't EditMode-unit-testable.)

---

## Self-Review

**Spec coverage:**
- ASP.NET Core Minimal API + EF/SQLite + entities → Task 1 ✓
- Ported PBKDF2 + validation (exact params) → Task 2 ✓
- JWT access+refresh, revocable/rotated → Tasks 3,4 ✓
- AuthService flows (signin/precheck/complete/change/refresh/signout) → Task 4 ✓
- Endpoints 1:1, `change-password` Bearer-required, no reset endpoint, `{code,message}` errors, CORS, config → Task 5 ✓
- Dockerfile + README → Task 6 ✓
- `SO_AuthServerConfig`, `SessionStore` refresh extension → Task 7 ✓
- `RestAuthService` (UnityWebRequest, mapping, auto-refresh), mode switch → Task 8 ✓
- Forgot Password removed from client → `SC_SignIn` script already edited (this session); the SignIn prefab's leftover forgot element is addressed in the deferred eyes-on UI pass (noted in `.git/sdd/progress.md`). ✓
- Server tests (integration + unit) → Tasks 2,3,4,5 ✓

**Placeholder scan:** none — all steps have concrete code/commands. `Jwt:Secret` dev value is explicitly a placeholder to be overridden by env in prod (documented in Task 6 README), not a plan gap.

**Type consistency:** DTO record names (`SignInRequest`, `CompleteRequest`, `ProfileDto`, `TokenResponse`, `ErrorResponse`, `RefreshRequest`, `ChangePasswordRequest`) consistent across Tasks 4/5/8. `AuthService` method signatures match between Task 4 definition and Task 5 endpoint calls. `AuthError` enum identical names server-side (Task 2) and mapped client-side from the same strings (Task 8) — note the server enum omits `PasswordMismatch`/`NetworkError` (client-only concerns); the client maps unknown/[]`status==0` to `NetworkError`. `TokenDto`/`ErrorDto` field names match the server's camelCase JSON (`accessToken`, etc.; ASP.NET serializes camelCase by default). `RestAuthService` implements the exact Phase 1 `IAuthService` surface.
```
