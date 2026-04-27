using System.Collections.Generic;
using TruOS.Utilities.UI.Listing;
using TruOS.Shared.Features.AppData;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.ProjectManagement.UI
{
    public class WC_ProjectList : MonoBehaviour
    {
        [Header("Project List")]
        [SerializeField] private WC_Lister<WC_ProjectItem> _projectLister;
        private List<WC_ProjectItem> _projectItems = new();
        private IReadOnlyList<Project.ProjectIndex_Entry> projectIndex;

        /// <summary>
        /// Clears and repopulates the project list from the current project index.
        /// </summary>
        public void Refresh()
        {
            Clear();
            projectIndex = AppPersistentData.Project.GetProjectsIndex();
            _projectLister.Show(projectIndex.Count, SetupItem);
        }

        public void Clear()
        {
            foreach (var projectItem in _projectItems)
            {
                Destroy(projectItem.gameObject);
            }
            _projectItems.Clear();
        }

        private void SetupItem(WC_ProjectItem item, int index)
        {
            // Retrieve project save
            if (AppPersistentData.Project.GetById(projectIndex[index].Id, out ProjectSave projectSave))
            {
                item.Initialize(projectSave);
            }
            else
            {
                item.Initialize(projectIndex[index], nonExistant: true);
            }
        }
    }
}