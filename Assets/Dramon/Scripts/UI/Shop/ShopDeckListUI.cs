using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>덱 탭: 지금 덱의 카드 종류와 장수를 보여 주고, [제거]로 카드 1장을 뺀다 (확인 창을 거쳐요).</summary>
    public class ShopDeckListUI : MonoBehaviour, ILocalizedSource
    {
        [Header("번역")]
        [Tooltip("번역 표(CSV)에서 찾을 키 앞부분. 비워 두면 shop.deck. 아래 문구 칸은 원문(한국어)이고, 화면에는 번역 표의 글자가 나와요")]
        [SerializeField] string locKey = "";

        [Header("연결")]
        [SerializeField] CardRemover remover;
        [SerializeField] CardStatCalculator calculator;
        [Tooltip("카드 강화가 바뀌면 이름(+)을 다시 써요")]
        [SerializeField] CardUpgradeState cardUpgrades;
        [SerializeField] RectTransform listRoot;
        [SerializeField] ShopCardRow rowPrefab;
        [SerializeField] ShopToastUI toast;
        [SerializeField] ShopConfirmDialog confirmDialog;
        [Tooltip("덱 장수와 제거 가격 안내")]
        [SerializeField] Text summaryLabel;

        [Header("설정")]
        [Tooltip("켜면 [제거] 버튼을 보여 줘요. 끄면 덱 보기만")]
        [SerializeField] bool allowRemove = true;

        [Header("문구")]
        [Tooltip("제거 가격이 오를 때. {0} = 덱 장수, {1} = 지금 제거 가격, {2} = 최소 장수, {3} = 오르는 가격")]
        [SerializeField] string summaryFormat = "덱 {0}장 · 카드 제거 {1} G (뺄 때마다 +{3}, 최소 {2}장)";
        [Tooltip("제거 가격이 늘지 않을 때 (오르는 가격 0). {0} = 덱 장수, {1} = 제거 가격, {2} = 최소 장수")]
        [SerializeField] string fixedPriceSummaryFormat = "덱 {0}장 · 카드 제거 {1} G (최소 {2}장)";
        [Tooltip("{0} = 코스트")]
        [SerializeField] string costFormat = "코스트 {0}";
        [Tooltip("{0} = 장수")]
        [SerializeField] string countFormat = "× {0}";
        [SerializeField] string priceFormat = "{0} G";
        [SerializeField] string buttonText = "제거";
        [SerializeField] string notEnoughMoneyText = "돈이 모자라요";
        [SerializeField] string deckTooSmallText = "덱이 너무 작아요";
        [Tooltip("{0} = 카드 이름, {1} = 가격")]
        [SerializeField] string confirmFormat = "{0} 1장을 덱에서 뺄까요?\n({1} G)";
        [Tooltip("{0} = 카드 이름, {1} = 낸 돈")]
        [SerializeField] string removedFormat = "{0} 1장을 덱에서 뺐어요 (-{1} G)";

        readonly List<ShopCardRow> rows = new List<ShopCardRow>();

        void OnEnable()
        {
            Loc.Changed += Rebuild; // 언어를 바꾸면 목록 글자를 다시 써요
            if (remover != null && remover.Wallet != null) remover.Wallet.MoneyChanged += HandleMoney;
            if (remover != null && remover.Deck != null) remover.Deck.Changed += Rebuild;
            if (cardUpgrades != null) cardUpgrades.Changed += Rebuild;
            Rebuild();
        }

        void OnDisable()
        {
            Loc.Changed -= Rebuild;
            if (remover != null && remover.Wallet != null) remover.Wallet.MoneyChanged -= HandleMoney;
            if (remover != null && remover.Deck != null) remover.Deck.Changed -= Rebuild;
            if (cardUpgrades != null) cardUpgrades.Changed -= Rebuild;
        }

        void HandleMoney(int _) => Rebuild();

        void AskRemove(CardData card)
        {
            if (remover == null) return;
            var block = remover.Check(card);
            if (block != CardRemover.Block.None)
            {
                if (toast != null) toast.Show(Reason(block), ShopFeedbackKind.Fail);
                return;
            }
            int price = remover.Price;
            if (confirmDialog != null) confirmDialog.Show(F("confirm", confirmFormat, card.LocalizedName, price), () => Remove(card));
            else Remove(card);
        }

        void Remove(CardData card)
        {
            int price = remover.Price;
            if (remover.TryRemove(card))
            {
                if (toast != null) toast.Show(F("removed", removedFormat, card.LocalizedName, price), ShopFeedbackKind.Upgrade);
            }
            else if (toast != null) toast.Show(Reason(remover.Check(card)), ShopFeedbackKind.Fail);
        }

        string Reason(CardRemover.Block b) =>
            b == CardRemover.Block.NotEnoughMoney ? L("notEnoughMoney", notEnoughMoneyText) : b == CardRemover.Block.DeckTooSmall ? L("deckTooSmall", deckTooSmallText) : "";

        void Rebuild()
        {
            foreach (var r in rows) if (r != null) Destroy(r.gameObject);
            rows.Clear();
            if (remover == null || remover.Deck == null) return;
            var deck = remover.Deck;
            if (summaryLabel != null)
                summaryLabel.text = string.Format(remover.PriceStep > 0 ? L("summary", summaryFormat) : L("summaryFixed", fixedPriceSummaryFormat),
                    deck.Count, remover.Price, remover.MinDeckSize, remover.PriceStep);
            if (rowPrefab == null || listRoot == null) return;
            foreach (var card in deck.DistinctCards())
            {
                if (card == null) continue;
                var block = remover.Check(card);
                var row = Instantiate(rowPrefab, listRoot);
                row.Setup(card, calculator != null ? calculator.NameOf(card) : card.LocalizedName,
                    F("cost", costFormat, row.CostNumber(calculator != null ? calculator.Cost(card) : card.Cost, card.Cost)),
                    ShopCardBuyListUI.OneLine(calculator != null ? calculator.Describe(card) : CardText.Format(card)),
                    string.Format(countFormat, deck.CountOf(card)),
                    allowRemove ? string.Format(priceFormat, remover.Price) : "", allowRemove ? Reason(block) : "",
                    L("button", buttonText), block == CardRemover.Block.None, allowRemove ? AskRemove : (System.Action<CardData>)null);
                rows.Add(row);
            }
        }

        // ── 번역 ──
        const string LocDefault = "shop.deck";
        string K(string suffix) => Loc.Key(locKey, LocDefault, suffix);
        string L(string suffix, string original) => Loc.GetOr(K(suffix), original);
        string F(string suffix, string original, params object[] args) => Loc.FormatOr(K(suffix), original, args);

        public void CollectLocEntries(List<LocEntry> into)
        {
            into.Add(new LocEntry(K("summary"), summaryFormat));
            into.Add(new LocEntry(K("summaryFixed"), fixedPriceSummaryFormat));
            into.Add(new LocEntry(K("cost"), costFormat));
            into.Add(new LocEntry(K("button"), buttonText));
            into.Add(new LocEntry(K("notEnoughMoney"), notEnoughMoneyText));
            into.Add(new LocEntry(K("deckTooSmall"), deckTooSmallText));
            into.Add(new LocEntry(K("confirm"), confirmFormat));
            into.Add(new LocEntry(K("removed"), removedFormat));
        }
    }
}
