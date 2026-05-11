using TruOS.Utilities.UI.Listing;
using TruOS.Shared.Features.AppData;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.ProjectManagement.UI
{
    /// <summary>Manages and displays the scrollable list of project items.</summary>
    public class WC_ProjectList : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Project List")]
        [SerializeField] private WC_Lister<WC_ProjectItem> _projectLister;

        [Header("Options Menu")]
        [SerializeField] private WC_ProjectOptionsMenu _optionsMenu;

        #endregion

        #region Private Fields

        private System.Collections.Generic.IReadOnlyList<Project.ProjectIndex_Entry> _projectIndex;

        #endregion

        #region Public Methods

        public void Refresh()
        {
            _projectIndex = AppPersistentData.Project.GetProjectsIndex();
            _projectLister.Set(_projectIndex.Count, SetupItem);
        }

        public void SetSearch(string query)
        {
            _projectLister.SetFilter(string.IsNullOrEmpty(query)
                ? null
                : item => item.MatchesSearch(query));
        }

        public void Clear()
        {
            _projectLister.Clear();
        }

        #endregion

        #region Private Methods

        private void SetupItem(WC_ProjectItem item, int index)
        {
            if (AppPersistentData.Project.GetById(_projectIndex[index].Id, out ProjectSave projectSave))
                item.Initialize(projectSave);
            else
                item.Initialize(_projectIndex[index], nonExistent: true);

            item.SetContext(_optionsMenu, Refresh);
        }

        #endregion
    }
}
