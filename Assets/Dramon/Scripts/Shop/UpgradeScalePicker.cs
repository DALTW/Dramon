using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 강화에 낼 재료(비늘, 에너지 강화의 희귀 재료 등)를 자동으로 고르고 인벤토리에서 뺀다. 고르는 순서는 강화 비용 규칙(UpgradeCostRules)의 순서,
    /// 그래도 같으면 상점 목록의 재료 순서 (불꽃 비늘 ×2 → 이끼 비늘 ×1처럼 한 종류를 다 쓰고 다음 종류로). 보유 비늘 합계도 알려 준다.
    /// </summary>
    public class UpgradeScalePicker : MonoBehaviour
    {
        /// <summary>낼 비늘 한 종류와 개수</summary>
        [Serializable]
        public struct Use
        {
            public MaterialData material;
            public int count;
            public Use(MaterialData material, int count) { this.material = material; this.count = count; }
        }

        [Header("연결")]
        [Tooltip("비늘을 꺼낼 인벤토리")]
        [SerializeField] PlayerInventory inventory;
        [Tooltip("강화 비용 규칙 (비늘 등급·고르는 순서)")]
        [SerializeField] UpgradeCostRules rules;
        [Tooltip("판매가(또는 개수)가 같을 때 쓸 재료 순서 (상점 목록의 재료 순서)")]
        [SerializeField] ShopCatalog catalog;

        public PlayerInventory Inventory => inventory;
        public UpgradeCostRules Rules => rules;

        /// <summary>강화 재료(비늘)인지 (규칙이 없으면 일반 등급)</summary>
        public bool IsScale(MaterialData material) =>
            rules != null ? rules.IsScale(material) : material != null && material.Rarity == MaterialRarity.Common;

        /// <summary>비늘 등급 (규칙이 없으면 일반)</summary>
        public MaterialRarity ScaleRarity => rules != null ? rules.ScaleRarity : MaterialRarity.Common;

        /// <summary>가진 비늘 합계</summary>
        public int TotalScales() => TotalOf(ScaleRarity);

        /// <summary>이 등급 재료를 가진 합계</summary>
        public int TotalOf(MaterialRarity rarity)
        {
            int sum = 0;
            if (inventory == null) return 0;
            foreach (var pair in inventory.Counts)
                if (pair.Key != null && pair.Value > 0 && pair.Key.Rarity == rarity) sum += pair.Value;
            return sum;
        }

        /// <summary>count개를 낼 때 쓰일 비늘 (모자라면 null). 0개면 빈 목록</summary>
        public List<Use> Pick(int count) => Pick(count, ScaleRarity);

        /// <summary>이 등급 재료 count개를 낼 때 쓰일 재료 (모자라면 null). 0개면 빈 목록</summary>
        public List<Use> Pick(int count, MaterialRarity rarity)
        {
            var result = new List<Use>();
            if (count <= 0) return result;
            if (inventory == null) return null;
            int left = count;
            foreach (var m in Ordered(rarity))
            {
                int take = Mathf.Min(left, inventory.GetCount(m));
                if (take <= 0) continue;
                result.Add(new Use(m, take));
                left -= take;
                if (left <= 0) return result;
            }
            return null;
        }

        /// <summary>비늘 count개를 골라서 인벤토리에서 뺀다. 모자라면 아무것도 빼지 않고 false</summary>
        public bool TryConsume(int count, out List<Use> used) => TryConsume(count, ScaleRarity, out used);

        /// <summary>이 등급 재료 count개를 골라서 인벤토리에서 뺀다. 모자라면 아무것도 빼지 않고 false</summary>
        public bool TryConsume(int count, MaterialRarity rarity, out List<Use> used)
        {
            used = Pick(count, rarity);
            if (used == null) return false;
            foreach (var u in used) inventory.TryRemove(u.material, u.count);
            return true;
        }

        /// <summary>가진 이 등급 재료를 낼 순서대로</summary>
        List<MaterialData> Ordered(MaterialRarity rarity)
        {
            var list = new List<MaterialData>();
            foreach (var pair in inventory.Counts)
                if (pair.Key != null && pair.Value > 0 && pair.Key.Rarity == rarity) list.Add(pair.Key);
            var order = rules != null ? rules.SpendOrder : ScaleSpendOrder.CheapestFirst;
            list.Sort((a, b) =>
            {
                int byPrice = a.SellPrice.CompareTo(b.SellPrice);
                if (order == ScaleSpendOrder.MostOwnedFirst)
                {
                    int byCount = inventory.GetCount(b).CompareTo(inventory.GetCount(a));
                    if (byCount != 0) return byCount;
                }
                if (byPrice != 0) return byPrice;
                return CatalogIndex(a).CompareTo(CatalogIndex(b)); // 같으면 상점 목록 순서 (한 종류를 다 쓰고 다음 종류로)
            });
            return list;
        }

        int CatalogIndex(MaterialData m)
        {
            if (catalog == null || catalog.MaterialOrder == null) return int.MaxValue;
            for (int i = 0; i < catalog.MaterialOrder.Count; i++) if (catalog.MaterialOrder[i] == m) return i;
            return int.MaxValue;
        }
    }
}
