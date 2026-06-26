# Auth Module — Design Spec

**Date:** 2026-06-17
**Status:** Approved (design); pending spec review
**Branch context:** `remove-legacy-code`

## Summary

Add an authentication module to the TruOS Unity configurator. It presents a sign-in
gate before the Project Browser, plus registration (two steps), a profile-completion
form, and a change-password screen. The four screens come from Figma
(file `vDJmbaopAVed9a56LgVy07`, nodes `175-128`, `179-75`, `179-178`, `212-126`).

Authentication is **required on WebGL** and **optional on desktop**. There is no backend
yet, so the auth logic sits behind an `IAuthService` interface with a **local stub
implementation** now. A REST adapter and the real server are a **separate later phase**
(Phase 2) that swaps in behind the same interface.

### Phasing
- **Phase 1 (this spec):** Unity auth UI (4 screens) + flow + gate + `IAuthService` +
  `LocalAuthService` stub. Fully functional offline.
- **Phase 2 (separate brainstorm/spec, after Phase 1):** `RestAuthService` (Unity) and
  the real REST backend server, built together. Out of scope here beyond keeping the
  `IAuthService` seam clean.

## Goals / Non-Goals

**Goals**
- Four screens matching Figma, built as reusable uGUI prefabs, following existing
  `SC_`/`WC_` conventions.
- A clean, swappable auth service boundary (`IAuthService`).
- Platform-aware gate: WebGL enforces sign-in; desktop can skip.
- Session persistence + auto-login.
- Unit-tested local auth logic.

**Non-Goals (Phase 1)**
- Real server, network calls, or REST adapter (Phase 2).
- Email-based password reset (needs backend; local stub sets password directly).
- Post-login editable profile/settings navigation (structure allows it; not wired).
- Real cryptographic account security (local hashing is a stand-in — see Security).

## Conventions followed (from the existing codebase)
- `SC_` = Screen (one per route, `MonoBehaviourR3` + `IScreen`, self-registers via
  `AppRouter.RegisterScreen(route, this)`; toggles a serialized `_screen` GameObject).
- `WC_` = reusable widget component.
- Per-feature folders: `Assets/Features/<Feature>/{Scripts}` and
  `Assets/Features/UI/<Feature>/{Scripts,Prefabs,Sprites}`.
- R3 reactive `Subscribe(...)`, `UniTask` async, `MyLogger<T>` logging, TextMeshPro.
- Screens are **prefab instances pre-placed in `Home.unity`** under the app Canvas;
  the router only toggles them via enter/exit — it does not instantiate them.
- Routes declared in `[RouteProvider]` `AppRoutes` (TruOS).

## Architecture

Two layers:

### Logic feature — `Assets/Features/Auth/Scripts/` (no UI deps, unit-testable)
- `IAuthService` — swap boundary. Methods (all `UniTask`-based):
  - `AuthSession CurrentSession { get; }`, `bool IsSignedIn { get; }`
  - `Observable<AuthSession> OnSessionChanged { get; }` (R3)
  - `SignInAsync(email, pw, ct) -> AuthResult`
  - `RegisterAsync(email, pw, ct) -> AuthResult` (step 1: validates email is free, stages credentials)
  - `CompleteProfileAsync(UserProfile, ct) -> AuthResult` (step 2: creates account, signs in)
  - `ChangePasswordAsync(emailOrUser, newPw, ct) -> AuthResult`
  - `SignOutAsync()`
- `LocalAuthService : IAuthService` — stub:
  - Accounts persisted as JSON under `Application.persistentDataPath` (e.g. `auth/accounts.json`).
  - Passwords hashed with PBKDF2 + per-account random salt (never stored in plaintext).
  - Session token persisted (PlayerPrefs — works on WebGL).
  - Simulated async latency; returns typed `AuthResult` for expected failures.
- `AuthFlowController` — orchestrates the flow and navigation; holds transient register
  state (email/pw staged from Register → ProfileSetup); calls the service; on success
  pushes `AppRoutes.ProjectBrowser`. Single owner of auth navigation decisions.
- `AuthGate` — at bootstrap, chooses the first route (see Startup).
- Models: `AuthSession` (token, userId, email), `UserAccount` (id, email, passwordHash,
  salt, profile), `UserProfile` (userName, email, company name, business type, street,
  city, postcode, country, phone+country code, web url, avatar ref), `AuthResult`
  (`bool Success`, `AuthError Code`, `string Message`).
- `AuthError` enum: `None, InvalidCredentials, EmailInUse, EmailInvalid, WeakPassword,
  PasswordMismatch, AccountNotFound, NetworkError, Unknown`.

### UI feature — `Assets/Features/UI/Auth/{Scripts,Prefabs,Sprites}`
- `SC_SignIn`, `SC_Register`, `SC_ProfileSetup`, `SC_ChangePassword` — thin views.
  Each: registers its route in `Initialize()`, wires inputs/buttons, validates input,
  shows inline errors, disables submit + shows progress during the await, delegates to
  `AuthFlowController`/`IAuthService`.
