using TruOS.Features.Features.Utilities.R3;
using UnityEngine;

namespace TruOS.Features.Audio
{
    public partial class AudioManager : MonoBehaviourR3
    {
        [Header("Buttons")]
        [SerializeField] private AudioClipVariants _buttonMechanical;
        [SerializeField] private AudioClipVariants _buttonGlass;
        [SerializeField] private AudioClipVariants _buttonWooden;
        [SerializeField] private AudioClipVariants _scifi;

        [Header("Notifications")]
        [SerializeField] private AudioClipVariants _info;
        [SerializeField] private AudioClipVariants _error;
        [SerializeField] private AudioClipVariants _success;

        #region Public Methods
        public static void PlayButton(ButtonAudioType buttonAudio)
        {
            var clip = buttonAudio switch
            {
                ButtonAudioType.Mechanical => Instance._buttonMechanical.Get(),
                ButtonAudioType.Glass => Instance._buttonGlass.Get(),
                ButtonAudioType.Wooden => Instance._buttonWooden.Get(),
                ButtonAudioType.Scifi => Instance._scifi.Get(),
                _ => Instance._buttonMechanical.Get()
            };
            PlayUISound(clip);
        }

        public static void PlayNotification(NotificationAudio notificationAudio)
        {
            var clip = notificationAudio switch
            {
                NotificationAudio.Info => Instance._info.Get(),
                NotificationAudio.Error => Instance._error.Get(),
                NotificationAudio.Success => Instance._success.Get(),
                _ => Instance._info.Get()
            };
            PlayUISound(clip);
        }
        #endregion

        #region Types
        public enum ButtonAudioType
        {
            Mechanical,
            Glass,
            Wooden,
            Scifi,
        }

        public enum NotificationAudio
        {
            Info,
            Error,
            Success,
        }
        #endregion
    }
}