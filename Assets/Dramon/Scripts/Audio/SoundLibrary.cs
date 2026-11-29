using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace Dramon
{
    /// <summary>
    /// 소리 목록: 소리마다 한 줄 (키 = 파일 이름). 클립이 비어 있으면 아무 소리도 내지 않는다.
    /// 클립은 "Dramon/사운드 - 폴더에서 소리 자동 연결" 메뉴로 Audio 폴더에서 이름이 같은 파일을 채울 수 있어요.
    /// </summary>
    [CreateAssetMenu(fileName = "SoundLibrary", menuName = "Dramon/Sound Library")]
    public class SoundLibrary : ScriptableObject
    {
        [Tooltip("소리 목록 (키로 찾아서 재생)")]
        [SerializeField] List<SoundEntry> entries = new List<SoundEntry>();

        Dictionary<string, SoundEntry> lookup;

        public IReadOnlyList<SoundEntry> Entries => entries;

        /// <summary>키로 소리 한 줄 찾기 (없으면 false)</summary>
        public bool TryGet(string key, out SoundEntry entry)
        {
            entry = null;
            if (string.IsNullOrEmpty(key)) return false;
            if (lookup == null || lookup.Count != entries.Count) BuildLookup();
            return lookup.TryGetValue(key, out entry);
        }

        void BuildLookup()
        {
            lookup = new Dictionary<string, SoundEntry>();
            foreach (var e in entries)
                if (e != null && !string.IsNullOrEmpty(e.key)) lookup[e.key] = e;
        }

        void OnValidate() => lookup = null;

#if UNITY_EDITOR
        /// <summary>에디터 설치용: 키가 없으면 한 줄 추가 (이미 있으면 그대로)</summary>
        public SoundEntry EditorEnsure(string key)
        {
            foreach (var e in entries) if (e != null && e.key == key) return e;
            var entry = new SoundEntry { key = key };
            entries.Add(entry);
            lookup = null;
            return entry;
        }
#endif
    }

    /// <summary>소리 한 줄</summary>
    [Serializable]
    public class SoundEntry
    {
        [Tooltip("키 = 소리 파일 이름 (예: SFX_Tile_Open)")]
        public string key;
        [Tooltip("재생할 클립. 여러 개면 그중 하나를 무작위로. 비어 있으면 소리 없음")]
        public List<AudioClip> clips = new List<AudioClip>();
        [Tooltip("크기 (0~1)")]
        [Range(0f, 1f)] public float volume = 1f;
        [Tooltip("재생할 때마다 이 범위에서 음높이를 무작위로 (1 = 원래 음높이)")]
        public Vector2 pitchRange = new Vector2(1f, 1f);
        [Tooltip("보낼 믹서 그룹 (BGM / Ambient / SFX / UI)")]
        public AudioMixerGroup group;
        [Tooltip("같은 소리를 다시 낼 수 있는 최소 간격 (초). 한 번에 겹쳐서 너무 크게 나는 것을 막아요")]
        [Min(0f)] public float minInterval = 0.05f;
        [Tooltip("같은 소리가 동시에 울릴 수 있는 수")]
        [Min(1)] public int maxConcurrent = 3;
        [Tooltip("켜면 일시정지 중에도 소리가 나요 (UI 소리)")]
        public bool playWhilePaused;

        public bool HasClip
        {
            get
            {
                foreach (var c in clips) if (c != null) return true;
                return false;
            }
        }

        /// <summary>클립 하나 고르기 (없으면 null)</summary>
        public AudioClip PickClip()
        {
            if (clips == null || clips.Count == 0) return null;
            int count = 0;
            foreach (var c in clips) if (c != null) count++;
            if (count == 0) return null;
            int pick = UnityEngine.Random.Range(0, count);
            foreach (var c in clips)
            {
                if (c == null) continue;
                if (pick-- == 0) return c;
            }
            return null;
        }

        public float PickPitch()
        {
            float min = Mathf.Min(pitchRange.x, pitchRange.y), max = Mathf.Max(pitchRange.x, pitchRange.y);
            if (min <= 0f) min = 1f;
            if (max <= 0f) max = 1f;
            return UnityEngine.Random.Range(min, max);
        }
    }
}
