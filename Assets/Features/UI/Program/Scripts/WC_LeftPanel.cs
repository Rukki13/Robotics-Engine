using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using R3;
using TMPro;
using TruOS.Features.AppData;
using TruOS.Features.Features.Utilities.R3;
using TruOS.Utilities.UI.Listing;
using UnityEngine;

namespace TruOS.Features.UI.Program
{
    public class WC_LeftPanel : MonoBehaviourR3
    {
        [SerializeField] private TMP_Text _projectTitleText;
        [SerializeField] private WC_Lister<WC_Component> _componentLister;

        #region MonoBehaviourR3
        protected override void Initialize()
        {
            Subscribe(AppPersistentData.Project.CurrentProject, OnOpenProjectChanged);
            Subscribe(AppPersistentData.Program.OnComponentListChanged, OnAvailableComponentsChanged);
            OnAvailableComponentsChanged(AppPersistentData.Program.Components);
        }
        #endregion

        #region Event Handlers
        private void OnAvailableComponentsChanged(IReadOnlyList<ProgramExportedComponent> components)
        {
            _componentLister.Set(components.Count, (item, index) =>
            {
                item.Initialize(components[index]);
            });
        }

        private void OnOpenProjectChanged(ProjectSave project)
        {
            if (project == null)
            {
                _projectTitleText.text = "NO PROJECT IS CURRENTLY OPEN";
                return;
            }
            _projectTitleText.text = project.Name;
        }
        #endregion
    }
}