using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 카드 강화 탭: 지금 덱에 있는 카드 종류마다 줄을 만들고 [강화]를 처리한다 (카드 종류 단위, 카드의 최대 강화 단계까지).
    /// 줄에는 현재 단계(이름 "+N"), 다음 단계에서 바뀌는 숫자(초록색), 필요한 비늘·골드(모자라면 빨간색), 사용될 비늘 미리보기.
    /// </summary>
    public class ShopCardUpgradeListUI : MonoBehaviour, ILocalizedSource
    {
        [Header("번역")]
        [Tooltip("번역 표(CSV)에서 찾을 키 앞부분. 비워 두면 shop.cardUpgrade. 아래 문구 칸은 원문(한국어)이고, 화면에는 번역 표의 글자가 나와요")]
        [SerializeField] string locKey = "";

        [Header("연결")]
        [SerializeField] CardUpgrader upgrader;
        [SerializeField] CardStatCalculator calculator;
        [Tooltip("보유 비늘 수와 사용될 비늘 미리보기 (비우면 강화 처리기의 것을 씀)")]
        [SerializeField] UpgradeScalePicker scalePicker;
        [SerializeField] RectTransform listRoot;
        [Tooltip("카드 강화 한 줄 Prefab (Prefabs/UI/Shop/ShopCardUpgradeRow)")]
        [SerializeField] ShopCardRow rowPrefab;
        [SerializeField] ShopToastUI toast;
        [Tooltip("강화할 카드가 없을 때 보일 문구 오브젝트")]
        [SerializeField] GameObject emptyLabel;

        [Header("문구")]
        [Tooltip("{0} = 지금 코스트, {1} = 다음 단계 코스트")]
        [SerializeField] string costChangeFormat = "코스트 {0} → {1}";
        [Tooltip("{0} = 코스트")]
        [SerializeField] string costFormat = "코스트 {0}";
        [Tooltip("다음 단계에서 바뀌는 숫자. {0} = 지금, {1} = 다음 (다음 숫자는 초록색). 비우면 다음 숫자만")]
        [SerializeField] string changedNumberFormat = "{0}→{1}";
        [Tooltip("{0} = 덱에 있는 장수")]
        [SerializeField] string countFormat = "덱에 {0}장";
        [Tooltip("필요한 비늘. {0} = 필요한 개수, {1} = 가진 비늘 합계")]
        [SerializeField] string scaleCostFormat = "비늘 {0} (보유 {1})";
        [Tooltip("필요한 골드. {0} = 골드")]
        [SerializeField] string goldCostFormat = "골드 {0}";
        [Tooltip("비늘과 골드 사이")]
        [SerializeField] string costSeparator = "   ";
        [Tooltip("모자란 비늘·골드 색")]
        [SerializeField] Color shortColor = new Color(0.69f, 0.13f, 0.13f, 1f);
        [Tooltip("사용될 비늘 미리보기. {0} = 비늘 목록")]
        [SerializeField] string previewFormat = "사용될 비늘: {0}";
        [Tooltip("미리보기 한 종류. {0} = 비늘 이름, {1} = 개수")]
        [SerializeField] string previewItemFormat = "{0} ×{1}";
        [SerializeField] string previewSeparator = ", ";
        [SerializeField] string buttonText = "강화";
        [SerializeField] string notEnoughMoneyText = "돈이 모자라요";
        [SerializeField] string notEnoughScalesText = "비늘이 모자라요";
        [SerializeField] string notEnoughBothText = "비늘·돈이 모자라요";
        [SerializeField] string notUpgradableText = "강화할 수 없어요";
        [Tooltip("최대 강화 단계일 때 (동전 +1 등)")]
        [SerializeField] string maxLevelText = "최대 강화";
        [Tooltip("최대 강화 단계일 때 비용 칸")]
        [SerializeField] string maxCostText = "-";
        [Tooltip("강화 완료 안내. {0} = 새 이름(\"검 베기 +2\"), {1} = 카드 이름, {2} = 낸 골드, {3} = 낸 비늘 수")]
        [SerializeField] string levelUpFormat = "{0} 강화 완료! 덱의 {1} 모두에 적용돼요 (골드 -{2}, 비늘 -{3})";

        readonly List<ShopCardRow> rows = new List<ShopCardRow>();

        UpgradeScalePicker Picker => scalePicker != null ? scalePicker : upgrader != null ? upgrader.ScalePicker : null;
        PlayerInventory Inventory => Picker != null ? Picker.Inventory : null;

        void OnEnable()
        {
            Loc.Changed += Rebuild; // 언어를 바꾸면 목록 글자를 다시 써요
            if (upgrader != null && upgrader.Wallet != null) upgrader.Wallet.MoneyChanged += HandleMoney;
            if (upgrader != null && upgrader.Deck != null) upgrader.Deck.Changed += Rebuild;
            if (upgrader != null && upgrader.State != null) upgrader.State.Changed += Rebuild;
            if (Inventory != null) Inventory.Changed += Rebuild;
            Rebuild();
        }

        void OnDisable()
        {
            Loc.Changed -= Rebuild;
            if (upgrader != null && upgrader.Wallet != null) upgrader.Wallet.MoneyChanged -= HandleMoney;
            if (upgrader != null && upgrader.Deck != null) upgrader.Deck.Changed -= Rebuild;
            if (upgrader != null && upgrader.State != null) upgrader.State.Changed -= Rebuild;
            if (Inventory != null) Inventory.Changed -= Rebuild;
        }

        void HandleMoney(int _) => Rebuild();

        void Upgrade(CardData card)
        {
            if (upgrader == null) return;
            int gold = upgrader.NextGold(card);
            int scales = upgrader.ScaleCost(card);
            if (upgrader.TryUpgrade(card))
            {
                if (toast != null)
                    toast.Show(F("levelUp", levelUpFormat, NameAt(card, upgrader.LevelOf(card)), card.LocalizedName, gold, scales), ShopFeedbackKind.Upgrade);
            }
            else if (toast != null) toast.Show(Reason(upgrader.Check(card)), ShopFeedbackKind.Fail);
        }

        string Reason(CardUpgrader.Block b) =>
            b == CardUpgrader.Block.NotEnoughMoney ? L("notEnoughMoney", notEnoughMoneyText)
            : b == CardUpgrader.Block.NotEnoughScales ? L("notEnoughScales", notEnoughScalesText)
            : b == CardUpgrader.Block.NotEnoughBoth ? L("notEnoughBoth", notEnoughBothText)
            : b == CardUpgrader.Block.NotUpgradable ? L("notUpgradable", notUpgradableText)
            : b == CardUpgrader.Block.MaxLevel ? L("maxLevel", maxLevelText) : "";

        string NameAt(CardData card, int level) =>
            calculator != null ? calculator.NameAt(card, level) : level > 0 ? $"{card.LocalizedName} +{level}" : card.LocalizedName;

        void Rebuild()
        {
            foreach (var r in rows) if (r != null) Destroy(r.gameObject);
            rows.Clear();
            if (upgrader == null || upgrader.Deck == null || rowPrefab == null || listRoot == null) return;
            int ownedScales = Picker != null ? Picker.TotalScales() : 0;
            var previews = new Dictionary<int, string>(); // 비늘 수 → 미리보기 (같은 수면 같은 비늘이 골라져요)
            int money = upgrader.Wallet != null ? upgrader.Wallet.Money : 0;
            foreach (var card in upgrader.Deck.DistinctCards())
            {
                if (card == null || !card.Upgradable) continue;
                int level = upgrader.LevelOf(card);
                bool maxed = card.IsMaxLevel(level);
                // 최대 강화면 지금 단계 설명 그대로 (바뀌는 숫자 없음)
                string next = ShopCardBuyListUI.OneLine(calculator == null ? CardText.Format(card)
                    : maxed ? calculator.DescribeAt(card, level)
                    : calculator.DescribeNextLevel(card, level, changedNumberFormat));
                int c0 = card.CostFor(level), c1 = maxed ? c0 : card.CostFor(level + 1);
                int gold = upgrader.NextGold(card);
                int scaleCost = upgrader.ScaleCost(card);
                string preview = "";
                if (!maxed && !previews.TryGetValue(scaleCost, out preview)) previews[scaleCost] = preview = Preview(scaleCost);
                var block = upgrader.Check(card);
                var row = Instantiate(rowPrefab, listRoot);
                string cost = c0 != c1 ? F("costChange", costChangeFormat, row.CostNumber(c0, card.Cost), row.CostNumber(c1, card.Cost))
                    : F("cost", costFormat, row.CostNumber(c0, card.Cost));
                row.Setup(card, NameAt(card, level), cost, next,
                    F("count", countFormat, upgrader.Deck.CountOf(card)),
                    maxed ? maxCostText : Costs(scaleCost, ownedScales, gold, money), Reason(block),
                    L("button", buttonText), block == CardUpgrader.Block.None, Upgrade);
                row.SetPreview(preview);
                rows.Add(row);
            }
            if (emptyLabel != null) emptyLabel.SetActive(rows.Count == 0);
        }

        /// <summary>"비늘 3 (보유 12)   골드 90" — 모자란 쪽은 빨간색</summary>
        string Costs(int scaleCost, int ownedScales, int gold, int money)
        {
            string hex = "#" + ColorUtility.ToHtmlStringRGB(shortColor);
            var sb = new StringBuilder();
            if (scaleCost > 0)
            {
                string s = F("scaleCost", scaleCostFormat, scaleCost, ownedScales);
                sb.Append(ownedScales < scaleCost ? $"<color={hex}>{s}</color>" : s).Append(costSeparator);
            }
            string g = F("goldCost", goldCostFormat, gold);
            sb.Append(money < gold ? $"<color={hex}>{g}</color>" : g);
            return sb.ToString();
        }

        /// <summary>"사용될 비늘: 불꽃 비늘 ×2, 이끼 비늘 ×1" (비늘이 모자라거나 안 들면 빈칸)</summary>
        string Preview(int scaleCost) => PreviewText(Picker, scaleCost, L("preview", previewFormat), previewItemFormat, previewSeparator);

        /// <summary>사용될 비늘 미리보기 글 (능력 강화 탭도 같이 씀)</summary>
        public static string PreviewText(UpgradeScalePicker picker, int scaleCost, string format, string itemFormat, string separator)
        {
            if (picker == null || scaleCost <= 0) return "";
            var used = picker.Pick(scaleCost);
            if (used == null || used.Count == 0) return "";
            var parts = new List<string>();
            foreach (var u in used) parts.Add(string.Format(itemFormat, u.material.LocalizedName, u.count));
            return string.Format(format, string.Join(separator, parts));
        }

        // ── 번역 ──
        const string LocDefault = "shop.cardUpgrade";
        string K(string suffix) => Loc.Key(locKey, LocDefault, suffix);
        string L(string suffix, string original) => Loc.GetOr(K(suffix), original);
        string F(string suffix, string original, params object[] args) => Loc.FormatOr(K(suffix), original, args);

        public void CollectLocEntries(List<LocEntry> into)
        {
            into.Add(new LocEntry(K("costChange"), costChangeFormat));
            into.Add(new LocEntry(K("cost"), costFormat));
            into.Add(new LocEntry(K("count"), countFormat));
            into.Add(new LocEntry(K("scaleCost"), scaleCostFormat));
            into.Add(new LocEntry(K("goldCost"), goldCostFormat));
            into.Add(new LocEntry(K("preview"), previewFormat));
            into.Add(new LocEntry(K("button"), buttonText));
            into.Add(new LocEntry(K("notEnoughMoney"), notEnoughMoneyText));
            into.Add(new LocEntry(K("notEnoughScales"), notEnoughScalesText));
            into.Add(new LocEntry(K("notEnoughBoth"), notEnoughBothText));
            into.Add(new LocEntry(K("notUpgradable"), notUpgradableText));
            into.Add(new LocEntry(K("maxLevel"), maxLevelText));
            into.Add(new LocEntry(K("levelUp"), levelUpFormat));
        }
    }
}
