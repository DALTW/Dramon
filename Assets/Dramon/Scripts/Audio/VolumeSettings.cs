using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace Dramon
{
    /// <summary>
    /// 볼륨 설정 (전체 / 음악 / 효과음): 믹서의 노출 파라미터에 적용하고 PlayerPrefs에 저장해 다음 실행에도 유지한다.
    /// </summary>
    public class VolumeSettings : MonoBehaviour
    {
        [Serializable]
        public class Channel
        {
            [Tooltip("이름 (슬라이더 옆 글자)")]
            public string label;
            [Tooltip("PlayerPrefs 저장 키")]
            public string prefsKey;
            [Tooltip("이 볼륨이 바꿀 믹서 노출 파라미터들 (예: BGMVolume)")]
            public List<string> mixerParameters = new List<string>();
            [Tooltip("처음 실행할 때 값 (0~1)")]
            [Range(0f, 1f)] public float defaultValue = 0.8f;
        }

        [Header("연결")]
        [Tooltip("소리 믹서 (Settings/Audio/DramonMixer)")]
        [SerializeField] AudioMixer mixer;

        [Header("볼륨")]
        [SerializeField] List<Channel> channels = new List<Channel>();

        public IReadOnlyList<Channel> Channels => channels;
        public event Action<int, float> Changed;

        // AudioMixer.SetFloat은 Awake에서 안 먹을 때가 있어서 Start에서 적용
        void Start()
        {
            for (int i = 0; i < channels.Count; i++) Apply(i, Get(i));
        }

        /// <summary>지금 값 (0~1)</summary>
        public float Get(int index)
        {
            if (index < 0 || index >= channels.Count) return 1f;
            var c = channels[index];
            return Mathf.Clamp01(PlayerPrefs.GetFloat(c.prefsKey, c.defaultValue));
        }

        /// <summary>값 바꾸기 (적용 + 저장)</summary>
        public void Set(int index, float value)
        {
            if (index < 0 || index >= channels.Count) return;
            value = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(channels[index].prefsKey, value);
            PlayerPrefs.Save();
            Apply(index, value);
            Changed?.Invoke(index, value);
        }

        void Apply(int index, float value)
        {
            if (mixer == null) return;
            float db = value <= 0.0001f ? -80f : Mathf.Log10(value) * 20f;
            foreach (var p in channels[index].mixerParameters)
                if (!string.IsNullOrEmpty(p)) mixer.SetFloat(p, db);
        }
    }
}
