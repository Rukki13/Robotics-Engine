using System;
using TruOS.TrubaseUI.Features.AppRouters;
using TruOS.TrubaseUI.Features.AppRouters.TruOS;
using UnityEngine;
using UnityEngine.UI;

namespace TruOS.TrubaseUI.Features.AppLayout
{

    public class WC_NavigationBar : MonoBehaviour
    {
        [SerializeField] private Button _dashboardButton;
        [SerializeField] private Button _mapButton;
        [SerializeField] private Button _missionButton;

        #region Unity Lifecycle
        void Start()
        {
            _dashboardButton.onClick.AddListener(UI_OnDashboardClick);
            _mapButton.onClick.AddListener(UI_OnMapClick);
            _missionButton.onClick.AddListener(UI_OnMissionClick);
        }

        void OnDestroy()
        {
            if(_dashboardButton)
                _dashboardButton.onClick.RemoveListener(UI_OnDashboardClick);
            if(_mapButton)
                _mapButton.onClick.RemoveListener(UI_OnMapClick);
            if(_missionButton)
                _missionButton.onClick.RemoveListener(UI_OnMissionClick);
        }
        #endregion

        #region Private Methods
        private void UI_OnDashboardClick()
        {
            AppRouter.Push(AppRoutes.Dashboard).Execute();
        }

        private void UI_OnMapClick()
        {
            AppRouter.Push(AppRoutes.Map).Execute();
        }

        private void UI_OnMissionClick()
        {
            AppRouter.Push(AppRoutes.Mission).Execute();
        }
        #endregion
    }
}