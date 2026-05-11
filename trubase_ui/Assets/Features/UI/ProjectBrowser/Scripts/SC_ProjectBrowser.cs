using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using TruOS.Shared.Features.AppData;
using TruOS.Shared.Features.Utilities.R3;
using TruOS.Shared.Utilities.Logging;
using TruOS.TrubaseUI.Features.AppRouters;
using TruOS.TrubaseUI.Features.AppRouters.TruOS;
using UnityEngine;
using UnityEngine.UI;

namespace TruOS.TrubaseUI.Features.ProjectManagement.UI
{
    /// <summary>
    /// Project browser screen. Tests: no-payload route, basic enter/exit.
    /// </summary>
    public class SC_ProjectBrowser : MonoBehaviourR3, IScreen
    {
        #region Serialized Fields

        [Header("Screen References")]
        [SerializeField] private GameObject _screen;
        [SerializeField] private WC_ProjectList _projectList;
        [SerializeField] private TMP_Dropdown _dropdown;
        [SerializeField] private TMP_InputField _searchField;
        [SerializeField] private WC_NewProjectPopup _newProjectPopup;

        [Header("Logging")]
        [SerializeField] private MyLogger<SC_ProjectBrowser> _logger;

        #endregion

        #region Private Fields

        private IDisposable _screenRegistration;
        private const int DropdownIndexCreateNew = 1;

        #endregion

        #region Unity Lifecycle

        protected override void Initialize()
        {
            _screenRegistration = AppRouter.RegisterScreen(AppRoutes.ProjectBrowser, this);
            _dropdown.onValueChanged.AddListener(OnDropdownValueChanged);
            _searchField.onValueChanged.AddListener(OnSearchChanged);
            Subscribe(AppPersistentData.Project.OnProjectCreated, _ => Refresh());
            Subscribe(AppPersistentData.Project.OnProjectUpdated, _ => Refresh());
            Subscribe(AppPersistentData.Project.OnProjectDeleted, _ => Refresh());
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _screenRegistration?.Dispose();
            _dropdown.onValueChanged.RemoveListener(OnDropdownValueChanged);
            _searchField.onValueChanged.RemoveListener(OnSearchChanged);
        }

        #endregion

        #region IScreen

        public UniTask OnScreenEnter(CancellationToken ct)
        {
            _screen.SetActive(true);
            _searchField.SetTextWithoutNotify(string.Empty);
            _projectList.SetSearch(string.Empty);
            Refresh();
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

        #region Private Methods

        private void Refresh()
        {
            _projectList.Refresh();
        }

        private void OnSearchChanged(string query)
        {
            _projectList.SetSearch(query);
        }

        private void OnDropdownValueChanged(int index)
        {
            if (index == DropdownIndexCreateNew)
                _newProjectPopup.Show();

            _dropdown.SetValueWithoutNotify(0);
        }

        #endregion
    }
}
