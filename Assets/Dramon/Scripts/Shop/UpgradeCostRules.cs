using UnityEngine;
using UnityEngine.Serialization;

namespace Dramon
{
    /// <summary>강화에 낼 비늘을 고르는 순서</summary>
    public enum ScaleSpendOrder
    {
        [InspectorName("판매가 낮은 비늘부터 (같으면 상점 목록 순서)")] CheapestFirst,
        [InspectorName("많이 가진 비늘부터 (같으면 판매가 낮은 것부터)")] MostOwnedFirst,
    }

    /// <summary>
    /// 강화 비용 규칙: 강화 재료로 쓰는 비늘(재료 등급), 카드 강화 비늘 수(단계에 따라 늘어남), 낼 비늘 순서, 카드 강화 골드의 단계당 증가량.
    /// (체력 증가 같은 능력 강화의 비늘 수·가격은 각 ShopUpgradeData에서 정해요)
    /// </summary>
    [CreateAssetMenu(fileName = "UpgradeCostRules", menuName = "Dramon/Upgrade Cost Rules")]
    public class UpgradeCostRules : ScriptableObject
    {
        [Header("비늘 (강화 재료)")]
        [Tooltip("강화 재료로 쓰는 재료 등급 (일반 = \"OO 비늘\" 10종, 어느 드래곤의 비늘이든 상관없음)")]
        [SerializeField] MaterialRarity scaleRarity = MaterialRarity.Common;
        [Tooltip("낼 비늘을 고르는 순서")]
        [SerializeField] ScaleSpendOrder spendOrder = ScaleSpendOrder.CheapestFirst;

        [Header("카드 강화")]
        [Tooltip("카드 강화 비늘 시작 개수 (+1에 드는 비늘)")]
        [Min(0)]
        [FormerlySerializedAs("cardScaleCost")]
        [SerializeField] int cardScaleStart = 1;
        [Tooltip("비늘이 1개씩 늘어나는 간격 (2 = +1·+2는 1개, +3·+4는 2개, +5·+6은 3개 …). 0 = 늘지 않고 고정")]
        [Min(0)]
        [SerializeField] int cardScaleEveryLevels = 2;
        [Tooltip("+2부터 단계마다 더해지는 골드 (+1 = 카드의 시작 금액, +2 = 시작 + 이 값, +3 = 시작 + 이 값 × 2 …)")]
        [Min(0)]
        [SerializeField] int cardGoldStepPerLevel = 10;

        public MaterialRarity ScaleRarity => scaleRarity;
        public ScaleSpendOrder SpendOrder => spendOrder;
        public int CardScaleStart => cardScaleStart;
        public int CardScaleEveryLevels => cardScaleEveryLevels;

        /// <summary>카드를 targetLevel 단계로 올릴 때 드는 비늘 (n단계 = 시작 + ⌊(n − 1) ÷ 간격⌋)</summary>
        public int CardScalesFor(int targetLevel) =>
            cardScaleStart + (cardScaleEveryLevels > 0 ? Mathf.Max(0, targetLevel - 1) / cardScaleEveryLevels : 0);
        public int CardGoldStepPerLevel => cardGoldStepPerLevel;

        /// <summary>강화 재료(비늘)인지</summary>
        public bool IsScale(MaterialData material) => material != null && material.Rarity == scaleRarity;

        /// <summary>카드를 targetLevel 단계로 올릴 때의 골드</summary>
        public int CardGoldFor(CardData card, int targetLevel) => card != null ? card.UpgradeGoldFor(targetLevel, cardGoldStepPerLevel) : 0;
    }
}
