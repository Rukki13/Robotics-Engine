using TMPro;
using TruOS.Shared.Features.AppData;
using TruOS.Shared.Features.ProjectManagement;
using UnityEngine;
using static TruOS.Shared.Features.AppData.Project;

namespace TruOS.TrubaseUI.Features.ProjectManagement.UI
{
    /// <summary>
    /// UI component for displaying a project in the project list.
    /// </summary>
    public class WC_ProjectItem : MonoBehaviour
    {
        #region Serialized Fields
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _lastModifiedText;
        #endregion

        private ProjectSave _projectSave;
        private ProjectIndex_Entry _projectIndexEntry;

        public void Initialize(ProjectSave projectSave)
        {

            _projectSave = projectSave;
            Refresh();
        }

        public void Initialize(ProjectIndex_Entry projectIndexEntry, bool nonExistant = false)
        {
            _projectIndexEntry = projectIndexEntry;
            _projectSave = null;
            Refresh();
        }

        private void Refresh()
        {
            if (_projectSave != null)
            {
                _nameText.text = _projectSave.Name;
                if (_lastModifiedText)
                    _lastModifiedText.text = $"Last Modified: {_projectSave.LastModifiedAt.ToLocalTime():g}";
            }
            else
            {
                _nameText.text = _projectIndexEntry.Name;
                if (_lastModifiedText)
                    _lastModifiedText.text = "(Project data not found)";
            }
        }
    }
}