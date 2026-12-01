using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>상점 창 위쪽(탭 위)의 보유 비늘 합계 "보유 비늘 12". 인벤토리가 바뀌면 다시 쓴다.</summary>
    public class ShopScaleTotalUI : MonoBehaviour, ILocalizedSource
    {
        [Header("번역")]
        [Tooltip("번역 표(CSV)에서 찾을 키 앞부분. 비워 두면 shop.scaleTotal. 아래 문구 칸은 원문(한국어)이고, 화면에는 번역 표의 글자가 나와요")]
        [SerializeField] string locKey = "";

        [Header("연결")]
        [Tooltip("비늘 합계를 세는 곳")]
        [SerializeField] UpgradeScalePicker scalePicker;
        [Tooltip("합계를 표시할 Text")]
        [SerializeField] Text label;

        [Header("표시")]
        [Tooltip("표시 형식. {0} = 가진 비늘 합계")]
        [SerializeField] string format = "보유 비늘 {0}";

        PlayerInventory Inventory => scalePicker != null ? scalePicker.Inventory : null;

        void OnEnable()
        {
            if (Inventory != null) Inventory.Changed += Refresh;
            Loc.Changed += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            if (Inventory != null) Inventory.Changed -= Refresh;
            Loc.Changed -= Refresh;
        }

        void Refresh()
        {
            if (label != null) label.text = F("format", format, scalePicker != null ? scalePicker.TotalScales() : 0);
        }

        // ── 번역 ──
        const string LocDefault = "shop.scaleTotal";
        string K(string suffix) => Loc.Key(locKey, LocDefault, suffix);
        string L(string suffix, string original) => Loc.GetOr(K(suffix), original);
        string F(string suffix, string original, params object[] args) => Loc.FormatOr(K(suffix), original, args);

        public void CollectLocEntries(List<LocEntry> into)
        {
            into.Add(new LocEntry(K("format"), format));
        }
    }
}
