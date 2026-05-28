using System.Collections.Generic;
using TruOS.Features.AppData;
using TruOS.Utilities.UI.Listing;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

namespace TruOS.Features.UI.Program
{
    public class WC_ProgramTabPanel : MonoBehaviour
    {
        #region Serialized Fields
        [SerializeField] private WC_Lister<WC_ProgramTab> _tabLister;
        [SerializeField] private Button _newProgramButton;
        #endregion

        #region Public Events
        public UnityAction<ProgramSave> OnProgramTabClicked;
        public UnityAction OnNewProgramClicked;
        #endregion

        #region Unity Lifecycle
        void Start()
        {
            _newProgramButton.onClick.AddListener(OnNewProgramClicked);
        }

        void OnDestroy()
        {
            if (_newProgramButton)
                _newProgramButton.onClick.RemoveListener(OnNewProgramClicked);
        }
        #endregion

        #region Public Methods
        public void SetTabs(IReadOnlyList<ProgramSave> programSheets)
        {
            _tabLister.Set(programSheets.Count, (item, index) =>
            {
                item.Initialize(programSheets[index], UI_OnProgramTabClicked);
            });
        }
        
        public void SetSelectedTab(ProgramSave programSheet)
        {
            _tabLister.ForEach((item, index) =>
            {
                item.SetSelected(item.ProgramSheet == programSheet);
            });
        }
        #endregion

        #region Event Handlers
        private void OnProgramListChanged(IReadOnlyList<ProgramSave> programSheets)
        {
            _tabLister.Set(programSheets.Count, (item, index) =>
            {
                item.Initialize(programSheets[index], UI_OnProgramTabClicked);
            });
        }

        private void UI_OnProgramTabClicked(WC_ProgramTab programTab)
        {
            OnProgramTabClicked?.Invoke(programTab.ProgramSheet);
        }
        #endregion
    }
}