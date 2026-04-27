using Cysharp.Threading.Tasks;
using R3;
using TMPro;
using TruOS.Shared.Features.AppData;
using TruOS.Shared.Features.Utilities.R3;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.UI.Program
{
    public class WC_LeftPanel : MonoBehaviourR3
    {
        [SerializeField] private TMP_Text _projectTitleText;

        #region MonoBehaviourR3
        protected override void Initialize()
        {
            Subscribe(AppPersistentData.Project.CurrentProject, OnOpenProjectChanged);
        }
        #endregion

        #region Event Handlers
        private void OnOpenProjectChanged(ProjectSave project)
        {
            if(project == null)
            {
                _projectTitleText.text = "No Project Open";
                return;
            }
            _projectTitleText.text = project.Name;
        }
        #endregion
    }
}