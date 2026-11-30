using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 능력 강화 구매: 다음 단계에 드는 골드·재료(비늘·희귀 재료 등)·클리어 증표를 내고 강화 단계를 올린다.
    /// (체력 증가 = 골드만, 에너지 강화 = 증표 + 희귀 재료)
    /// </summary>
    public class UpgradePurchaser : MonoBehaviour
    {
        /// <summary>강화할 수 없는 이유</summary>
        public enum Block { None, MaxLevel, NotEnough, Missing }

        /// <summary>모자란 것 (여러 개일 수 있음)</summary>
        [Flags]
        public enum Shortage { None = 0, Gold = 1, Materials = 2, Tokens = 4 }

        [Header("연결")]
        [Tooltip("강화 단계를 보관하는 곳")]
        [SerializeField] PlayerUpgrades upgrades;
        [Tooltip("돈을 낼 지갑")]
        [SerializeField] PlayerWallet wallet;
        [Tooltip("재료가 드는 강화에서 낼 재료를 고르고 빼는 곳")]
        [SerializeField] UpgradeScalePicker scalePicker;
        [Tooltip("클리어 증표가 드는 강화(에너지 강화)에서 증표를 낼 곳")]
        [SerializeField] ClearTokenWallet tokens;

        /// <summary>강화했을 때 (강화, 새 단계, 낸 돈)</summary>
        public event Action<ShopUpgradeData, int, int> Purchased;

        public PlayerUpgrades Upgrades => upgrades;
        public UpgradeScalePicker ScalePicker => scalePicker;
        public ClearTokenWallet Tokens => tokens;

        /// <summary>다음 단계 가격 (최대 단계면 0)</summary>
        public int NextPrice(ShopUpgradeData upgrade)
        {
            if (upgrade == null || upgrades == null || upgrades.IsMaxed(upgrade)) return 0;
            return upgrade.PriceForLevel(upgrades.GetLevel(upgrade) + 1);
        }

        /// <summary>다음 단계에 드는 재료 수 (등급은 upgrade.MaterialRarity)</summary>
        public int MaterialCost(ShopUpgradeData upgrade)
        {
            if (upgrade == null || upgrades == null || upgrades.IsMaxed(upgrade)) return 0;
            return upgrade.MaterialCostFor(upgrades.GetLevel(upgrade) + 1);
        }

        /// <summary>다음 단계에 드는 클리어 증표 수</summary>
        public int TokenCost(ShopUpgradeData upgrade) =>
            upgrade == null || upgrades == null || upgrades.IsMaxed(upgrade) ? 0 : upgrade.TokenCost;

        /// <summary>가진 이 등급 재료 합계</summary>
        public int OwnedMaterials(ShopUpgradeData upgrade) =>
            upgrade != null && scalePicker != null ? scalePicker.TotalOf(upgrade.MaterialRarity) : 0;

        public int OwnedTokens => tokens != null ? tokens.Count : 0;

        /// <summary>다음 단계에 모자란 것</summary>
        public Shortage ShortageOf(ShopUpgradeData upgrade)
        {
            var s = Shortage.None;
            if (upgrade == null) return s;
            if (wallet == null || wallet.Money < NextPrice(upgrade)) s |= Shortage.Gold;
            int materials = MaterialCost(upgrade);
            if (materials > 0 && OwnedMaterials(upgrade) < materials) s |= Shortage.Materials;
            int tokenCost = TokenCost(upgrade);
            if (tokenCost > 0 && OwnedTokens < tokenCost) s |= Shortage.Tokens;
            return s;
        }

        public Block Check(ShopUpgradeData upgrade)
        {
            if (upgrade == null || upgrades == null || wallet == null) return Block.Missing;
            if (upgrades.IsMaxed(upgrade)) return Block.MaxLevel;
            if (MaterialCost(upgrade) > 0 && scalePicker == null) return Block.Missing;
            if (TokenCost(upgrade) > 0 && tokens == null) return Block.Missing;
            return ShortageOf(upgrade) != Shortage.None ? Block.NotEnough : Block.None;
        }

        /// <summary>한 단계 강화한다. 성공하면 true.</summary>
        public bool TryBuy(ShopUpgradeData upgrade)
        {
            if (Check(upgrade) != Block.None) return false;
            int price = NextPrice(upgrade);
            int materials = MaterialCost(upgrade);
            int tokenCost = TokenCost(upgrade);
            var rarity = upgrade.MaterialRarity;
            if (materials > 0 && scalePicker.Pick(materials, rarity) == null) return false;
            if (!wallet.TrySpend(price)) return false;
            if (tokenCost > 0 && !tokens.TrySpend(tokenCost))
            {
                wallet.Add(price);
                return false;
            }
            if (materials > 0 && !scalePicker.TryConsume(materials, rarity, out List<UpgradeScalePicker.Use> _))
            {
                // 재료를 못 냈으면 돌려줌 (확인했으니 보통은 일어나지 않아요)
                wallet.Add(price);
                if (tokenCost > 0) tokens.Add(tokenCost);
                return false;
            }
            upgrades.LevelUp(upgrade);
            Purchased?.Invoke(upgrade, upgrades.GetLevel(upgrade), price);
            return true;
        }
    }
}
