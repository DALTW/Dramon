using System.Collections.Generic;
using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 카드 한 종류: 이름·종류·코스트·그림·설명·태그·효과 목록·소멸·검사 동작·상점 가격.
    /// 설명의 {0}, {1} … 은 효과 목록의 그 번호 수치, {0x}는 횟수로 바뀌어요 (강화가 반영된 최종 값).
    /// 줄 앞에 {?1}을 붙이면 효과 1의 수치가 0보다 클 때만 그 줄을 보여 줘요 (강화로 새로 생긴 줄은 초록색).
    /// {0b}·{?0b}는 효과 0의 추가 수치 (레몬 폭발의 + 추가 피해).
    /// </summary>
    [CreateAssetMenu(fileName = "CardData", menuName = "Dramon/Card Data")]
    public class CardData : ScriptableObject, ILocalizedSource
    {
        [Header("번역")]
        [Tooltip("번역 표에서 찾을 키 앞부분. 비워 두면 에셋 이름을 사용 (Card_SmokeRoll → card.SmokeRoll: .name · .desc)")]
        [SerializeField] string locKey = "";

        [Header("표시 (이름·설명은 원문 · 키가 없을 때 표시용, 실제 글자는 번역 표)")]
        [SerializeField] string displayName = "카드";
        [Tooltip("카드 종류 (틀 색이 정해져요)")]
        [SerializeField] CardType type = CardType.Attack;
        [Tooltip("사용에 드는 레몬 에너지")]
        [Min(0)]
        [SerializeField] int cost = 1;
        [Tooltip("틀 + 그림이 합쳐진 완성 카드 (있으면 이것을 써요)")]
        [SerializeField] Sprite composedImage;
        [Tooltip("카드 그림 (완성 카드가 없을 때 틀 안에 넣어요)")]
        [SerializeField] Sprite art;
        [Tooltip("설명. {0}·{1} = 효과 목록 번호의 수치, {0x} = 그 효과의 횟수, {0b} = 추가 수치, 줄 앞 {?1}·{?0b} = 그 값이 0보다 클 때만 그 줄을 보여 줌")]
        [TextArea(2, 6)]
        [SerializeField] string description = "피해 {0}";
        [Tooltip("0보다 크면 이 카드 설명만 이 글자 크기로 (0 = 카드 기본). 설명이 칸을 넘칠 때만 써요")]
        [Min(0)]
        [SerializeField] int descriptionFontSize;
        [Tooltip("0보다 크면 이 카드 설명만 이 줄 간격으로 (0 = 카드 기본)")]
        [Min(0f)]
        [SerializeField] float descriptionLineSpacing;
        [Tooltip("켜면 에너지가 모자라 낼 수 없을 때 손패에서 마우스를 올리면 \"에너지 N 필요\" 설명 창을 띄워요 (흐리게 표시는 이 칸과 상관없이 항상)")]
        [SerializeField] bool showEnergyShortTooltip = true;

        [Header("효과")]
        [Tooltip("검·레몬 태그 (검 단련 강화는 검 태그 카드에만)")]
        [SerializeField] CardTag tags = CardTag.None;
        [Tooltip("위에서부터 차례로 적용돼요")]
        [SerializeField] List<CardEffect> effects = new List<CardEffect>();
        [Tooltip("켜면 사용 후 이번 결투에서 제외 (소멸)")]
        [SerializeField] bool exhaust;

        [Header("검사 동작")]
        [SerializeField] HeroCardAction heroAction = HeroCardAction.Slash;
        [Tooltip("동작 반복 횟수 (연속 베기 = 2)")]
        [Min(1)]
        [SerializeField] int heroActionRepeat = 1;

        [Header("카드 강화 (카드 종류 단위: +1, +2, +3 …)")]
        [Tooltip("켜면 상점에서 이 카드를 강화할 수 있어요")]
        [SerializeField] bool upgradable = true;
        [Tooltip("최대 강화 단계 (0 = 제한 없음). 동전 = 1 (+1에서 더 강화되지 않음)")]
        [Min(0)]
        [SerializeField] int maxUpgradeLevel;
        [Tooltip("+1 골드 (시작 금액). +2부터는 강화 비용 규칙(UpgradeCostRules)의 단계당 증가량만큼 더해져요 (+2 = 시작 + 10 …). 비늘은 따로 들어요")]
        [Min(0)]
        [SerializeField] int upgradePrice = 100;
        [Tooltip("강화 방식\n· 예전 방식: +1은 아래 '+1 강화 값', +2부터 단계당 증가량\n· +1부터 수치 증가: 코스트 그대로, 단계당 증가량이 +1부터\n· +1은 코스트 −1: +1에서 코스트만 줄고, 수치는 +2부터")]
        [SerializeField] CardUpgradeStyle upgradeStyle = CardUpgradeStyle.Legacy;
        [Tooltip("'+1은 코스트 −1' 방식에서 +1 때 줄어드는 코스트 (한 번뿐, 0 아래로는 안 내려감)")]
        [Min(0)]
        [SerializeField] int upgradeCostReduction = 1;
        [Tooltip("(예전 방식일 때만) +1 이상일 때 코스트 (-1 = 그대로)")]
        [Min(-1)]
        [SerializeField] int upgradedCost = -1;
        [Tooltip("(예전 방식일 때만) +1 효과 수치. 위 효과 목록과 같은 순서로 수치·횟수·추가 수치만 바꿔 넣어요 (비우면 그대로)")]
        [SerializeField] List<CardEffect> upgradedEffects = new List<CardEffect>();
        [Tooltip("단계당 증가량: 강화 단계마다 더해지는 양 (효과 번호·항목·양·몇 단계마다·처음 오르는 단계)")]
        [SerializeField] List<CardLevelGrowth> levelGrowth = new List<CardLevelGrowth>();

        [Header("상점")]
        [Tooltip("상점 가격 (0 = 상점에서 팔지 않음)")]
        [Min(0)]
        [SerializeField] int shopPrice;
        [Tooltip("덱에 가질 수 있는 최대 장수 (상점 구매 기준, 0 = 제한 없음)")]
        [Min(0)]
        [SerializeField] int maxOwned = 3;

        [Header("임시 에셋 표시")]
        [Tooltip("그림을 임시로 다른 카드 그림으로 채웠으면 여기에 적어 둬요 (비어 있으면 정식 그림)")]
        [SerializeField] string tempAssetNote = "";

        /// <summary>원문(한국어) 이름. 화면에는 LocalizedName을 써요</summary>
        public string DisplayName => displayName;
        /// <summary>번역 키 앞부분 (card.SmokeRoll 등)</summary>
        public string LocKey => Loc.AssetKey("card", this, locKey);
        /// <summary>지금 언어의 카드 이름</summary>
        public string LocalizedName => Loc.GetOr(LocKey + ".name", displayName);
        /// <summary>지금 언어의 설명 원본 ({0}·{?1} 자리는 CardText가 채워요)</summary>
        public string LocalizedDescription => Loc.GetOr(LocKey + ".desc", description);
        public CardType Type => type;
        public int Cost => cost;
        public Sprite ComposedImage => composedImage;
        public Sprite Art => art;
        /// <summary>원문(한국어) 설명. 화면에는 LocalizedDescription을 써요</summary>
        public string Description => description;
        /// <summary>이 카드만 쓰는 설명 글자 크기 (0 = 카드 기본)</summary>
        public int DescriptionFontSize => descriptionFontSize;
        /// <summary>이 카드만 쓰는 설명 줄 간격 (0 = 카드 기본)</summary>
        public float DescriptionLineSpacing => descriptionLineSpacing;
        /// <summary>에너지가 모자랄 때 "에너지 N 필요" 설명 창을 띄울지</summary>
        public bool ShowEnergyShortTooltip => showEnergyShortTooltip;
        public CardTag Tags => tags;
        public IReadOnlyList<CardEffect> Effects => effects;
        public bool Exhaust => exhaust;
        public HeroCardAction HeroAction => heroAction;
        public int HeroActionRepeat => heroActionRepeat;
        public int ShopPrice => shopPrice;
        public int MaxOwned => maxOwned;
        public bool HasTag(CardTag tag) => (tags & tag) != 0;
        public bool Upgradable => upgradable;
        /// <summary>최대 강화 단계 (0 = 제한 없음)</summary>
        public int MaxUpgradeLevel => maxUpgradeLevel;
        /// <summary>level 단계가 최대 강화 단계인지</summary>
        public bool IsMaxLevel(int level) => maxUpgradeLevel > 0 && level >= maxUpgradeLevel;
        public int UpgradePrice => upgradePrice;
        public string TempAssetNote => tempAssetNote;

        /// <summary>단계당 증가량 목록</summary>
        public IReadOnlyList<CardLevelGrowth> LevelGrowth => levelGrowth;
        /// <summary>강화 방식</summary>
        public CardUpgradeStyle UpgradeStyle => upgradeStyle;

        /// <summary>level 단계(0 = 강화 전)의 코스트</summary>
        public int CostFor(int level)
        {
            if (level <= 0) return cost;
            switch (upgradeStyle)
            {
                case CardUpgradeStyle.CostDownFirst: return Mathf.Max(0, cost - upgradeCostReduction);
                case CardUpgradeStyle.GrowFromFirst: return cost;
                default: return upgradedCost >= 0 ? upgradedCost : cost;
            }
        }

        /// <summary>강화 여부에 따른 코스트 (+1 기준)</summary>
        public int CostFor(bool upgraded) => CostFor(upgraded ? 1 : 0);

        /// <summary>
        /// level 단계(0 = 강화 전)의 효과 i. 예전 방식은 +1 강화 값 위에 +2부터 단계당 증가량,
        /// 다른 방식은 기본 효과 위에 단계당 증가량 (+1부터 / 코스트 −1 방식은 +2부터).
        /// </summary>
        public CardEffect EffectFor(int i, int level)
        {
            var e = effects[i];
            if (level <= 0) return e;
            int value = e.value, count = e.count, bonus = e.bonus;
            bool legacy = upgradeStyle == CardUpgradeStyle.Legacy;
            if (legacy && upgradedEffects != null && i < upgradedEffects.Count && upgradedEffects[i] != null)
            {
                var u = upgradedEffects[i];
                value = u.value;
                count = u.count;
                bonus = u.bonus;
            }
            if (levelGrowth != null)
            {
                foreach (var g in levelGrowth)
                {
                    if (g == null || g.effectIndex != i) continue;
                    int autoFirst = legacy ? 1 + Mathf.Max(1, g.everyLevels)
                        : upgradeStyle == CardUpgradeStyle.CostDownFirst ? 2 : 1;
                    int add = g.amount * g.StepsAt(level, autoFirst);
                    if (g.target == CardGrowthTarget.Count) count += add;
                    else if (g.target == CardGrowthTarget.Bonus) bonus += add;
                    else value += add;
                }
            }
            return new CardEffect(e.type, value, Mathf.Max(1, count), bonus);
        }

        /// <summary>강화 여부에 따른 효과 i (+1 기준)</summary>
        public CardEffect EffectFor(int i, bool upgraded) => EffectFor(i, upgraded ? 1 : 0);

        public void CollectLocEntries(List<LocEntry> into)
        {
            into.Add(new LocEntry(LocKey + ".name", displayName));
            into.Add(new LocEntry(LocKey + ".desc", description));
        }

        /// <summary>targetLevel 단계로 올릴 때의 골드: +1 = 시작 금액, 그 뒤로 단계마다 stepPerLevel씩</summary>
        public int UpgradeGoldFor(int targetLevel, int stepPerLevel) =>
            upgradePrice + Mathf.Max(0, stepPerLevel) * Mathf.Max(0, targetLevel - 1);
    }
}
