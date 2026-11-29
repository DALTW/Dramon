using UnityEngine;

namespace Dramon
{
    /// <summary>숲 환경음 반복 재생 (켜고 끌 때 천천히). 일시정지 중에는 게임 소리처럼 멈춘다. 클립이 비어 있으면 조용히 넘어간다.</summary>
    public class AmbientPlayer : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("소리 목록 (AMB_… 키)")]
        [SerializeField] SoundLibrary library;
        [Tooltip("환경음용 AudioSource")]
        [SerializeField] AudioSource source;

        [Header("전환")]
        [Tooltip("켜고 끌 때 걸리는 시간 (초)")]
        [Min(0f)] [SerializeField] float fadeSeconds = 1.5f;

        string currentKey = "";
        float baseVolume = 1f, level, levelTarget;

        public string CurrentKey => currentKey;

        void Awake()
        {
            if (source == null) return;
            source.loop = true;
            source.playOnAwake = false;
            source.ignoreListenerPause = false;
        }

        /// <summary>환경음 바꾸기. 빈 키("")면 끈다</summary>
        public void SetAmbient(string key)
        {
            key ??= "";
            if (key == currentKey) return;
            currentKey = key;
            if (source == null) return;
            if (key == "" || library == null || !library.TryGet(key, out var entry) || entry.PickClip() is not AudioClip clip)
            {
                levelTarget = 0f;
                return;
            }
            baseVolume = entry.volume;
            if (entry.group != null) source.outputAudioMixerGroup = entry.group;
            if (source.clip != clip || !source.isPlaying)
            {
                source.clip = clip;
                source.Play();
                SoundPlayLog.Report(clip.name);
                level = 0f;
            }
            levelTarget = 1f;
        }

        void Update()
        {
            if (source == null) return;
            level = Mathf.MoveTowards(level, levelTarget, fadeSeconds > 0f ? Time.unscaledDeltaTime / fadeSeconds : 1f);
            source.volume = baseVolume * level;
            if (level <= 0f && levelTarget <= 0f && source.isPlaying) source.Stop();
        }
    }
}
