using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using TruOS.Shared.Utilities.Logging;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.AppRouters.Demo
{
    /// <summary>
    /// Bootstrapper for testing AppRouter features.
    /// Provides OnGUI buttons to trigger various navigation scenarios.
    /// Place on a GameObject in the demo scene alongside the AppRouter prefab.
    /// </summary>
    public class AppRouterDemoBootstrap : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Logging")]
        [SerializeField] private MyLogger<AppRouterDemoBootstrap> _logger;

        #endregion

        #region Private Fields

        private IDisposable _globalGuardSub;
        private IDisposable _routeChangedSub;
        private IDisposable _blockHandlerSub;

        #endregion

        #region Unity Lifecycle

        private void Start()
        {
            // Subscribe to all route changes for logging
            AppRouter.OnRouteChanged += OnRouteChanged;

            // Subscribe to blocked navigations
            AppRouter.OnNavigationBlocked += OnNavigationBlocked;

            // Add a global auth guard that checks the "auth" metadata
            _globalGuardSub = AppRouter.AddGlobalGuard(async (route, ct) =>
            {
                var requiresAuth = route.GetMetadata<bool>("auth");
                if (!requiresAuth) return GuardResult.Allow;

                _logger.Log($"[AuthGuard] Route {route.FullPath} requires auth — allowing for demo.");
                return GuardResult.Allow;
            });

            _logger.Log("Demo bootstrap initialized. Use the GUI buttons to test navigation.");

            // Navigate to initial route once the router is ready
            AppRouter.SubscribeOnReady(() =>
            {
                _logger.Log("Router ready — navigating to Home.");
                AppRouter.Push(AppRoutes.Home)
                    .With(AppRoutes.Home, new HomePayload("Ahmed"))
                    .Execute();
            });
        }

        private void OnDestroy()
        {
            AppRouter.OnRouteChanged -= OnRouteChanged;
            AppRouter.OnNavigationBlocked -= OnNavigationBlocked;
            _globalGuardSub?.Dispose();
        }

        #endregion

        #region Private Methods

        private void OnRouteChanged(RouteContext ctx)
        {
            _logger.Log($"[RouteChanged] Now at: {ctx.Path}");
            _logger.Log($"  Active chain: {string.Join(" → ", ctx.ActiveChain)}");
        }

        private void OnNavigationBlocked(NavigationBlockContext ctx)
        {
            _logger.LogWarning($"[Blocked] Tried to navigate to {ctx.IntendedRoute.FullPath} — Reason: {ctx.Reason}");
        }

        private void OnGUI()
        {
            float x = 10;
            float y = 10;
            float w = 280;
            float h = 35;
            float gap = 5;

            GUI.Label(new Rect(x, y, w, h), "<b>AppRouter Demo</b>", new GUIStyle(GUI.skin.label) { richText = true, fontSize = 16 });
            y += h + gap;

            // --- Basic Navigation ---
            GUI.Label(new Rect(x, y, w, h), "── Basic Navigation ──");
            y += 25;

            if (GUI.Button(new Rect(x, y, w, h), "Push → Home (payload: Ahmed)"))
            {
                AppRouter.Push(AppRoutes.Home)
                    .With(AppRoutes.Home, new HomePayload("Ahmed"))
                    .Execute();
            }
            y += h + gap;

            if (GUI.Button(new Rect(x, y, w, h), "Push → ProjectBrowser (no payload)"))
            {
                AppRouter.Push(AppRoutes.ProjectBrowser).Execute();
            }
            y += h + gap;

            if (GUI.Button(new Rect(x, y, w, h), "Push → Missions (workspace: ws-1)"))
            {
                AppRouter.Push(AppRoutes.Missions)
                    .With(AppRoutes.Missions, new MissionsPayload("ws-1"))
                    .Execute();
            }
            y += h + gap;

            // --- Hierarchy ---
            GUI.Label(new Rect(x, y, w, h), "── Hierarchy ──");
            y += 25;

            if (GUI.Button(new Rect(x, y, w, h), "Push → MissionDetail (full chain)"))
            {
                AppRouter.Push(AppRoutes.MissionDetail)
                    .With(AppRoutes.Missions, new MissionsPayload("ws-1"))
                    .With(AppRoutes.MissionDetail, new MissionDetailPayload("m-42", true, "Test notes"))
                    .Execute();
            }
            y += h + gap;

            if (GUI.Button(new Rect(x, y, w, h), "Push → MissionDetail (inherit Missions)"))
            {
                _logger.Log("Navigating to MissionDetail — inheriting Missions payload from active chain.");
                AppRouter.Push(AppRoutes.MissionDetail)
                    .With(AppRoutes.MissionDetail, new MissionDetailPayload("m-99", false))
                    .Execute();
            }
            y += h + gap;

            if (GUI.Button(new Rect(x, y, w, h), "Push → MissionSettings (sibling)"))
            {
                AppRouter.Push(AppRoutes.MissionSettings).Execute();
            }
            y += h + gap;

            // --- History ---
            GUI.Label(new Rect(x, y, w, h), "── History ──");
            y += 25;

            if (GUI.Button(new Rect(x, y, w, h), "Pop (go back)"))
            {
                AppRouter.Pop();
            }
            y += h + gap;

            if (GUI.Button(new Rect(x, y, w, h), "Replace → Home (no history)"))
            {
                AppRouter.Replace(AppRoutes.Home)
                    .With(AppRoutes.Home, new HomePayload("ReplacedUser"))
                    .Execute();
            }
            y += h + gap;

            // --- Guards ---
            GUI.Label(new Rect(x, y, w, h), "── Guards ──");
            y += 25;

            GUI.Label(new Rect(x, y, w * 2, h), "Toggle 'Has Unsaved Changes' on SC_Mission to test exit guard blocking.");
            y += 25;

            // --- State Query ---
            GUI.Label(new Rect(x, y, w, h), "── State ──");
            y += 25;

            string homeActive = AppRouter.IsActive(AppRoutes.Home) ? "YES" : "no";
            string missionsActive = AppRouter.IsActive(AppRoutes.Missions) ? "YES" : "no";
            string detailActive = AppRouter.IsActive(AppRoutes.MissionDetail) ? "YES" : "no";
            string projectsActive = AppRouter.IsActive(AppRoutes.ProjectBrowser) ? "YES" : "no";

            GUI.Label(new Rect(x, y, w * 2, h), $"Home: {homeActive}  |  Missions: {missionsActive}  |  Detail: {detailActive}  |  Projects: {projectsActive}");
            y += 25;

            if (AppRouter.IsActive(AppRoutes.Missions))
            {
                var payload = AppRouter.GetCurrentPayload(AppRoutes.Missions);
                GUI.Label(new Rect(x, y, w * 2, h), $"Missions payload — WorkspaceId: {payload.WorkspaceId}");
                y += 25;
            }

            if (AppRouter.IsActive(AppRoutes.MissionDetail))
            {
                var payload = AppRouter.GetCurrentPayload(AppRoutes.MissionDetail);
                GUI.Label(new Rect(x, y, w * 2, h), $"MissionDetail payload — Id: {payload.MissionId}, Edit: {payload.EditMode}, Notes: {payload.Notes ?? "(none)"}");
                y += 25;
            }
        }

        #endregion
    }
}
