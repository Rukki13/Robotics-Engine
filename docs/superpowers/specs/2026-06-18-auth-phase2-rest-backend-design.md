# Auth Phase 2 — REST Backend + RestAuthService Design Spec

**Date:** 2026-06-18
**Status:** Approved (design); pending spec review
**Depends on:** Phase 1 (`docs/superpowers/specs/2026-06-17-auth-module-design.md`) — the `IAuthService` boundary, models, and 4 screens already exist and are verified.

## Summary

Build a real authentication backend and the Unity client adapter that talks to it, replacing the Phase 1 `LocalAuthService` stub behind the existing `IAuthService` seam. The backend is an **ASP.NET Core (.NET 8) Minimal API** with **EF Core + SQLite** and **JWT (access + refresh)**. The Unity side adds **`RestAuthService : IAuthService`** using **`UnityWebRequest`** (WebGL-safe). Swapping is a one-line change: `Auth.Service = new RestAuthService(config)`. No screen/flow code changes except removing the Forgot Password feature (below).

## Goals / Non-Goals

**Goals**
- A standalone, self-hostable ASP.NET Core auth API in a `Server/` folder in this repo.
- Endpoints mapping 1:1 to the `IAuthService` surface (sign in, register pre-check, register complete, authenticated change-password, refresh, sign out).
- Secure password storage (PBKDF2, ported from Phase 1 so hashes are consistent), JWT access+refresh with revocable refresh tokens.
- A WebGL-safe Unity `RestAuthService` adapter that maps responses to the existing `AuthResult`/`AuthError` and persists tokens, with auto-refresh on 401.
- Remove the Forgot Password feature from the client.
- Server integration tests.

