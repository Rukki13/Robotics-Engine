using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using MyProject.Utilities.Logging;
using TruOS.Shared.Features.AppData;
using TruOS.Shared.Features.ProjectManagement;
using TruOS.TrubaseUI.Features.AppRouters;
using TruOS.TrubaseUI.Features.AppRouters.TruOS;
using UnityEngine;
using UnityEngine.UI;

namespace TruOS.TrubaseUI.Features.ProjectManagement.UI
{
    /// <summary>
    /// Project browser screen. Tests: no-payload route, basic enter/exit.
    /// </summary>
    public class SC_ProjectBrowser : MonoBehaviour, IScreen
    {
        #region Serialized Fields

        [Header("Screen References")]
        [SerializeField] private GameObject _screen;
        [SerializeField] private WC_ProjectList _projectList;
        [SerializeField] private Button _newProjectButton;

        [Header("Logging")]
        [SerializeField] private MyLogger<SC_ProjectBrowser> _logger;
        #endregion

        #region Private Fields
        private IDisposable _screenRegistration;
        #endregion

        #region IScreen Implementation
        public UniTask OnScreenEnter(CancellationToken ct)
        {
            Refresh();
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
            _screenRegistration = AppRouter.RegisterScreen(AppRoutes.ProjectBrowser, this);
            _newProjectButton.onClick.AddListener(UI_NewProject);
        }

        private void OnDisable()
        {
            _screenRegistration?.Dispose();
        }
        #endregion

        #region Private Methods
        private void Refresh()
        {
            _projectList.Refresh();
        }
        #endregion

        #region UI Callbacks
        private void UI_NewProject()
        {
            ProjectSave projectSave = AppPersistentData.project.CreateProject("C:\\Users\\zeine\\Downloads","New Project", "A new project created from the Project Browser.");
            _logger.Log($"Created new project: {projectSave.Name} at {projectSave.DirectoryPath}");           
        }
        #endregion
    }
}