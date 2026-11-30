using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>가진 클리어 증표 수를 Text에 보여 준다 (HUD "증표 0", 상점 창 위쪽).</summary>
    public class ClearTokenCountUI : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("클리어 증표를 보관하는 곳")]
        [SerializeField] ClearTokenWallet tokens;
        [Tooltip("개수를 표시할 Text")]
        [SerializeField] Text label;

        [Header("표시")]
        [Tooltip("표시 형식. {0} = 가진 클리어 증표 수")]
        [SerializeField] string format = "증표 {0}";

        void OnEnable()
        {
            if (tokens != null) tokens.Changed += HandleChanged;
            Refresh();
        }

        void OnDisable()
        {
            if (tokens != null) tokens.Changed -= HandleChanged;
        }

        void HandleChanged(int _) => Refresh();

        void Refresh()
        {
            if (label != null) label.text = string.Format(format, tokens != null ? tokens.Count : 0);
        }
    }
}
