# Auth Module Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add a sign-in gate (sign in, register → profile, change password) that shows before the Project Browser, with a swappable auth backend that ships as a local stub now.

**Architecture:** A pure, dependency-free `Auth.Core` assembly (`asmdef`) holds the testable logic (hashing, validation, account CRUD, models). `Assembly-CSharp` wraps it with the async `IAuthService` (UniTask), persistence, R3 session events, an `AuthFlowController`, an `AuthGate`, and four `SC_` screens + a reusable `WC_PasswordField`, all following existing `ProjectBrowser` conventions.

**Tech Stack:** Unity 6000.3.8f1, uGUI 2.0.0, C#, UniTask 2.5.10, R3 (DLL), Newtonsoft JSON, Unity Test Framework 1.4.6 (NUnit EditMode). Prefabs built via the Unity MCP. Figma file `vDJmbaopAVed9a56LgVy07`.

## Global Constraints

- All app code currently lives in `Assembly-CSharp` (no asmdefs). The **only** new asmdefs are `Auth.Core` and its test assembly. Everything else (glue, screens) stays in `Assembly-CSharp`.
- `Auth.Core` must depend on **nothing** but `netstandard`/`System.*` + `R3.dll`. No UniTask, no UnityEngine, no AppRouter/AppData. (This is what makes it testable and asmdef-safe.)
- Naming: screens `SC_<Name>`, widgets `WC_<Name>`. Namespaces under `TruOS.Features.Auth*`.
- Screens extend `MonoBehaviourR3`, register their route in `Initialize()`, toggle a serialized `_screen` GameObject in `OnScreenEnter/Exit`, use `MyLogger<T>`, TextMeshPro, R3 `Subscribe`, UniTask.
- Screen prefab instances are pre-placed in `Home.unity` under the app Canvas (router only toggles them).
- Password rule: min length 8. Email: must match a basic email regex.
- WebGL (`#if UNITY_WEBGL && !UNITY_EDITOR`): sign-in required, Sign-In × hidden. Desktop: × visible → skips to ProjectBrowser.
- Local hashing is a stand-in (documented in class header), NOT production security. Phase 2 (REST + server) is a separate plan.
- Run EditMode tests via Unity MCP `run_tests` (testMode `EditMode`); check compilation via `read_console` (errors only) after every script change; poll `editor_state.isCompiling`.

## File Structure

```
Assets/Features/Auth/
  Core/                                  (asmdef: TruOS.Features.Auth.Core)
    TruOS.Features.Auth.Core.asmdef
    AuthError.cs            enum
    AuthResult.cs           result type
    UserProfile.cs          profile model (POCO)
    UserAccount.cs          account model (POCO, holds hash+salt+profile)
    PasswordHasher.cs       PBKDF2 hash/verify
    IAccountRepository.cs    persistence seam
    InMemoryAccountRepository.cs  (used by tests + as base)
    AuthValidation.cs       email/password validators
    AuthCore.cs             SignIn / PreCheckRegistration / CompleteRegistration / ChangePassword
  Core.Tests/                            (asmdef: TruOS.Features.Auth.Core.Tests, Editor-only)
    TruOS.Features.Auth.Core.Tests.asmdef
    PasswordHasherTests.cs
    AuthCoreTests.cs
  Scripts/                               (Assembly-CSharp)
    AuthSession.cs
    IAuthService.cs
    LocalAuthService.cs     async wrapper + R3 session event + simulated latency
    FileAccountRepository.cs  JSON persistence (persistentDataPath/auth/accounts.json)
    SessionStore.cs         PlayerPrefs token persistence
    Auth.cs                 static service locator (swappable): Auth.Service
    AuthFlowController.cs   transient register state + navigation
    AuthGate.cs             start-route resolver (platform + session)
Assets/Features/UI/Auth/
  Scripts/
    WC_PasswordField.cs
    SC_SignIn.cs
    SC_Register.cs
    SC_ProfileSetup.cs
    SC_ChangePassword.cs
  Prefabs/   (built via MCP: PasswordField.prefab, SignIn.prefab, Register.prefab, ProfileSetup.prefab, ChangePassword.prefab)
  Sprites/   (avatar, eye-open/eye-closed, imported from Figma)
Assets/Features/AppRouter/TruOS/AppRoutes.cs    (modify: add Auth routes)
Assets/Features/AppRouter/TruOS/AppRouterBootstrap.cs  (modify: use AuthGate)
Assets/Features/Scenes/Home/Home.unity          (modify: add screen instances; revert /projects override)
```

---

### Task 1: Auth.Core assembly + result/error/model POCOs

**Files:**
- Create: `Assets/Features/Auth/Core/TruOS.Features.Auth.Core.asmdef`
- Create: `Assets/Features/Auth/Core/AuthError.cs`
- Create: `Assets/Features/Auth/Core/AuthResult.cs`
- Create: `Assets/Features/Auth/Core/UserProfile.cs`
- Create: `Assets/Features/Auth/Core/UserAccount.cs`

**Interfaces:**
- Produces: `AuthError` (enum), `AuthResult` (`bool Success`, `AuthError Code`, `string Message`, `AuthResult.Ok()`, `AuthResult.Fail(AuthError, string)`), `UserProfile` (string fields), `UserAccount` (`Id, Email, PasswordHash, Salt, UserProfile Profile`).

- [ ] **Step 1: Create the asmdef** (no Unity/UniTask deps; R3 referenced as a precompiled DLL is auto-available, so leave precompiledReferences default)

