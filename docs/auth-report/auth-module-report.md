# Authentication Module — Engineering Report

**Project:** TruOS / CityClean robotics-engine (Unity 6000.3.8f1)
**Date:** 2026-06-21
**Scope:** End-to-end authentication for the Unity configurator — UI, client logic, and a REST backend.

---

## 1. Executive summary

The auth module is delivered in two phases behind a single swappable seam (`IAuthService`):

- **Phase 1 — Unity client + local stub:** four screens (Sign In, Register, Profile, Change Password), a pure/testable logic core, a platform-aware startup gate (WebGL enforces sign-in; desktop can skip), and a fully working **offline** `LocalAuthService`.
- **Phase 2 — REST backend + adapter:** a standalone **ASP.NET Core 8** auth API (EF Core/SQLite, JWT access+refresh) and a WebGL-safe Unity `RestAuthService` that drops in behind the same interface with **zero changes to screens or flow**.

**Status:** Functionally complete and verified. **41 automated tests pass** (21 client-core + 20 server). All four screens were rebuilt to match the Figma designs. Nothing is committed yet (by request — commits are handled manually).

---

## 2. The screens (live, in-engine)

Rendered in Play mode against the Figma file `CONfiGURATOR - FINAL`. Forgot-Password was intentionally removed (no secure unauthenticated reset without email infrastructure).

### Sign In
![Sign In](screenshots/01-signin.png)

### Register
![Register](screenshots/02-register.png)

### Profile (complete registration)
![Profile](screenshots/03-profile.png)

### Change Password
![Change Password](screenshots/04-changepassword.png)

---

## 3. Architecture

Two layers on the client, one service on the server, joined by an HTTP/JSON contract. The **`IAuthService` interface is the single swap point** — the UI never knows whether it's talking to the local stub or the real server.

```
            ┌─────────────────────────── Unity client ───────────────────────────┐
  Screens   │  SC_SignIn / SC_Register / SC_ProfileSetup / SC_ChangePassword       │
 (views)    │  + WC_PasswordField (reusable)        ── MonoBehaviourR3 + IScreen   │
            │            │ calls                                                    │
 routing    │  AppRouter (route-per-screen) ◀── AuthGate (startup) ◀── Bootstrap   │
            │            │                                                          │
 service    │  Auth.Service : IAuthService  ──┬── LocalAuthService (stub, offline) │
 (seam)     │                                 └── RestAuthService (UnityWebRequest)─┼──HTTP──┐
            │  AuthFlowController (staged register state) · SessionStore (tokens)  │        │
 logic core │  Auth.Core asmdef: AuthCore · PasswordHasher(PBKDF2) · AuthValidation│        │
            └─────────────────────────────────────────────────────────────────────┘        │
                                                                                             ▼
            ┌──────────────── ASP.NET Core 8 server (Server/) ───────────────┐
            │  Minimal API endpoints (/auth/*)  →  AuthService                │
            │  JwtTokenService (access+refresh)  ·  PasswordHasher (PBKDF2)   │
            │  EF Core → SQLite (Users, RefreshTokens)                        │
            └────────────────────────────────────────────────────────────────┘
```

**Key boundary decisions**
- **`Auth.Core` is a dependency-free assembly** (`asmdef`, `noEngineReferences`) — no UnityEngine, no UniTask — which is what makes the credential/validation logic unit-testable outside the editor.
- The **same PBKDF2 hashing** (SaltBytes 16, HashBytes 32, 100 000 iterations, SHA-256, `FixedTimeEquals`) is used client-side and server-side, so hashes are consistent across the swap.
- **Stateless JWT** access tokens + **revocable, rotated** refresh tokens (stored hashed in the DB).
- **Platform gate:** `AuthGate` enforces sign-in on WebGL (`#if UNITY_WEBGL && !UNITY_EDITOR`) and allows skip on desktop; auto-login on a valid stored session.

---

## 4. By the numbers

### Code size (production C#, non-blank lines)

| Area | Files | LOC |
|---|---:|---:|
| Unity `Auth.Core` (pure logic asmdef) | 9 | 212 |
| Unity auth glue (`Assembly-CSharp`) | 11 | 366 |
| Unity UI scripts (`SC_*`, `WC_*`) | 5 | 411 |
| ASP.NET Core server (source) | 10 | 219 |
| **Total production** | **35** | **1,208** |
| Automated tests (Unity + server) | 7 | 244 |

### Surface area

| Thing | Count | Detail |
|---|---:|---|
| Screens | 4 | SignIn, Register, ProfileSetup, ChangePassword |
| Reusable widgets | 1 | `WC_PasswordField` (used on all password inputs) |
| Prefabs | 5 | 4 screens + the shared password field |
| Routes | 5 | `auth` parent + 4 children |
| REST endpoints | 6 | signin, register/precheck, register/complete, change-password, refresh, signout (+ health) |
| Domain models | 5 (client) + 2 entities + 8 DTOs | AuthResult, AuthError, AuthSession, UserAccount, UserProfile / UserEntity, RefreshTokenEntity |

### Tests

| Suite | Tests | What they cover |
|---|---:|---|
| Unity `Auth.Core.Tests` | **21** | PBKDF2 hash/verify, email/password validation, register→sign-in, wrong password, duplicate email, change-password, repository persistence |
| Server `TruOS.Auth.Server.Tests` | **20** | JWT round-trip + rejection, refresh rotation/revocation, full HTTP flow, auth-gate (401 without token), bad-creds 401, duplicate/weak/invalid cases |
| **Total** | **41** | all passing |

> The UI screens are deliberately thin (views only) — business logic lives in `Auth.Core`/`AuthService`, which is why ~80% of the logic is covered by fast, editor-independent tests.

