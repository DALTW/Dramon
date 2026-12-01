using System.Collections.Generic;
using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 상점에서 파는 결투용 소모품 한 종류: 이름·아이콘·설명·가격·상점 재고·최대 보유 개수.
    /// 효과는 카드 결투 단계에서 만들고, 지금은 PlayerItemBag에 보관만 한다.
    /// </summary>
    [CreateAssetMenu(fileName = "ShopItemData", menuName = "Dramon/Shop Item Data")]
    public class ShopItemData : ScriptableObject, ILocalizedSource
    {
        [Header("번역")]
        [Tooltip("번역 표에서 찾을 키 앞부분. 비워 두면 에셋 이름을 사용 (Item_HealingHerb → item.HealingHerb: .name · .desc)")]
        [SerializeField] string locKey = "";

        [Header("표시 (이름·설명은 원문 · 키가 없을 때 표시용, 실제 글자는 번역 표)")]
        [Tooltip("상점에 보일 아이템 이름")]
        [SerializeField] string displayName = "아이템";
        [Tooltip("아이템 아이콘")]
        [SerializeField] Sprite icon;
        [Tooltip("상점에 보일 짧은 설명 (효과는 카드 결투 단계에서 사용)")]
        [TextArea(1, 3)]
        [SerializeField] string description;

        [Header("판매")]
        [Tooltip("가격")]
        [Min(0)]
        [SerializeField] int price = 30;
        [Tooltip("켜면 상점 재고가 무제한이에요")]
        [SerializeField] bool unlimitedStock = true;
        [Tooltip("상점 재고 (무제한이 꺼져 있을 때만). 다시 시작하면 처음 재고로 돌아와요")]
        [Min(0)]
        [SerializeField] int stock = 5;
        [Tooltip("플레이어가 가질 수 있는 최대 개수 (0 = 제한 없음)")]
        [Min(0)]
        [SerializeField] int maxOwned = 5;

        /// <summary>원문(한국어) 이름. 화면에는 LocalizedName을 써요</summary>
        public string DisplayName => displayName;
        /// <summary>번역 키 앞부분</summary>
        public string LocKey => Loc.AssetKey("item", this, locKey);
        /// <summary>지금 언어의 이름</summary>
        public string LocalizedName => Loc.GetOr(LocKey + ".name", displayName);
        /// <summary>지금 언어의 설명</summary>
        public string LocalizedDescription => string.IsNullOrEmpty(description) ? "" : Loc.GetOr(LocKey + ".desc", description);
        public Sprite Icon => icon;
        /// <summary>원문(한국어) 설명. 화면에는 LocalizedDescription을 써요</summary>
        public string Description => description;
        public int Price => price;
        public bool UnlimitedStock => unlimitedStock;
        public int Stock => stock;
        public int MaxOwned => maxOwned;

        public void CollectLocEntries(List<LocEntry> into)
        {
            into.Add(new LocEntry(LocKey + ".name", displayName));
            if (!string.IsNullOrEmpty(description)) into.Add(new LocEntry(LocKey + ".desc", description));
        }
    }
}
