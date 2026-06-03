using System.Collections.Generic;
using R3;
using TruOS.Features.AppData;
using TruOS.Features.UI.Program;
using TruOS.Features.Features.Utilities.R3;
using UnityEngine;

namespace TruOS.Features.Program
{
    public class ProgramController : MonoBehaviourR3
    {
        [Header("UI")]
        [SerializeField] private WC_ProgramTabPanel _wc_programTabPanel;
        [SerializeField] private WC_ProgramGraph _wc_programGraph;

        #region Unity Lifecycle
        protected override void Initialize()
        {
            Subscribe(AppPersistentData.Program.OnProgramStateRequested, HandleProgramStateRequested);
            Subscribe(AppPersistentData.Program.OnSelectedProgramChanged, OnSelectedProgramChanged);
            Subscribe(AppPersistentData.Program.OnProgramListChanged, OnProgramListChanged);

            if (_wc_programTabPanel)
            {
                _wc_programTabPanel.OnProgramTabClicked += UI_OnProgramTabClicked;
                _wc_programTabPanel.OnNewProgramClicked += UI_OnNewProgramClicked;
            }
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (_wc_programTabPanel)
            {
                _wc_programTabPanel.OnProgramTabClicked -= UI_OnProgramTabClicked;
                _wc_programTabPanel.OnNewProgramClicked -= UI_OnNewProgramClicked;
            }
        }
        #endregion

        #region Event Handlers
        private void OnProgramListChanged(IReadOnlyList<ProgramSave> programs)
        {
            _wc_programTabPanel.SetTabs(programs);
        }

        private void OnSelectedProgramChanged(ProgramSave program)
        {
            _wc_programGraph.Initialize(program);
            _wc_programTabPanel.SetSelectedTab(program);
        }

        private void UI_OnProgramTabClicked(ProgramSave program)
        {
            AppPersistentData.Program.SelectProgram(program);
        }

        private void UI_OnNewProgramClicked()
        {
            var program = AppPersistentData.Program.CreateNewProgram("New Program");
            AppPersistentData.Program.SelectProgram(program);
        }

        private void HandleProgramStateRequested((ProgramSave program, ProgramState state) request)
        {
            switch (request.state)
            {
                case ProgramState.Playing:
                    if (request.program != null)
                        AppPersistentData.Program.Play(request.program);
                    break;
                case ProgramState.Paused:
                    AppPersistentData.Program.Pause();
                    break;
                case ProgramState.Stopped:
                    AppPersistentData.Program.Stop();
                    break;
            }
        }
        #endregion
    }
}
