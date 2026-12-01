using System;
using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Audio;

namespace ShoulderDelivery.Infrastructure
{
    public class AudioManager : MonoBehaviour
    {
        const float DefaultVolume = 0.8f;
        const float BgmTransitionDuration = 0.7f;
        const float MinimumDecibels = -80f;
        const string BgmVolumeParameter = "BGMVolume";
        const string SeVolumeParameter = "SEVolume";
        const string BgmVolumeKey = "Audio.BGMVolume";
        const string SeVolumeKey = "Audio.SEVolume";

        [SerializeField] AudioMixerGroup _bgmMixerGroup;
        [SerializeField] AudioMixerGroup _seMixerGroup;
        [SerializeField] AudioData[] _clips;
        readonly Dictionary<string, AudioClip> _clipByName = new(StringComparer.Ordinal);
        readonly HashSet<AudioSource> _playingSources = new();
        AudioSource _bgmSource;
        Coroutine _bgmFade;
        float _bgmVolumeBeforeFade;
        internal AudioPublisher Effects { get; private set; }
        internal AudioPublisher Bike { get; private set; }

        internal static AudioManager Current { get; private set; }

        internal float BgmVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(BgmVolumeKey, DefaultVolume));
        internal float SeVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(SeVolumeKey, DefaultVolume));

        private void Awake()
        {
            Effects = AudioPublisher.Create(transform, "One-shot SE");
            Bike = AudioPublisher.Create(transform, "Bike SE");
            if (_clips == null) return;

            foreach (var data in _clips)
            {
                if (data == null || string.IsNullOrWhiteSpace(data.ClipName) || data.Clip == null) continue;
                if (!_clipByName.TryAdd(data.ClipName, data.Clip))
                    Debug.LogWarning($"オーディオの名前が重複しています: {data.ClipName}", this);
            }
        }

        private void OnEnable()
        {
            if (Current != null && Current != this)
            {
                Debug.LogWarning("AudioManagerはシーンに1つ配置してください。", this);
                enabled = false;
                return;
            }
            Current = this;
        }

        private void OnDisable()
        {
            if (Current != this) return;

            foreach (var source in _playingSources)
                if (source != null) source.Stop();
            CancelBgmFade();
            _playingSources.Clear();
            _bgmSource = null;
            Current = null;
        }

        private void Start()
        {
            ApplyVolume(_bgmMixerGroup, BgmVolumeParameter, BgmVolume);
            ApplyVolume(_seMixerGroup, SeVolumeParameter, SeVolume);
        }

        internal void SetBgmVolume(float volume)
        {
            volume = Mathf.Clamp01(volume);
            if (ApplyVolume(_bgmMixerGroup, BgmVolumeParameter, volume))
                PlayerPrefs.SetFloat(BgmVolumeKey, volume);
        }

        internal void SetSeVolume(float volume)
        {
            volume = Mathf.Clamp01(volume);
            if (ApplyVolume(_seMixerGroup, SeVolumeParameter, volume))
                PlayerPrefs.SetFloat(SeVolumeKey, volume);
        }

        bool ApplyVolume(AudioMixerGroup group, string parameter, float volume)
        {
            if (group == null) return false;

            var decibels = volume > 0f
                ? Mathf.Max(MinimumDecibels, 20f * Mathf.Log10(volume))
                : MinimumDecibels;
            if (group.audioMixer.SetFloat(parameter, decibels)) return true;

            Debug.LogWarning($"AudioMixerの音量パラメーターを設定できません: {parameter}", group);
            return false;
        }

        internal void Play(AudioPublishData data)
        {
            var source = data.AudioSource;
            if (source == null || !source.isActiveAndEnabled) return;

            var clip = source.clip;
            if (!string.IsNullOrWhiteSpace(data.ClipName))
                _clipByName.TryGetValue(data.ClipName, out clip);
            if (clip == null)
            {
                Debug.LogWarning($"再生するAudioClipが見つかりません: {data.ClipName}", source);
                return;
            }

            var isBgm = data.AudioType == AudioType.OnShotBGM || data.AudioType == AudioType.LoopBGM;
            var loop = data.AudioType == AudioType.LoopBGM || data.AudioType == AudioType.LoopSE;
            var mixerGroup = isBgm ? _bgmMixerGroup : _seMixerGroup;
            if (mixerGroup != null) source.outputAudioMixerGroup = mixerGroup;

            if (isBgm && _bgmSource != null && _bgmSource != source)
                Stop(_bgmSource);

            if (_bgmSource == source) CancelBgmFade();

            _playingSources.Add(source);
            if (isBgm) _bgmSource = source;
            else if (_bgmSource == source) _bgmSource = null;

            // 単発SEは重ねて鳴らせる。ループの切り替えでは前の再生を止める
            if (data.AudioType == AudioType.OnShotSE)
            {
                if (source.loop) source.Stop();
                source.loop = false;
                source.PlayOneShot(clip);
                return;
            }

            if (loop && source.loop && source.isPlaying && source.clip == clip) return;

            source.Stop();
            source.clip = clip;
            source.loop = loop;
            source.Play();
        }

        /// <summary>現在のBGMを指定秒数で消音し、停止してから元の音量に戻す。</summary>
        public void FadeOutBgm(float duration)
        {
            var source = _bgmSource;
            if (source == null) return;

            if (!(duration > 0f) || float.IsInfinity(duration))
            {
                Stop(source);
                return;
            }

            var startVolume = source.volume;
            if (_bgmFade == null) _bgmVolumeBeforeFade = startVolume;
            else StopCoroutine(_bgmFade);

            _bgmFade = StartCoroutine(FadeBgm(source, startVolume, duration));
        }

        public static async UniTask FadeOutCurrentBgmAsync()
        {
            var manager = Current;
            if (manager == null) return;

            if (manager._bgmFade == null) manager.FadeOutBgm(BgmTransitionDuration);
            var fade = manager._bgmFade;
            if (fade != null)
                await UniTask.WaitUntil(() => manager == null || manager._bgmFade != fade);
        }

        IEnumerator FadeBgm(AudioSource source, float startVolume, float duration)
        {
            var startTime = Time.unscaledTimeAsDouble;
            double elapsed;
            do
            {
                yield return null;
                if (source == null) break;

                elapsed = Time.unscaledTimeAsDouble - startTime;
                source.volume = Mathf.Lerp(startVolume, 0f, (float)(elapsed / duration));
            } while (elapsed < duration);

            _bgmFade = null;
            Stop(source);
            if (source != null) source.volume = _bgmVolumeBeforeFade;
        }

        void CancelBgmFade()
        {
            if (_bgmFade == null) return;

            StopCoroutine(_bgmFade);
            _bgmFade = null;
            if (_bgmSource != null) _bgmSource.volume = _bgmVolumeBeforeFade;
        }

        internal void Stop(AudioSource source)
        {
            if (!_playingSources.Remove(source)) return;

            if (source != null) source.Stop();
            if (_bgmSource == source)
            {
                CancelBgmFade();
                _bgmSource = null;
            }
        }

        [Serializable]
        class AudioData
        {
            [SerializeField] string _clipName;
            [SerializeField] AudioClip _clip;

            public string ClipName => _clipName;
            public AudioClip Clip => _clip;
        }
    }
}
