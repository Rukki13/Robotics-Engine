using System.Linq;
using TMPro;
using TruOS.Features.Features.Utilities.R3;
using TruOS.Features.UI.Utilities.Buttons.PlayButton;
using UnityEngine;
using TruOS.Features.AppData;
using TruOS.Features.UI.Program;
using UnityEngine.EventSystems;
using TruOS.Features.AppRouters;
using TruOS.Features.AppRouters.TruOS;

namespace TruOS.Features.AppLayout
{
    public class WC_AppLayout : MonoBehaviourR3
    {
        [Header("Widget")]
        [SerializeField] private GameObject _widget;

        [Header("Program Controls")]
        [SerializeField] private WC_PlayButton _playButton;
        [SerializeField] private WC_PlayButton _stopButton;
        [SerializeField] private WC_ProgramSaveLister _programLister;
        [SerializeField] private TMP_Text _programNameText;

        [Header("Bottom Bar")]
        [SerializeField] private TMP_Text _inputText;

        #region Unity Lifecycle
        protected override void Initialize()
        {
            _playButton.SubscribeOnClick(UI_OnPlayButtonClick);
            _stopButton.SubscribeOnClick(UI_OnStopButtonClick);
            _programLister.OnProgramSheetSelected += OnProgramSheetSelected;
            Subscribe(AppPersistentData.Program.State, OnProgramStateChanged);
            Subscribe(AppPersistentData.Program.OnSelectedProgramChanged, OnSelectedProgramChanged);
            AppRouter.OnRouteChanged += AppRouter_OnRouteChanged;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _playButton.UnsubscribeOnClick(UI_OnPlayButtonClick);
            _stopButton.UnsubscribeOnClick(UI_OnStopButtonClick);
        }
        #endregion

        #region Event Handlers
        private void AppRouter_OnRouteChanged(RouteContext routeContext)
        {
            if (!routeContext.CurrentRoute.IsChildOf(AppRoutes.Home)) // Hide applayout
            {
                _widget.SetActive(false);
            }
            else if (!_widget.activeSelf)
            {
                _widget.SetActive(true);
            }
        }

        private void OnProgramSheetSelected(ProgramSave program)
        {
            if (program == null) return;
            AppPersistentData.Program.SelectProgram(program);
            _programNameText.text = program.Name;
        }

        private void OnSelectedProgramChanged(ProgramSave program)
        {
            _programNameText.text = program?.Name ?? "No Program Selected";
        }

        private void UI_OnPlayButtonClick(PointerEventData pointerEventData)
        {
            if (pointerEventData.button == PointerEventData.InputButton.Right)
            {
                _programLister.Initialize(AppPersistentData.Program.Programs);
                _programLister.gameObject.SetActive(!_programLister.gameObject.activeSelf);
                return;
            }

            _programLister.gameObject.SetActive(false);

            var currentState = AppPersistentData.Program.State.CurrentValue;
            ProgramState newState = currentState == ProgramState.Playing
                ? ProgramState.Paused
                : ProgramState.Playing;

            var selected = AppPersistentData.Program.SelectedProgram;
            ValidateSelectedProgram(ref selected);

            switch (newState)
            {
                case ProgramState.Playing:
                    if (selected == null)
                    {
                        _programLister.Initialize(AppPersistentData.Program.Programs);
                        _programLister.gameObject.SetActive(true);
                    }
                    else
                    {
                        AppPersistentData.Program.RequestProgramState(selected, newState);
                    }
                    break;
                case ProgramState.Paused:
                case ProgramState.Stopped:
                    AppPersistentData.Program.RequestProgramState(selected, newState);
                    break;
            }
        }

        private void ValidateSelectedProgram(ref ProgramSave selected)
        {
            var programs = AppPersistentData.Program.Programs;
            if (selected == null || !programs.Contains(selected))
                selected = null;

            if (selected == null && programs.Count == 1)
            {
                selected = programs[0];
                AppPersistentData.Program.SelectProgram(selected);
            }
        }
        #endregion

        #region Event Handlers
        private void OnProgramStateChanged(ProgramState newState)
        {
            switch (newState)
            {
                case ProgramState.Playing:
                    _playButton.SetState(WC_PlayButton.State.Playing);
                    _stopButton.SetState(WC_PlayButton.State.Playing);
                    break;
                case ProgramState.Paused:
                    _playButton.SetState(WC_PlayButton.State.Paused);
                    _stopButton.SetState(WC_PlayButton.State.Paused);
                    break;
                case ProgramState.Stopped:
                    _playButton.SetState(WC_PlayButton.State.Stopped);
                    _stopButton.SetState(WC_PlayButton.State.Stopped);
                    break;
            }
        }

        private void UI_OnStopButtonClick(PointerEventData pointerEventData)
        {
            AppPersistentData.Program.RequestProgramState(null, ProgramState.Stopped);
        }
        #endregion
    }
}
