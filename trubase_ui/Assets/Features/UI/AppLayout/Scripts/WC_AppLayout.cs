using TruOS.Shared.Features.AppData;
using TruOS.TrubaseUI.Features.UI.Utilities.Buttons.PlayButton;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TruOS.TrubaseUI.Features.AppLayout
{
    public class WC_AppLayout : MonoBehaviour
    {
        [SerializeField] private WC_PlayButton _playButton;
        [SerializeField] private WC_PlayButton _stopButton;

        #region Unity Lifecycle
        void Start()
        {
            // Program
            AppPersistentData.program.SubscribeOnStateChanged(OnProgramStateChanged);
            _playButton.SubscribeOnClick(UI_OnPlayButtonClick);
            _stopButton.SubscribeOnClick(UI_OnStopButtonClick);

        }

        void OnDestroy()
        {
            // Program
            AppPersistentData.program.UnsubscribeOnStateChanged(OnProgramStateChanged);
            _playButton.UnsubscribeOnClick(UI_OnPlayButtonClick);
            _stopButton.UnsubscribeOnClick(UI_OnStopButtonClick);
        }
        #endregion

        #region Private Methods
        private void UI_OnPlayButtonClick()
        {
            ProgramState newState =
                AppPersistentData.program.State == ProgramState.Playing ?
                ProgramState.Paused :
                ProgramState.Playing;
            AppPersistentData.program.RequestState(newState);
            // TODO: Create and use WC_LoadingWidget
        }

        private void UI_OnStopButtonClick()
        {
            AppPersistentData.program.RequestState(ProgramState.Stopped);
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
                    _playButton.SetState(WC_PlayButton.State.Paused);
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