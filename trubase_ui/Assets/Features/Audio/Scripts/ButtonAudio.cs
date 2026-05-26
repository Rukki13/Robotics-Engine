using UnityEngine;
using UnityEngine.UI;

namespace TruOS.Features.Audio
{
    [RequireComponent(typeof(Button))]
    public class ButtonAudio : MonoBehaviour
    {
        [SerializeField] private AudioManager.ButtonAudioType _audioType;
        
        void Awake()
        {
            var button = GetComponent<Button>();
            button.onClick.AddListener(() => AudioManager.PlayButton(_audioType));
        }
    }
}