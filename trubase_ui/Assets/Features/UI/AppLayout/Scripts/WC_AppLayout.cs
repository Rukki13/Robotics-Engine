using TruOS.Shared.Features.AppData;
using TruOS.Shared.Features.Utilities.R3;
using TruOS.TrubaseUI.Features.UI.Utilities.Buttons.PlayButton;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TruOS.TrubaseUI.Features.AppLayout
{
    public class WC_AppLayout : MonoBehaviourR3
    {
        [SerializeField] private WC_PlayButton _playButton;
        [SerializeField] private WC_PlayButton _stopButton;

        #region Unity Lifecycle
        protected override void Initialize()
        {
            _playButton.SubscribeOnClick(UI_OnPlayButtonClick);
            _stopButton.SubscribeOnClick(UI_OnStopButtonClick);
            Subscribe(AppPersistentData.Program.State, OnProgramStateChanged);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _playButton.UnsubscribeOnClick(UI_OnPlayButtonClick);
            _stopButton.UnsubscribeOnClick(UI_OnStopButtonClick);
        }
        #endregion

        #region Private Methods
        private void UI_OnPlayButtonClick()
        {
            ProgramState newState =
                AppPersistentData.Program.State.CurrentValue == ProgramState.Playing ?
                ProgramState.Paused :
                ProgramState.Playing;
            AppPersistentData.Program.RequestState(newState);
            // TODO: Create and use WC_LoadingWidget
        }

        private void UI_OnStopButtonClick()
        {
            AppPersistentData.Program.RequestState(ProgramState.Stopped);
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
        #endregion
    }
}