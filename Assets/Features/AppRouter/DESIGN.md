# AppRouter — Design Document

## Vision
A **type-safe navigation protocol** for Unity, heavily inspired by React Router.
The router is a pure event/state machine — it owns no UI, no prefabs, no animations.
It enforces good programming patterns by making bad code impossible to write.

---

## Core Principles

1. **Routes are typed contracts** — every route declares its payload type at definition time
2. **Hierarchical routes** — routes form parent-child trees. Navigating to a leaf activates all ancestors. Exits fire leaf-to-root, entries fire root-to-leaf.
3. **Payloads are structs** — value semantics (can't be null, no shared mutation). Reference-type fields are unavoidable (strings, etc.) but payloads should be lightweight data carriers — IDs, enums, flags. Never heavy objects like textures or large arrays.
4. **Constructor enforcement** — required fields enforced via constructor params; optional fields via nullable params with defaults
5. **Reference-type safety** — required reference-type fields throw `ArgumentNullException` in constructor, ensuring payloads can never exist in an invalid state
6. **[Optional] attribute** — reference-type optional fields are explicitly marked `[Optional]` to remove ambiguity between "not provided" and "intentionally null"
7. **Subscribe-based** — any system (UI, logic, audio, analytics) can subscribe to route events. The router doesn't know or care who's listening
8. **UI is fully decoupled** — UI devs and logic devs work against the shared payload contracts, never touching each other's code
9. **No dictionaries** — all payloads are compile-time described structs
10. **Animations are external** — the router provides lifecycle hooks (OnScreenEnter/Exit); devs choose their own animation approach (UniTask-based)
11. **Interfaces over inheritance** — screens implement interfaces, no base class inheritance
12. **Single entry point** — callers always use `AppRouter`, never a scene-specific or scoped router. One API surface, always.
13. **Router owns no scene knowledge** — scene loading, data fetching, and other transition concerns are handled by pluggable middleware, not the router itself
14. **Guards and middleware must be always-alive** — they live in DontDestroyOnLoad or static services, never in scene-bound MonoBehaviours, because they must be available regardless of which scene is loaded. **Exception:** exit guards can be runtime-scoped (added when a screen enters, removed when it exits) because they run while the source screen still exists.
15. **Static cleanup** — all static fields must be explicitly reset via `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` to support Unity's Enter Play Mode Settings with Domain Reload disabled. This only fires when entering Play Mode, not on scene changes — which is correct because the AppRouter lives in DontDestroyOnLoad and persists across scenes. Scene-level cleanup is handled by subscribers unsubscribing in OnDisable/OnDestroy.
16. **Testable core** — the routing state machine, guard evaluation, and hierarchy resolution are pure C# classes. The MonoBehaviour is a thin wrapper. This enables unit testing without Play Mode.
17. **Cancel, don't queue** — a new navigation cancels any in-flight navigation (same as React Router, Angular Router, Vue Router). Guards and middleware receive CancellationToken and must respect it.
18. **Redirect loop protection** — the router tracks visited routes and enforces a max redirect count per navigation attempt. If a loop is detected or the limit is hit, navigation aborts with an error log.
19. **No guard bypass** — there is no `bypassGuards` mechanism. If a guard blocks navigation, the correct approach is to resolve the blocking condition (save data, discard changes, etc.) and retry. Guards always run.
20. **Modular via partial classes** — AppRouter is a partial class. Features like screen support, history, and subscriptions are added in separate files. The core can function independently.
21. **Dev responsibility** — the AppRouter prefab must be placed in the scene by the developer. The system does not auto-create itself.
22. **IDisposable for all registrations** — Subscribe, AddGuard, AddExitGuard, RegisterScreen all return `IDisposable`. This is the standard C# pattern for "I started listening, here's a token to stop." Consistent across the entire API.
23. **One screen per route** — only one `IScreen` can register per route. Duplicate registration logs an error. This enforces clean ownership and predictable transition behavior.
24. **Bounded history** — the history stack has a configurable max depth (default: 10). When full, the oldest entry is evicted.

---

## Route Definition

Routes are defined in `.routeconfig` JSON files and auto-generated into typed C# classes.
Each route has a segment (not full path), an optional parent reference, a payload type, and optional metadata.
Full paths are computed from the parent chain.

### Source of truth: .routeconfig JSON

Payload types are stored as **fully qualified type names** to avoid namespace ambiguity.

```json
{
    "namespace": "Project.Features.Missions",
    "className": "MissionRoutes",
    "routes": [
        {
            "name": "Missions",
            "segment": "missions",
            "parent": null,
            "payloadType": "Project.Features.Missions.MissionsPayload",
            "metadata": {
                "scene": "MainScene",
                "auth": true
            }
        },
        {
            "name": "Detail",
            "segment": "detail",
            "parent": "Missions",
            "payloadType": "Project.Features.Missions.MissionDetailPayload",
            "metadata": {
                "auth": true
            }
        },
        {
            "name": "Older",
            "segment": "older",
            "parent": "Detail",
            "payloadType": "Project.Features.Missions.MissionOlderPayload",
            "metadata": {}
        },
        {
            "name": "Stats",
            "segment": "stats",
            "parent": "Detail",
            "payloadType": "Project.Features.Missions.MissionStatsPayload",
            "metadata": {}
        }
    ]
}
```

### Generated C# (auto-generated, DO NOT EDIT)

```csharp
// <auto-generated>
// Generated by AppRouter from MissionRoutes.routeconfig. Do not edit manually.
// </auto-generated>

using Project.Features.Missions;

namespace Project.Features.Missions
{
    public static class MissionRoutes
    {
        public static readonly Route<MissionsPayload> Missions = new("missions")
            .WithMetadata("scene", "MainScene")
            .WithMetadata("auth", true);

        public static readonly Route<MissionDetailPayload> Detail = new("detail", parent: Missions)
            .WithMetadata("auth", true);

        public static readonly Route<MissionOlderPayload> Older = new("older", parent: Detail);

        public static readonly Route<MissionStatsPayload> Stats = new("stats", parent: Detail);
    }
}
```

Path resolution: `Older.FullPath` = parent chain segments joined = `/missions/detail/older`.

### Global aggregator

```json
{
    "namespace": "Project",
    "className": "Routes",
    "imports": [
        "Project.Features.Missions.MissionRoutes",
        "Project.Features.Dashboard.DashboardRoutes"
    ],
    "aliases": [
        { "name": "Dashboard", "source": "DashboardRoutes.Dashboard" },
        { "name": "Missions", "source": "MissionRoutes.Missions" },
        { "name": "MissionDetail", "source": "MissionRoutes.Detail" },
        { "name": "MissionOlder", "source": "MissionRoutes.Older" },
        { "name": "MissionStats", "source": "MissionRoutes.Stats" }
    ]
}
```

Generates:

```csharp
// <auto-generated>
using Project.Features.Missions;
using Project.Features.Dashboard;

namespace Project
{
    public static class Routes
    {
        public static Route<DashboardPayload> Dashboard => DashboardRoutes.Dashboard;
        public static Route<MissionsPayload> Missions => MissionRoutes.Missions;
        public static Route<MissionDetailPayload> MissionDetail => MissionRoutes.Detail;
        public static Route<MissionOlderPayload> MissionOlder => MissionRoutes.Older;
        public static Route<MissionStatsPayload> MissionStats => MissionRoutes.Stats;
    }
}
```

### No-payload routes

For routes with no payload, `payloadType` is `null` in JSON:

```json
{
    "name": "Settings",
    "segment": "settings",
    "parent": null,
    "payloadType": null,
    "metadata": {}
}
```

Generates:

```csharp
public static readonly Route Settings = new("settings");
```

### Code Generator Validation
- Payload type exists and implements `IRoutePayload` (resolved by fully qualified name)
- No duplicate segments under the same parent
- No circular parent references
- Parent references resolve to existing routes in the same file
- **Namespace change recovery:** if a fully qualified type is not found, the generator searches all assemblies for the class name. If exactly one match → auto-fixes the JSON and logs a warning. If multiple matches → error, manual resolution required.

### Editor Window Payload Selection
When using the editor window to select a payload type:
- Dropdown scans all assemblies for types implementing `IRoutePayload`
- Displays as `MissionDetailPayload (Project.Features.Missions)`
- Stores the fully qualified name in JSON
- If the payload type's namespace changes in code, the generator's namespace change recovery handles it automatically (see above)

Metadata is a generic key-value store. The routing system itself never reads it — only middleware and guards do.

---

## Editor Window

The editor window reads `.routeconfig` JSON files and provides a visual tree for editing routes.

### Capabilities
- **View** the full route tree with resolved paths, payload types, and metadata
- **Add route** — pick parent, name segment, select payload type (dropdown of all `IRoutePayload` types via reflection), add metadata
- **Edit route** — change segment, parent, metadata, payload type
- **Delete route** — with confirmation
- **Reparent** — drag to move routes in the hierarchy
- **Show active middleware** — queries `AppRouter.GetMiddleware()` at runtime
- **Broken route highlighting** — routes with unresolved payload types shown in red

On any change → saves JSON → triggers code generation → Unity recompiles.

---

## Hierarchical Route Activation

Navigating to a leaf activates the **entire ancestor chain**. Each route in the chain receives its own typed payload and a hierarchy depth value.

### Hierarchy depth
- `0` = leaf (the route navigated to directly)
- `1` = immediate parent
- `2` = grandparent
- etc.

### Entry/exit order
- **Entering:** root-to-leaf (parent initializes before child)
- **Exiting:** leaf-to-root (child cleans up before parent)

### Subscriber notification

```csharp
AppRouter.Subscribe(MissionRoutes.Missions, new RouteHandler<MissionsPayload>
{
    OnEnter = (payload, depth) => {
        // depth 0 → navigated directly to /missions
        // depth 1 → navigated to /missions/detail
        // depth 2 → navigated to /missions/detail/older
    },
    OnExit = () => { ... }
});
```

### Providing payloads — route-explicit builder

Payloads are matched by **explicit route reference**, not by position or type.
This is safe regardless of hierarchy changes or shared payload types.

**Full navigation from scratch:**

```csharp
AppRouter.Push(MissionRoutes.Older)
    .With(MissionRoutes.Missions, new MissionsPayload("workspace-1"))
    .With(MissionRoutes.Detail, new MissionDetailPayload("m-42", MissionMode.Edit))
    .With(MissionRoutes.Older, new MissionOlderPayload(olderThan: DateTime.Now.AddDays(-30)))
    .Execute();
```

**Smart inheritance — navigating deeper from current position:**

```csharp
// Currently at /missions/detail (Missions + Detail are active with their payloads)
// Navigate to child — only provide the new leaf payload
AppRouter.Push(MissionRoutes.Older, new MissionOlderPayload(olderThan: DateTime.Now.AddDays(-30)));

// Router internally:
// 1. Target chain: [Missions, Detail, Older]
// 2. Current chain: [Missions, Detail]
// 3. Shared ancestors: Missions, Detail — reuse their active payloads
// 4. New node: Older — developer provided its payload ✓
// 5. Missing payload with no active ancestor to inherit from → runtime error
```

**Navigating to a sibling:**

```csharp
// Currently at /missions/detail/older → navigate to sibling /missions/detail/stats
AppRouter.Push(MissionRoutes.Stats, new MissionStatsPayload(...));
// Older exits, Stats enters. Missions and Detail payloads inherited.
```

**Navigating to a different branch:**

```csharp
// Currently at /missions/detail/older → navigate to /dashboard
AppRouter.Push(DashboardRoutes.Dashboard, new DashboardPayload("workspace-1"));
// Exit: Older → Detail → Missions (leaf-to-root)
// Enter: Dashboard
```

**Overriding an inherited parent payload:**

```csharp
AppRouter.Push(MissionRoutes.Older)
    .With(MissionRoutes.Missions, new MissionsPayload("different-workspace"))
    .With(MissionRoutes.Older, new MissionOlderPayload(...))
    .Execute();
// Missions payload overridden → Missions gets OnExit then OnEnter with new payload
// Detail payload inherited (not overridden)
```

---

## Payload Definition

Payloads are readonly structs implementing `IRoutePayload`.
Required fields = constructor params. Optional fields = nullable (value types) or `[Optional]` (reference types).

Payloads should be **lightweight data carriers** — IDs, enums, flags, simple strings.
Never put heavy objects (textures, meshes, large arrays) in payloads.
If a screen needs heavy data, pass an ID and fetch the data in the screen.

```csharp
public readonly struct MissionDetailPayload : IRoutePayload
{
    // Required
    public readonly string MissionId;
    public readonly MissionMode Mode;

    // Optional — value type uses nullable
    public readonly int? StepIndex;

    // Optional — reference type uses [Optional]
    [Optional] public readonly string Description;

    public MissionDetailPayload(
        string missionId,
        MissionMode mode,
        int? stepIndex = null,
        [Optional] string description = null)
    {
        MissionId = missionId ?? throw new ArgumentNullException(nameof(missionId));
        Mode = mode;
        StepIndex = stepIndex;
        Description = description;
    }
}
```

### [Optional] attribute purpose
- **Documentation:** unambiguous intent — "this field can be null by design"
- **Validation:** the router can validate at runtime that all non-`[Optional]` reference fields are non-null

---

## Navigation

```csharp
// Single route with payload
AppRouter.Push(DashboardRoutes.Dashboard, new DashboardPayload("workspace-1"));

// Deep route — explicit builder
AppRouter.Push(MissionRoutes.Older)
    .With(MissionRoutes.Missions, new MissionsPayload("workspace-1"))
    .With(MissionRoutes.Detail, new MissionDetailPayload("m-42", MissionMode.Edit))
    .With(MissionRoutes.Older, new MissionOlderPayload(...))
    .Execute();

// Deep route from current position — smart inheritance
AppRouter.Push(MissionRoutes.Older, new MissionOlderPayload(...));

// No-payload route
AppRouter.Push(Routes.Settings);

// Back — restores full chain with original payloads
// If history is empty, does nothing silently.
AppRouter.Pop();

// Replace current (no history entry)
AppRouter.Replace(Routes.Map, new MapPayload());
```

### Navigation Cancellation

A new navigation **cancels** any in-flight navigation. Same behavior as React Router, Angular, and Vue.

```csharp
// User taps Dashboard, then immediately taps Map
AppRouter.Push(Routes.Dashboard, new DashboardPayload(...));  // starts pipeline
AppRouter.Push(Routes.Map, new MapPayload(...));              // cancels previous, starts new

// Internally:
// 1. First Push() creates a CancellationTokenSource, starts guards/middleware
// 2. Second Push() cancels the first CTS → guards/middleware receive cancellation
// 3. Second Push() starts its own pipeline from scratch
```

Guards and middleware receive `CancellationToken` and must respect it:

```csharp
public async UniTask<MiddlewareResult> Process(NavigationContext ctx, CancellationToken ct)
{
    await SomeAsyncWork(ct);  // throws if cancelled
    ct.ThrowIfCancellationRequested();
    return MiddlewareResult.Continue;
}
```

### Redirect Loop Protection

When a guard returns a redirect, the router restarts the pipeline with the new target.
To prevent infinite loops:

1. **Visited set** — tracks all route paths visited during a single navigation attempt. If a redirect targets an already-visited path → abort with error log.
2. **Max redirect count** — hard cap (default: 10). If exceeded → abort with error log.

Both checks run on every redirect. The navigation fails gracefully (stays on current route) and logs a clear error.

```csharp
// Internal pseudocode
private async UniTask ExecuteNavigation(Route target, ...)
{
    var visitedRoutes = new HashSet<string>();
    var redirectCount = 0;

    while (true)
    {
        if (!visitedRoutes.Add(target.FullPath))
        {
            Debug.LogError($"[AppRouter] Redirect loop: {target.FullPath} already visited");
            return;
        }

        if (++redirectCount > MaxRedirects)
        {
            Debug.LogError($"[AppRouter] Max redirects ({MaxRedirects}) exceeded");
            return;
        }

        var guardResult = await RunGuards(target, ct);

        if (guardResult.IsRedirect)
            target = guardResult.RedirectTarget;
        else
            break;
    }
    // proceed with middleware → exit → enter
}
```

---

## Partial Class Architecture

AppRouter is a **partial class**. Core routing logic is in the base file. Features are added in separate files without touching the core.

```
AppRouter/Scripts/Core/
├── AppRouter.cs                    // Core: navigation state, guard pipeline, middleware pipeline
├── AppRouter.Screens.cs            // Extension: IScreen registration, payload injection
├── AppRouter.History.cs            // Extension: history stack, Pop(), Replace()
├── AppRouter.Subscriptions.cs      // Extension: subscribe/unsubscribe, replay, events
```

### Screen support as an extension (AppRouter.Screens.cs)

Screens self-register in `OnEnable` and unregister in `OnDisable`:

```csharp
// AppRouter.Screens.cs
public partial class AppRouter
{
    private static readonly Dictionary<string, List<IScreen>> _registeredScreens = new();

    public static IDisposable RegisterScreen(Route route, IScreen screen)
    {
        var path = route.FullPath;
        if (_registeredScreens.ContainsKey(path))
        {
            Debug.LogError($"[AppRouter] Screen already registered for route '{path}'. Only one IScreen per route.");
            return Disposable.Empty;
        }
        _registeredScreens[path] = screen;
        return new ScreenRegistration(path);
    }

    private class ScreenRegistration : IDisposable
    {
        private readonly string _path;
        public ScreenRegistration(string path) => _path = path;
        public void Dispose() => _registeredScreens.Remove(_path);
    }
}
```

Screen controller with self-registration:

```csharp
public class SC_MissionDetail : MonoBehaviour, IScreen<MissionDetailPayload>
{
    public MissionDetailPayload Payload { get; set; }

    private IDisposable _screenRegistration;

    private void OnEnable()
    {
        _screenRegistration = AppRouter.RegisterScreen(MissionRoutes.Detail, this);
    }

    private void OnDisable()
    {
        _screenRegistration?.Dispose();
    }

    public async UniTask OnScreenEnter(CancellationToken ct)
    {
        Debug.Log(Payload.MissionId);
    }

    public async UniTask OnScreenExit(CancellationToken ct) { }
}
```

When a route enters, the router finds all registered screens for that route, sets their `Payload`, and calls `OnScreenEnter`.

---

## Screen Interface

```csharp
public interface IScreen
{
    UniTask OnScreenEnter(CancellationToken ct);
    UniTask OnScreenExit(CancellationToken ct);
}

public interface IScreen<T> : IScreen where T : struct, IRoutePayload
{
    T Payload { get; set; }  // auto-set by router before OnScreenEnter

    // Called instead of OnScreenEnter when returning via Pop()
    // Default: falls back to OnScreenEnter (React-style)
    UniTask OnScreenResume(CancellationToken ct) => OnScreenEnter(ct);
}
```

---

## Subscribing

Any system can subscribe. All subscriptions return `IDisposable` for clean unsubscription.

```csharp
// With payload + hierarchy depth
IDisposable sub = AppRouter.Subscribe(MissionRoutes.Missions, new RouteHandler<MissionsPayload>
{
    OnEnter = (payload, depth) => LoadMissionData(payload.MissionId),
    OnExit = () => UnloadMissionData()
});

// Without payload
IDisposable sub = AppRouter.Subscribe(MissionRoutes.Missions, new RouteHandler
{
    OnEnter = () => EnableMissionsUI(),
    OnExit = () => DisableMissionsUI()
});

// Global — any route change
AppRouter.OnRouteChanged += (routeContext) => {
    Analytics.Track(routeContext.Path);
};

// Cleanup — just dispose
sub.Dispose();
```

### Late Subscribers & Replay

```csharp
// If route is already active, immediately fires OnEnter with current payload
AppRouter.Subscribe(MissionRoutes.Detail, handler, replayCurrent: true);
```

This solves app startup, scene transitions, and late spawners.

```csharp
// Manual state query
if (AppRouter.IsActive(MissionRoutes.Detail))
{
    var payload = AppRouter.GetCurrentPayload<MissionDetailPayload>();
}
```

---

## Guards

Can Allow, Block (with typed reason), or Redirect.
Execution order: Global guards → Exit guards (current route) → Enter guards (target route).

**Enter guards** must be always-alive. **Exit guards** can be runtime-scoped via `IDisposable`.

There is **no guard bypass mechanism**. If a guard blocks, the correct approach is to resolve the blocking condition and retry navigation.

### Per-route enter guard

```csharp
AppRouter.AddGuard(MissionRoutes.Detail, async (payload, ctx) => {
    var exists = await MissionService.Exists(payload.MissionId);
    if (!exists) return ctx.Redirect(DashboardRoutes.Dashboard, new DashboardPayload("default"));
    return GuardResult.Allow;
});
```

### Runtime-scoped exit guard

```csharp
public class SC_MissionDetail : MonoBehaviour, IScreen<MissionDetailPayload>
{
    public MissionDetailPayload Payload { get; set; }
    private IDisposable _exitGuard;

    private IDisposable _screenRegistration;

    private void OnEnable()
    {
        _screenRegistration = AppRouter.RegisterScreen(MissionRoutes.Detail, this);
    }

    private void OnDisable()
    {
        _screenRegistration?.Dispose();
    }

    public async UniTask OnScreenEnter(CancellationToken ct)
    {
        _exitGuard = AppRouter.AddExitGuard(MissionRoutes.Detail, async (ctx) => {
            if (HasUnsavedChanges())
                return GuardResult.Block(new UnsavedChangesBlockReason());
            return GuardResult.Allow;
        });
    }

    public async UniTask OnScreenExit(CancellationToken ct)
    {
        _exitGuard?.Dispose();
    }
}
```

### Global guard with metadata (authentication)

```csharp
AppRouter.AddGlobalGuard(async (route, ctx) => {
    var requiresAuth = route.GetMetadata<bool>("auth");
    if (!requiresAuth) return GuardResult.Allow;

    if (!AuthService.IsLoggedIn)
        return ctx.Redirect(Routes.Login);

    var requiredRole = route.GetMetadata<string>("role");
    if (requiredRole != null && !AuthService.HasRole(requiredRole))
        return GuardResult.Block(new InsufficientPermissionsReason(requiredRole));

    return GuardResult.Allow;
});
```

### Guard Failure Handling

Guards return typed block reasons. A dedicated always-alive MonoBehaviour handles UI reactions.
The handler resolves the blocking condition and retries navigation — no guard bypass.

```csharp
public class NavigationBlockHandler : MonoBehaviour
{
    private void OnEnable() => AppRouter.OnNavigationBlocked += HandleBlock;
    private void OnDisable() => AppRouter.OnNavigationBlocked -= HandleBlock;

    private void HandleBlock(NavigationBlockContext ctx)
    {
        if (ctx.Reason is UnsavedChangesBlockReason)
        {
            ModalService.Show("Unsaved Changes", "Save before leaving?",
                onSave: async () => {
                    await SaveService.Save();
                    // Data is now saved — guard will Allow on retry
                    AppRouter.Push(ctx.IntendedRoute, ctx.IntendedPayload);
                },
                onDiscard: () => {
                    DiscardService.Discard();
                    // Changes discarded — guard will Allow on retry
                    AppRouter.Push(ctx.IntendedRoute, ctx.IntendedPayload);
                }
            );
        }
        else if (ctx.Reason is InsufficientPermissionsReason r)
        {
            ModalService.Show("Access Denied", $"Requires role: {r.RequiredRole}");
        }
    }
}
```

---

## Middleware Pipeline

Middleware are **pure C# classes** implementing `IRouteMiddleware`.
This keeps them testable, consistent with guards, and independent of Unity lifecycle.

### Interface

```csharp
public interface IRouteMiddleware
{
    int Order { get; }
    UniTask<MiddlewareResult> Process(NavigationContext context, CancellationToken ct);
}
```

`MiddlewareResult`: Continue, Block.

### Registration

```csharp
AppRouter.UseMiddleware(new SceneLoadMiddleware(sceneLoader));
AppRouter.UseMiddleware(new AuthRefreshMiddleware(authService));
```

The editor window can display active middleware by querying `AppRouter.GetMiddleware()` at runtime.

### Scene loading middleware example

```csharp
public interface ISceneLoader
{
    string ActiveScene { get; }
    UniTask LoadScene(string sceneName, CancellationToken ct);
}

public class SceneLoadMiddleware : IRouteMiddleware
{
    private readonly ISceneLoader _sceneLoader;

    public int Order => 0;

    public SceneLoadMiddleware(ISceneLoader sceneLoader)
    {
        _sceneLoader = sceneLoader;
    }

    public async UniTask<MiddlewareResult> Process(NavigationContext context, CancellationToken ct)
    {
        var targetScene = context.TargetRoute.GetMetadata<string>("scene");
        if (targetScene == null || targetScene == _sceneLoader.ActiveScene)
            return MiddlewareResult.Continue;

        await _sceneLoader.LoadScene(targetScene, ct);
        return MiddlewareResult.Continue;
    }
}
```

### Full Navigation Pipeline

```
AppRouter.Push(route, payload)
    │
    ▼
0. Cancel any in-flight navigation (cancel previous CancellationTokenSource)
    │
    ▼
1. Guards (with redirect loop protection: visited set + max redirect count)
    ├── Global guards (check metadata like auth, roles)
    ├── Exit guards (current route — runtime-scoped, can check screen state)
    └── Enter guards (target route — always-alive)
    │ (Block with reason → OnNavigationBlocked fires, navigation stays on current route)
    │ (Redirect → restarts guard evaluation with new target, tracked for loops)
    │ (Cancelled → pipeline aborts silently)
    ▼
2. Middleware pipeline (ordered, async, pure C#)
    ├── SceneLoadMiddleware (loads scene if needed, via ISceneLoader)
    ├── AuthRefreshMiddleware (refreshes tokens if needed)
    └── ... any custom middleware
    │ (Block → navigation aborts)
    │ (Cancelled → pipeline aborts silently)
    ▼
3. Resolve hierarchy
    ├── Determine target chain (root-to-leaf)
    ├── Determine current chain
    ├── Find shared ancestors
    ├── Match payloads (explicit > inherited > error)
    ▼
4. Exit divergent routes (leaf-to-root order)
    └── For each route leaving the active chain: notify subscribers OnExit
    │
    ▼
5. Update router state
    └── ActiveChain = target chain, payloads stored per route
    │
    ▼
6. Enter new routes (root-to-leaf order)
    └── For each route entering the active chain: notify subscribers OnEnter(payload, depth)
    └── Late subscribers with replayCurrent: true get immediate OnEnter
```

---

## Static Cleanup (Domain Reload Support)

All static fields across all partial class files must be reset.

```csharp
// AppRouter.cs
public partial class AppRouter : MonoBehaviour
{
    private static AppRouter _instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
        ResetScreenStatics();
        ResetHistoryStatics();
        ResetSubscriptionStatics();
    }
}

// AppRouter.Screens.cs
public partial class AppRouter
{
    private static readonly Dictionary<string, IScreen> _registeredScreens = new();

    internal static void ResetScreenStatics()
    {
        _registeredScreens.Clear();
    }
}

// etc. for each partial file
```

Only fires when entering Play Mode. The AppRouter persists across scenes via DontDestroyOnLoad.
Scene-level cleanup is handled by subscribers unsubscribing in OnDisable/OnDestroy.

---

## Pop / Back Navigation

- `Pop()` re-triggers the full pipeline (cancel → guards → middleware → hierarchy → exit → enter) with the **original payloads** from the history stack
- The history stack stores the full active chain + all payloads
- React-style: re-runs on back navigation by default
- Screens can optionally override `OnScreenResume` to differentiate first visit vs returning
- If history is empty, `Pop()` does nothing silently

### History stack configuration

```csharp
public partial class AppRouter
{
    [SerializeField] private int _maxHistoryDepth = 10;  // configurable in inspector
}
```

When the stack reaches max depth, the oldest entry is evicted (FIFO).

### History stack warning
The history stack holds payload structs, which may contain references (strings, etc.).
Keep payloads lightweight — pass IDs, not heavy objects.

---

## File Organization & Naming Conventions

### Naming rules
- **SC_Name** — Screen Controller. Implements `IScreen`, manages an entire screen. Self-registers with AppRouter in OnEnable/OnDisable.
- **WC_Name** — Widget Controller. Controls a reusable UI widget/panel within a screen. Does NOT subscribe to routes — receives data from its parent SC.
- **Payloads** — `{RouteName}Payload.cs`, hand-written by developers.
- **Routes** — `{Feature}Routes.routeconfig` (JSON, source of truth) + `{Feature}Routes.g.cs` (generated).

### Example structure

```
Assets/
├── Features/
│   ├── AppRouter/
│   │   ├── Scripts/
│   │   │   ├── Core/
│   │   │   │   ├── AppRouter.cs              // Core partial: navigation state, guard/middleware pipelines
│   │   │   │   ├── AppRouter.Screens.cs      // Partial: IScreen registration, payload injection
│   │   │   │   ├── AppRouter.History.cs      // Partial: history stack, Pop(), Replace()
│   │   │   │   ├── AppRouter.Subscriptions.cs // Partial: subscribe/unsubscribe, replay, events
│   │   │   │   ├── RouterStateMachine.cs     // Pure C# — core logic, testable
│   │   │   │   ├── Route.cs                  // Route and Route<T> types
│   │   │   │   ├── IRoutePayload.cs          // Payload marker interface
│   │   │   │   ├── OptionalAttribute.cs      // [Optional] attribute
│   │   │   │   ├── IScreen.cs                // IScreen and IScreen<T>
│   │   │   │   ├── RouteHandler.cs           // RouteHandler and RouteHandler<T>
│   │   │   │   ├── GuardResult.cs            // Guard result types + block reasons
│   │   │   │   ├── NavigationContext.cs       // Context for guards/middleware
│   │   │   │   ├── IRouteMiddleware.cs        // Middleware interface
│   │   │   │   └── ISceneLoader.cs            // Scene loader interface
│   │   │   └── Middleware/
│   │   │       ├── SceneLoadMiddleware.cs
│   │   │       └── AuthRefreshMiddleware.cs
│   │   ├── Editor/
│   │   │   ├── RouteConfigEditorWindow.cs    // Editor window (visual route editing)
│   │   │   └── RouteCodeGenerator.cs         // JSON → C# generator
│   │   └── Prefabs/
│   │       └── AppRouter.prefab
│   │
│   ├── Missions/
│   │   ├── Routes/
│   │   │   ├── MissionRoutes.routeconfig     // Source of truth (JSON)
│   │   │   ├── MissionRoutes.g.cs            // Generated (DO NOT EDIT)
│   │   │   ├── MissionsPayload.cs            // Hand-written
│   │   │   ├── MissionDetailPayload.cs       // Hand-written
│   │   │   ├── MissionOlderPayload.cs        // Hand-written
│   │   │   └── MissionStatsPayload.cs        // Hand-written
│   │   ├── Screens/
│   │   │   ├── MissionList/
│   │   │   │   ├── SC_MissionList.cs
│   │   │   │   ├── SC_MissionList.prefab
│   │   │   │   ├── WC_MissionQueuePanel.cs
│   │   │   │   ├── WC_MissionFilterBar.cs
│   │   │   │   └── WC_MissionCard.cs
│   │   │   └── MissionDetail/
│   │   │       ├── SC_MissionDetail.cs
│   │   │       ├── SC_MissionDetail.prefab
│   │   │       ├── WC_MissionStepEditor.cs
│   │   │       ├── WC_MissionProperties.cs
│   │   │       └── WC_MissionTimeline.cs
│   │   ├── Services/
│   │   │   └── MissionService.cs             // Always-alive data/logic layer
│   │   └── Guards/
│   │       └── MissionExistsGuard.cs         // Always-alive enter guard
│   │
│   └── Dashboard/
│       ├── Routes/
│       │   ├── DashboardRoutes.routeconfig
│       │   ├── DashboardRoutes.g.cs
│       │   └── DashboardPayload.cs
│       ├── Screens/
│       │   └── Dashboard/
│       │       ├── SC_Dashboard.cs
│       │       ├── SC_Dashboard.prefab
│       │       ├── WC_RobotStatusPanel.cs
│       │       ├── WC_QuickActions.cs
│       │       └── WC_SystemOverview.cs
│       └── Services/
│           └── DashboardService.cs
│
├── Shared/
│   └── Routes/
│       ├── Routes.routeconfig                // Global aggregator (JSON)
│       └── Routes.g.cs                       // Generated aggregator
```

---

## Use Case Examples

### Use Case 1: Adding a new screen (the common path)

**Goal:** Add a "Mission Stats" screen under Mission Detail.

1. **Create payload** — `MissionStatsPayload.cs`:
```csharp
public readonly struct MissionStatsPayload : IRoutePayload
{
    public readonly string MissionId;
    public readonly DateRange Period;

    public MissionStatsPayload(string missionId, DateRange period)
    {
        MissionId = missionId ?? throw new ArgumentNullException(nameof(missionId));
        Period = period;
    }
}
```

2. **Add route to .routeconfig** (via editor window or JSON):
```json
{
    "name": "Stats",
    "segment": "stats",
    "parent": "Detail",
    "payloadType": "Project.Features.Missions.MissionStatsPayload",
    "metadata": { "auth": true }
}
```

3. **Implement screen** — `SC_MissionStats.cs`:
```csharp
public class SC_MissionStats : MonoBehaviour, IScreen<MissionStatsPayload>
{
    public MissionStatsPayload Payload { get; set; }
    [SerializeField] private WC_StatsChart _chart;

    private IDisposable _screenRegistration;
    private void OnEnable() => _screenRegistration = AppRouter.RegisterScreen(MissionRoutes.Stats, this);
    private void OnDisable() => _screenRegistration?.Dispose();

    public async UniTask OnScreenEnter(CancellationToken ct)
    {
        var data = await MissionService.GetStats(Payload.MissionId, Payload.Period);
        _chart.Display(data);
    }

    public async UniTask OnScreenExit(CancellationToken ct)
    {
        _chart.Clear();
    }
}
```

4. **Navigate to it:**
```csharp
// From the Mission Detail screen (Detail is already active)
AppRouter.Push(MissionRoutes.Stats, new MissionStatsPayload("m-42", DateRange.LastWeek));
```

That's it. 4 steps. Guards, middleware, hierarchy — all handled automatically.

### Use Case 2: Protecting a screen with an unsaved-changes guard

```csharp
public class SC_MissionDetail : MonoBehaviour, IScreen<MissionDetailPayload>
{
    public MissionDetailPayload Payload { get; set; }
    [SerializeField] private WC_MissionStepEditor _stepEditor;
    private IDisposable _exitGuard;

    private IDisposable _screenRegistration;
    private void OnEnable() => _screenRegistration = AppRouter.RegisterScreen(MissionRoutes.Detail, this);
    private void OnDisable() => _screenRegistration?.Dispose();

    public async UniTask OnScreenEnter(CancellationToken ct)
    {
        _stepEditor.Load(Payload.MissionId);

        _exitGuard = AppRouter.AddExitGuard(MissionRoutes.Detail, async (ctx) => {
            if (_stepEditor.HasUnsavedChanges)
                return GuardResult.Block(new UnsavedChangesBlockReason());
            return GuardResult.Allow;
        });
    }

    public async UniTask OnScreenExit(CancellationToken ct)
    {
        _exitGuard?.Dispose();
    }
}
```

The `NavigationBlockHandler` catches the block, shows a modal, resolves the condition, and retries.

### Use Case 3: Non-UI system reacting to routes

```csharp
// Audio system — plays sounds on navigation. Lives in DontDestroyOnLoad.
public class NavigationAudioSystem : MonoBehaviour
{
    [SerializeField] private AudioClip _screenTransitionSound;
    [SerializeField] private AudioClip _missionAlertSound;

    private void OnEnable()
    {
        AppRouter.OnRouteChanged += OnRouteChanged;
        AppRouter.Subscribe(MissionRoutes.Detail, new RouteHandler
        {
            OnEnter = () => AudioSource.PlayClipAtPoint(_missionAlertSound, Vector3.zero)
        });
    }

    private void OnDisable()
    {
        AppRouter.OnRouteChanged -= OnRouteChanged;
    }

    private void OnRouteChanged(RouteContext ctx)
    {
        AudioSource.PlayClipAtPoint(_screenTransitionSound, Vector3.zero);
    }
}
```

### Use Case 4: Authentication middleware

```csharp
public class AuthRefreshMiddleware : IRouteMiddleware
{
    private readonly IAuthService _auth;
    public int Order => 5;

    public AuthRefreshMiddleware(IAuthService auth) => _auth = auth;

    public async UniTask<MiddlewareResult> Process(NavigationContext ctx, CancellationToken ct)
    {
        var requiresAuth = ctx.TargetRoute.GetMetadata<bool>("auth");
        if (!requiresAuth) return MiddlewareResult.Continue;

        if (_auth.IsTokenExpiringSoon)
        {
            var refreshed = await _auth.RefreshToken(ct);
            if (!refreshed) return MiddlewareResult.Block;
        }

        return MiddlewareResult.Continue;
    }
}
```

### Use Case 5: Scene loading for cross-scene navigation

```csharp
public class SceneLoadMiddleware : IRouteMiddleware
{
    private readonly ISceneLoader _sceneLoader;
    public int Order => 0;

    public SceneLoadMiddleware(ISceneLoader sceneLoader) => _sceneLoader = sceneLoader;

    public async UniTask<MiddlewareResult> Process(NavigationContext ctx, CancellationToken ct)
    {
        var targetScene = ctx.TargetRoute.GetMetadata<string>("scene");
        if (targetScene == null || targetScene == _sceneLoader.ActiveScene)
            return MiddlewareResult.Continue;

        await _sceneLoader.LoadScene(targetScene, ct);
        return MiddlewareResult.Continue;
    }
}
```

### Use Case 6: Logging/analytics subscriber

```csharp
// Pure C# — no MonoBehaviour needed
public class NavigationLogger
{
    public NavigationLogger()
    {
        AppRouter.OnRouteChanged += ctx =>
        {
            Debug.Log($"[Nav] {ctx.PreviousRoute?.FullPath ?? "none"} → {ctx.CurrentRoute.FullPath}");
        };

        AppRouter.OnNavigationBlocked += ctx =>
        {
            Debug.LogWarning($"[Nav] Blocked: {ctx.IntendedRoute.FullPath} — {ctx.Reason}");
        };
    }
}
```

---

## Architecture Layers

```
Always Alive (DontDestroyOnLoad / Static)
├── AppRouter MonoBehaviour (partial class, thin wrapper)
│   ├── AppRouter.cs (core: navigation, guards, middleware)
│   ├── AppRouter.Screens.cs (screen registration)
│   ├── AppRouter.History.cs (history stack, Pop)
│   ├── AppRouter.Subscriptions.cs (subscribe, replay, events)
│   └── RouterStateMachine (pure C# — testable core)
├── Route definitions (static readonly, generated from .routeconfig)
├── Enter guards (always-alive, pure C#)
├── Middleware (pure C# classes — scene loading, auth, data preload)
├── Services (AuthService, MissionService, etc.)
├── ISceneLoader implementation
├── NavigationBlockHandler MonoBehaviour (guard failure → modal/retry)
└── Global subscribers (analytics, audio, logging)

Per-Scene (created/destroyed with scene lifecycle)
├── Screen controllers (SC_*) — implement IScreen, self-register in OnEnable
├── Widget controllers (WC_*) — receive data from parent SC, NOT from router
├── Exit guards (runtime-scoped, IDisposable, added/removed with screen lifecycle)
└── Scene-specific subscribers
```

---

## Modals

Deferred — will be designed separately. Not routes.

---

## Open Decisions

1. Whether to introduce `NonEmptyString` for payload string fields
2. Modal system design (separate effort)
3. Screen lifecycle ownership — who instantiates/destroys screens (deferred to experimentation)

## Dependencies

- **UniTask** — required for async screen lifecycle and middleware. Install via git URL in manifest.json:
  `"com.cysharp.unitask": "https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask"`
- **Unity 6** (6000.x) — required for C# 9 default interface methods
