using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>가진 클리어 증표 수를 Text에 보여 준다 (HUD "증표 0", 상점 창 위쪽).</summary>
    public class ClearTokenCountUI : MonoBehaviour, ILocalizedSource
    {
        [Header("연결")]
        [Tooltip("클리어 증표를 보관하는 곳")]
        [SerializeField] ClearTokenWallet tokens;
        [Tooltip("개수를 표시할 Text")]
        [SerializeField] Text label;

        [Header("번역")]
        [Tooltip("번역 표(CSV)에서 찾을 키 앞부분. 비워 두면 hud.token (hud.token.format). 상점 창 위쪽은 shop.tokenTotal")]
        [SerializeField] string locKey = "";

        [Header("표시 (원문 · 실제 글자는 번역 표)")]
        [Tooltip("표시 형식. {0} = 가진 클리어 증표 수")]
        [SerializeField] string format = "증표 {0}";

        const string LocDefault = "hud.token";
        string K(string suffix) => Loc.Key(locKey, LocDefault, suffix);
        public void CollectLocEntries(List<LocEntry> into) => into.Add(new LocEntry(K("format"), format));

        void OnEnable()
        {
            if (tokens != null) tokens.Changed += HandleChanged;
            Loc.Changed += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            if (tokens != null) tokens.Changed -= HandleChanged;
            Loc.Changed -= Refresh;
        }

        void HandleChanged(int _) => Refresh();

        void Refresh()
        {
            if (label != null) label.text = Loc.FormatOr(K("format"), format, tokens != null ? tokens.Count : 0);
        }
    }
}