---

## 5. Maintainability

**Strong points**

- **Single swap seam.** Moving from the offline stub to the real server is one line (`Auth.Service = new RestAuthService(config)`), gated by an inspector flag on `SO_AuthServerConfig`. No screen, route, or flow code changes — proven by the fact Phase 2 added zero edits to the four `SC_*` screens.
- **Small, single-responsibility files.** Average production file ≈ **35 LOC**; the largest screen (`SC_ProfileSetup`) is ~120 LOC and is pure view wiring. Nothing is a "god class."
- **Logic isolated from Unity.** `Auth.Core` compiles without the engine, so the rules (hashing, validation, account CRUD, sign-in/register/change) are unit-tested in milliseconds and reused verbatim on the server.
- **Consistent project conventions.** Follows the existing codebase patterns: `SC_`=screen, `WC_`=widget, `MonoBehaviourR3` + R3 reactive, `UniTask` async, per-feature folders, route-per-screen via the existing `AppRouter`.
- **Shared contract, not duplicated logic.** The error vocabulary (`AuthError`) and PBKDF2 parameters are identical on both sides, so a change in one place has an obvious mirror.
- **Test-first on all core/server logic** (TDD red→green captured per task), so regressions surface immediately.

**Known debt / follow-ups (all triaged, none blocking)**
- `JwtTokenService` could fail-fast on a too-short secret (library rejects it anyway).
- `RefreshTokens.UserId` has no FK constraint (no account-deletion flow exists yet).
- `RestAuthService` doesn't abort an in-flight request on cancellation (bounded by `timeout`).
- A few cosmetic test-hygiene items (one test class without a namespace, shared `HttpClient`).
- **UI:** screens match Figma; final pixel-polish (exact paddings/typography weights) is best finished eyes-on in the editor.

---

## 6. Scalability

| Dimension | Current | Path forward |
|---|---|---|
| **Statelessness** | JWT access tokens carry identity; no server session affinity needed | Horizontally scale the API behind a load balancer with no sticky sessions |
| **Database** | SQLite via EF Core (zero-infra, self-host) | Swap the provider to **PostgreSQL/SQL Server in one line** (`UseNpgsql(...)`) — EF Core abstracts it; entities/queries unchanged |
| **Sessions** | Refresh tokens stored hashed, revocable, rotated on use | Add reuse-detection chains, device list, sliding expiry without schema upheaval |
| **Concurrency** | Per-request `AuthService` (scoped DI), unique email index enforces no duplicates | Connection pooling + Postgres for multi-instance writes |
| **Deployment** | `Dockerfile` (multi-stage) provided; configurable via env (`Jwt__Secret`, CORS origins, connection string) | Containerized deploy anywhere; secrets via env/secret store |
| **Client platforms** | WebGL-safe (`UnityWebRequest`, no `HttpClient`/threads); desktop offline via local stub | Same binary serves WebGL (gated) and desktop (optional) |
| **Throughput note** | PBKDF2 at 100k iterations ≈ tens of ms/login (intentional, for security) | Tune iteration count or move to Argon2 if login QPS becomes a bottleneck |

The architecture is sized for a **modest, self-hostable user base** today, with explicit, low-friction upgrade paths (DB engine, token strategy, horizontal scale) that don't touch the client or the domain logic.

---

## 7. Security posture

- Passwords never stored in plaintext; PBKDF2 + per-account salt; constant-time verify.
- Real credential protection is **server-side** (the client local-stub hashing is a documented offline stand-in).
- `change-password` requires a valid **Bearer access token**; the user id comes from the JWT claim, **never the request body** (no IDOR).
- No unauthenticated password reset exists (Forgot Password removed) — closes the "reset anyone's password" vector until email-based reset is added.
- CORS is **origin-restricted** (configured allow-list, not `AllowAnyOrigin`).
- JWT secret comes from config/env and must be overridden in production (flagged in `Server/README.md`); refresh tokens are stored hashed and revoked on rotation/sign-out.

---

## 8. How to run

**Server**
```bash
export PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet"
cd Server/TruOS.Auth.Server
Jwt__Secret="<a-real-32+char-secret>" ASPNETCORE_URLS=http://localhost:5080 dotnet run
dotnet test            # from Server/ — 20 server tests
```

**Unity client**
1. Create an `AuthServerConfig` asset (`Assets → Create → TruOS → Auth Server Config`), set `BaseUrl` to the server, tick `UseRestBackend`.
2. Add an `AuthBootstrapInstaller` in `Home.unity` referencing that asset (leave it off to use the offline stub).
3. Enter Play — the gate shows Sign In first; register → profile → ProjectBrowser.

---

## 9. File map

```
Assets/Features/Auth/Core/           # pure logic (asmdef) — AuthCore, PasswordHasher, AuthValidation, models
Assets/Features/Auth/Core.Tests/     # 21 EditMode tests
Assets/Features/Auth/Scripts/        # IAuthService, Local/RestAuthService, Auth locator, AuthGate, AuthFlowController, SessionStore, SO_AuthServerConfig
Assets/Features/UI/Auth/Scripts/     # SC_* screens + WC_PasswordField
Assets/Features/UI/Auth/Prefabs/     # 5 prefabs
Server/TruOS.Auth.Server/            # ASP.NET Core 8 API (Auth/, Data/, Contracts/, Program.cs, Dockerfile)
Server/TruOS.Auth.Server.Tests/      # 20 xUnit tests
docs/superpowers/specs/              # design specs (Phase 1 + Phase 2)
docs/superpowers/plans/              # implementation plans
```