- `WC_PasswordField` — reusable: input + show/hide eye toggle (used 4×).
- One prefab per screen + sprites imported from Figma (avatar, eye icons, etc.).

## Routes (added to `AppRoutes`)
```
Auth ("auth")
 ├─ SignIn         ("auth/signin")
 ├─ Register       ("auth/register")
 ├─ ProfileSetup   ("auth/profile")
 └─ ChangePassword ("auth/password")
```

## Screens & flow

| Screen | Figma node | Fields | Primary action | Navigation |
|---|---|---|---|---|
| Sign In | 175-128 | email, password | Sign in → ProjectBrowser | Forgot Password? → ChangePassword; Register now → Register; × → skip (desktop) / hidden (WebGL) |
| Register | 179-75 | email, password (eye) | Continue → ProfileSetup | × → SignIn |
| Profile | 179-178 | userName, email, password (+Change Password?), companyName, businessType, street, city, postcode, country, phone, webUrl, avatar | Complete Registration → create account + sign in → ProjectBrowser | × → SignIn; Change Password? → ChangePassword |
| Change Password | 212-126 | userName (read-only), newPassword (eye), repeatNewPassword (eye) | Set New Password → SignIn | × → SignIn |

### Data flow
- **Sign In:** `SignInAsync` → success: session stored, `Push(ProjectBrowser)`; failure: inline error.
- **Register:** validate → `RegisterAsync` (email free?) → controller stages email/pw → `Push(ProfileSetup)`.
- **Profile:** `CompleteProfileAsync(profile)` → account created + signed in → `Push(ProjectBrowser)`.
- **Change Password:** require both fields match → `ChangePasswordAsync(identifier, newPw)` → `Push(SignIn)`.
  - The read-only identifier is prefilled from: the current session (Change-Password path from Profile),
    or the email typed on Sign In (Forgot-Password path). If arriving via Forgot Password with an empty
    email, the field is editable so the user can supply their email/username. Local stub looks the account
    up by this identifier; `AccountNotFound` if none.

## Startup / gate

`AuthGate` runs at bootstrap (replaces the interim "ProjectBrowser first" change made earlier):
1. If a valid stored session exists → **auto-login** → `Push(ProjectBrowser)`.
2. Else → `Push(Auth.SignIn)`.
- **WebGL** (`#if UNITY_WEBGL && !UNITY_EDITOR`): Sign-In × hidden; cannot reach the app without a session.
- **Desktop**: Sign-In × visible → skips directly to ProjectBrowser; sign-in still available.

`AppRouterBootstrap` is updated to delegate the start route to `AuthGate` (the earlier
`/projects` default + the `Home.unity` `_startRoute` override are superseded).

## Error handling
- Service returns `AuthResult` for all expected failures (no exceptions for control flow);
  unexpected internal errors → `AuthError.Unknown` + logged via `MyLogger`.
- Screens map `AuthError` → a localized-ready inline message near the relevant field/form,
  disable the submit button and show a progress state for the duration of the `UniTask`.
- All async calls accept a `CancellationToken` tied to the screen lifecycle.

## Testing
EditMode unit tests for `LocalAuthService` (pure C#):
- register → sign-in roundtrip succeeds
- sign-in with wrong password → `InvalidCredentials`
- register with existing email → `EmailInUse`
- password is hashed (stored value ≠ plaintext; verify via re-hash)
- change-password then sign-in with new password
- session persistence + auto-login resolution
Screens stay thin; logic coverage lives in the service/controller.

## Security note (must be documented in code)
`LocalAuthService` hashing is **not** real security — it is a local stand-in until the
REST backend (Phase 2) performs real server-side auth. This will be called out in the
class header so no one mistakes it for production-grade credential protection.

## Modularity highlights
- `IAuthService` is the single swap point (local ↔ REST) — no UI/flow change in Phase 2.
- `WC_PasswordField` reused across 4 screens.
- One prefab per screen; logic separated from views (`AuthFlowController`).
- Platform gating isolated in `AuthGate`.

## Open items resolved during planning
- Exact prefab structure/positions extracted from Figma (`get_design_context` /
  `get_variable_defs`) at build time, built via the Unity MCP to match conventions.
- Confirm the auth screen prefab instances are added under the existing Canvas in `Home.unity`.

## Phase 2 (separate spec, after Phase 1)
Build the real REST auth server (stack TBD: language/framework, DB, hosting, token/JWT
strategy, endpoints for login/register/complete-profile/change-password) and the Unity
`RestAuthService : IAuthService` against it, simultaneously. Gets its own brainstorm →
spec → plan. Swaps in behind `IAuthService` with no change to the UI/flow.
