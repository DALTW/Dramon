using System.Collections.Generic;
using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 능력 강화 탭: 상점 목록의 강화마다 줄(ShopUpgradeRow Prefab)을 만들고, [강화]를 처리한다.
    /// 줄에는 현재 단계, 다음 단계 효과(체력 "최대 체력 120 → 130", 에너지 "최대 에너지 3 → 4", 행운 "드랍 비늘 80% 1~3개 · 고급 40% · 희귀 10%"),
    /// 필요한 클리어 증표·재료·골드(모자라면 빨간색, 0이면 안 보임), 사용될 재료 미리보기.
    /// 모자라거나 최대 단계면 버튼을 끄고 이유를 보여 준다.
    /// </summary>
    public class ShopUpgradeListUI : MonoBehaviour, ILocalizedSource
    {
        [Header("번역")]
        [Tooltip("번역 표(CSV)에서 찾을 키 앞부분. 비워 두면 shop.ability. 아래 문구 칸은 원문(한국어)이고, 화면에는 번역 표의 글자가 나와요")]
        [SerializeField] string locKey = "";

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
        [Tooltip("보유 재료 수와 사용될 재료 미리보기 (비우면 구매 처리기의 것을 씀)")]
        [SerializeField] UpgradeScalePicker scalePicker;
        [Tooltip("최대 체력 표시에 쓸 시작 체력 (결투 규칙)")]
        [SerializeField] BattleRules battleRules;
        [Tooltip("최대 에너지 표시에 쓸 결투 진행 (지금 최대 에너지)")]
        [SerializeField] CardBattleController battle;
        [Tooltip("행운 강화 줄에 드랍 확률을 보여 줄 규칙 (비우면 \"행운 +1 → +2\"처럼 보여요)")]
        [SerializeField] LuckRules luckRules;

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
        [Tooltip("에너지 강화 효과 (결투 진행이 연결돼 있을 때). {0} = 지금 최대 에너지, {1} = 다음 단계 (초록색)")]
        [SerializeField] string energyEffectFormat = "최대 에너지 {0} → {1}";
        [Tooltip("에너지 강화가 최대 단계일 때. {0} = 지금 최대 에너지")]
        [SerializeField] string maxEnergyEffectFormat = "최대 에너지 {0} (최대)";
        [Tooltip("다음 단계 숫자 색")]
        [SerializeField] Color nextColor = new Color32(0x1E, 0x7A, 0x1E, 0xFF);

        [Header("행운 표시 (드랍 확률)")]
        [Tooltip("행운 효과 줄. {0} = 지금 드랍 확률 한 줄")]
        [SerializeField] string luckEffectFormat = "드랍 {0}";
        [Tooltip("행운이 최대 단계일 때. {0} = 지금 드랍 확률 한 줄")]
        [SerializeField] string luckMaxEffectFormat = "드랍 {0} (최대)";
        [Tooltip("버튼 위 다음 단계 안내. {0} = 다음 단계 드랍 확률 한 줄 (바뀌는 값은 초록색)")]
        [SerializeField] string luckNextFormat = "다음 단계: {0}";
        [Tooltip("비늘 칸. {0} = 확률(%), {1} = 최소 개수, {2} = 최대 개수")]
        [SerializeField] string luckCommonFormat = "비늘 {0}% {1}~{2}개";
        [Tooltip("고급 재료 칸. {0} = 확률(%)")]
        [SerializeField] string luckUncommonFormat = "고급 {0}%";
        [Tooltip("희귀 재료 칸. {0} = 확률(%)")]
        [SerializeField] string luckRareFormat = "희귀 {0}%";
        [Tooltip("칸 사이")]
        [SerializeField] string luckSeparator = " · ";

        [Header("비용 표시")]
        [Tooltip("필요한 클리어 증표. {0} = 필요한 개수, {1} = 가진 증표")]
        [SerializeField] string tokenCostFormat = "증표 {0} (보유 {1})";
        [Tooltip("필요한 재료. {0} = 재료 이름(등급), {1} = 필요한 개수, {2} = 가진 합계")]
        [SerializeField] string materialCostFormat = "{0} {1} (보유 {2})";
        [Tooltip("재료 등급별 이름 (흔함·보통·희귀 순서. 보통 = 고급 재료)")]
        [SerializeField] string[] materialNames = { "비늘", "고급 재료", "희귀 재료" };
        [Tooltip("필요한 골드. {0} = 다음 단계 가격")]
        [SerializeField] string goldCostFormat = "골드 {0}";
        [Tooltip("비용 사이")]
        [SerializeField] string costSeparator = "   ";
        [Tooltip("모자란 비용 색")]
        [SerializeField] Color shortColor = new Color(0.69f, 0.13f, 0.13f, 1f);
        [SerializeField] string maxPriceText = "-";
        [Tooltip("사용될 재료 미리보기. {0} = 재료 이름(등급), {1} = 재료 목록")]
        [SerializeField] string materialPreviewFormat = "사용될 {0}: {1}";
        [Tooltip("미리보기 한 종류. {0} = 재료 이름, {1} = 개수")]
        [SerializeField] string previewItemFormat = "{0} ×{1}";
        [SerializeField] string previewSeparator = ", ";
        [Tooltip("미리보기에 이름을 보여 줄 재료 종류 수. 넘치면 뒤에 \"외 N종\"을 붙여요 (0 = 모두)")]
        [Min(0)]
        [SerializeField] int previewMaxKinds = 3;
        [Tooltip("보여 주지 못한 재료 종류. {0} = 남은 종류 수")]
        [SerializeField] string previewMoreFormat = " 외 {0}종";

        [Header("못 하는 이유")]
        [Tooltip("모자란 것. {0} = 모자란 것들 (\"증표·희귀 재료\"), 뒤에 이/가가 붙어요")]
        [SerializeField] string shortageFormat = "{0} 모자라요";
        [Tooltip("모자란 것 이름: 골드")]
        [SerializeField] string goldName = "돈";
        [Tooltip("모자란 것 이름: 클리어 증표")]
        [SerializeField] string tokenName = "증표";
        [Tooltip("모자란 것 사이")]
        [SerializeField] string shortageSeparator = "·";
        [SerializeField] string maxLevelText = "최대 단계";

        [Header("안내 문구")]
        [Tooltip("{0} = 강화 이름, {1} = 새 단계, {2} = 낸 비용 (\"골드 -70\", \"증표 -1, 희귀 재료 -2\")")]
        [SerializeField] string upgradeDoneFormat = "{0} {1}단계 강화 완료! ({2})";
        [Tooltip("낸 비용 한 가지. {0} = 이름, {1} = 개수")]
        [SerializeField] string spentFormat = "{0} -{1}";
        [Tooltip("낸 골드 이름")]
        [SerializeField] string spentGoldName = "골드";

        readonly List<ShopUpgradeRow> rows = new List<ShopUpgradeRow>();

        PlayerUpgrades Upgrades => purchaser != null ? purchaser.Upgrades : null;
        UpgradeScalePicker Picker => scalePicker != null ? scalePicker : purchaser != null ? purchaser.ScalePicker : null;
        PlayerInventory Inventory => Picker != null ? Picker.Inventory : null;
        ClearTokenWallet Tokens => purchaser != null ? purchaser.Tokens : null;

        void OnEnable()
        {
            Loc.Changed += Rebuild; // 언어를 바꾸면 목록 글자를 다시 써요
            if (wallet != null) wallet.MoneyChanged += HandleMoney;
            if (Upgrades != null) Upgrades.Changed += Rebuild;
            if (Inventory != null) Inventory.Changed += Rebuild;
            if (Tokens != null) Tokens.Changed += HandleTokens;
            Rebuild();
        }

        void OnDisable()
        {
            Loc.Changed -= Rebuild;
            if (wallet != null) wallet.MoneyChanged -= HandleMoney;
            if (Upgrades != null) Upgrades.Changed -= Rebuild;
            if (Inventory != null) Inventory.Changed -= Rebuild;
            if (Tokens != null) Tokens.Changed -= HandleTokens;
        }

        void HandleMoney(int _) => Rebuild();
        void HandleTokens(int _) => Rebuild();

        string MaterialName(MaterialRarity rarity)
        {
            int i = (int)rarity;
            string original = materialNames != null && i < materialNames.Length ? materialNames[i] : rarity.ToString();
            return L("material." + rarity, original);
        }

        void Buy(ShopUpgradeData upgrade)
        {
            if (purchaser == null) return;
            int price = purchaser.NextPrice(upgrade);
            int materials = purchaser.MaterialCost(upgrade);
            int tokenCost = purchaser.TokenCost(upgrade);
            if (purchaser.TryBuy(upgrade))
            {
                if (toast == null) return;
                var spent = new List<string>();
                if (tokenCost > 0) spent.Add(string.Format(spentFormat, L("tokenName", tokenName), tokenCost));
                if (materials > 0) spent.Add(string.Format(spentFormat, MaterialName(upgrade.MaterialRarity), materials));
                if (price > 0) spent.Add(string.Format(spentFormat, L("spentGold", spentGoldName), price));
                toast.Show(F("done", upgradeDoneFormat, upgrade.LocalizedName, Upgrades.GetLevel(upgrade), string.Join(", ", spent)),
                    ShopFeedbackKind.Upgrade);
            }
            else if (toast != null) toast.Show(Reason(upgrade, purchaser.Check(upgrade)), ShopFeedbackKind.Fail);
        }

        string Reason(ShopUpgradeData upgrade, UpgradePurchaser.Block b)
        {
            if (b == UpgradePurchaser.Block.MaxLevel) return L("maxLevel", maxLevelText);
            if (b != UpgradePurchaser.Block.NotEnough) return "";
            var s = purchaser.ShortageOf(upgrade);
            var names = new List<string>();
            if ((s & UpgradePurchaser.Shortage.Tokens) != 0) names.Add(L("tokenName", tokenName));
            if ((s & UpgradePurchaser.Shortage.Materials) != 0) names.Add(MaterialName(upgrade.MaterialRarity));
            if ((s & UpgradePurchaser.Shortage.Gold) != 0) names.Add(L("goldName", goldName));
            if (names.Count == 0) return "";
            string joined = string.Join(L("shortageSeparator", shortageSeparator), names);
            // 한국어 주격 조사(이/가)는 한국어일 때만 붙여요
            return F("shortage", shortageFormat, joined + (Loc.IsKorean ? SubjectParticle(joined) : ""));
        }

        /// <summary>한국어 주격 조사: 받침이 있으면 "이", 없으면 "가"</summary>
        static string SubjectParticle(string word)
        {
            if (string.IsNullOrEmpty(word)) return "";
            char c = word[word.Length - 1];
            if (c < 0xAC00 || c > 0xD7A3) return "이";
            return (c - 0xAC00) % 28 != 0 ? "이" : "가";
        }

        void Rebuild()
        {
            foreach (var row in rows) if (row != null) Destroy(row.gameObject);
            rows.Clear();
            if (catalog == null || rowPrefab == null || listRoot == null || purchaser == null || Upgrades == null) return;
            int money = wallet != null ? wallet.Money : 0;

            foreach (var upgrade in catalog.Upgrades)
            {
                if (upgrade == null) continue;
                int level = Upgrades.GetLevel(upgrade);
                bool maxed = Upgrades.IsMaxed(upgrade);
                var block = purchaser.Check(upgrade);
                int materials = purchaser.MaterialCost(upgrade);
                string levelText = upgrade.Unlimited ? F("levelUnlimited", unlimitedLevelFormat, level)
                    : F("level", levelFormat, level, Upgrades.MaxLevelOf(upgrade));
                string price = maxed ? maxPriceText : Costs(upgrade, money);

                var row = Instantiate(rowPrefab, listRoot);
                row.Setup(upgrade, levelText, Effect(upgrade, level, maxed), price, Reason(upgrade, block),
                    block == UpgradePurchaser.Block.None, Buy);
                if (!maxed && materials > 0) row.SetPreview(Preview(upgrade.MaterialRarity, materials));
                else if (!maxed && upgrade.Stat == UpgradeStat.Luck && luckRules != null)
                {
                    int luck = Upgrades.GetBonus(UpgradeStat.Luck);
                    int next = luck + upgrade.BonusAt(level + 1) - upgrade.BonusAt(level);
                    row.SetPreview(F("luckNext", luckNextFormat, LuckRow(next, luck)));
                }
                rows.Add(row);
            }
        }

        string Effect(ShopUpgradeData upgrade, int level, bool maxed)
        {
            string hex = "#" + ColorUtility.ToHtmlStringRGB(nextColor);
            int change = upgrade.BonusAt(level + 1) - upgrade.BonusAt(level);
            if (upgrade.Stat == UpgradeStat.MaxHealth && battleRules != null)
            {
                int now = battleRules.StartHealth + Upgrades.GetBonus(UpgradeStat.MaxHealth);
                return maxed ? F("healthMax", maxHealthEffectFormat, now)
                    : F("health", healthEffectFormat, now, $"<color={hex}>{now + change}</color>");
            }
            if (upgrade.Stat == UpgradeStat.MaxEnergy && battle != null)
            {
                int now = battle.MaxEnergy;
                return maxed ? F("energyMax", maxEnergyEffectFormat, now)
                    : F("energy", energyEffectFormat, now, $"<color={hex}>{now + change}</color>");
            }
            if (upgrade.Stat == UpgradeStat.Luck && luckRules != null)
            {
                string now = LuckRow(Upgrades.GetBonus(UpgradeStat.Luck), -1);
                return string.Format(maxed ? L("luckMax", luckMaxEffectFormat) : L("luck", luckEffectFormat), now);
            }
            string statName = UpgradeStatNames.Localized(upgrade.Stat);
            return maxed ? F("effectMax", maxEffectFormat, statName, upgrade.BonusAt(level))
                : F("effect", effectFormat, statName, upgrade.BonusAt(level), $"<color={hex}>{upgrade.BonusAt(level + 1)}</color>");
        }

        /// <summary>
        /// 행운 단계의 드랍 확률 한 줄 "비늘 80% 1~3개 · 고급 40% · 희귀 10%".
        /// compareLuck이 0 이상이면 그 단계와 달라지는 숫자를 초록색으로.
        /// </summary>
        string LuckRow(int luck, int compareLuck)
        {
            string hex = "#" + ColorUtility.ToHtmlStringRGB(nextColor);
            string Mark(int value, int before) => compareLuck >= 0 && value != before ? $"<color={hex}>{value}</color>" : value.ToString();
            var parts = new List<string>();
            for (int r = 0; r < 3; r++)
            {
                var rarity = (MaterialRarity)r;
                if (!luckRules.TryGetDisplayRates(rarity, luck, out float chance, out int min, out int max)) continue;
                float chanceBefore = chance;
                int maxBefore = max;
                if (compareLuck >= 0) luckRules.TryGetDisplayRates(rarity, compareLuck, out chanceBefore, out _, out maxBefore);
                string pct = Mark(Mathf.RoundToInt(chance * 100f), Mathf.RoundToInt(chanceBefore * 100f));
                if (rarity == MaterialRarity.Common) parts.Add(F("luckCommon", luckCommonFormat, pct, min, Mark(max, maxBefore)));
                else parts.Add(string.Format(rarity == MaterialRarity.Uncommon ? L("luckUncommon", luckUncommonFormat) : L("luckRare", luckRareFormat), pct));
            }
            return string.Join(luckSeparator, parts);
        }

        /// <summary>"증표 1 (보유 0)   희귀 재료 2 (보유 3)   골드 70" — 0인 비용은 빼고, 모자란 쪽은 빨간색</summary>
        string Costs(ShopUpgradeData upgrade, int money)
        {
            string hex = "#" + ColorUtility.ToHtmlStringRGB(shortColor);
            var parts = new List<string>();
            int tokenCost = purchaser.TokenCost(upgrade);
            if (tokenCost > 0)
            {
                int owned = purchaser.OwnedTokens;
                string t = F("tokenCost", tokenCostFormat, tokenCost, owned);
                parts.Add(owned < tokenCost ? $"<color={hex}>{t}</color>" : t);
            }
            int materials = purchaser.MaterialCost(upgrade);
            if (materials > 0)
            {
                int owned = purchaser.OwnedMaterials(upgrade);
                string m = F("materialCost", materialCostFormat, MaterialName(upgrade.MaterialRarity), materials, owned);
                parts.Add(owned < materials ? $"<color={hex}>{m}</color>" : m);
            }
            int gold = purchaser.NextPrice(upgrade);
            if (gold > 0 || parts.Count == 0)
            {
                string g = F("goldCost", goldCostFormat, gold);
                parts.Add(money < gold ? $"<color={hex}>{g}</color>" : g);
            }
            return string.Join(costSeparator, parts);
        }

        /// <summary>"사용될 희귀 재료: 불씨 심장 ×2, 생명의 씨앗 ×1 외 1종" (모자라면 빈칸)</summary>
        string Preview(MaterialRarity rarity, int count)
        {
            var picker = Picker;
            if (picker == null || count <= 0) return "";
            var used = picker.Pick(count, rarity);
            if (used == null || used.Count == 0) return "";
            var parts = new List<string>();
            int shown = previewMaxKinds > 0 ? Mathf.Min(previewMaxKinds, used.Count) : used.Count;
            for (int i = 0; i < shown; i++) parts.Add(string.Format(previewItemFormat, used[i].material.LocalizedName, used[i].count));
            string list = string.Join(previewSeparator, parts);
            if (shown < used.Count) list += F("previewMore", previewMoreFormat, used.Count - shown);
            return F("preview", materialPreviewFormat, MaterialName(rarity), list);
        }

        // ── 번역 ──
        const string LocDefault = "shop.ability";
        string K(string suffix) => Loc.Key(locKey, LocDefault, suffix);
        string L(string suffix, string original) => Loc.GetOr(K(suffix), original);
        string F(string suffix, string original, params object[] args) => Loc.FormatOr(K(suffix), original, args);

        public void CollectLocEntries(List<LocEntry> into)
        {
            into.Add(new LocEntry(K("level"), levelFormat));
            into.Add(new LocEntry(K("levelUnlimited"), unlimitedLevelFormat));
            into.Add(new LocEntry(K("health"), healthEffectFormat));
            into.Add(new LocEntry(K("healthMax"), maxHealthEffectFormat));
            into.Add(new LocEntry(K("energy"), energyEffectFormat));
            into.Add(new LocEntry(K("energyMax"), maxEnergyEffectFormat));
            into.Add(new LocEntry(K("luck"), luckEffectFormat));
            into.Add(new LocEntry(K("luckMax"), luckMaxEffectFormat));
            into.Add(new LocEntry(K("luckNext"), luckNextFormat));
            into.Add(new LocEntry(K("luckCommon"), luckCommonFormat));
            into.Add(new LocEntry(K("luckUncommon"), luckUncommonFormat));
            into.Add(new LocEntry(K("luckRare"), luckRareFormat));
            into.Add(new LocEntry(K("tokenCost"), tokenCostFormat));
            into.Add(new LocEntry(K("materialCost"), materialCostFormat));
            into.Add(new LocEntry(K("goldCost"), goldCostFormat));
            into.Add(new LocEntry(K("preview"), materialPreviewFormat));
            into.Add(new LocEntry(K("previewMore"), previewMoreFormat));
            into.Add(new LocEntry(K("shortage"), shortageFormat));
            into.Add(new LocEntry(K("goldName"), goldName));
            into.Add(new LocEntry(K("tokenName"), tokenName));
            into.Add(new LocEntry(K("maxLevel"), maxLevelText));
            into.Add(new LocEntry(K("done"), upgradeDoneFormat));
            into.Add(new LocEntry(K("spentGold"), spentGoldName));
            into.Add(new LocEntry(K("effect"), effectFormat));
            into.Add(new LocEntry(K("shortageSeparator"), shortageSeparator));
            for (int i = 0; materialNames != null && i < materialNames.Length && i < 3; i++)
                into.Add(new LocEntry(K("material." + (MaterialRarity)i), materialNames[i]));
            into.Add(new LocEntry(K("effectMax"), maxEffectFormat));
        }
    }
}
