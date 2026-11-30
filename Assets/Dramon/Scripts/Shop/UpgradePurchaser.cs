using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dramon
{
    /// <summary>능력 강화 구매: 다음 단계 가격만큼 돈을 빼고(비늘이 드는 강화면 비늘도 빼고) 강화 단계를 올린다.</summary>
    public class UpgradePurchaser : MonoBehaviour
    {
        /// <summary>강화할 수 없는 이유</summary>
        public enum Block { None, MaxLevel, NotEnoughMoney, NotEnoughScales, NotEnoughBoth, Missing }

        [Header("연결")]
        [Tooltip("강화 단계를 보관하는 곳")]
        [SerializeField] PlayerUpgrades upgrades;
        [Tooltip("돈을 낼 지갑")]
        [SerializeField] PlayerWallet wallet;
        [Tooltip("비늘이 드는 강화(체력 증가)에서 낼 비늘을 고르고 빼는 곳")]
        [SerializeField] UpgradeScalePicker scalePicker;

        /// <summary>강화했을 때 (강화, 새 단계, 낸 돈)</summary>
        public event Action<ShopUpgradeData, int, int> Purchased;

        public PlayerUpgrades Upgrades => upgrades;
        public UpgradeScalePicker ScalePicker => scalePicker;

        /// <summary>다음 단계 가격 (최대 단계면 0)</summary>
        public int NextPrice(ShopUpgradeData upgrade)
        {
            if (upgrade == null || upgrades == null || upgrades.IsMaxed(upgrade)) return 0;
            return upgrade.PriceForLevel(upgrades.GetLevel(upgrade) + 1);
        }

        /// <summary>한 단계 올릴 때 드는 비늘 수</summary>
        public int ScaleCost(ShopUpgradeData upgrade) => upgrade != null ? upgrade.ScaleCost : 0;

        bool HasScales(ShopUpgradeData upgrade) =>
            ScaleCost(upgrade) <= 0 || (scalePicker != null && scalePicker.TotalScales() >= ScaleCost(upgrade));

        public Block Check(ShopUpgradeData upgrade)
        {
            if (upgrade == null || upgrades == null || wallet == null) return Block.Missing;
            if (ScaleCost(upgrade) > 0 && scalePicker == null) return Block.Missing;
            if (upgrades.IsMaxed(upgrade)) return Block.MaxLevel;
            bool money = wallet.Money >= NextPrice(upgrade);
            bool scales = HasScales(upgrade);
            if (!money && !scales) return Block.NotEnoughBoth;
            if (!money) return Block.NotEnoughMoney;
            if (!scales) return Block.NotEnoughScales;
            return Block.None;
        }

        /// <summary>한 단계 강화한다. 성공하면 true.</summary>
        public bool TryBuy(ShopUpgradeData upgrade)
        {
            if (Check(upgrade) != Block.None) return false;
            int price = NextPrice(upgrade);
            int scales = ScaleCost(upgrade);
            if (scales > 0 && scalePicker.Pick(scales) == null) return false;
            if (!wallet.TrySpend(price)) return false;
            if (scales > 0 && !scalePicker.TryConsume(scales, out List<UpgradeScalePicker.Use> _))
            {
                wallet.Add(price); // 비늘을 못 냈으면 돈을 돌려줌 (확인했으니 보통은 일어나지 않아요)
                return false;
            }
            upgrades.LevelUp(upgrade);
            Purchased?.Invoke(upgrade, upgrades.GetLevel(upgrade), price);
            return true;
        }
    }
}
