using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 배경음악 재생: 음악이 바뀌면 크로스페이드, 짧은 징글은 음악을 잠시 줄였다가 끝나면 원래(또는 그사이 바뀐) 음악으로 돌아간다.
    /// 같은 음악을 다시 요청하면 처음부터 다시 틀지 않는다 (다시하기 때 끊기지 않게).
    /// 일시정지 중에는 작게(덕킹) 계속 재생된다. 클립이 비어 있으면 조용히 넘어간다.
    /// </summary>
    public class BgmPlayer : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("소리 목록 (BGM_… / Jingle_… 키)")]
        [SerializeField] SoundLibrary library;
        [Tooltip("음악용 AudioSource 2개 (번갈아 쓰며 크로스페이드)")]
        [SerializeField] AudioSource musicA;
        [SerializeField] AudioSource musicB;
        [Tooltip("징글용 AudioSource")]
        [SerializeField] AudioSource jingleSource;

        [Header("전환")]
        [Tooltip("음악이 바뀔 때 크로스페이드 시간 (초)")]
        [Min(0f)] [SerializeField] float crossfadeSeconds = 1.2f;
        [Tooltip("징글 전에 음악을 줄이는 시간 (초)")]
        [Min(0f)] [SerializeField] float jingleFadeOutSeconds = 0.25f;
        [Tooltip("징글이 끝난 뒤 음악을 다시 키우는 시간 (초)")]
        [Min(0f)] [SerializeField] float jingleFadeInSeconds = 1f;

        [Header("일시정지")]
        [Tooltip("일시정지 중 음악 크기 (1 = 그대로, 0.3 = 30%)")]
        [Range(0f, 1f)] [SerializeField] float duckVolume = 0.35f;
        [Tooltip("덕킹으로 바뀌는 시간 (초)")]
        [Min(0f)] [SerializeField] float duckSeconds = 0.3f;

        AudioSource current, previous;
        float currentTarget, previousStart;
        float fadeT = 1f, fadeDuration;
        string currentKey = "", targetKey = "";
        float jingleEnd = -1f;
        float musicLevel = 1f;   // 징글 때 줄였다 키우는 값
        float duck = 1f, duckTarget = 1f;
        float jingleVolume = 1f;

        /// <summary>지금 원하는 음악 키 (징글 중이면 끝난 뒤 틀 음악)</summary>
        public string TargetKey => targetKey;
        /// <summary>지금 실제로 나오는 음악 키</summary>
        public string CurrentKey => currentKey;
        public bool IsJinglePlaying => jingleEnd > 0f;

        void Awake()
        {
            foreach (var s in new[] { musicA, musicB, jingleSource })
            {
                if (s == null) continue;
                s.ignoreListenerPause = true; // 일시정지 중에도 (작게) 재생
                s.playOnAwake = false;
            }
            if (musicA != null) musicA.loop = true;
            if (musicB != null) musicB.loop = true;
            if (jingleSource != null) jingleSource.loop = false;
            current = musicA;
        }

        /// <summary>배경음악 바꾸기. 빈 키("")면 음악을 끈다. 같은 음악이면 그대로 둔다</summary>
        public void SetMusic(string key)
        {
            key ??= "";
            if (key == targetKey) return;
            targetKey = key;
            if (!IsJinglePlaying) CrossfadeTo(key, crossfadeSeconds);
        }

        /// <summary>
        /// 징글 재생: 음악을 잠시 줄이고 징글을 튼 뒤, 끝나면 그때 원하는 음악(TargetKey)으로 돌아간다.
        /// 클립이 없으면 아무것도 바꾸지 않는다.
        /// </summary>
        public void PlayJingle(string key)
        {
            if (jingleSource == null || library == null || !library.TryGet(key, out var entry)) return;
            var clip = entry.PickClip();
            if (clip == null) return;
            jingleSource.Stop();
            jingleSource.clip = clip;
            jingleVolume = entry.volume;
            jingleSource.volume = jingleVolume * duck;
            jingleSource.pitch = 1f;
            if (entry.group != null) jingleSource.outputAudioMixerGroup = entry.group;
            jingleSource.Play();
            SoundPlayLog.Report(clip.name);
            jingleEnd = Time.unscaledTime + clip.length;
        }

        /// <summary>일시정지 덕킹 켜기·끄기</summary>
        public void SetDucked(bool ducked) => duckTarget = ducked ? duckVolume : 1f;

        /// <summary>음악·징글을 바로 끈다</summary>
        public void StopAll()
        {
            foreach (var s in new[] { musicA, musicB, jingleSource }) if (s != null) s.Stop();
            currentKey = targetKey = "";
            jingleEnd = -1f;
            previous = null;
            fadeT = 1f;
        }

        void CrossfadeTo(string key, float seconds)
        {
            if (key == currentKey && current != null && current.isPlaying) return;
            AudioClip clip = null;
            float volume = 1f;
            UnityEngine.Audio.AudioMixerGroup group = null;
            if (library != null && library.TryGet(key, out var entry))
            {
                clip = entry.PickClip();
                volume = entry.volume;
                group = entry.group;
            }

            // 지금 음악은 꺼지는 쪽으로
            if (previous != null && previous != current) previous.Stop();
            previous = current != null && current.isPlaying ? current : null;
            previousStart = previous != null ? previous.volume : 0f;

            current = current == musicA ? musicB : musicA;
            currentKey = clip != null ? key : "";
            currentTarget = volume;
            if (current != null)
            {
                current.Stop();
                if (clip != null)
                {
                    current.clip = clip;
                    if (group != null) current.outputAudioMixerGroup = group;
                    current.volume = 0f;
                    current.Play();
                    SoundPlayLog.Report(clip.name);
                }
            }
            fadeDuration = Mathf.Max(0.01f, seconds);
            fadeT = 0f;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // 일시정지 덕킹
            duck = Mathf.MoveTowards(duck, duckTarget, duckSeconds > 0f ? dt / duckSeconds : 1f);

            // 징글: 음악을 줄였다가 끝나면 원하는 음악으로
            if (IsJinglePlaying)
            {
                musicLevel = Mathf.MoveTowards(musicLevel, 0f, jingleFadeOutSeconds > 0f ? dt / jingleFadeOutSeconds : 1f);
                bool finished = Time.unscaledTime >= jingleEnd || (jingleSource != null && !jingleSource.isPlaying && Time.unscaledTime > jingleEnd - 0.05f);
                if (finished)
                {
                    jingleEnd = -1f;
                    if (targetKey != currentKey) CrossfadeTo(targetKey, 0.01f);
                }
            }
            else musicLevel = Mathf.MoveTowards(musicLevel, 1f, jingleFadeInSeconds > 0f ? dt / jingleFadeInSeconds : 1f);

            // 크로스페이드
            if (fadeT < 1f)
            {
                fadeT = Mathf.Min(1f, fadeT + dt / fadeDuration);
                if (previous != null)
                {
                    previous.volume = previousStart * (1f - fadeT);
                    if (fadeT >= 1f) { previous.Stop(); previous = null; }
                }
            }
            if (current != null && current.isPlaying) current.volume = currentTarget * Mathf.Min(fadeT, 1f) * musicLevel * duck;
            if (previous != null) previous.volume = Mathf.Min(previous.volume, previousStart * musicLevel * duck);
            if (jingleSource != null && jingleSource.isPlaying) jingleSource.volume = jingleVolume * duck;
        }
    }
}
