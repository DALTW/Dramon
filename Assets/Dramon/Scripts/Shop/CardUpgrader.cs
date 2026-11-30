using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 카드 강화: 카드 종류 단위로 한 단계씩 (+1, +2 …, 카드의 최대 강화 단계까지). 비늘과 골드(둘 다 단계에 따라 늘어남)를 내고
    /// CardUpgradeState의 단계를 올린다 (덱의 그 카드 모두에 적용).
    /// </summary>
    public class CardUpgrader : MonoBehaviour
    {
        public enum Block { None, NotEnoughMoney, NotEnoughScales, NotEnoughBoth, NotUpgradable, Missing, MaxLevel }

        [Header("연결")]
        [SerializeField] PlayerWallet wallet;
        [Tooltip("카드 강화 상태")]
        [SerializeField] CardUpgradeState upgrades;
        [Tooltip("강화할 카드 목록을 가져올 덱")]
        [SerializeField] PlayerDeck deck;
        [Tooltip("강화 비용 규칙 (비늘 수·골드 단계당 증가량)")]
        [SerializeField] UpgradeCostRules costRules;
        [Tooltip("낼 비늘을 고르고 빼는 곳")]
        [SerializeField] UpgradeScalePicker scalePicker;

        /// <summary>강화했을 때 (카드, 새 단계, 낸 골드, 낸 비늘)</summary>
        public event Action<CardData, int, int, IReadOnlyList<UpgradeScalePicker.Use>> Upgraded;

        public PlayerDeck Deck => deck;
        public PlayerWallet Wallet => wallet;
        public CardUpgradeState State => upgrades;
        public UpgradeScalePicker ScalePicker => scalePicker;

        public int LevelOf(CardData card) => upgrades != null ? upgrades.GetLevel(card) : 0;
        public bool IsUpgraded(CardData card) => LevelOf(card) > 0;

        /// <summary>이 카드를 다음 단계로 올릴 때 드는 비늘 수</summary>
        public int ScaleCost(CardData card) => card == null || costRules == null ? 0 : costRules.CardScalesFor(LevelOf(card) + 1);

        /// <summary>다음 단계로 올릴 때의 골드</summary>
        public int NextGold(CardData card) =>
            card == null ? 0 : costRules != null ? costRules.CardGoldFor(card, LevelOf(card) + 1) : card.UpgradePrice;

        public bool HasEnoughScales(CardData card)
        {
            int need = ScaleCost(card);
            return need <= 0 || (scalePicker != null && scalePicker.TotalScales() >= need);
        }

        public Block Check(CardData card)
        {
            if (card == null || wallet == null || upgrades == null) return Block.Missing;
            if (ScaleCost(card) > 0 && scalePicker == null) return Block.Missing;
            if (!card.Upgradable) return Block.NotUpgradable;
            if (card.IsMaxLevel(LevelOf(card))) return Block.MaxLevel;
            bool money = wallet.Money >= NextGold(card);
            bool scales = HasEnoughScales(card);
            if (!money && !scales) return Block.NotEnoughBoth;
            if (!money) return Block.NotEnoughMoney;
            if (!scales) return Block.NotEnoughScales;
            return Block.None;
        }

        public bool TryUpgrade(CardData card)
        {
            if (Check(card) != Block.None) return false;
            int gold = NextGold(card);
            int scales = ScaleCost(card);
            var used = new List<UpgradeScalePicker.Use>();
            if (scales > 0 && scalePicker.Pick(scales) == null) return false;
            if (!wallet.TrySpend(gold)) return false;
            if (scales > 0 && !scalePicker.TryConsume(scales, out used))
            {
                wallet.Add(gold); // 비늘을 못 냈으면 골드를 돌려줌 (확인했으니 보통은 일어나지 않아요)
                return false;
            }
            upgrades.Upgrade(card);
            Upgraded?.Invoke(card, LevelOf(card), gold, used);
            return true;
        }
    }
}
