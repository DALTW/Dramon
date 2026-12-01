using System.Collections.Generic;
using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 카드 효과 처리. 공격 피해는 AttackDamageMath로 계산: (카드 피해 + 강화 + 산미 보너스) → 공포 −25%(내림) → + 산미 → 드래곤 방어로 먼저 막음 (연타는 한 번마다).
    /// 산미 비례 피해(레몬 폭발)는 산미 × 배수 (+ 추가 피해)만 들어가요. 산미는 카드를 내기 시작할 때 값 (이번 카드가 준 산미는 이번 피해에 안 들어감).
    /// 효과마다 결투 기록에 한 줄씩 남긴다 ("검 베기! 6 + 산미 3 = 9 피해 (방어 4 막힘, 5 들어감)").
    /// </summary>
    public class CardEffectResolver : MonoBehaviour, ILocalizedSource
    {
        [Header("번역")]
        [Tooltip("번역 표(CSV)에서 찾을 키 앞부분. 비워 두면 log.card. 아래 문구 칸은 원문(한국어)이고, 화면에는 번역 표의 글자가 나와요")]
        [SerializeField] string locKey = "";

        /// <summary>카드 한 장을 쓴 결과 (메시지용)</summary>
        public struct Result
        {
            public int damage;   // 드래곤 체력에 들어간 피해 합
            public int blocked;  // 드래곤 방어가 막은 양
            public int hits;     // 때린 횟수
            public int block;    // 얻은 방어
            public int drawn;    // 뽑은 장수
            public int energy;   // 얻은 에너지 (동전)
            public int sour;     // 준 산미
            public int healed;   // 회복한 체력
            public int reflect;  // 얻은 반사
            public bool negate;  // 다음 공격 무효
            public bool aura;    // 지속 효과 시작
        }

        [Header("연결")]
        [SerializeField] PlayerBattleStats player;
        [SerializeField] DragonBattleStats dragon;
        [Tooltip("카드 뽑기·지속 효과에 씀")]
        [SerializeField] PlayerTurn playerTurn;
        [Tooltip("강화·상태가 반영된 최종 수치")]
        [SerializeField] CardStatCalculator calculator;
        [Tooltip("드래곤 상태 효과 (산미)")]
        [SerializeField] StatusEffects dragonStatus;
        [Tooltip("떠오르는 숫자")]
        [SerializeField] FloatingNumberUI floating;
        [Tooltip("드래곤 피격 모션")]
        [SerializeField] BattleMotionLink motions;
        [Tooltip("결투 기록 (로그 창·메시지 창이 같이 씀)")]
        [SerializeField] BattleLog battleLog;

        [Header("피해 규칙")]
        [Tooltip("켜면 산미 비례 피해(레몬 폭발)에도 때릴 때마다 +산미를 더해요. 끄면 산미 × 배수 (+ 추가 피해)만 들어가요 (기본: 끔)")]
        [SerializeField] bool addSourToScaledDamage = false;

        [Header("기록 문구 — 피해 계산")]
        [Tooltip("연타에서 몇 번째인지 (계산 앞에 붙음). {0} = 몇 번째, {1} = 모두 몇 번")]
        [SerializeField] string hitIndexFormat = "[{0}/{1}] ";
        [Tooltip("공포로 줄어든 부분. {0} = 줄어든 뒤 피해")]
        [SerializeField] string fearPart = " → 공포 {0}";
        [Tooltip("산미로 늘어난 부분. {0} = 산미 수")]
        [SerializeField] string sourPart = " + 산미 {0}";
        [Tooltip("산미가 더해졌을 때의 합계. {0} = 최종 피해")]
        [SerializeField] string totalPart = " = {0} 피해";
        [Tooltip("산미가 없을 때 끝말")]
        [SerializeField] string damageWord = " 피해";
        [Tooltip("드래곤 방어에 막혔을 때. {0} = 막힌 양, {1} = 들어간 피해")]
        [SerializeField] string blockedPart = " (방어 {0} 막힘, {1} 들어감)";
        [Tooltip("산미 비례 피해(레몬 폭발)의 계산 앞부분. {0} = 드래곤 산미, {1} = 배수")]
        [SerializeField] string sourScaledFormat = "산미 {0} × {1}";
        [Tooltip("산미 비례 피해의 추가 피해 (강화로 생김). {0} = 추가 피해")]
        [SerializeField] string scaledBonusPart = " + 추가 피해 {0}";
        [Tooltip("능력 강화(검 단련·공격력 증가)로 더한 피해. {0} = 더한 양")]
        [SerializeField] string upgradePart = " + 강화 {0}";
        [Tooltip("산미가 있을 때 더한 피해 (드래곤 슬레이어). {0} = 보너스")]
        [SerializeField] string slayerPart = " + 보너스 {0}";
        [Tooltip("여러 값을 더한 뒤 공포를 적용할 때 공포 앞의 합계. {0} = 공포 전 합계")]
        [SerializeField] string subtotalPart = " = {0}";

        [Header("기록 문구 — 그 밖의 효과 ({0} = 수치)")]
        [SerializeField] string blockFormat = "방어 {0}";
        [SerializeField] string healFormat = "체력 {0} 회복";
        [SerializeField] string energyFormat = "에너지 +{0}";
        [SerializeField] string reflectFormat = "이번 드래곤 턴에 공격받으면 {0} 반사";
        [SerializeField] string negateFormat = "다음 드래곤 공격 피해 1번 무효";
        [SerializeField] string auraFormat = "내 턴 시작마다 드래곤에게 산미 {0}";

        [Header("떠오르는 숫자")]
        [Tooltip("켜면 산미로 늘어난 피해를 최종 피해 숫자 옆에 작은 레몬색으로 보여 줘요 (검 베기 \"+3\", 드래곤 슬레이어 \"+10 +3\", 레몬 폭발은 없음)")]
        [SerializeField] bool showSourBonus = true;

        CardData current;
        bool headWritten;

        public Result Apply(CardData card)
        {
            var r = new Result();
            if (card == null) return r;
            current = card;
            headWritten = false;

            // 공격 계산 조건: 산미는 카드를 내기 시작할 때 값 (이번 카드가 준 산미는 이번 카드 피해에 안 들어감)
            var effects = new List<CardEffect>();
            for (int i = 0; i < card.Effects.Count; i++) effects.Add(Effect(card, i));
            var ctx = calculator != null ? calculator.AttackContext(card, Sour, addSourToScaledDamage)
                : new AttackDamageMath.Context { sour = Sour, fearMultiplier = 1f, addSourToScaled = addSourToScaledDamage };
            // 산미가 있으면 더해지는 피해 (드래곤 슬레이어) → 첫 피해 효과에 더함
            int slayer = AttackDamageMath.SlayerBonus(effects, ctx.sour);
            int slayerTarget = AttackDamageMath.SlayerTarget(effects);

            for (int i = 0; i < effects.Count; i++)
            {
                if (dragon != null && dragon.IsDead) break;
                var e = effects[i];
                // 수치 0인 방어·카드 뽑기는 아직 강화로 열리지 않은 효과 (연막 구르기 등) → 건너뜀
                if (e.value <= 0 && (e.type == CardEffectType.Block || e.type == CardEffectType.Draw)) continue;
                switch (e.type)
                {
                    case CardEffectType.Damage:
                        Hit(AttackDamageMath.Normal(e.value, i == slayerTarget ? slayer : 0, ctx), ref r, 0, 1);
                        break;
                    case CardEffectType.MultiDamage:
                    {
                        int n = Mathf.Max(1, e.count);
                        for (int k = 0; k < n && dragon != null && !dragon.IsDead; k++) Hit(AttackDamageMath.Normal(e.value, 0, ctx), ref r, k + 1, n);
                        break;
                    }
                    case CardEffectType.SourScaledDamage:
                        Hit(AttackDamageMath.Scaled(e.value, e.bonus, ctx), ref r, 0, 1); // 산미 × 배수 + 추가 피해, 산미는 유지
                        break;
                    case CardEffectType.Block:
                    {
                        int b = calculator != null ? calculator.Block(e.value) : e.value;
                        if (player != null) player.GainBlock(b);
                        r.block += b;
                        if (floating != null && b > 0) floating.OnPlayer($"+{b}", FloatingNumberUI.Kind.Block);
                        Line(F("block", blockFormat, b), BattleLogCategory.Player);
                        break;
                    }
                    case CardEffectType.Sour:
                        WriteHeadOnly(); // 산미 수치는 상태 효과 기록(BattleStatusLogger)이 남겨요
                        if (dragonStatus != null) dragonStatus.Add(StatusType.Sour, e.value);
                        r.sour += e.value;
                        if (floating != null) floating.OnDragon(Loc.FormatOr("battle.float.sour", "산미 +{0}", e.value), FloatingNumberUI.Kind.Status);
                        break;
                    case CardEffectType.Heal:
                    {
                        int h = player != null ? player.Heal(e.value) : 0;
                        r.healed += h;
                        if (floating != null) floating.OnPlayer($"+{h}", FloatingNumberUI.Kind.Heal);
                        Line(F("heal", healFormat, h), BattleLogCategory.StatusHeal);
                        break;
                    }
                    case CardEffectType.Draw:
                        WriteHeadOnly(); // 뽑은 장수는 PlayerTurn이 남겨요
                        if (playerTurn != null) r.drawn += playerTurn.Draw(e.value);
                        break;
                    case CardEffectType.Energy:
                        if (player != null) player.AddEnergy(e.value);
                        r.energy += e.value;
                        Line(F("energy", energyFormat, e.value), BattleLogCategory.Player);
                        break;
                    case CardEffectType.Reflect:
                        if (player != null) player.AddReflect(e.value);
                        r.reflect += e.value;
                        Line(F("reflect", reflectFormat, e.value), BattleLogCategory.Player);
                        break;
                    case CardEffectType.SourEachTurn:
                        if (playerTurn != null) playerTurn.AddSourAura(e.value);
                        r.aura = true;
                        Line(F("aura", auraFormat, e.value), BattleLogCategory.Player);
                        break;
                    case CardEffectType.NegateNextAttack:
                        if (player != null) player.AddNegate(1);
                        r.negate = true;
                        Line(L("negate", negateFormat), BattleLogCategory.Player);
                        break;
                }
            }
            WriteHeadOnly(); // 기록할 효과가 하나도 없었어도 카드를 쓴 줄은 남김
            current = null;
            return r;
        }

        string CardName => current != null ? current.LocalizedName : Loc.GetOr("ui.common.card", "카드");

        /// <summary>"카드 이름! 내용" 한 줄 — 로그 창에만 (메시지 창에는 PlayerTurn이 짧은 요약을 보여 줌)</summary>
        void Line(string body, BattleLogCategory category)
        {
            if (battleLog == null) return;
            battleLog.Add(Loc.FormatOr("log.card.line", "{0}! {1}", CardName, body), category);
            headWritten = true;
        }

        /// <summary>아직 이 카드 줄이 없으면 "카드 이름!"만 먼저 남김 (산미·카드 뽑기 줄보다 앞에 오게)</summary>
        void WriteHeadOnly()
        {
            if (headWritten || battleLog == null || current == null) return;
            battleLog.Add(Loc.FormatOr("log.card.head", "{0}!", CardName), BattleLogCategory.Player);
            headWritten = true;
        }

        int Sour => dragonStatus != null ? dragonStatus.Get(StatusType.Sour) : 0;

        CardEffect Effect(CardData card, int i) => calculator != null ? calculator.BaseEffect(card, i) : card.Effects[i];

        /// <summary>한 번 때리기 (피해는 AttackDamageMath가 계산한 값). index·count = 연타에서 몇 번째 / 모두 몇 번 (한 번이면 0, 1)</summary>
        void Hit(AttackDamageMath.Hit h, ref Result r, int index, int count)
        {
            if (dragon == null) return;
            var (blocked, lost) = dragon.TakeAttack(h.total);
            r.damage += lost;
            r.blocked += blocked;
            r.hits++;
            if (floating != null)
            {
                string main = lost > 0 ? $"-{lost}" : blocked > 0 ? Loc.GetOr("battle.float.blocked", "막음") : null;
                var kind = lost > 0 ? FloatingNumberUI.Kind.Damage : FloatingNumberUI.Kind.Block;
                string bonus = showSourBonus && lost > 0 ? BonusText(h) : null;
                if (main != null)
                {
                    if (!string.IsNullOrEmpty(bonus)) floating.OnDragonWithBonus(main, kind, bonus);
                    else floating.OnDragon(main, kind);
                }
            }
            if (motions != null && lost > 0) motions.DragonHurt();
            Line(DamageText(h, blocked, lost, index, count), BattleLogCategory.Player);
        }

        /// <summary>떠오르는 숫자 옆 작은 레몬색 숫자: 산미 보너스(공포 뒤 실제로 늘어난 양) · 더한 산미 ("+10 +3")</summary>
        static string BonusText(AttackDamageMath.Hit h)
        {
            string s = "";
            if (h.slayerAfterFear > 0) s += $"+{h.slayerAfterFear}";
            if (h.sourAdded > 0) s += (s.Length > 0 ? " " : "") + $"+{h.sourAdded}";
            return s;
        }

        /// <summary>
        /// 계산 과정 한 줄: "6 + 산미 3 = 9 피해", "산미 3 × 2 = 6 피해", "20 + 보너스 10 + 산미 3 = 33 피해",
        /// 공포가 있으면 "20 + 보너스 10 = 30 → 공포 22 + 산미 3 = 25 피해". 드래곤 방어에 막히면 "(방어 4 막힘, 5 들어감)"
        /// </summary>
        string DamageText(AttackDamageMath.Hit h, int blocked, int lost, int index, int count)
        {
            var sb = new System.Text.StringBuilder();
            if (count > 1) sb.AppendFormat(hitIndexFormat, index, count);
            if (h.scaled)
            {
                sb.Append(F("sourScaled", sourScaledFormat, h.scaledSour, h.scaledMultiplier));
                if (h.scaledBonus > 0) sb.Append(F("scaledBonusPart", scaledBonusPart, h.scaledBonus));
            }
            else sb.Append(h.baseDamage);
            if (h.upgradeBonus > 0) sb.Append(F("upgradePart", upgradePart, h.upgradeBonus));
            if (h.slayerBonus > 0) sb.Append(F("slayerPart", slayerPart, h.slayerBonus));
            bool summed = h.scaled || h.upgradeBonus > 0 || h.slayerBonus > 0; // 아직 하나의 숫자로 묶이지 않음
            if (h.fear)
            {
                if (summed) sb.Append(F("subtotalPart", subtotalPart, h.beforeFear));
                sb.Append(F("fearPart", fearPart, h.afterFear));
                summed = false;
            }
            if (h.sourAdded > 0) sb.Append(F("sourPart", sourPart, h.sourAdded)).Append(F("totalPart", totalPart, h.total));
            else if (summed) sb.Append(F("totalPart", totalPart, h.total));
            else sb.Append(L("damageWord", damageWord));
            if (blocked > 0) sb.Append(F("blockedPart", blockedPart, blocked, lost));
            return sb.ToString();
        }

        /// <summary>한 줄 요약: "검 베기! 드래곤에게 9 피해, 산미 2" (메시지 창용. 계산 과정까지 담은 전체 내용은 효과마다 결투 기록에)</summary>
        public static string Describe(CardData card, Result r)
        {
            var parts = new List<string>();
            if (r.hits > 0) parts.Add(Loc.FormatOr("log.summary.damage", "드래곤에게 {0} 피해", r.damage)
                                      + (r.hits > 1 ? Loc.FormatOr("log.summary.hits", " ({0}번)", r.hits) : ""));
            if (r.sour > 0) parts.Add(Loc.FormatOr("log.summary.sour", "산미 {0}", r.sour));
            if (r.block > 0) parts.Add(Loc.FormatOr("log.summary.block", "방어 {0}", r.block));
            if (r.healed > 0) parts.Add(Loc.FormatOr("log.summary.heal", "체력 {0} 회복", r.healed));
            if (r.reflect > 0) parts.Add(Loc.FormatOr("log.summary.reflect", "반사 {0}", r.reflect));
            if (r.energy > 0) parts.Add(Loc.FormatOr("log.summary.energy", "에너지 +{0}", r.energy));
            if (r.drawn > 0) parts.Add(Loc.FormatOr("log.summary.draw", "카드 {0}장", r.drawn));
            if (r.negate) parts.Add(Loc.GetOr("log.summary.negate", "다음 공격 피해 무효"));
            if (r.aura) parts.Add(Loc.GetOr("log.summary.aura", "내 턴마다 산미"));
            string head = card != null ? card.LocalizedName : Loc.GetOr("ui.common.card", "카드");
            return parts.Count > 0 ? Loc.FormatOr("log.card.line", "{0}! {1}", head, string.Join(Loc.GetOr("log.summary.separator", ", "), parts))
                : Loc.FormatOr("log.card.head", "{0}!", head);
        }

        // ── 번역 ──
        const string LocDefault = "log.card";
        string K(string suffix) => Loc.Key(locKey, LocDefault, suffix);
        string L(string suffix, string original) => Loc.GetOr(K(suffix), original);
        string F(string suffix, string original, params object[] args) => Loc.FormatOr(K(suffix), original, args);

        public void CollectLocEntries(List<LocEntry> into)
        {
            into.Add(new LocEntry(K("fearPart"), fearPart));
            into.Add(new LocEntry(K("sourPart"), sourPart));
            into.Add(new LocEntry(K("totalPart"), totalPart));
            into.Add(new LocEntry(K("damageWord"), damageWord));
            into.Add(new LocEntry(K("blockedPart"), blockedPart));
            into.Add(new LocEntry(K("sourScaled"), sourScaledFormat));
            into.Add(new LocEntry(K("scaledBonusPart"), scaledBonusPart));
            into.Add(new LocEntry(K("upgradePart"), upgradePart));
            into.Add(new LocEntry(K("slayerPart"), slayerPart));
            into.Add(new LocEntry(K("subtotalPart"), subtotalPart));
            into.Add(new LocEntry(K("block"), blockFormat));
            into.Add(new LocEntry(K("heal"), healFormat));
            into.Add(new LocEntry(K("energy"), energyFormat));
            into.Add(new LocEntry(K("reflect"), reflectFormat));
            into.Add(new LocEntry(K("negate"), negateFormat));
            into.Add(new LocEntry(K("aura"), auraFormat));
        }
    }
}
