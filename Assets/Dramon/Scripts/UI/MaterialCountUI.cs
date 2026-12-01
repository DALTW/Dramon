using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>HUD에 모은 재료 개수를 "재료 n개"로 보여 준다.</summary>
    public class MaterialCountUI : MonoBehaviour, ILocalizedSource
    {
        [Header("연결")]
        [Tooltip("재료를 보관하는 인벤토리")]
        [SerializeField] PlayerInventory inventory;
        [Tooltip("개수를 표시할 Text")]
        [SerializeField] Text label;

        [Header("번역")]
        [Tooltip("번역 표(CSV)에서 찾을 키 앞부분. 비워 두면 hud.material (hud.material.format)")]
        [SerializeField] string locKey = "";

        [Header("표시 (원문 · 실제 글자는 번역 표)")]
        [Tooltip("표시 형식. {0} 자리에 모든 재료 개수의 합이 들어가요")]
        [SerializeField] string format = "재료 {0}개";

        const string LocDefault = "hud.material";
        string K(string suffix) => Loc.Key(locKey, LocDefault, suffix);
        public void CollectLocEntries(List<LocEntry> into) => into.Add(new LocEntry(K("format"), format));

        void OnEnable()
        {
            if (inventory != null) inventory.Changed += Refresh;
            Loc.Changed += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            if (inventory != null) inventory.Changed -= Refresh;
            Loc.Changed -= Refresh;
        }

        void Refresh()
        {
            if (label != null) label.text = Loc.FormatOr(K("format"), format, inventory != null ? inventory.TotalCount : 0);
        }
    }
}
