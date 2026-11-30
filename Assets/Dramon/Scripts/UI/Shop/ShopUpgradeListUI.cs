using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 능력 강화 탭: 상점 목록의 강화마다 줄(ShopUpgradeRow Prefab)을 만들고, [강화]를 처리한다.
    /// 줄에는 현재 단계, 다음 단계 효과(체력 증가는 최대 체력 "120 → 130"), 필요한 비늘·골드(모자라면 빨간색), 사용될 비늘.
    /// 모자라거나 최대 단계면 버튼을 끄고 이유를 보여 준다. (강화 효과는 카드 결투 단계에서 사용)
    /// </summary>
    public class ShopUpgradeListUI : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("강화 구매 처리")]
        [SerializeField] UpgradePurchaser purchaser;
        [Tooltip("돈이 바뀌면 버튼 상태를 다시 계산해요")]
        [SerializeField] PlayerWallet wallet;
        [Tooltip("상점에 보일 강화 목록")]
        [SerializeField] ShopCatalog catalog;
        [Tooltip("줄이 들어갈 곳 (스크롤 Content, Vertical Layout Group)")]
        [SerializeField] RectTransform listRoot;
        [Tooltip("강화 한 줄 Prefab")]
        [SerializeField] ShopUpgradeRow rowPrefab;
        [Tooltip("거래 안내 문구")]
        [SerializeField] ShopToastUI toast;
        [Tooltip("보유 비늘 수와 사용될 비늘 미리보기 (비우면 구매 처리기의 것을 씀)")]
        [SerializeField] UpgradeScalePicker scalePicker;
        [Tooltip("최대 체력 표시에 쓸 시작 체력 (결투 규칙)")]
        [SerializeField] BattleRules battleRules;

        [Header("표시")]
        [Tooltip("{0} = 현재 단계, {1} = 최대 단계")]
        [SerializeField] string levelFormat = "단계 {0} / {1}";
        [Tooltip("단계 제한 없는 강화. {0} = 현재 단계")]
        [SerializeField] string unlimitedLevelFormat = "단계 {0}";
        [Tooltip("다음 단계 효과. {0} = 능력 이름, {1} = 지금 보너스, {2} = 강화 후 보너스")]
        [SerializeField] string effectFormat = "{0} +{1} → +{2}";
        [Tooltip("최대 단계일 때. {0} = 능력 이름, {1} = 지금 보너스")]
        [SerializeField] string maxEffectFormat = "{0} +{1}";
        [Tooltip("체력 증가 효과 (결투 규칙이 연결돼 있을 때). {0} = 지금 최대 체력, {1} = 다음 단계 최대 체력 (초록색)")]
        [SerializeField] string healthEffectFormat = "최대 체력 {0} → {1}";
        [Tooltip("체력 증가가 최대 단계일 때. {0} = 지금 최대 체력")]
        [SerializeField] string maxHealthEffectFormat = "최대 체력 {0}";
        [Tooltip("다음 단계 숫자 색")]
        [SerializeField] Color nextColor = new Color32(0x1E, 0x7A, 0x1E, 0xFF);
        [Tooltip("필요한 비늘. {0} = 필요한 개수, {1} = 가진 비늘 합계")]
        [SerializeField] string scaleCostFormat = "비늘 {0} (보유 {1})";
        [Tooltip("필요한 골드. {0} = 다음 단계 가격")]
        [SerializeField] string goldCostFormat = "골드 {0}";
        [Tooltip("비늘과 골드 사이")]
        [SerializeField] string costSeparator = "   ";
        [Tooltip("모자란 비늘·골드 색")]
        [SerializeField] Color shortColor = new Color(0.69f, 0.13f, 0.13f, 1f);
        [SerializeField] string maxPriceText = "-";
        [Tooltip("사용될 비늘 미리보기. {0} = 비늘 목록")]
        [SerializeField] string previewFormat = "사용될 비늘: {0}";
        [Tooltip("미리보기 한 종류. {0} = 비늘 이름, {1} = 개수")]
        [SerializeField] string previewItemFormat = "{0} ×{1}";
        [SerializeField] string previewSeparator = ", ";
        [SerializeField] string notEnoughMoneyText = "돈이 모자라요";
        [SerializeField] string notEnoughScalesText = "비늘이 모자라요";
        [SerializeField] string notEnoughBothText = "비늘·돈이 모자라요";
        [SerializeField] string maxLevelText = "최대 단계";

        [Header("안내 문구")]
        [Tooltip("{0} = 강화 이름, {1} = 새 단계, {2} = 낸 돈")]
        [SerializeField] string upgradedFormat = "{0} {1}단계 강화 완료! (-{2} G)";
        [Tooltip("비늘도 냈을 때. {0} = 강화 이름, {1} = 새 단계, {2} = 낸 골드, {3} = 낸 비늘 수")]
        [SerializeField] string upgradedWithScalesFormat = "{0} {1}단계 강화 완료! (골드 -{2}, 비늘 -{3})";

        readonly List<ShopUpgradeRow> rows = new List<ShopUpgradeRow>();

        PlayerUpgrades Upgrades => purchaser != null ? purchaser.Upgrades : null;
        UpgradeScalePicker Picker => scalePicker != null ? scalePicker : purchaser != null ? purchaser.ScalePicker : null;
        PlayerInventory Inventory => Picker != null ? Picker.Inventory : null;

        void OnEnable()
        {
            if (wallet != null) wallet.MoneyChanged += HandleMoney;
            if (Upgrades != null) Upgrades.Changed += Rebuild;
            if (Inventory != null) Inventory.Changed += Rebuild;
            Rebuild();
        }

        void OnDisable()
        {
            if (wallet != null) wallet.MoneyChanged -= HandleMoney;
            if (Upgrades != null) Upgrades.Changed -= Rebuild;
            if (Inventory != null) Inventory.Changed -= Rebuild;
        }

        void HandleMoney(int _) => Rebuild();

        void Buy(ShopUpgradeData upgrade)
        {
            if (purchaser == null) return;
            int price = purchaser.NextPrice(upgrade);
            int scales = purchaser.ScaleCost(upgrade);
            if (purchaser.TryBuy(upgrade))
            {
                if (toast != null)
                {
                    int level = Upgrades.GetLevel(upgrade);
                    string text = scales > 0 ? string.Format(upgradedWithScalesFormat, upgrade.DisplayName, level, price, scales)
                        : string.Format(upgradedFormat, upgrade.DisplayName, level, price);
                    toast.Show(text, ShopFeedbackKind.Upgrade);
                }
            }
            else if (toast != null) toast.Show(Reason(purchaser.Check(upgrade)), ShopFeedbackKind.Fail);
        }

        string Reason(UpgradePurchaser.Block b) =>
            b == UpgradePurchaser.Block.MaxLevel ? maxLevelText
            : b == UpgradePurchaser.Block.NotEnoughMoney ? notEnoughMoneyText
            : b == UpgradePurchaser.Block.NotEnoughScales ? notEnoughScalesText
            : b == UpgradePurchaser.Block.NotEnoughBoth ? notEnoughBothText : "";

        void Rebuild()
        {
            foreach (var row in rows) if (row != null) Destroy(row.gameObject);
            rows.Clear();
            if (catalog == null || rowPrefab == null || listRoot == null || purchaser == null || Upgrades == null) return;
            int ownedScales = Picker != null ? Picker.TotalScales() : 0;
            int money = wallet != null ? wallet.Money : 0;

            foreach (var upgrade in catalog.Upgrades)
            {
                if (upgrade == null) continue;
                int level = Upgrades.GetLevel(upgrade);
                bool maxed = Upgrades.IsMaxed(upgrade);
                var block = purchaser.Check(upgrade);
                int scaleCost = purchaser.ScaleCost(upgrade);
                string levelText = upgrade.Unlimited ? string.Format(unlimitedLevelFormat, level)
                    : string.Format(levelFormat, level, Upgrades.MaxLevelOf(upgrade));
                string price = maxed ? maxPriceText : Costs(scaleCost, ownedScales, purchaser.NextPrice(upgrade), money);

                var row = Instantiate(rowPrefab, listRoot);
                row.Setup(upgrade, levelText, Effect(upgrade, level, maxed), price, Reason(block),
                    block == UpgradePurchaser.Block.None, Buy);
                if (!maxed) row.SetPreview(ShopCardUpgradeListUI.PreviewText(Picker, scaleCost, previewFormat, previewItemFormat, previewSeparator));
                rows.Add(row);
            }
        }

        string Effect(ShopUpgradeData upgrade, int level, bool maxed)
        {
            string hex = "#" + ColorUtility.ToHtmlStringRGB(nextColor);
            if (upgrade.Stat == UpgradeStat.MaxHealth && battleRules != null)
            {
                // 지금 최대 체력 = 시작 체력 + 모든 체력 강화 보너스 (이 강화의 다음 단계만 바꿔서 다음 값)
                int now = battleRules.StartHealth + Upgrades.GetBonus(UpgradeStat.MaxHealth);
                if (maxed) return string.Format(maxHealthEffectFormat, now);
                int next = now - upgrade.BonusAt(level) + upgrade.BonusAt(level + 1);
                return string.Format(healthEffectFormat, now, $"<color={hex}>{next}</color>");
            }
            string statName = UpgradeStatNames.Get(upgrade.Stat);
            return maxed ? string.Format(maxEffectFormat, statName, upgrade.BonusAt(level))
                : string.Format(effectFormat, statName, upgrade.BonusAt(level), $"<color={hex}>{upgrade.BonusAt(level + 1)}</color>");
        }

        /// <summary>"비늘 3 (보유 12)   골드 70" — 모자란 쪽은 빨간색 (비늘이 안 드는 강화는 골드만)</summary>
        string Costs(int scaleCost, int ownedScales, int gold, int money)
        {
            string hex = "#" + ColorUtility.ToHtmlStringRGB(shortColor);
            var sb = new StringBuilder();
            if (scaleCost > 0)
            {
                string s = string.Format(scaleCostFormat, scaleCost, ownedScales);
                sb.Append(ownedScales < scaleCost ? $"<color={hex}>{s}</color>" : s).Append(costSeparator);
            }
            string g = string.Format(goldCostFormat, gold);
            sb.Append(money < gold ? $"<color={hex}>{g}</color>" : g);
            return sb.ToString();
        }
    }
}