`TruOS.Features.Auth.Core.asmdef`:
```json
{
  "name": "TruOS.Features.Auth.Core",
  "rootNamespace": "TruOS.Features.Auth.Core",
  "references": [],
  "includePlatforms": [],
  "excludePlatforms": [],
  "allowUnsafeCode": false,
  "autoReferenced": true,
  "noEngineReferences": true
}
```
(`noEngineReferences: true` keeps it pure C#, so it cannot accidentally take a UnityEngine dependency. `autoReferenced: true` lets `Assembly-CSharp` use it.)

- [ ] **Step 2: AuthError.cs**
```csharp
namespace TruOS.Features.Auth.Core
{
    public enum AuthError
    {
        None = 0,
        InvalidCredentials,
        EmailInUse,
        EmailInvalid,
        WeakPassword,
        PasswordMismatch,
        AccountNotFound,
        Unknown
    }
}
```

- [ ] **Step 3: AuthResult.cs**
```csharp
namespace TruOS.Features.Auth.Core
{
    public sealed class AuthResult
    {
        public bool Success { get; }
        public AuthError Code { get; }
        public string Message { get; }

        private AuthResult(bool success, AuthError code, string message)
        {
            Success = success;
            Code = code;
            Message = message;
        }

        public static AuthResult Ok() => new(true, AuthError.None, null);
        public static AuthResult Fail(AuthError code, string message) => new(false, code, message);
    }
}
```

- [ ] **Step 4: UserProfile.cs**
```csharp
namespace TruOS.Features.Auth.Core
{
    /// <summary>Editable profile captured at registration (Figma "Profile" screen).</summary>
    public sealed class UserProfile
    {
        public string UserName;
        public string Email;
        public string CompanyName;
        public string BusinessType;
        public string Street;
        public string City;
        public string Postcode;
        public string Country;
        public string Phone;
        public string WebUrl;
        public string AvatarPath;
    }
}
```

- [ ] **Step 5: UserAccount.cs**
```csharp
namespace TruOS.Features.Auth.Core
{
    public sealed class UserAccount
    {
        public string Id;
        public string Email;
        public string PasswordHash;
        public string Salt;
        public UserProfile Profile = new();
    }
}
```

- [ ] **Step 6: Verify compilation**
Unity MCP `read_console` (types: error). Poll `editor_state.isCompiling` until false.
Expected: no errors; assembly `TruOS.Features.Auth.Core` appears.

- [ ] **Step 7: Commit**
```bash
git add Assets/Features/Auth/Core
git commit -m "feat(auth): add Auth.Core assembly with result/error/model types"
```

---

### Task 2: PasswordHasher (PBKDF2) — TDD + test assembly

**Files:**
- Create: `Assets/Features/Auth/Core/PasswordHasher.cs`
- Create: `Assets/Features/Auth/Core.Tests/TruOS.Features.Auth.Core.Tests.asmdef`
- Test: `Assets/Features/Auth/Core.Tests/PasswordHasherTests.cs`

**Interfaces:**
- Produces: `PasswordHasher.Hash(string password) -> (string hash, string salt)`, `PasswordHasher.Verify(string password, string hash, string salt) -> bool`.

- [ ] **Step 1: Create the test asmdef**
`TruOS.Features.Auth.Core.Tests.asmdef`:
```json
{
  "name": "TruOS.Features.Auth.Core.Tests",
  "rootNamespace": "TruOS.Features.Auth.Core.Tests",
  "references": [
    "TruOS.Features.Auth.Core",
    "UnityEngine.TestRunner",
    "UnityEditor.TestRunner"
  ],
  "includePlatforms": [ "Editor" ],
  "excludePlatforms": [],
  "allowUnsafeCode": false,
  "autoReferenced": false,
  "defineConstraints": [ "UNITY_INCLUDE_TESTS" ],
  "precompiledReferences": [ "nunit.framework.dll" ],
  "noEngineReferences": false
}
```

- [ ] **Step 2: Write the failing tests** — `PasswordHasherTests.cs`
```csharp
using NUnit.Framework;
using TruOS.Features.Auth.Core;

namespace TruOS.Features.Auth.Core.Tests
{
    public class PasswordHasherTests
    {
        [Test]
        public void Hash_ProducesNonPlaintextHashAndSalt()
        {
            var (hash, salt) = PasswordHasher.Hash("hunter2pass");
            Assert.IsNotEmpty(hash);
            Assert.IsNotEmpty(salt);
            Assert.AreNotEqual("hunter2pass", hash);
        }

        [Test]
        public void Verify_TrueForCorrectPassword()
        {
            var (hash, salt) = PasswordHasher.Hash("hunter2pass");
            Assert.IsTrue(PasswordHasher.Verify("hunter2pass", hash, salt));
        }

        [Test]
        public void Verify_FalseForWrongPassword()
        {
            var (hash, salt) = PasswordHasher.Hash("hunter2pass");
            Assert.IsFalse(PasswordHasher.Verify("wrongpass", hash, salt));
        }

        [Test]
        public void Hash_DifferentSaltsProduceDifferentHashes()
        {
            var a = PasswordHasher.Hash("samePassword1");
            var b = PasswordHasher.Hash("samePassword1");
            Assert.AreNotEqual(a.salt, b.salt);
            Assert.AreNotEqual(a.hash, b.hash);
        }
    }
}
```

- [ ] **Step 3: Run tests — verify they FAIL**
Unity MCP `run_tests` (testMode: `EditMode`, filter: `PasswordHasherTests`).
Expected: compile error / FAIL ("PasswordHasher does not exist").

- [ ] **Step 4: Implement PasswordHasher.cs**
```csharp
using System;
using System.Security.Cryptography;

namespace TruOS.Features.Auth.Core
{
    /// <summary>
    /// PBKDF2 password hashing. NOTE: local stand-in only — real credential
    /// security arrives with the REST backend (Phase 2). Do not treat this as
    /// production-grade protection.
    /// </summary>
    public static class PasswordHasher
    {
        private const int SaltBytes = 16;
        private const int HashBytes = 32;
        private const int Iterations = 100_000;

        public static (string hash, string salt) Hash(string password)
        {
            byte[] salt = new byte[SaltBytes];
            using (var rng = RandomNumberGenerator.Create())
                rng.GetBytes(salt);
            byte[] hash = Derive(password, salt);
            return (Convert.ToBase64String(hash), Convert.ToBase64String(salt));
        }

        public static bool Verify(string password, string hash, string salt)
        {
            if (string.IsNullOrEmpty(hash) || string.IsNullOrEmpty(salt)) return false;
            byte[] saltBytes = Convert.FromBase64String(salt);
            byte[] expected = Convert.FromBase64String(hash);
            byte[] actual = Derive(password, saltBytes);
            return CryptographicOperations.FixedTimeEquals(expected, actual);
        }

        private static byte[] Derive(string password, byte[] salt)
        {
            using var pbkdf2 = new Rfc2898DeriveBytes(
                password, salt, Iterations, HashAlgorithmName.SHA256);
            return pbkdf2.GetBytes(HashBytes);
        }
    }
}
```

- [ ] **Step 5: Run tests — verify they PASS**
Unity MCP `run_tests` (EditMode, filter `PasswordHasherTests`). Expected: 4 passed.

- [ ] **Step 6: Commit**
```bash
git add Assets/Features/Auth/Core/PasswordHasher.cs Assets/Features/Auth/Core.Tests
git commit -m "feat(auth): PBKDF2 password hashing with tests"
```

---

### Task 3: Account repository + validation

**Files:**
- Create: `Assets/Features/Auth/Core/IAccountRepository.cs`
- Create: `Assets/Features/Auth/Core/InMemoryAccountRepository.cs`
- Create: `Assets/Features/Auth/Core/AuthValidation.cs`
- Test: `Assets/Features/Auth/Core.Tests/AuthValidationTests.cs`

**Interfaces:**
- Produces: `IAccountRepository` (`IReadOnlyList<UserAccount> LoadAll()`, `void SaveAll(IReadOnlyList<UserAccount> accounts)`); `InMemoryAccountRepository : IAccountRepository`; `AuthValidation.IsValidEmail(string) -> bool`, `AuthValidation.IsStrongEnough(string password) -> bool` (len >= 8).

- [ ] **Step 1: IAccountRepository.cs**
```csharp
using System.Collections.Generic;

namespace TruOS.Features.Auth.Core
{
    /// <summary>Persistence seam for accounts. Implemented in-memory (tests) and as a JSON file (runtime).</summary>
    public interface IAccountRepository
    {
        IReadOnlyList<UserAccount> LoadAll();
        void SaveAll(IReadOnlyList<UserAccount> accounts);
    }
}
```

- [ ] **Step 2: InMemoryAccountRepository.cs**
```csharp
using System.Collections.Generic;

namespace TruOS.Features.Auth.Core
{
    public sealed class InMemoryAccountRepository : IAccountRepository
    {
        private List<UserAccount> _accounts = new();
        public IReadOnlyList<UserAccount> LoadAll() => _accounts;
        public void SaveAll(IReadOnlyList<UserAccount> accounts) => _accounts = new List<UserAccount>(accounts);
    }
}
```

- [ ] **Step 3: Write failing validation tests** — `AuthValidationTests.cs`
```csharp
using NUnit.Framework;
using TruOS.Features.Auth.Core;

namespace TruOS.Features.Auth.Core.Tests
{
    public class AuthValidationTests
    {
        [TestCase("info@truphysics.com", true)]
        [TestCase("a@b.co", true)]
        [TestCase("not-an-email", false)]
        [TestCase("missing@dot", false)]
        [TestCase("", false)]
        public void IsValidEmail_Cases(string email, bool expected)
            => Assert.AreEqual(expected, AuthValidation.IsValidEmail(email));

        [TestCase("12345678", true)]
        [TestCase("1234567", false)]
        [TestCase("", false)]
        public void IsStrongEnough_Cases(string pw, bool expected)
            => Assert.AreEqual(expected, AuthValidation.IsStrongEnough(pw));
    }
}
```

- [ ] **Step 4: Run tests — verify FAIL** (`run_tests` EditMode, filter `AuthValidationTests`). Expected: compile error ("AuthValidation does not exist").

- [ ] **Step 5: Implement AuthValidation.cs**
```csharp
using System.Text.RegularExpressions;

namespace TruOS.Features.Auth.Core
{
    public static class AuthValidation
    {
        public const int MinPasswordLength = 8;

        private static readonly Regex EmailRegex =
            new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

        public static bool IsValidEmail(string email)
            => !string.IsNullOrWhiteSpace(email) && EmailRegex.IsMatch(email);

        public static bool IsStrongEnough(string password)
            => !string.IsNullOrEmpty(password) && password.Length >= MinPasswordLength;
    }
}
```

- [ ] **Step 6: Run tests — verify PASS.** Expected: 8 cases passed.

- [ ] **Step 7: Commit**
```bash
git add Assets/Features/Auth/Core/IAccountRepository.cs Assets/Features/Auth/Core/InMemoryAccountRepository.cs Assets/Features/Auth/Core/AuthValidation.cs Assets/Features/Auth/Core.Tests/AuthValidationTests.cs
git commit -m "feat(auth): account repository seam + validation with tests"
```

---

### Task 4: AuthCore — sign in / register / change password (TDD)

**Files:**
- Create: `Assets/Features/Auth/Core/AuthCore.cs`
- Test: `Assets/Features/Auth/Core.Tests/AuthCoreTests.cs`

**Interfaces:**
- Consumes: `IAccountRepository`, `PasswordHasher`, `AuthValidation`, `AuthResult`, `UserAccount`, `UserProfile`.
- Produces:
  - `AuthCore(IAccountRepository repo)`
  - `AuthResult SignIn(string email, string password, out UserAccount account)`
  - `AuthResult PreCheckRegistration(string email, string password)`
  - `AuthResult CompleteRegistration(string email, string password, UserProfile profile, out UserAccount account)`
  - `AuthResult ChangePassword(string identifier, string newPassword)`

- [ ] **Step 1: Write failing tests** — `AuthCoreTests.cs`
```csharp
using NUnit.Framework;
using TruOS.Features.Auth.Core;

namespace TruOS.Features.Auth.Core.Tests
{
    public class AuthCoreTests
    {
        private AuthCore NewCore() => new(new InMemoryAccountRepository());

        private static UserProfile Profile(string email) => new() { Email = email, UserName = "Test" };

        [Test]
        public void Register_ThenSignIn_Succeeds()
        {
            var core = NewCore();
            Assert.IsTrue(core.PreCheckRegistration("info@truphysics.com", "password1").Success);
            Assert.IsTrue(core.CompleteRegistration("info@truphysics.com", "password1",
                Profile("info@truphysics.com"), out _).Success);

            var result = core.SignIn("info@truphysics.com", "password1", out var account);
            Assert.IsTrue(result.Success);
            Assert.AreEqual("info@truphysics.com", account.Email);
        }

        [Test]
        public void SignIn_WrongPassword_InvalidCredentials()
        {
            var core = NewCore();
            core.CompleteRegistration("a@b.co", "password1", Profile("a@b.co"), out _);
            var result = core.SignIn("a@b.co", "nope", out var account);
            Assert.IsFalse(result.Success);
            Assert.AreEqual(AuthError.InvalidCredentials, result.Code);
            Assert.IsNull(account);
        }

        [Test]
        public void SignIn_UnknownEmail_InvalidCredentials()
        {
            var core = NewCore();
            var result = core.SignIn("ghost@b.co", "password1", out _);
            Assert.AreEqual(AuthError.InvalidCredentials, result.Code);
        }

        [Test]
        public void PreCheckRegistration_DuplicateEmail_EmailInUse()
        {
            var core = NewCore();
            core.CompleteRegistration("a@b.co", "password1", Profile("a@b.co"), out _);
            var result = core.PreCheckRegistration("a@b.co", "password1");
            Assert.AreEqual(AuthError.EmailInUse, result.Code);
        }

        [Test]
        public void PreCheckRegistration_BadEmail_EmailInvalid()
            => Assert.AreEqual(AuthError.EmailInvalid,
                NewCore().PreCheckRegistration("nope", "password1").Code);

        [Test]
        public void PreCheckRegistration_WeakPassword_WeakPassword()
            => Assert.AreEqual(AuthError.WeakPassword,
                NewCore().PreCheckRegistration("a@b.co", "short").Code);

        [Test]
        public void ChangePassword_ThenSignInWithNew_Succeeds()
        {
            var core = NewCore();
            core.CompleteRegistration("a@b.co", "password1", Profile("a@b.co"), out _);
            Assert.IsTrue(core.ChangePassword("a@b.co", "newpassword2").Success);
            Assert.IsFalse(core.SignIn("a@b.co", "password1", out _).Success);
            Assert.IsTrue(core.SignIn("a@b.co", "newpassword2", out _).Success);
        }

        [Test]
        public void ChangePassword_UnknownAccount_AccountNotFound()
            => Assert.AreEqual(AuthError.AccountNotFound,
                NewCore().ChangePassword("ghost@b.co", "newpassword2").Code);

        [Test]
        public void Accounts_PersistThroughRepository()
        {
            var repo = new InMemoryAccountRepository();
            new AuthCore(repo).CompleteRegistration("a@b.co", "password1", Profile("a@b.co"), out _);
            // A fresh core over the same repo can sign the user in.
            Assert.IsTrue(new AuthCore(repo).SignIn("a@b.co", "password1", out _).Success);
        }
    }
}
```

- [ ] **Step 2: Run tests — verify FAIL** (`run_tests` EditMode, filter `AuthCoreTests`). Expected: compile error ("AuthCore does not exist").

- [ ] **Step 3: Implement AuthCore.cs**
```csharp
using System;
using System.Collections.Generic;
using System.Linq;

namespace TruOS.Features.Auth.Core
{
    /// <summary>
    /// Pure authentication logic over an IAccountRepository. No Unity/UniTask deps
    /// so it is fully unit-testable. The async/persistence/session glue lives in
    /// LocalAuthService (Assembly-CSharp).
    /// </summary>
    public sealed class AuthCore
    {
        private readonly IAccountRepository _repo;

        public AuthCore(IAccountRepository repo) => _repo = repo;

        public AuthResult SignIn(string email, string password, out UserAccount account)
        {
            account = null;
            var found = Find(email);
            if (found == null || !PasswordHasher.Verify(password, found.PasswordHash, found.Salt))
                return AuthResult.Fail(AuthError.InvalidCredentials, "Incorrect e-mail or password.");
            account = found;
            return AuthResult.Ok();
        }

        public AuthResult PreCheckRegistration(string email, string password)
        {
            if (!AuthValidation.IsValidEmail(email))
                return AuthResult.Fail(AuthError.EmailInvalid, "Please enter a valid e-mail address.");
            if (!AuthValidation.IsStrongEnough(password))
                return AuthResult.Fail(AuthError.WeakPassword,
                    $"Password must be at least {AuthValidation.MinPasswordLength} characters.");
            if (Find(email) != null)
                return AuthResult.Fail(AuthError.EmailInUse, "An account with this e-mail already exists.");
            return AuthResult.Ok();
        }

        public AuthResult CompleteRegistration(string email, string password, UserProfile profile,
            out UserAccount account)
        {
            account = null;
            var pre = PreCheckRegistration(email, password);
            if (!pre.Success) return pre;

            var (hash, salt) = PasswordHasher.Hash(password);
            profile ??= new UserProfile();
            profile.Email = email;
            account = new UserAccount
            {
                Id = Guid.NewGuid().ToString("N"),
                Email = email,
                PasswordHash = hash,
                Salt = salt,
                Profile = profile
            };
            var all = _repo.LoadAll().ToList();
            all.Add(account);
            _repo.SaveAll(all);
            return AuthResult.Ok();
        }

        public AuthResult ChangePassword(string identifier, string newPassword)
        {
            if (!AuthValidation.IsStrongEnough(newPassword))
                return AuthResult.Fail(AuthError.WeakPassword,
                    $"Password must be at least {AuthValidation.MinPasswordLength} characters.");
            var all = _repo.LoadAll().ToList();
            var account = all.FirstOrDefault(a => Matches(a, identifier));
            if (account == null)
                return AuthResult.Fail(AuthError.AccountNotFound, "No account found for that user.");
            var (hash, salt) = PasswordHasher.Hash(newPassword);
            account.PasswordHash = hash;
            account.Salt = salt;
            _repo.SaveAll(all);
            return AuthResult.Ok();
        }

        private UserAccount Find(string email) =>
            _repo.LoadAll().FirstOrDefault(a =>
                string.Equals(a.Email, email, StringComparison.OrdinalIgnoreCase));

        private static bool Matches(UserAccount a, string identifier) =>
            string.Equals(a.Email, identifier, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(a.Profile?.UserName, identifier, StringComparison.OrdinalIgnoreCase);
    }
}
```

- [ ] **Step 4: Run tests — verify PASS.** Expected: all `AuthCoreTests` pass.

- [ ] **Step 5: Commit**
```bash
git add Assets/Features/Auth/Core/AuthCore.cs Assets/Features/Auth/Core.Tests/AuthCoreTests.cs
git commit -m "feat(auth): AuthCore sign-in/register/change-password with tests"
```

---

### Task 5: Session model + persistence (Assembly-CSharp)

**Files:**
- Create: `Assets/Features/Auth/Scripts/AuthSession.cs`
- Create: `Assets/Features/Auth/Scripts/FileAccountRepository.cs`
- Create: `Assets/Features/Auth/Scripts/SessionStore.cs`

**Interfaces:**
- Produces: `AuthSession` (`string Token, UserId, Email`); `FileAccountRepository : IAccountRepository`; `SessionStore.Save(AuthSession)`, `SessionStore.Load() -> AuthSession` (null if none), `SessionStore.Clear()`.

- [ ] **Step 1: AuthSession.cs**
```csharp
namespace TruOS.Features.Auth
{
    public sealed class AuthSession
    {
        public string Token;
        public string UserId;
        public string Email;
    }
}
```

- [ ] **Step 2: FileAccountRepository.cs** (JSON via Newtonsoft, under persistentDataPath)
```csharp
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using TruOS.Features.Auth.Core;
using UnityEngine;

namespace TruOS.Features.Auth
{
    /// <summary>Persists accounts as JSON under Application.persistentDataPath/auth/accounts.json.</summary>
    public sealed class FileAccountRepository : IAccountRepository
    {
        private readonly string _path;

        public FileAccountRepository()
        {
            string dir = Path.Combine(Application.persistentDataPath, "auth");
            Directory.CreateDirectory(dir);
            _path = Path.Combine(dir, "accounts.json");
        }

        public IReadOnlyList<UserAccount> LoadAll()
        {
            if (!File.Exists(_path)) return new List<UserAccount>();
            string json = File.ReadAllText(_path);
            return JsonConvert.DeserializeObject<List<UserAccount>>(json) ?? new List<UserAccount>();
        }

        public void SaveAll(IReadOnlyList<UserAccount> accounts)
        {
            string json = JsonConvert.SerializeObject(accounts, Formatting.Indented);
            File.WriteAllText(_path, json);
        }
    }
}
```

- [ ] **Step 3: SessionStore.cs** (PlayerPrefs — persists on WebGL via IndexedDB)
```csharp
using UnityEngine;

namespace TruOS.Features.Auth
{
    /// <summary>Stores the active session in PlayerPrefs (works on WebGL).</summary>
    public static class SessionStore
    {
        private const string KToken = "auth.token";
        private const string KUserId = "auth.userId";
        private const string KEmail = "auth.email";

        public static void Save(AuthSession session)
        {
            PlayerPrefs.SetString(KToken, session.Token);
            PlayerPrefs.SetString(KUserId, session.UserId);
            PlayerPrefs.SetString(KEmail, session.Email);
            PlayerPrefs.Save();
        }

        public static AuthSession Load()
        {
            string token = PlayerPrefs.GetString(KToken, null);
            if (string.IsNullOrEmpty(token)) return null;
            return new AuthSession
            {
                Token = token,
                UserId = PlayerPrefs.GetString(KUserId, null),
                Email = PlayerPrefs.GetString(KEmail, null)
            };
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(KToken);
            PlayerPrefs.DeleteKey(KUserId);
            PlayerPrefs.DeleteKey(KEmail);
            PlayerPrefs.Save();
        }
    }
}
```

- [ ] **Step 4: Verify compilation** (`read_console` errors). Expected: none.

- [ ] **Step 5: Commit**
```bash
git add Assets/Features/Auth/Scripts/AuthSession.cs Assets/Features/Auth/Scripts/FileAccountRepository.cs Assets/Features/Auth/Scripts/SessionStore.cs
git commit -m "feat(auth): session model, JSON account repo, PlayerPrefs session store"
```

---

### Task 6: IAuthService + LocalAuthService + Auth locator

**Files:**
- Create: `Assets/Features/Auth/Scripts/IAuthService.cs`
- Create: `Assets/Features/Auth/Scripts/LocalAuthService.cs`
- Create: `Assets/Features/Auth/Scripts/Auth.cs`

**Interfaces:**
- Consumes: `AuthCore`, `FileAccountRepository`, `SessionStore`, `AuthSession`, `AuthResult`, `UserProfile`, R3 `Observable`/`Subject`, UniTask.
- Produces:
  - `IAuthService`: `AuthSession CurrentSession { get; }`, `bool IsSignedIn { get; }`, `Observable<AuthSession> OnSessionChanged { get; }`, `UniTask<AuthResult> SignInAsync(string,string,CancellationToken)`, `UniTask<AuthResult> PreCheckRegistrationAsync(string,string,CancellationToken)`, `UniTask<AuthResult> CompleteRegistrationAsync(string,string,UserProfile,CancellationToken)`, `UniTask<AuthResult> ChangePasswordAsync(string,string,CancellationToken)`, `UniTask SignOutAsync()`, `void RestoreSession()`.
  - `LocalAuthService : IAuthService`.
  - `static Auth { IAuthService Service { get; set; } }` (defaults to `new LocalAuthService()`; settable for Phase 2 / tests).

- [ ] **Step 1: IAuthService.cs**
```csharp
using System.Threading;
using Cysharp.Threading.Tasks;
using R3;
using TruOS.Features.Auth.Core;

namespace TruOS.Features.Auth
{
    public interface IAuthService
    {
        AuthSession CurrentSession { get; }
        bool IsSignedIn { get; }
        Observable<AuthSession> OnSessionChanged { get; }

        void RestoreSession();
        UniTask<AuthResult> SignInAsync(string email, string password, CancellationToken ct);
        UniTask<AuthResult> PreCheckRegistrationAsync(string email, string password, CancellationToken ct);
        UniTask<AuthResult> CompleteRegistrationAsync(string email, string password, UserProfile profile, CancellationToken ct);
        UniTask<AuthResult> ChangePasswordAsync(string identifier, string newPassword, CancellationToken ct);
        UniTask SignOutAsync();
    }
}
```

- [ ] **Step 2: LocalAuthService.cs**
```csharp
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using R3;
using TruOS.Features.Auth.Core;

namespace TruOS.Features.Auth
{
    /// <summary>
    /// Local stub IAuthService. Wraps the pure AuthCore with async signatures,
    /// JSON persistence, PlayerPrefs sessions and a simulated network delay.
    /// Swapped for a RestAuthService in Phase 2 — no UI/flow change required.
    /// </summary>
    public sealed class LocalAuthService : IAuthService
    {
        private static readonly TimeSpan SimulatedLatency = TimeSpan.FromMilliseconds(250);

        private readonly AuthCore _core;
        private readonly Subject<AuthSession> _sessionChanged = new();

        public AuthSession CurrentSession { get; private set; }
        public bool IsSignedIn => CurrentSession != null;
        public Observable<AuthSession> OnSessionChanged => _sessionChanged;

        public LocalAuthService() => _core = new AuthCore(new FileAccountRepository());

        public void RestoreSession()
        {
            CurrentSession = SessionStore.Load();
            _sessionChanged.OnNext(CurrentSession);
        }

        public async UniTask<AuthResult> SignInAsync(string email, string password, CancellationToken ct)
        {
            await UniTask.Delay(SimulatedLatency, cancellationToken: ct);
            var result = _core.SignIn(email, password, out var account);
            if (result.Success) SetSession(account);
            return result;
        }

        public async UniTask<AuthResult> PreCheckRegistrationAsync(string email, string password, CancellationToken ct)
        {
            await UniTask.Delay(SimulatedLatency, cancellationToken: ct);
            return _core.PreCheckRegistration(email, password);
        }

        public async UniTask<AuthResult> CompleteRegistrationAsync(string email, string password, UserProfile profile, CancellationToken ct)
        {
            await UniTask.Delay(SimulatedLatency, cancellationToken: ct);
            var result = _core.CompleteRegistration(email, password, profile, out var account);
            if (result.Success) SetSession(account);
            return result;
        }

        public async UniTask<AuthResult> ChangePasswordAsync(string identifier, string newPassword, CancellationToken ct)
        {
            await UniTask.Delay(SimulatedLatency, cancellationToken: ct);
            return _core.ChangePassword(identifier, newPassword);
        }

        public UniTask SignOutAsync()
        {
            CurrentSession = null;
            SessionStore.Clear();
            _sessionChanged.OnNext(null);
            return UniTask.CompletedTask;
        }

        private void SetSession(UserAccount account)
        {
            CurrentSession = new AuthSession
            {
                Token = Guid.NewGuid().ToString("N"),
                UserId = account.Id,
                Email = account.Email
            };
            SessionStore.Save(CurrentSession);
            _sessionChanged.OnNext(CurrentSession);
        }
    }
}
```

- [ ] **Step 3: Auth.cs** (static locator, swappable for Phase 2)
```csharp
namespace TruOS.Features.Auth
{
    /// <summary>Static access point for the auth service (mirrors AppRouter/AppPersistentData).
    /// Assign a RestAuthService here in Phase 2.</summary>
    public static class Auth
    {
        private static IAuthService _service;
        public static IAuthService Service
        {
            get => _service ??= new LocalAuthService();
            set => _service = value;
        }
    }
}
```

- [ ] **Step 4: Verify compilation** (`read_console` errors). Confirm `R3` and `Cysharp.Threading.Tasks` namespaces resolve in Assembly-CSharp. Expected: none.

- [ ] **Step 5: Commit**
```bash
git add Assets/Features/Auth/Scripts/IAuthService.cs Assets/Features/Auth/Scripts/LocalAuthService.cs Assets/Features/Auth/Scripts/Auth.cs
git commit -m "feat(auth): IAuthService + LocalAuthService stub + static locator"
```

---

### Task 7: Routes, AuthFlowController, AuthGate, bootstrap wiring

**Files:**
- Modify: `Assets/Features/AppRouter/TruOS/AppRoutes.cs`
- Create: `Assets/Features/Auth/Scripts/AuthFlowController.cs`
- Create: `Assets/Features/Auth/Scripts/AuthGate.cs`
- Modify: `Assets/Features/AppRouter/TruOS/AppRouterBootstrap.cs`
- Modify: `Assets/Features/Scenes/Home/Home.unity` (revert interim `_startRoute: /projects` → leave gate in charge)

**Interfaces:**
- Consumes: `AppRoutes`, `AppRouter`, `Route`, `Auth`, `AuthSession`.
- Produces:
  - `AppRoutes.Auth/SignIn/Register/ProfileSetup/ChangePassword` routes.
  - `static AuthFlowController`: `StageCredentials(string email, string password)`, `string StagedEmail { get; }`, `string StagedPassword { get; }`, `void ClearStaged()`, `string ChangePasswordIdentifier { get; set; }`.
  - `static AuthGate.ResolveStartRoute() -> Route`.

- [ ] **Step 1: Add routes to AppRoutes.cs**
Replace the file body's class with (keep existing routes, add Auth group):
```csharp
using UnityEngine;

namespace TruOS.Features.AppRouters.TruOS
{
    [RouteProvider]
    public static class AppRoutes
    {
        // Auth
        public static readonly Route Auth = new("auth");
        public static readonly Route SignIn = new("signin", Auth);
        public static readonly Route Register = new("register", Auth);
        public static readonly Route ProfileSetup = new("profile", Auth);
        public static readonly Route ChangePassword = new("password", Auth);

        // Project Browser
        public static readonly Route ProjectBrowser = new("projects");
        // Home
        public static readonly Route Home = new("home");
        public static readonly Route Dashboard = new("dashboard", Home);
        public static readonly Route Map = new("map", Home);
        public static readonly Route Program = new("program", Home);
    }
}
```

- [ ] **Step 2: AuthFlowController.cs**
```csharp
namespace TruOS.Features.Auth
{
    /// <summary>Holds transient state shared across the multi-step auth flow
    /// (Register → Profile) and the change-password identifier.</summary>
    public static class AuthFlowController
    {
        public static string StagedEmail { get; private set; }
        public static string StagedPassword { get; private set; }
        public static string ChangePasswordIdentifier { get; set; }

        public static void StageCredentials(string email, string password)
        {
            StagedEmail = email;
            StagedPassword = password;
        }

        public static void ClearStaged()
        {
            StagedEmail = null;
            StagedPassword = null;
        }
    }
}
```

- [ ] **Step 3: AuthGate.cs**
```csharp
using TruOS.Features.AppRouters;
using TruOS.Features.AppRouters.TruOS;

namespace TruOS.Features.Auth
{
    /// <summary>Decides the startup route based on platform and stored session.</summary>
    public static class AuthGate
    {
        public static Route ResolveStartRoute()
        {
            Auth.Service.RestoreSession();
            if (Auth.Service.IsSignedIn)
                return AppRoutes.ProjectBrowser;   // auto-login
            return AppRoutes.SignIn;
        }

        /// <summary>True when sign-in cannot be skipped (WebGL player build).</summary>
        public static bool IsSignInRequired
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            get => true;
#else
            get => false;
#endif
        }
    }
}
```

- [ ] **Step 4: Update AppRouterBootstrap.cs** — replace `OnAppRouterReady`:
```csharp
        private void OnAppRouterReady()
        {
            Route route = AuthGate.ResolveStartRoute();
#if UNITY_EDITOR
            // Optional dev override: if _startRoute is set in the scene, honor it.
            Route dev = _startRoute.Resolve();
            if (dev != null) route = dev;
#endif
            AppRouter.Push(route).Execute();
            _logger.Log($"Navigated to start route '{route.FullPath}'.");
        }
```
Add `using TruOS.Features.Auth;` at the top.

- [ ] **Step 5: Clear the interim `_startRoute` override in Home.unity**
Via Unity MCP (scene is live): set the `AppRouter` prefab instance modification `_startRoute._path` to empty so the gate decides. Use `manage_gameobject` to find the AppRouter instance and set the serialized field, OR edit `Home.unity`: change `value: /projects` under `propertyPath: _startRoute._path` to `value: ` (empty). Save scene via `manage_scene` (save).

- [ ] **Step 6: Verify compilation** (`read_console` errors). Expected: none.

- [ ] **Step 7: Commit**
```bash
git add Assets/Features/AppRouter/TruOS/AppRoutes.cs Assets/Features/Auth/Scripts/AuthFlowController.cs Assets/Features/Auth/Scripts/AuthGate.cs Assets/Features/AppRouter/TruOS/AppRouterBootstrap.cs Assets/Features/Scenes/Home/Home.unity
git commit -m "feat(auth): auth routes, flow controller, gate, bootstrap wiring"
```

---

### Task 8: WC_PasswordField widget + prefab

**Files:**
- Create: `Assets/Features/UI/Auth/Scripts/WC_PasswordField.cs`
- Create (MCP): `Assets/Features/UI/Auth/Prefabs/PasswordField.prefab`
- Import (MCP): eye-open / eye-closed sprites from Figma.

**Interfaces:**
- Produces: `WC_PasswordField` MonoBehaviour: `string Text { get; set; }`, `void SetInteractable(bool)`, `event` not needed (reads on demand). Has `[SerializeField] TMP_InputField _input; [SerializeField] Button _toggle; [SerializeField] Image _toggleIcon; [SerializeField] Sprite _eyeOpen; [SerializeField] Sprite _eyeClosed;`.

- [ ] **Step 1: WC_PasswordField.cs**
```csharp
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TruOS.Features.Auth.UI
{
    /// <summary>Reusable password input with a show/hide eye toggle.</summary>
    public class WC_PasswordField : MonoBehaviour
    {
        [SerializeField] private TMP_InputField _input;
        [SerializeField] private Button _toggle;
        [SerializeField] private Image _toggleIcon;
        [SerializeField] private Sprite _eyeOpen;
        [SerializeField] private Sprite _eyeClosed;

        private bool _revealed;

        public string Text
        {
            get => _input.text;
            set => _input.SetTextWithoutNotify(value);
        }

        private void Awake()
        {
            ApplyMask();
            _toggle.onClick.AddListener(ToggleReveal);
        }

        private void OnDestroy() => _toggle.onClick.RemoveListener(ToggleReveal);

        public void SetInteractable(bool interactable) => _input.interactable = interactable;

        private void ToggleReveal()
        {
            _revealed = !_revealed;
            ApplyMask();
        }

        private void ApplyMask()
        {
            _input.contentType = _revealed
                ? TMP_InputField.ContentType.Standard
                : TMP_InputField.ContentType.Password;
            _input.ForceLabelUpdate();
            if (_toggleIcon != null)
                _toggleIcon.sprite = _revealed ? _eyeOpen : _eyeClosed;
        }
    }
}
```

- [ ] **Step 2: Extract Figma styling for the field** — Unity MCP not used here; use Figma MCP `get_design_context` on node `179-75` (the Register card has the eye field) and `get_variable_defs` to capture input height, corner radius, colors, font. Download eye icons via the asset URLs in the response; import to `Assets/Features/UI/Auth/Sprites/` (`manage_asset`).

- [ ] **Step 3: Build PasswordField.prefab via MCP** (`manage_gameobject` / `manage_ui` / `manage_prefabs`)
Structure:
```
PasswordField (RectTransform, WC_PasswordField)
 └─ InputField (TMP_InputField, Image bg)
     ├─ Text Area ─ Placeholder (TMP), Text (TMP)
     └─ ToggleButton (Button, Image=_toggleIcon)
```
Wire `_input`, `_toggle`, `_toggleIcon`, `_eyeOpen`, `_eyeClosed`. Save as prefab. `read_console` for errors.

- [ ] **Step 4: Commit**
```bash
git add Assets/Features/UI/Auth/Scripts/WC_PasswordField.cs Assets/Features/UI/Auth/Prefabs/PasswordField.prefab Assets/Features/UI/Auth/Sprites
git commit -m "feat(auth-ui): reusable WC_PasswordField widget + prefab"
```

---

### Task 9: SC_SignIn screen + prefab

**Files:**
- Create: `Assets/Features/UI/Auth/Scripts/SC_SignIn.cs`
- Create (MCP): `Assets/Features/UI/Auth/Prefabs/SignIn.prefab`; instance under Home Canvas.

**Interfaces:**
- Consumes: `AppRoutes`, `AppRouter`, `IScreen`, `Auth`, `AuthFlowController`, `AuthGate`, `WC_PasswordField`, `AuthError`.
- Produces: `SC_SignIn : MonoBehaviourR3, IScreen` registered for `AppRoutes.SignIn`.

- [ ] **Step 1: SC_SignIn.cs**
```csharp
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using TruOS.Features.AppRouters;
using TruOS.Features.AppRouters.TruOS;
using TruOS.Features.Auth;
using TruOS.Features.Utilities.Logging;
using TruOS.Features.Utilities.R3;
using UnityEngine;
using UnityEngine.UI;

namespace TruOS.Features.Auth.UI
{
    /// <summary>Sign In screen (Figma 175-128). Entry point of the auth gate.</summary>
    public class SC_SignIn : MonoBehaviourR3, IScreen
    {
        [Header("Screen References")]
        [SerializeField] private GameObject _screen;
        [SerializeField] private TMP_InputField _emailField;
        [SerializeField] private WC_PasswordField _passwordField;
        [SerializeField] private Button _signInButton;
        [SerializeField] private Button _forgotPasswordButton;
        [SerializeField] private Button _registerButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private TMP_Text _errorText;

        [Header("Logging")]
        [SerializeField] private MyLogger<SC_SignIn> _logger;

        private IDisposable _screenRegistration;
        private CancellationTokenSource _cts;

        protected override void Initialize()
        {
            _screenRegistration = AppRouter.RegisterScreen(AppRoutes.SignIn, this);
            _signInButton.onClick.AddListener(OnSignIn);
            _forgotPasswordButton.onClick.AddListener(OnForgotPassword);
            _registerButton.onClick.AddListener(OnRegister);
            _closeButton.onClick.AddListener(OnClose);
            // WebGL: cannot skip the gate.
            _closeButton.gameObject.SetActive(!AuthGate.IsSignInRequired);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _screenRegistration?.Dispose();
            _signInButton.onClick.RemoveListener(OnSignIn);
            _forgotPasswordButton.onClick.RemoveListener(OnForgotPassword);
            _registerButton.onClick.RemoveListener(OnRegister);
            _closeButton.onClick.RemoveListener(OnClose);
            _cts?.Cancel();
            _cts?.Dispose();
        }

        public UniTask OnScreenEnter(CancellationToken ct)
        {
            _screen.SetActive(true);
            _errorText.text = string.Empty;
            return UniTask.CompletedTask;
        }

        public UniTask OnScreenExit(CancellationToken ct, bool isInitialHide = false)
        {
            _screen.SetActive(false);
            return UniTask.CompletedTask;
        }

        private void OnSignIn() => SignInAsync().Forget();

        private async UniTaskVoid SignInAsync()
        {
            _errorText.text = string.Empty;
            SetBusy(true);
            _cts = new CancellationTokenSource();
            try
            {
                var result = await Auth.Service.SignInAsync(_emailField.text, _passwordField.Text, _cts.Token);
                if (result.Success)
                    AppRouter.Push(AppRoutes.ProjectBrowser).Execute();
                else
                    _errorText.text = result.Message;
            }
            catch (OperationCanceledException) { }
            finally { SetBusy(false); }
        }

        private void OnForgotPassword()
        {
            AuthFlowController.ChangePasswordIdentifier = _emailField.text;
            AppRouter.Push(AppRoutes.ChangePassword).Execute();
        }

        private void OnRegister() => AppRouter.Push(AppRoutes.Register).Execute();

        private void OnClose() => AppRouter.Push(AppRoutes.ProjectBrowser).Execute(); // desktop skip

        private void SetBusy(bool busy)
        {
            _signInButton.interactable = !busy;
            _emailField.interactable = !busy;
            _passwordField.SetInteractable(!busy);
        }
    }
}
```

- [ ] **Step 2: Extract Figma layout** — Figma MCP `get_design_context` + `get_screenshot` (node `175-128`), `get_variable_defs` for colors/spacing. Note: card bg, title "User Account", avatar, E-Mail label+input, Password label + WC_PasswordField, "Forgot Password?" link (blue), "Sign in" primary button (blue), "or" divider, "Register now" outlined button, × top-right.

- [ ] **Step 3: Build SignIn.prefab via MCP** matching the screenshot. Use `WC_PasswordField` prefab for the password row. Root has `_screen` child holding the card. Add `SC_SignIn`; wire all serialized refs. Save prefab.

- [ ] **Step 4: Place an instance in Home.unity** under the app Canvas (`manage_scene` to ensure Home is open; `manage_gameobject` to instantiate the prefab under the Canvas). Save scene.

- [ ] **Step 5: Verify** — `read_console` (no errors). Enter Play via `manage_editor` (play), confirm Sign In shows first (gate), `read_console` clean, capture a screenshot. Exit Play.

- [ ] **Step 6: Commit**
```bash
git add Assets/Features/UI/Auth/Scripts/SC_SignIn.cs Assets/Features/UI/Auth/Prefabs/SignIn.prefab Assets/Features/Scenes/Home/Home.unity
git commit -m "feat(auth-ui): SC_SignIn screen + prefab, shown first via gate"
```

---

### Task 10: SC_Register screen + prefab

**Files:**
- Create: `Assets/Features/UI/Auth/Scripts/SC_Register.cs`
- Create (MCP): `Assets/Features/UI/Auth/Prefabs/Register.prefab`; instance under Home Canvas.

**Interfaces:**
- Consumes: `AppRoutes`, `AppRouter`, `IScreen`, `Auth`, `AuthFlowController`, `WC_PasswordField`.
- Produces: `SC_Register : MonoBehaviourR3, IScreen` for `AppRoutes.Register`.

- [ ] **Step 1: SC_Register.cs**
```csharp
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using TruOS.Features.AppRouters;
using TruOS.Features.AppRouters.TruOS;
using TruOS.Features.Auth;
using TruOS.Features.Utilities.Logging;
using TruOS.Features.Utilities.R3;
using UnityEngine;
using UnityEngine.UI;

namespace TruOS.Features.Auth.UI
{
    /// <summary>Register step 1 (Figma 179-75): email + password → ProfileSetup.</summary>
    public class SC_Register : MonoBehaviourR3, IScreen
    {
        [Header("Screen References")]
        [SerializeField] private GameObject _screen;
        [SerializeField] private TMP_InputField _emailField;
        [SerializeField] private WC_PasswordField _passwordField;
        [SerializeField] private Button _continueButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private TMP_Text _errorText;

        [Header("Logging")]
        [SerializeField] private MyLogger<SC_Register> _logger;

        private IDisposable _screenRegistration;
        private CancellationTokenSource _cts;

        protected override void Initialize()
        {
            _screenRegistration = AppRouter.RegisterScreen(AppRoutes.Register, this);
            _continueButton.onClick.AddListener(OnContinue);
            _closeButton.onClick.AddListener(OnClose);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _screenRegistration?.Dispose();
            _continueButton.onClick.RemoveListener(OnContinue);
            _closeButton.onClick.RemoveListener(OnClose);
            _cts?.Cancel();
            _cts?.Dispose();
        }

        public UniTask OnScreenEnter(CancellationToken ct)
        {
            _screen.SetActive(true);
            _errorText.text = string.Empty;
            return UniTask.CompletedTask;
        }

        public UniTask OnScreenExit(CancellationToken ct, bool isInitialHide = false)
        {
            _screen.SetActive(false);
            return UniTask.CompletedTask;
        }

        private void OnContinue() => ContinueAsync().Forget();

        private async UniTaskVoid ContinueAsync()
        {
            _errorText.text = string.Empty;
            SetBusy(true);
            _cts = new CancellationTokenSource();
            try
            {
                var result = await Auth.Service.PreCheckRegistrationAsync(
                    _emailField.text, _passwordField.Text, _cts.Token);
                if (result.Success)
                {
                    AuthFlowController.StageCredentials(_emailField.text, _passwordField.Text);
                    AppRouter.Push(AppRoutes.ProfileSetup).Execute();
                }
                else _errorText.text = result.Message;
            }
            catch (OperationCanceledException) { }
            finally { SetBusy(false); }
        }

        private void OnClose() => AppRouter.Push(AppRoutes.SignIn).Execute();

        private void SetBusy(bool busy)
        {
            _continueButton.interactable = !busy;
            _emailField.interactable = !busy;
            _passwordField.SetInteractable(!busy);
        }
    }
}
```

- [ ] **Step 2: Extract Figma (node 179-75), build Register.prefab via MCP** (card, title "Register Account", avatar, E-Mail input, Password = WC_PasswordField, "Continue" primary button, ×). Wire refs; save prefab.

- [ ] **Step 3: Place instance under Home Canvas; save scene.**

- [ ] **Step 4: Verify** — `read_console` clean; Play, navigate Sign In → Register now, confirm transition; screenshot. Exit Play.

- [ ] **Step 5: Commit**
```bash
git add Assets/Features/UI/Auth/Scripts/SC_Register.cs Assets/Features/UI/Auth/Prefabs/Register.prefab Assets/Features/Scenes/Home/Home.unity
git commit -m "feat(auth-ui): SC_Register screen + prefab"
```

---

### Task 11: SC_ProfileSetup screen + prefab

**Files:**
- Create: `Assets/Features/UI/Auth/Scripts/SC_ProfileSetup.cs`
- Create (MCP): `Assets/Features/UI/Auth/Prefabs/ProfileSetup.prefab`; instance under Home Canvas.

**Interfaces:**
- Consumes: `AppRoutes`, `AppRouter`, `IScreen`, `Auth`, `AuthFlowController`, `UserProfile`, `WC_PasswordField`.
- Produces: `SC_ProfileSetup : MonoBehaviourR3, IScreen` for `AppRoutes.ProfileSetup`.

- [ ] **Step 1: SC_ProfileSetup.cs**
```csharp
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using TruOS.Features.AppRouters;
using TruOS.Features.AppRouters.TruOS;
using TruOS.Features.Auth;
using TruOS.Features.Auth.Core;
using TruOS.Features.Utilities.Logging;
using TruOS.Features.Utilities.R3;
using UnityEngine;
using UnityEngine.UI;

namespace TruOS.Features.Auth.UI
{
    /// <summary>Register step 2 (Figma 179-178): full profile → create account + sign in.</summary>
    public class SC_ProfileSetup : MonoBehaviourR3, IScreen
    {
        [Header("Screen References")]
        [SerializeField] private GameObject _screen;
        [SerializeField] private TMP_InputField _userNameField;
        [SerializeField] private TMP_InputField _emailField;
        [SerializeField] private WC_PasswordField _passwordField;
        [SerializeField] private Button _changePasswordButton;
        [SerializeField] private TMP_InputField _companyNameField;
        [SerializeField] private TMP_InputField _businessTypeField;
        [SerializeField] private TMP_InputField _streetField;
        [SerializeField] private TMP_InputField _cityField;
        [SerializeField] private TMP_InputField _postcodeField;
        [SerializeField] private TMP_InputField _countryField;
        [SerializeField] private TMP_InputField _phoneField;
        [SerializeField] private TMP_InputField _webUrlField;
        [SerializeField] private Button _completeButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private TMP_Text _errorText;

        [Header("Logging")]
        [SerializeField] private MyLogger<SC_ProfileSetup> _logger;

        private IDisposable _screenRegistration;
        private CancellationTokenSource _cts;

        protected override void Initialize()
        {
            _screenRegistration = AppRouter.RegisterScreen(AppRoutes.ProfileSetup, this);
            _completeButton.onClick.AddListener(OnComplete);
            _changePasswordButton.onClick.AddListener(OnChangePassword);
            _closeButton.onClick.AddListener(OnClose);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _screenRegistration?.Dispose();
            _completeButton.onClick.RemoveListener(OnComplete);
            _changePasswordButton.onClick.RemoveListener(OnChangePassword);
            _closeButton.onClick.RemoveListener(OnClose);
            _cts?.Cancel();
            _cts?.Dispose();
        }

        public UniTask OnScreenEnter(CancellationToken ct)
        {
            _screen.SetActive(true);
            _errorText.text = string.Empty;
            // Prefill from the staged Register step.
            _emailField.SetTextWithoutNotify(AuthFlowController.StagedEmail);
            _passwordField.Text = AuthFlowController.StagedPassword;
            return UniTask.CompletedTask;
        }

        public UniTask OnScreenExit(CancellationToken ct, bool isInitialHide = false)
        {
            _screen.SetActive(false);
            return UniTask.CompletedTask;
        }

        private void OnComplete() => CompleteAsync().Forget();

        private async UniTaskVoid CompleteAsync()
        {
            _errorText.text = string.Empty;
            SetBusy(true);
            _cts = new CancellationTokenSource();
            try
            {
                var profile = new UserProfile
                {
                    UserName = _userNameField.text,
                    Email = _emailField.text,
                    CompanyName = _companyNameField.text,
                    BusinessType = _businessTypeField.text,
                    Street = _streetField.text,
                    City = _cityField.text,
                    Postcode = _postcodeField.text,
                    Country = _countryField.text,
                    Phone = _phoneField.text,
                    WebUrl = _webUrlField.text
                };
                var result = await Auth.Service.CompleteRegistrationAsync(
                    _emailField.text, _passwordField.Text, profile, _cts.Token);
                if (result.Success)
                {
                    AuthFlowController.ClearStaged();
                    AppRouter.Push(AppRoutes.ProjectBrowser).Execute();
                }
                else _errorText.text = result.Message;
            }
            catch (OperationCanceledException) { }
            finally { SetBusy(false); }
        }

        private void OnChangePassword()
        {
            AuthFlowController.ChangePasswordIdentifier = _emailField.text;
            AppRouter.Push(AppRoutes.ChangePassword).Execute();
        }

        private void OnClose() => AppRouter.Push(AppRoutes.SignIn).Execute();

        private void SetBusy(bool busy) => _completeButton.interactable = !busy;
    }
}
```

- [ ] **Step 2: Extract Figma (node 179-178), build ProfileSetup.prefab via MCP** — two-column form per the screenshot (left: User Name, E-Mail, Password + "Change Password?", "Contact & Infos": Company Name, Business Type; right: Street, City, Postcode, Country, Telephone, Web/Url), avatar with upload affordance, "Complete Registration" primary button, ×. Use a layout group for the columns. Wire all refs; save prefab.

- [ ] **Step 3: Place instance under Home Canvas; save scene.**

- [ ] **Step 4: Verify** — `read_console` clean; Play, run Register → Continue → Profile → Complete, confirm lands on ProjectBrowser and the account file is written; screenshot. Exit Play.

- [ ] **Step 5: Commit**
```bash
git add Assets/Features/UI/Auth/Scripts/SC_ProfileSetup.cs Assets/Features/UI/Auth/Prefabs/ProfileSetup.prefab Assets/Features/Scenes/Home/Home.unity
git commit -m "feat(auth-ui): SC_ProfileSetup screen + prefab; completes registration"
```

---

### Task 12: SC_ChangePassword screen + prefab

**Files:**
- Create: `Assets/Features/UI/Auth/Scripts/SC_ChangePassword.cs`
- Create (MCP): `Assets/Features/UI/Auth/Prefabs/ChangePassword.prefab`; instance under Home Canvas.

**Interfaces:**
- Consumes: `AppRoutes`, `AppRouter`, `IScreen`, `Auth`, `AuthFlowController`, `WC_PasswordField`, `AuthError`.
- Produces: `SC_ChangePassword : MonoBehaviourR3, IScreen` for `AppRoutes.ChangePassword`.

- [ ] **Step 1: SC_ChangePassword.cs**
```csharp
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using TruOS.Features.AppRouters;
using TruOS.Features.AppRouters.TruOS;
using TruOS.Features.Auth;
using TruOS.Features.Auth.Core;
using TruOS.Features.Utilities.Logging;
using TruOS.Features.Utilities.R3;
using UnityEngine;
using UnityEngine.UI;

namespace TruOS.Features.Auth.UI
{
    /// <summary>Change/Set password (Figma 212-126). Reached from Forgot/Change Password.</summary>
    public class SC_ChangePassword : MonoBehaviourR3, IScreen
    {
        [Header("Screen References")]
        [SerializeField] private GameObject _screen;
        [SerializeField] private TMP_InputField _userNameField;
        [SerializeField] private WC_PasswordField _newPasswordField;
        [SerializeField] private WC_PasswordField _repeatPasswordField;
        [SerializeField] private Button _setButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private TMP_Text _errorText;

        [Header("Logging")]
        [SerializeField] private MyLogger<SC_ChangePassword> _logger;

        private IDisposable _screenRegistration;
        private CancellationTokenSource _cts;

        protected override void Initialize()
        {
            _screenRegistration = AppRouter.RegisterScreen(AppRoutes.ChangePassword, this);
            _setButton.onClick.AddListener(OnSet);
            _closeButton.onClick.AddListener(OnClose);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _screenRegistration?.Dispose();
            _setButton.onClick.RemoveListener(OnSet);
            _closeButton.onClick.RemoveListener(OnClose);
            _cts?.Cancel();
            _cts?.Dispose();
        }

        public UniTask OnScreenEnter(CancellationToken ct)
        {
            _screen.SetActive(true);
            _errorText.text = string.Empty;
            string identifier = AuthFlowController.ChangePasswordIdentifier;
            _userNameField.SetTextWithoutNotify(identifier);
            // Editable only when arriving without a known identifier (forgot-password, empty email).
            _userNameField.interactable = string.IsNullOrEmpty(identifier);
            return UniTask.CompletedTask;
        }

        public UniTask OnScreenExit(CancellationToken ct, bool isInitialHide = false)
        {
            _screen.SetActive(false);
            return UniTask.CompletedTask;
        }

        private void OnSet() => SetAsync().Forget();

        private async UniTaskVoid SetAsync()
        {
            _errorText.text = string.Empty;
            if (_newPasswordField.Text != _repeatPasswordField.Text)
            {
                _errorText.text = "Passwords do not match.";
                return;
            }
            SetBusy(true);
            _cts = new CancellationTokenSource();
            try
            {
                var result = await Auth.Service.ChangePasswordAsync(
                    _userNameField.text, _newPasswordField.Text, _cts.Token);
                if (result.Success)
                    AppRouter.Push(AppRoutes.SignIn).Execute();
                else
                    _errorText.text = result.Message;
            }
            catch (OperationCanceledException) { }
            finally { SetBusy(false); }
        }

        private void OnClose() => AppRouter.Push(AppRoutes.SignIn).Execute();

        private void SetBusy(bool busy)
        {
            _setButton.interactable = !busy;
            _newPasswordField.SetInteractable(!busy);
            _repeatPasswordField.SetInteractable(!busy);
        }
    }
}
```

- [ ] **Step 2: Extract Figma (node 212-126), build ChangePassword.prefab via MCP** — card, title "Change Password", avatar, User Name (read-only style), New Password + Repeat New Password (both WC_PasswordField), "Set New Password" primary button, ×. Wire refs; save prefab.

- [ ] **Step 3: Place instance under Home Canvas; save scene.**

- [ ] **Step 4: Verify** — `read_console` clean; Play, Sign In → Forgot Password → set new password → returns to Sign In → sign in with the new password succeeds; screenshot. Exit Play.

- [ ] **Step 5: Commit**
```bash
git add Assets/Features/UI/Auth/Scripts/SC_ChangePassword.cs Assets/Features/UI/Auth/Prefabs/ChangePassword.prefab Assets/Features/Scenes/Home/Home.unity
git commit -m "feat(auth-ui): SC_ChangePassword screen + prefab"
```

---

### Task 13: End-to-end integration verification

**Files:** none (verification only).

- [ ] **Step 1: Run all auth EditMode tests** — `run_tests` (EditMode, filter `TruOS.Features.Auth.Core.Tests`). Expected: all pass.

- [ ] **Step 2: Editor playthrough (desktop path)** — `manage_editor` enter Play in `Home.unity`:
  - App opens on **Sign In** (gate).
  - Register now → Register → Continue → Profile → Complete Registration → **ProjectBrowser**.
  - Restart Play → auto-login goes straight to ProjectBrowser (stored session).
  - Verify `read_console` has no errors/exceptions at each step.

- [ ] **Step 3: Session reset check** — call `Auth.Service.SignOutAsync()` (via a temporary menu item or by clearing PlayerPrefs) and confirm next launch shows Sign In again.

- [ ] **Step 4: WebGL gate check (static)** — confirm `AuthGate.IsSignInRequired` compiles to `true` under `UNITY_WEBGL && !UNITY_EDITOR` (code review; no WebGL build required in this plan). The Sign-In × is hidden in that case.

- [ ] **Step 5: Final commit**
```bash
git add -A
git commit -m "test(auth): end-to-end verification of auth gate flow"
```

---

## Self-Review

**Spec coverage:**
- 4 screens → Tasks 9–12. ✓
- `IAuthService` + `LocalAuthService` stub → Tasks 6. ✓
- Models/result/error → Tasks 1, 4. ✓
- Hashing → Task 2. ✓ Validation → Task 3. ✓ Core logic + tests → Task 4. ✓
- `AuthFlowController`, `AuthGate`, routes, bootstrap → Task 7. ✓
- `WC_PasswordField` reuse → Task 8 (used in 9–12). ✓
- Gate WebGL-enforce / desktop-skip + auto-login → Tasks 7 (gate), 9 (× visibility), 13 (verify). ✓
- Session persistence → Task 5 (SessionStore) + 6 (RestoreSession/SetSession). ✓
- Tests → Tasks 2, 3, 4, 13. ✓
- Supersede interim `/projects` start route → Task 7 Step 5. ✓
- Phase 2 (REST + server) → out of scope; `IAuthService`/`Auth.Service` seam preserved (Task 6). ✓

**Placeholder scan:** No TBD/TODO. UI build steps reference concrete node IDs and component lists; Figma extraction is an explicit step, not a vague "style it."

**Type consistency:** `AuthResult.Ok()/Fail()`, `AuthCore` method signatures (`SignIn`, `PreCheckRegistration`, `CompleteRegistration`, `ChangePassword`), `IAuthService` async names (`SignInAsync`, `PreCheckRegistrationAsync`, `CompleteRegistrationAsync`, `ChangePasswordAsync`, `SignOutAsync`, `RestoreSession`), `WC_PasswordField.Text/SetInteractable`, `AuthFlowController.StageCredentials/StagedEmail/StagedPassword/ClearStaged/ChangePasswordIdentifier`, `AuthGate.ResolveStartRoute/IsSignInRequired`, `Auth.Service` — all consistent across consuming tasks.
```
