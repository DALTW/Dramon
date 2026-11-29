using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace Dramon
{
    /// <summary>
    /// 효과음 재생: 미리 만들어 둔 AudioSource(자식 Voice들)를 돌려 쓴다.
    /// 소리 목록(SoundLibrary)의 최소 간격·동시 재생 수를 지켜서 한 프레임에 겹쳐 너무 크게 나지 않게 한다.
    /// 클립이 비어 있으면 조용히 넘어간다.
    /// </summary>
    public class SfxPlayer : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("소리 목록")]
        [SerializeField] SoundLibrary library;
        [Tooltip("게임 효과음용 AudioSource (일시정지 중에는 멈춤)")]
        [SerializeField] List<AudioSource> gameVoices = new List<AudioSource>();
        [Tooltip("UI 소리용 AudioSource (일시정지 중에도 재생)")]
        [SerializeField] List<AudioSource> uiVoices = new List<AudioSource>();
        [Tooltip("목록 밖 클립(드래곤 숨결 등)을 보낼 믹서 그룹")]
        [SerializeField] AudioMixerGroup defaultGroup;

        readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        readonly Dictionary<AudioSource, string> voiceKey = new Dictionary<AudioSource, string>();
        readonly Dictionary<AudioSource, float> voiceStart = new Dictionary<AudioSource, float>();

        public SoundLibrary Library => library;

        void Awake()
        {
            foreach (var v in uiVoices) if (v != null) v.ignoreListenerPause = true;
            foreach (var v in gameVoices) if (v != null) v.ignoreListenerPause = false;
        }

        /// <summary>키로 효과음 재생. 소리가 나면 true (비어 있거나 간격·동시 재생 제한에 걸리면 false)</summary>
        public bool Play(string key, float volumeScale = 1f)
        {
            if (library == null || !library.TryGet(key, out var entry)) return false;
            var clip = entry.PickClip();
            if (clip == null) return false;

            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(key, out var last) && now - last < entry.minInterval) return false;
            var pool = entry.playWhilePaused ? uiVoices : gameVoices;
            if (CountPlaying(pool, key) >= Mathf.Max(1, entry.maxConcurrent)) return false;

            var voice = PickVoice(pool);
            if (voice == null) return false;
            lastPlayed[key] = now;
            StartVoice(voice, key, clip, entry.volume * volumeScale, entry.PickPitch(), entry.group != null ? entry.group : defaultGroup);
            return true;
        }

        /// <summary>목록에 없는 클립 바로 재생 (드래곤 숨결 등). 같은 클립은 최소 간격을 지킨다</summary>
        public bool PlayClip(AudioClip clip, float volume = 1f, AudioMixerGroup group = null, float minInterval = 0.05f)
        {
            if (clip == null) return false;
            string key = "clip:" + clip.name;
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(key, out var last) && now - last < minInterval) return false;
            var voice = PickVoice(gameVoices);
            if (voice == null) return false;
            lastPlayed[key] = now;
            StartVoice(voice, key, clip, volume, 1f, group != null ? group : defaultGroup);
            return true;
        }

        /// <summary>재생 중인 게임 효과음을 모두 멈춘다</summary>
        public void StopAll()
        {
            foreach (var v in gameVoices) if (v != null) v.Stop();
        }

        int CountPlaying(List<AudioSource> pool, string key)
        {
            int n = 0;
            foreach (var v in pool)
                if (v != null && v.isPlaying && voiceKey.TryGetValue(v, out var k) && k == key) n++;
            return n;
        }

        AudioSource PickVoice(List<AudioSource> pool)
        {
            AudioSource oldest = null;
            float oldestTime = float.MaxValue;
            foreach (var v in pool)
            {
                if (v == null) continue;
                if (!v.isPlaying && !IsPausedVoice(v)) return v;
                float t = voiceStart.TryGetValue(v, out var s) ? s : 0f;
                if (t < oldestTime) { oldestTime = t; oldest = v; }
            }
            return oldest; // 다 쓰는 중이면 가장 오래된 소리를 끊고 재사용
        }

        // 일시정지로 멈춰 있는 게임 소리는 isPlaying이 false여도 재개될 수 있어서 비어 있다고 보지 않는다
        static bool IsPausedVoice(AudioSource v) => AudioListener.pause && !v.ignoreListenerPause && v.time > 0f && v.clip != null && v.time < v.clip.length;

        void StartVoice(AudioSource voice, string key, AudioClip clip, float volume, float pitch, AudioMixerGroup group)
        {
            voice.Stop();
            voice.clip = clip;
            voice.volume = Mathf.Clamp01(volume);
            voice.pitch = pitch;
            voice.loop = false;
            voice.outputAudioMixerGroup = group;
            voice.Play();
            voiceKey[voice] = key;
            voiceStart[voice] = Time.unscaledTime;
            SoundPlayLog.Report(clip.name);
        }
    }
}
