using Cysharp.Threading.Tasks;
using TruOS.Features.Features.Utilities.R3;
using UnityEngine;
using UnityEngine.Pool;

namespace TruOS.Features.Audio
{
    public partial class AudioManager : MonoBehaviourR3
    {
        #region Private Fields
        private static AudioManager _instance;
        private ObjectPool<AudioSource> _audioSourcePool;
        #endregion

        #region Public Properties
        private static AudioManager Instance
        {
            get
            {
                if (!_instance)
                    _instance = FindFirstObjectByType<AudioManager>();
                return _instance;
            }
        }
        #endregion

        #region MonoBehaviourR3
        protected override void Initialize()
        {
            _audioSourcePool = new ObjectPool<AudioSource>(
                createFunc: () =>
                {
                    const string POOL_NAME = "AudioSourcePool";
                    var audioSource = new GameObject(POOL_NAME).AddComponent<AudioSource>();
                    audioSource.playOnAwake = false;
                    return audioSource;
                },
                actionOnGet: audioSource => audioSource.gameObject.SetActive(true),
                actionOnRelease: audioSource =>
                {
                    audioSource.Stop();
                    audioSource.gameObject.SetActive(false);
                },
                actionOnDestroy: audioSource => Destroy(audioSource.gameObject),
                collectionCheck: false,
                defaultCapacity: 10,
                maxSize: 50
            );
        }
        #endregion

        #region Public Methods
        public static async void PlayUISound(AudioClip clip)
        {
            var audioSource = Instance._audioSourcePool.Get();
            audioSource.clip = clip;
            audioSource.Play();
            while (audioSource.isPlaying)
            {
                await UniTask.Yield();
            }
            Instance._audioSourcePool.Release(audioSource);
        }
        #endregion

        #region Types
        [System.Serializable]
        private class AudioClipVariants
        {
            public AudioClip[] clips;
            private int _lastPlayedIndex = -1;
            public AudioClip Get(bool canRepeat = true)
            {
                int index = Random.Range(0, clips.Length);
                if (!canRepeat && index == _lastPlayedIndex)
                    _lastPlayedIndex = (index + 1) % clips.Length;
                else
                    _lastPlayedIndex = index;
                return clips[_lastPlayedIndex];
            }
        }
        #endregion
    }
}