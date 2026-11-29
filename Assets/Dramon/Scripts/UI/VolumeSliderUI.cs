using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>볼륨 슬라이더 한 개: VolumeSettings의 채널 값을 보여 주고, 움직이면 저장한다.</summary>
    public class VolumeSliderUI : MonoBehaviour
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
        [Tooltip("켜면 이름을 VolumeSettings의 이름으로 바꿔요")]
        [SerializeField] bool useChannelLabel = true;

        void OnEnable()
        {
            if (slider == null || settings == null) return;
            slider.SetValueWithoutNotify(settings.Get(channel));
            slider.onValueChanged.AddListener(HandleChanged);
            if (useChannelLabel && label != null && channel < settings.Channels.Count) label.text = settings.Channels[channel].label;
        }

        void OnDisable()
        {
            if (slider != null) slider.onValueChanged.RemoveListener(HandleChanged);
        }

        void HandleChanged(float value)
        {
            if (settings != null) settings.Set(channel, value);
        }
    }
}
