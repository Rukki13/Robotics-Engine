using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using TruOS.Shared.Utilities.Logging;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.AppRouters.Demo
{
    /// <summary>
    /// Missions list screen. Tests: hierarchical activation (parent of MissionDetail),
    /// exit guard with unsaved changes, depth parameter.
    /// </summary>
    public class SC_Mission : MonoBehaviour, IScreen<MissionsPayload>
    {
        #region Serialized Fields

        [Header("Logging")]
        [SerializeField] private MyLogger<SC_Mission> _logger;

        [Header("Screen References")]
        [SerializeField] private GameObject _screen;

        [Header("Test Controls")]
        [UnityEngine.Tooltip("Toggle this in inspector to simulate unsaved changes for exit guard testing.")]
        [SerializeField] private bool _hasUnsavedChanges;

        #endregion

        #region Private Fields

        private IDisposable _screenRegistration;
        private IDisposable _exitGuard;

        #endregion

        #region IScreen Implementation

        public MissionsPayload Payload { get; set; }

        public UniTask OnScreenEnter(CancellationToken ct)
        {
            _logger.Log($"OnScreenEnter — WorkspaceId: {Payload.WorkspaceId}");
            _screen.SetActive(true);

            // Register exit guard that checks for unsaved changes
            _exitGuard = AppRouter.AddExitGuard(AppRoutes.Missions, async (guardCt) =>
            {
                if (_hasUnsavedChanges)
                {
                    _logger.LogWarning("Exit guard BLOCKED — unsaved changes detected.");
                    return GuardResult.Block("Unsaved changes in Missions");
                }
                _logger.Log("Exit guard allowed.");
                return GuardResult.Allow;
            });

            return UniTask.CompletedTask;
        }

        public UniTask OnScreenExit(CancellationToken ct, bool isInitialHide = false)
        {
            if (!isInitialHide)
            {
                _logger.Log("OnScreenExit");
                _exitGuard?.Dispose();
                _exitGuard = null;
            }
            _screen.SetActive(false);
            return UniTask.CompletedTask;
        }

        #endregion

        #region Unity Lifecycle

        private void OnEnable()
        {
            _screenRegistration = AppRouter.RegisterScreen(AppRoutes.Missions, this);
        }

        private void OnDisable()
        {
            _exitGuard?.Dispose();
            _screenRegistration?.Dispose();
        }

        #endregion
    }
}
