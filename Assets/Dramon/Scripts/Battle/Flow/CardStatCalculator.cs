using System.Collections.Generic;
using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 카드의 최종 수치: 카드 강화 → 능력 강화(검 단련·공격력·방패 보강) → 공포(공격 −25%, 내림) / 젖음(방어 −50%).
    /// 공격 피해 계산은 AttackDamageMath 한 곳에서 해요 (실제 피해·손패 설명·검증 계산표가 같은 함수).
    /// 드래곤 방어는 때리는 순간에 CardEffectResolver가 뺀다.
    /// </summary>
    public class CardStatCalculator : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("카드 종류 강화 상태")]
        [SerializeField] CardUpgradeState cardUpgrades;
        [Tooltip("능력 강화 (검 단련·공격력 증가·방패 보강 — 지금 상점에서는 팔지 않지만 값이 있으면 반영)")]
        [SerializeField] PlayerUpgrades playerUpgrades;
        [Tooltip("플레이어 상태 효과 (공포·젖음)")]
        [SerializeField] StatusEffects playerStatus;

        [Header("상태 효과 비율")]
        [Tooltip("공포일 때 내 공격 피해 배율 (0.75 = −25%, 내림)")]
        [Range(0f, 1f)] [SerializeField] float fearDamageMultiplier = 0.75f;
        [Tooltip("젖음일 때 얻는 방어 배율 (0.5 = −50%, 내림)")]
        [Range(0f, 1f)] [SerializeField] float drenchedBlockMultiplier = 0.5f;

        [Header("카드 이름")]
        [Tooltip("강화한 카드 이름 형식 (상점 목록). {0} = 카드 이름, {1} = 강화 단계")]
        [SerializeField] string levelNameFormat = "{0} +{1}";

        /// <summary>카드 종류의 강화 단계 (0 = 강화 전)</summary>
        public int Level(CardData card) => cardUpgrades != null ? cardUpgrades.GetLevel(card) : 0;

        public bool IsUpgraded(CardData card) => Level(card) > 0;

        public int Cost(CardData card) => card != null ? card.CostFor(Level(card)) : 0;

        /// <summary>강화만 반영한 효과 (상태 효과 전)</summary>
        public CardEffect BaseEffect(CardData card, int i) => card.EffectFor(i, Level(card));

        /// <summary>단계를 붙인 카드 이름 ("검 베기 +3", 강화 전이면 이름만)</summary>
        public string NameOf(CardData card) => NameAt(card, Level(card));

        /// <summary>level 단계일 때의 카드 이름</summary>
        public string NameAt(CardData card, int level) =>
            card == null ? "" : level > 0 ? string.Format(levelNameFormat, card.LocalizedName, level) : card.LocalizedName;

        /// <summary>지금 공포가 걸려 있어 공격 피해가 줄어드는지</summary>
        public bool FearActive => playerStatus != null && playerStatus.Has(StatusType.Fear);

        /// <summary>공포일 때 공격 피해 배율 (검증 계산표가 씀)</summary>
        public float FearDamageMultiplier => fearDamageMultiplier;

        /// <summary>능력 강화로 더해지는 공격 피해 (검 카드는 검 단련도, 모든 공격은 공격력 증가)</summary>
        public int UpgradeAttackBonus(CardData card)
        {
            if (playerUpgrades == null) return 0;
            int v = playerUpgrades.GetBonus(UpgradeStat.AttackPower);
            if (card != null && card.HasTag(CardTag.Sword)) v += playerUpgrades.GetBonus(UpgradeStat.SwordAttack);
            return v;
        }

        /// <summary>지금 상황(공포·능력 강화)으로 만든 공격 계산 조건. sour = 드래곤 산미</summary>
        public AttackDamageMath.Context AttackContext(CardData card, int sour, bool addSourToScaled = false) =>
            new AttackDamageMath.Context
            {
                sour = Mathf.Max(0, sour),
                fear = FearActive,
                fearMultiplier = fearDamageMultiplier,
                upgradeBonus = UpgradeAttackBonus(card),
                addSourToScaled = addSourToScaled,
            };

        /// <summary>공격 피해 한 번: 카드 피해 + 강화까지 (공포·산미·드래곤 방어 전)</summary>
        public int AttackBeforeStatus(CardData card, int raw) => raw + UpgradeAttackBonus(card);

        /// <summary>공격 피해 한 번의 최종 값 (산미·드래곤 방어 전)</summary>
        public int AttackDamage(CardData card, int raw) => AttackDamageMath.Normal(raw, 0, AttackContext(card, 0)).afterFear;

        /// <summary>얻는 방어의 최종 값</summary>
        public int Block(int raw)
        {
            int v = raw;
            if (playerUpgrades != null) v += playerUpgrades.GetBonus(UpgradeStat.ShieldDefense);
            if (playerStatus != null && playerStatus.Has(StatusType.Drenched)) v = Mathf.FloorToInt(v * drenchedBlockMultiplier);
            return Mathf.Max(0, v);
        }

        /// <summary>카드 설명에 넣을 효과별 최종 수치</summary>
        public List<int> DisplayValues(CardData card) => DisplayValues(card, Level(card));

        /// <summary>level 단계로 계산한 효과별 최종 수치 (상점 강화 미리보기용)</summary>
        public List<int> DisplayValues(CardData card, int level) => NumbersAt(card, level).values;

        /// <summary>level 단계로 계산한 효과별 최종 수치·횟수·추가 수치</summary>
        public CardText.Numbers NumbersAt(CardData card, int level)
        {
            var n = new CardText.Numbers();
            if (card == null) return n;
            for (int i = 0; i < card.Effects.Count; i++)
            {
                var e = card.EffectFor(i, level);
                switch (e.type)
                {
                    case CardEffectType.Damage:
                    case CardEffectType.MultiDamage:
                        n.values.Add(AttackDamage(card, e.value));
                        break;
                    case CardEffectType.Block:
                        n.values.Add(e.value > 0 ? Block(e.value) : 0); // 0 = 아직 강화로 열리지 않은 방어 (설명 줄도 숨김)
                        break;
                    default:
                        n.values.Add(e.value);
                        break;
                }
                n.counts.Add(e.count);
                n.bonuses.Add(e.bonus);
            }
            return n;
        }

        /// <summary>카드 설명 (최종 수치, 바뀐 숫자는 초록색)</summary>
        public string Describe(CardData card) => DescribeAt(card, Level(card));

        /// <summary>
        /// 결투 중 손패 카드 설명: 드래곤에게 산미가 있으면 피해 숫자를 실제로 들어갈 값(AttackDamageMath)으로 바꾸고 그 숫자는 sourColor로.
        /// 보통 공격은 + 산미, 산미 보너스(드래곤 슬레이어)는 공포를 거친 뒤 늘어나는 양, 산미 비례 피해(레몬 폭발)는 배수 문구 그대로.
        /// 산미가 없으면 Describe와 같아요.
        /// </summary>
        public string DescribeInBattle(CardData card, int sour, string sourColor)
        {
            if (card == null) return "";
            if (sour <= 0) return Describe(card);
            int level = Level(card);
            var numbers = NumbersAt(card, level);
            var finals = numbers.values;
            var highlight = new List<bool>();
            var effects = new List<CardEffect>();
            for (int i = 0; i < card.Effects.Count; i++) effects.Add(card.EffectFor(i, level));
            var ctx = AttackContext(card, sour);
            int slayer = AttackDamageMath.SlayerBonus(effects, sour);
            int target = AttackDamageMath.SlayerTarget(effects);
            for (int i = 0; i < effects.Count && i < finals.Count; i++)
            {
                var e = effects[i];
                bool mark = false;
                switch (e.type)
                {
                    case CardEffectType.Damage:
                    case CardEffectType.MultiDamage:
                        finals[i] = AttackDamageMath.Normal(e.value, 0, ctx).total; // 한 번 때릴 때: 공포 → + 산미
                        mark = true;
                        break;
                    case CardEffectType.BonusDamageIfSour:
                        // 보너스는 첫 피해에 더해진 뒤 공포가 함께 적용 → 실제로 늘어나는 만큼
                        finals[i] = target >= 0 ? AttackDamageMath.Normal(effects[target].value, slayer, ctx).slayerAfterFear : 0;
                        mark = true;
                        break;
                }
                highlight.Add(mark);
            }
            return CardText.Format(card, finals, numbers.counts, highlight: highlight, highlightColor: sourColor, finalBonuses: numbers.bonuses);
        }

        /// <summary>level 단계로 만든 카드 설명 (카드 기본값보다 커진 숫자는 초록색)</summary>
        public string DescribeAt(CardData card, int level)
        {
            if (card == null) return "";
            var n = NumbersAt(card, level);
            return CardText.Format(card, n.values, n.counts, finalBonuses: n.bonuses);
        }

        /// <summary>
        /// 상점 강화 탭: level 단계에서 한 단계 올렸을 때의 설명. 지금 단계보다 바뀌는 숫자만 초록색,
        /// changedFormat("{0}→{1}")이 있으면 "지금→다음"으로.
        /// </summary>
        public string DescribeNextLevel(CardData card, int level, string changedFormat = null)
        {
            if (card == null) return "";
            var now = NumbersAt(card, level);
            var next = NumbersAt(card, level + 1);
            return CardText.Format(card, next.values, next.counts, next.bonuses, now, changedFormat: changedFormat);
        }
    }
}
