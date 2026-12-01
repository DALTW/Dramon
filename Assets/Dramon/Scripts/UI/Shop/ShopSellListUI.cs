using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>
    /// 재료 판매 탭: 가진 재료만 줄(ShopSellRow Prefab)로 보여 주고, 1개·모두·[재료 전부 팔기]를 처리한다.
    /// 강화 재료(비늘)는 이름 옆에 "강화 재료"를 붙인다.
    /// 희귀 재료를 모두 팔 때, [재료 전부 팔기]를 누를 때는 확인 창을 띄운다 (클리어 증표는 재료가 아니라 팔리지 않음).
    /// </summary>
    public class ShopSellListUI : MonoBehaviour, ILocalizedSource
    {
        [Header("번역")]
        [Tooltip("번역 표(CSV)에서 찾을 키 앞부분. 비워 두면 shop.sell. 아래 문구 칸은 원문(한국어)이고, 화면에는 번역 표의 글자가 나와요")]
        [SerializeField] string locKey = "";

        [Header("연결")]
        [Tooltip("재료 판매 처리")]
        [SerializeField] MaterialSeller seller;
        [Tooltip("재료를 보여 줄 순서가 들어 있는 상점 목록")]
        [SerializeField] ShopCatalog catalog;
        [Tooltip("줄이 들어갈 곳 (스크롤 Content, Vertical Layout Group)")]
        [SerializeField] RectTransform listRoot;
        [Tooltip("재료 한 줄 Prefab")]
        [SerializeField] ShopSellRow rowPrefab;
        [Tooltip("팔 재료가 없을 때 보여 줄 글")]
        [SerializeField] GameObject emptyLabel;
        [Tooltip("[재료 전부 팔기] 버튼 (팔 재료가 없으면 꺼져요). 버튼의 On Click은 SellAllMaterials")]
        [SerializeField] Button sellCommonButton;
        [Tooltip("확인 창")]
        [SerializeField] ShopConfirmDialog confirmDialog;
        [Tooltip("거래 안내 문구")]
        [SerializeField] ShopToastUI toast;
        [Tooltip("강화 재료(비늘)인지 알려 주는 곳 (비우면 표시 안 함)")]
        [SerializeField] UpgradeScalePicker scalePicker;

        [Header("희귀도 표시")]
        [SerializeField] string commonName = "흔함";
        [SerializeField] Color commonColor = new Color32(0x3B, 0x24, 0x14, 0xFF);
        [SerializeField] string uncommonName = "보통";
        [SerializeField] Color uncommonColor = new Color32(0x1F, 0x5F, 0xA8, 0xFF);
        [SerializeField] string rareName = "희귀";
        [SerializeField] Color rareColor = new Color32(0x8A, 0x2B, 0xB8, 0xFF);

        [Header("강화 재료 표시")]
        [Tooltip("강화 재료(비늘) 이름 뒤에 붙는 표시 (실수로 다 팔지 않게). 리치 텍스트 가능")]
        [SerializeField] string upgradeMaterialTag = " <size=9><color=#1E7A1E>강화 재료</color></size>";

        [Header("버튼 색")]
        [Tooltip("누를 수 있을 때 [재료 전부 팔기] 버튼 색")]
        [SerializeField] Color enabledButtonColor = Color.white;
        [Tooltip("팔 재료가 없을 때 버튼 색")]
        [SerializeField] Color disabledButtonColor = new Color(0.55f, 0.52f, 0.48f, 1f);

        [Header("확인 창")]
        [Tooltip("켜면 희귀 재료를 [모두 팔기]할 때 한 번 더 물어봐요")]
        [SerializeField] bool confirmRareSellAll = true;
        [Tooltip("확인 문구. {0} = 재료 이름, {1} = 개수")]
        [SerializeField] string confirmRareFormat = "희귀 재료 {0} {1}개를 정말 팔까요?";

        [Header("[재료 전부 팔기] 확인 창")]
        [Tooltip("확인 문구. {0} = 등급별 개수 (\"비늘 12개 · 고급 3개 · 희귀 2개\"), {1} = 받을 골드 합계")]
        [TextArea(2, 3)]
        [SerializeField] string confirmSellAllFormat = "{0}\n총 {1}골드에 모두 팔까요?";
        [Tooltip("등급별 개수 한 칸. {0} = 등급 이름, {1} = 개수")]
        [SerializeField] string sellAllCountFormat = "{0} {1}개";
        [Tooltip("등급별 개수 사이")]
        [SerializeField] string sellAllSeparator = " · ";
        [Tooltip("확인 창의 등급 이름 (흔함·보통·희귀 순서)")]
        [SerializeField] string[] sellAllRarityNames = { "비늘", "고급", "희귀" };
        [Tooltip("이 등급 재료가 섞여 있으면 아래 경고를 한 줄 더해요 (비늘 = 카드 강화, 희귀 = 에너지 강화)")]
        [SerializeField] MaterialRarity[] warnRarities = { MaterialRarity.Common, MaterialRarity.Rare };
        [Tooltip("강화 재료가 섞여 있을 때 경고 줄 (리치 텍스트 가능)")]
        [SerializeField] string upgradeMaterialWarning = "<color=#B02020>강화에 쓰는 재료도 함께 팔려요</color>";
        [Tooltip("확인 창 버튼 글자")]
        [SerializeField] string sellAllYesText = "판다";
        [SerializeField] string sellAllNoText = "취소";

        [Header("안내 문구")]
        [Tooltip("{0} = 재료 이름, {1} = 개수, {2} = 받은 돈")]
        [SerializeField] string soldFormat = "{0} {1}개를 {2} G에 팔았어요";
        [Tooltip("{0} = 판 개수, {1} = 받은 돈")]
        [SerializeField] string soldCommonFormat = "흔함 재료 {0}개를 {1} G에 팔았어요";
        [Tooltip("[재료 전부 팔기] 뒤. {0} = 판 개수, {1} = 받은 돈")]
        [SerializeField] string soldAllFormat = "재료 {0}개를 {1} G에 팔았어요";

        readonly List<ShopSellRow> rows = new List<ShopSellRow>();

        PlayerInventory Inventory => seller != null ? seller.Inventory : null;

        void OnEnable()
        {
            Loc.Changed += Rebuild; // 언어를 바꾸면 목록 글자를 다시 써요
            if (Inventory != null) Inventory.Changed += Rebuild;
            Rebuild();
        }

        void OnDisable()
        {
            Loc.Changed -= Rebuild;
            if (Inventory != null) Inventory.Changed -= Rebuild;
        }

        /// <summary>
        /// [재료 전부 팔기] 버튼: 가진 재료를 등급 상관없이 모두 팔기 전에 확인 창
        /// "비늘 12개 · 고급 3개 · 희귀 2개 / 총 640골드에 모두 팔까요?" (+ 강화 재료 경고) [판다] [취소]
        /// </summary>
        public void SellAllMaterials()
        {
            if (seller == null || Inventory == null) return;
            var counts = new int[3];
            int money = 0;
            bool warn = false;
            foreach (var pair in Inventory.Counts)
            {
                if (pair.Key == null || pair.Value <= 0) continue;
                counts[(int)pair.Key.Rarity] += pair.Value;
                money += pair.Key.SellPrice * pair.Value;
                if (warnRarities != null && System.Array.IndexOf(warnRarities, pair.Key.Rarity) >= 0) warn = true;
            }
            var parts = new List<string>();
            for (int r = 0; r < counts.Length; r++)
                if (counts[r] > 0) parts.Add(F("allCount", sellAllCountFormat, RarityLabel(r), counts[r]));
            if (parts.Count == 0) return;

            string message = F("confirmAll", confirmSellAllFormat, string.Join(sellAllSeparator, parts), money);
            if (warn && !string.IsNullOrEmpty(L("upgradeWarning", upgradeMaterialWarning))) message += "\n" + L("upgradeWarning", upgradeMaterialWarning);
            if (confirmDialog != null) confirmDialog.Show(message, DoSellAll, L("allYes", sellAllYesText), L("allNo", sellAllNoText));
            else DoSellAll();
        }

        void DoSellAll()
        {
            if (seller == null) return;
            var (count, money) = seller.SellAllMaterials();
            if (count > 0 && toast != null) toast.Show(F("soldAll", soldAllFormat, count, money), ShopFeedbackKind.Sell);
        }

        string RarityLabel(int r) => L("allRarity." + (MaterialRarity)r,
            sellAllRarityNames != null && r < sellAllRarityNames.Length ? sellAllRarityNames[r] : ((MaterialRarity)r).ToString());

        /// <summary>(예전) 흔함 재료만 모두 팔기. v5부터 버튼은 SellAllMaterials를 써요</summary>
        public void SellAllCommon()
        {
            if (seller == null) return;
            var (count, money) = seller.SellAllOfRarity(MaterialRarity.Common);
            if (count > 0 && toast != null) toast.Show(F("soldCommon", soldCommonFormat, count, money), ShopFeedbackKind.Sell);
        }

        void SellOne(MaterialData material) => Sell(material, 1);

        void SellAll(MaterialData material)
        {
            if (Inventory == null || material == null) return;
            int count = Inventory.GetCount(material);
            if (confirmRareSellAll && material.Rarity == MaterialRarity.Rare && confirmDialog != null)
                confirmDialog.Show(F("confirmRare", confirmRareFormat, material.LocalizedName, count), () => Sell(material, Inventory.GetCount(material)));
            else
                Sell(material, count);
        }

        void Sell(MaterialData material, int count)
        {
            if (seller == null || Inventory == null || material == null) return;
            int before = Inventory.GetCount(material);
            int money = seller.Sell(material, count);
            int sold = before - Inventory.GetCount(material);
            if (sold > 0 && toast != null) toast.Show(F("sold", soldFormat, material.LocalizedName, sold, money), ShopFeedbackKind.Sell);
        }

        void Rebuild()
        {
            foreach (var row in rows) if (row != null) Destroy(row.gameObject);
            rows.Clear();

            var materials = Ordered();
            if (rowPrefab != null && listRoot != null)
            {
                foreach (var m in materials)
                {
                    var row = Instantiate(rowPrefab, listRoot);
                    string tag = scalePicker != null && scalePicker.IsScale(m) ? L("upgradeTag", upgradeMaterialTag) : "";
                    row.Setup(m, Inventory.GetCount(m), RarityName(m.Rarity), RarityColor(m.Rarity), SellOne, SellAll, tag);
                    rows.Add(row);
                }
            }
            if (emptyLabel != null) emptyLabel.SetActive(materials.Count == 0);
            if (sellCommonButton != null)
            {
                bool any = materials.Count > 0;
                sellCommonButton.interactable = any;
                if (sellCommonButton.image != null) sellCommonButton.image.color = any ? enabledButtonColor : disabledButtonColor;
            }
        }

        /// <summary>가진 재료를 상점 목록 순서대로</summary>
        List<MaterialData> Ordered()
        {
            var result = new List<MaterialData>();
            var inv = Inventory;
            if (inv == null) return result;
            if (catalog != null)
                foreach (var m in catalog.MaterialOrder)
                    if (m != null && inv.GetCount(m) > 0 && !result.Contains(m)) result.Add(m);
            foreach (var pair in inv.Counts)
                if (pair.Key != null && pair.Value > 0 && !result.Contains(pair.Key)) result.Add(pair.Key);
            return result;
        }

        string RarityName(MaterialRarity r) => r == MaterialRarity.Rare ? L("rarity.rare", rareName) : r == MaterialRarity.Uncommon ? L("rarity.uncommon", uncommonName) : L("rarity.common", commonName);
        Color RarityColor(MaterialRarity r) => r == MaterialRarity.Rare ? rareColor : r == MaterialRarity.Uncommon ? uncommonColor : commonColor;

        // ── 번역 ──
        const string LocDefault = "shop.sell";
        string K(string suffix) => Loc.Key(locKey, LocDefault, suffix);
        string L(string suffix, string original) => Loc.GetOr(K(suffix), original);
        string F(string suffix, string original, params object[] args) => Loc.FormatOr(K(suffix), original, args);

        public void CollectLocEntries(List<LocEntry> into)
        {
            into.Add(new LocEntry(K("rarity.common"), commonName));
            into.Add(new LocEntry(K("rarity.uncommon"), uncommonName));
            into.Add(new LocEntry(K("rarity.rare"), rareName));
            into.Add(new LocEntry(K("upgradeTag"), upgradeMaterialTag));
            into.Add(new LocEntry(K("confirmRare"), confirmRareFormat));
            into.Add(new LocEntry(K("confirmAll"), confirmSellAllFormat));
            into.Add(new LocEntry(K("allCount"), sellAllCountFormat));
            into.Add(new LocEntry(K("upgradeWarning"), upgradeMaterialWarning));
            into.Add(new LocEntry(K("allYes"), sellAllYesText));
            into.Add(new LocEntry(K("allNo"), sellAllNoText));
            into.Add(new LocEntry(K("sold"), soldFormat));
            into.Add(new LocEntry(K("soldCommon"), soldCommonFormat));
            into.Add(new LocEntry(K("soldAll"), soldAllFormat));
            for (int i = 0; sellAllRarityNames != null && i < sellAllRarityNames.Length && i < 3; i++)
                into.Add(new LocEntry(K("allRarity." + (MaterialRarity)i), sellAllRarityNames[i]));
        }
    }
}
