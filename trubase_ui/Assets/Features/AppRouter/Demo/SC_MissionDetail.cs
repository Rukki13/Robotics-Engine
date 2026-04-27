using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using TruOS.Shared.Utilities.Logging;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.AppRouters.Demo
{
    /// <summary>
    /// Mission detail screen. Tests: child route in hierarchy, typed payload with [Optional] field,
    /// hierarchical payload inheritance when navigating from Missions.
    /// </summary>
    public class SC_MissionDetail : MonoBehaviour, IScreen<MissionDetailPayload>
    {
        #region Serialized Fields

        [Header("Logging")]
        [SerializeField] private MyLogger<SC_MissionDetail> _logger;

        [Header("Screen References")]
        [SerializeField] private GameObject _screen;

        #endregion

        #region Private Fields

        private IDisposable _screenRegistration;

        #endregion

        #region IScreen Implementation

        public MissionDetailPayload Payload { get; set; }

        public UniTask OnScreenEnter(CancellationToken ct)
        {
            _logger.Log($"OnScreenEnter — MissionId: {Payload.MissionId}, EditMode: {Payload.EditMode}, Notes: {Payload.Notes ?? "(none)"}");
            _screen.SetActive(true);
            return UniTask.CompletedTask;
        }

        public UniTask OnScreenExit(CancellationToken ct, bool isInitialHide = false)
        {
            if (!isInitialHide)
                _logger.Log("OnScreenExit");
            _screen.SetActive(false);
            return UniTask.CompletedTask;
        }

        #endregion

        #region Unity Lifecycle

        private void OnEnable()
        {
            _screenRegistration = AppRouter.RegisterScreen(AppRoutes.MissionDetail, this);
        }

        private void OnDisable()
        {
            _screenRegistration?.Dispose();
        }

        #endregion
    }
}
