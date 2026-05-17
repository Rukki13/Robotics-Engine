using UnityEngine.UI;

namespace TruOS.Shared
{
    public class RealtimeProgramControll : UICompnentRealtimeControllField<ProgramControll>
    {
        //public CustomToggle toggle;
        public Button PlayPauseButton;

        public Image playImage;
        public Image pauseImage;
        public TMPro.TMP_Text activeProgramName;
        public ContextMenu AddMissionToQueue;
        IProgramControll programControll;

        public override void Initialize(RobotBehaviour component, VarInfo field)
        {
            base.Initialize(component, field);
            programControll = component as IProgramControll;
        }


        public void Update()
        {
            if (programControll.IsPlaying())
            {
                playImage.gameObject.SetActive(false);
                pauseImage.gameObject.SetActive(true);
            }
            else
            {
                playImage.gameObject.SetActive(true);
                pauseImage.gameObject.SetActive(false);
            }

            activeProgramName.text = programControll.ActiveProgram();
        }

        public void OnClickPlayPause()
        {
            if (programControll.IsPlaying())
            {
                programControll.Pause();
            }
            else
            {
                programControll.Play();
            }
        }


        public void OnClickStop()
        {
            programControll.Stop();
        }

        public void OnToggleSendCommand()
        {
            //bool value = toggle.isOn;
            //if (realtimeAttribute.ask != null) {
            //    PopupManager.main.GetDefaultPopup().Show(title.text, realtimeAttribute.ask[Mathf.Clamp(value ? 1 : 0, 0, realtimeAttribute.ask.Length)], new List<DefaultPopup.PopupOption>{
            //        new DefaultPopup.PopupOption("Cancel",
            //        delegate () {
            //            return true;
            //        }),
            //        new DefaultPopup.PopupOption("Ok",
            //        delegate () {
            //            StartCoroutine(SendCommand(value));
            //            return true;
            //        })
            //    });
            //
            //}
        }

        //public IEnumerator SendCommand(bool isOn) {
        //   // yield return AgvClient.main.RealtimeCommand(new RealtimeControllCommand<bool>(component.id, fielName, isOn));
        //}
    }
}