**Non-Goals (Phase 2)**
- Email-based password reset / forgot-password (removed entirely).
- OAuth/social login, MFA, account lockout, email verification.
- Production hosting/CD setup (we ship a runnable server + a `Dockerfile`; deployment is the user's).
- Admin UI / user management beyond the auth endpoints.

## Decisions (locked)
- Stack: **ASP.NET Core .NET 8 Minimal API**. DB: **SQLite via EF Core**. Tokens: **JWT access + refresh** (refresh revocable in DB). Email reset: **out** (Forgot Password removed). Location: **`Server/` folder in this repo** (alongside `VzenseBridge/`).

## Architecture

Two units + a shared HTTP/JSON contract.

### Unit 1 — `Server/` (ASP.NET Core Minimal API)
Project: `Server/TruOS.Auth.Server/` (`net8.0`), plus `Server/TruOS.Auth.Server.Tests/` (xUnit).

**Structure (focused, one responsibility per file):**
- `Program.cs` — host setup: EF Core/SQLite, JWT auth, CORS, DI, endpoint registration.
- `Data/AuthDbContext.cs` — EF Core context.
- `Data/Entities/UserEntity.cs` — `Id, Email (unique), PasswordHash, Salt`, profile columns (UserName, CompanyName, BusinessType, Street, City, Postcode, Country, Phone, WebUrl, AvatarPath), timestamps.
- `Data/Entities/RefreshTokenEntity.cs` — `Id, UserId, TokenHash, ExpiresUtc, RevokedUtc?`.
- `Auth/PasswordHasher.cs` — PBKDF2 (ported verbatim from Phase 1 `Auth.Core/PasswordHasher.cs`; SaltBytes=16, HashBytes=32, Iterations=100_000, SHA256).
- `Auth/AuthValidation.cs` — ported from Phase 1 (email regex, min length 8).
- `Auth/JwtTokenService.cs` — issues access tokens (short TTL, e.g. 15 min) and refresh tokens (longer, e.g. 14 days); validates/rotates refresh tokens.
- `Auth/AuthService.cs` — application logic: SignIn, PreCheckRegistration, CompleteRegistration, ChangePassword, Refresh, SignOut over the DbContext.
- `Endpoints/AuthEndpoints.cs` — Minimal API endpoint mapping → `AuthService`, returning the contract DTOs.
- `Contracts/*.cs` — request/response DTOs (shared shape with the Unity adapter).
- `appsettings.json` — `Jwt:Secret`, `Jwt:AccessMinutes`, `Jwt:RefreshDays`, `Cors:AllowedOrigins`, `ConnectionStrings:Sqlite`.
- `Dockerfile` — runnable container.

### Unit 2 — Unity `RestAuthService` (`Assembly-CSharp`, `TruOS.Features.Auth`)
- `RestAuthService.cs : IAuthService` — `UnityWebRequest` calls (POST JSON via Newtonsoft), maps HTTP/JSON → `AuthResult`/`AuthError`, persists tokens, raises the R3 session subject. Auto-refresh on 401 (one retry).
- `SO_AuthServerConfig.cs` — ScriptableObject: base URL, request timeout. (So the URL isn't hard-coded.)
- `SessionStore` extended to also persist the **refresh token** (PlayerPrefs key `auth.refresh`).
- **Mode selection (explicit):** at bootstrap, an installer reads `SO_AuthServerConfig`. If it has a `UseRestBackend` flag enabled and a non-empty base URL, it sets `Auth.Service = new RestAuthService(config)`; otherwise `Auth.Service` stays the `LocalAuthService` stub (offline/desktop default). This is the single switch point — nothing else changes.

## Shared HTTP/JSON contract

Base path `/auth`. All responses on error use `{ "code": "<AuthError>", "message": "<text>" }` where `code` is one of the Phase 1 `AuthError` names. Tokens response shape `TokenResponse`:
```
{ "accessToken": "...", "refreshToken": "...", "userId": "...", "email": "..." }
```

| Method & path | Auth | Request | Success | Maps to |
|---|---|---|---|---|
| `POST /auth/signin` | none | `{email, password}` | `TokenResponse` | `SignInAsync` |
| `POST /auth/register/precheck` | none | `{email, password}` | `200 {}` | `PreCheckRegistrationAsync` |
| `POST /auth/register/complete` | none | `{email, password, profile{...}}` | `TokenResponse` | `CompleteRegistrationAsync` |
| `POST /auth/change-password` | **Bearer** | `{newPassword}` | `200 {}` | `ChangePasswordAsync` |
| `POST /auth/refresh` | none | `{refreshToken}` | `TokenResponse` | adapter internal (401 retry / RestoreSession) |
| `POST /auth/signout` | Bearer | `{refreshToken}` | `200 {}` | `SignOutAsync` (revoke refresh) |

Error mapping: invalid creds → `InvalidCredentials` (401); duplicate email → `EmailInUse` (409); bad email → `EmailInvalid` (400); weak pw → `WeakPassword` (400); unknown account → `AccountNotFound` (404); anything else/5xx/timeout → adapter yields `NetworkError` or `Unknown`.

**Note on `ChangePasswordAsync(identifier, newPassword)`:** the `IAuthService` signature keeps the `identifier` arg, but `RestAuthService` ignores it and changes the **authenticated** user's password (derived from the access token server-side). This preserves the interface while making the operation secure.

## Client flow changes (remove Forgot Password)
- `SC_SignIn`: remove `_forgotPasswordButton`, `OnForgotPassword`, and its listener; remove the "Forgot Password?" element from `SignIn.prefab`.
- `ChangePassword` screen remains, reachable only from `SC_ProfileSetup`'s "Change Password?" link (authenticated). Its `_userNameField` identifier is informational; the server changes the token's user. `AuthFlowController.ChangePasswordIdentifier` is still set from the profile email for display.
- `LocalAuthService` keeps working unchanged (local/desktop/offline mode); only the REST adapter enforces auth on change-password.

## Data flow
Screens → `Auth.Service` (Rest) → `UnityWebRequest` → ASP.NET endpoints → `AuthService` → EF/SQLite. On sign-in/register-complete: server issues access+refresh; adapter stores both via `SessionStore`; `RestoreSession()` validates/refreshes on startup. Access token sent as `Authorization: Bearer` on `change-password`/`signout`; a 401 triggers one `refresh` then retry.

## Error handling
- Server: typed problem responses (`{code,message}` + appropriate HTTP status); never leak stack traces; validation failures return the mapped `AuthError` code.
- Adapter: non-2xx → parse `{code,message}` → `AuthResult.Fail(code,...)`; connection/timeout → `NetworkError`; unparseable → `Unknown`. All calls honor the `CancellationToken`.

## Security notes
- PBKDF2 hashing (ported) — now server-side, which is the real protection (Phase 1's client-side note no longer applies once REST is the backend).
- JWT secret from config/env, never committed. Refresh tokens stored hashed in DB, revocable, rotated on use.
- CORS restricted to configured WebGL origin(s).
- `change-password` requires a valid access token (authenticated self-service); no unauthenticated password reset exists (Forgot Password removed).
- HTTPS assumed in deployment (the user's hosting concern).

## Testing
- Server xUnit integration tests (WebApplicationFactory + SQLite): register-complete → signin → refresh → authenticated change-password → signin-with-new; duplicate email → `EmailInUse`; bad creds → `InvalidCredentials`; change-password without/with token (401 vs 200); refresh with revoked token → 401.
- Ported `PasswordHasher`/`AuthValidation` unit tests on the server side.
- Unity adapter: manual/integration verification against the running server (sign-in, register, token persistence/refresh) — UnityWebRequest is hard to unit-test in EditMode without the server.

## Build order (for the plan)
1. Server project scaffold + EF/SQLite + entities + migration.
2. Port PasswordHasher/AuthValidation + JwtTokenService.
3. AuthService + endpoints + CORS/config.
4. Server integration tests.
5. Unity `SO_AuthServerConfig` + `SessionStore` refresh-token extension.
6. Unity `RestAuthService` + response/error mapping + auto-refresh.
7. Remove Forgot Password from `SC_SignIn`/`SignIn.prefab`.
8. Wire the REST/local mode switch at bootstrap; end-to-end verify against the running server.
