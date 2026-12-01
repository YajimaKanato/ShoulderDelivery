using UnityEngine;

namespace ShoulderDelivery.Infrastructure
{
    [RequireComponent(typeof(AudioSource))]
    public class AudioPublisher : MonoBehaviour
    {
        [SerializeField] AudioSource _audioSource;
        [SerializeField, Tooltip("AudioManagerに登録したクリップ名。空欄ならAudioSourceのクリップを使用")]
        string _clipName;
        [SerializeField] AudioType _audioType;

        internal bool IsPlaying => _audioSource != null && _audioSource.isPlaying;

        protected virtual void Awake()
        {
            if (_audioSource == null) _audioSource = GetComponent<AudioSource>();
            _audioSource.playOnAwake = false;
        }

        public void PlayAudio() => PlayAudio(_clipName, _audioType);

        internal static AudioPublisher Create(Transform parent, string objectName)
        {
            var audioObject = new GameObject(objectName);
            audioObject.SetActive(false);
            audioObject.transform.SetParent(parent, false);
            var source = audioObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            var publisher = audioObject.AddComponent<AudioPublisher>();
            audioObject.SetActive(true);
            return publisher;
        }

        public static void PlayEffect(string clipName)
        {
            var manager = AudioManager.Current;
            if (manager != null) manager.Effects.PlayAudio(clipName, AudioType.OnShotSE);
        }

        internal static void SetBikeRunning(bool running)
        {
            var manager = AudioManager.Current;
            if (manager == null) return;

            if (running) manager.Bike.PlayAudio("BikeRunning", AudioType.LoopSE);
            else manager.Bike.StopAudio();
        }

        protected internal void PlayAudio(string clipName, AudioType audioType)
        {
            if (!isActiveAndEnabled) return;

            var manager = AudioManager.Current;
            if (manager == null)
            {
                Debug.LogWarning("AudioManagerがシーンにありません。", this);
                return;
            }
            manager.Play(new AudioPublishData(_audioSource, clipName, audioType));
        }

        public void StopAudio()
        {
            AudioManager.Current?.Stop(_audioSource);
        }

        protected virtual void OnDisable() => StopAudio();

        protected virtual void Reset()
        {
            _audioSource = GetComponent<AudioSource>();
            _audioSource.playOnAwake = false;
        }
    }
}
