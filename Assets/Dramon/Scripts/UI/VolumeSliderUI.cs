using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>볼륨 슬라이더 한 개: VolumeSettings의 채널 값을 보여 주고, 움직이면 저장한다.</summary>
    public class VolumeSliderUI : MonoBehaviour, ILocalizedSource
    {
        [Header("연결")]
        [Tooltip("볼륨 설정 (Managers/Sound)")]
        [SerializeField] VolumeSettings settings;
        [Tooltip("몇 번째 볼륨인지 (0 = 전체, 1 = 음악, 2 = 효과음)")]
        [Min(0)] [SerializeField] int channel;
        [Tooltip("움직일 슬라이더")]
        [SerializeField] Slider slider;
        [Tooltip("이름을 표시할 Text (비우면 생략)")]
        [SerializeField] Text label;
        [Tooltip("켜면 이름을 VolumeSettings의 이름으로 바꿔요 (번역 표 키 ui.volume.저장키끝 — 예: ui.volume.Master, 없으면 VolumeSettings의 이름 원문)")]
        [SerializeField] bool useChannelLabel = true;

        void OnEnable()
        {
            if (slider == null || settings == null) return;
            slider.SetValueWithoutNotify(settings.Get(channel));
            slider.onValueChanged.AddListener(HandleChanged);
            Loc.Changed += ApplyLabel;
            ApplyLabel();
        }

        void OnDisable()
        {
            if (slider != null) slider.onValueChanged.RemoveListener(HandleChanged);
            Loc.Changed -= ApplyLabel;
        }

        void ApplyLabel()
        {
            if (!useChannelLabel || label == null || settings == null || channel >= settings.Channels.Count) return;
            label.text = Loc.GetOr(LabelKey(), settings.Channels[channel].label);
        }

        // 저장 키 끝부분으로 번역 키를 만든다 (Dramon.Volume.Master → ui.volume.Master)
        string LabelKey()
        {
            if (settings == null || channel >= settings.Channels.Count) return "";
            string prefs = settings.Channels[channel].prefsKey ?? "";
            int dot = prefs.LastIndexOf('.');
            string tail = dot >= 0 ? prefs.Substring(dot + 1) : prefs;
            return "ui.volume." + (string.IsNullOrEmpty(tail) ? channel.ToString() : tail);
        }

        public void CollectLocEntries(List<LocEntry> into)
        {
            if (!useChannelLabel || settings == null || channel >= settings.Channels.Count) return;
            into.Add(new LocEntry(LabelKey(), settings.Channels[channel].label));
        }

        void HandleChanged(float value)
        {
            if (settings != null) settings.Set(channel, value);
        }
    }
}
