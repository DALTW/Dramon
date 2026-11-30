using System.Collections.Generic;
using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 카드 효과 처리. 공격 피해 = (카드 피해 + 강화) → 공포 −25%(내림) → + 산미 → 드래곤 방어로 먼저 막음 (연타는 한 번마다).
    /// 효과마다 결투 기록에 한 줄씩 남긴다 ("검 베기! 6 + 산미 3 = 9 피해 (방어 4 막힘, 5 들어감)").
    /// </summary>
    public class CardEffectResolver : MonoBehaviour
    {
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

        [Header("기록 문구 — 그 밖의 효과 ({0} = 수치)")]
        [SerializeField] string blockFormat = "방어 {0}";
        [SerializeField] string healFormat = "체력 {0} 회복";
        [SerializeField] string energyFormat = "에너지 +{0}";
        [SerializeField] string reflectFormat = "이번 드래곤 턴에 공격받으면 {0} 반사";
        [SerializeField] string negateFormat = "다음 드래곤 공격 피해 1번 무효";
        [SerializeField] string auraFormat = "내 턴 시작마다 드래곤에게 산미 {0}";

        [Header("떠오르는 숫자")]
        [Tooltip("켜면 산미로 늘어난 피해를 최종 피해 숫자 옆에 작은 레몬색 \"+3\"으로 보여 줘요")]
        [SerializeField] bool showSourBonus = true;

        CardData current;
        bool headWritten;

        public Result Apply(CardData card)
        {
            var r = new Result();
            if (card == null) return r;
            current = card;
            headWritten = false;

            // 산미가 있으면 더해지는 피해 (드래곤 슬레이어) → 첫 피해 효과에 더함
            int sourBonus = 0;
            for (int i = 0; i < card.Effects.Count; i++)
            {
                var e = Effect(card, i);
                if (e.type == CardEffectType.BonusDamageIfSour && Sour > 0) sourBonus += e.value;
            }

            for (int i = 0; i < card.Effects.Count; i++)
            {
                if (dragon != null && dragon.IsDead) break;
                var e = Effect(card, i);
                // 수치 0인 방어·카드 뽑기는 아직 강화로 열리지 않은 효과 (연막 구르기 등) → 건너뜀
                if (e.value <= 0 && (e.type == CardEffectType.Block || e.type == CardEffectType.Draw)) continue;
                switch (e.type)
                {
                    case CardEffectType.Damage:
                        Hit(card, e.value + sourBonus, ref r, 0, 1);
                        sourBonus = 0;
                        break;
                    case CardEffectType.MultiDamage:
                    {
                        int n = Mathf.Max(1, e.count);
                        for (int k = 0; k < n && dragon != null && !dragon.IsDead; k++) Hit(card, e.value, ref r, k + 1, n);
                        break;
                    }
                    case CardEffectType.SourScaledDamage:
                        Hit(card, Sour * e.value + e.bonus, ref r, 0, 1); // 산미 × 배수 + 추가 피해, 산미는 유지
                        break;
                    case CardEffectType.Block:
                    {
                        int b = calculator != null ? calculator.Block(e.value) : e.value;
                        if (player != null) player.GainBlock(b);
                        r.block += b;
                        if (floating != null && b > 0) floating.OnPlayer($"+{b}", FloatingNumberUI.Kind.Block);
                        Line(string.Format(blockFormat, b), BattleLogCategory.Player);
                        break;
                    }
                    case CardEffectType.Sour:
                        WriteHeadOnly(); // 산미 수치는 상태 효과 기록(BattleStatusLogger)이 남겨요
                        if (dragonStatus != null) dragonStatus.Add(StatusType.Sour, e.value);
                        r.sour += e.value;
                        if (floating != null) floating.OnDragon($"산미 +{e.value}", FloatingNumberUI.Kind.Status);
                        break;
                    case CardEffectType.Heal:
                    {
                        int h = player != null ? player.Heal(e.value) : 0;
                        r.healed += h;
                        if (floating != null) floating.OnPlayer($"+{h}", FloatingNumberUI.Kind.Heal);
                        Line(string.Format(healFormat, h), BattleLogCategory.StatusHeal);
                        break;
                    }
                    case CardEffectType.Draw:
                        WriteHeadOnly(); // 뽑은 장수는 PlayerTurn이 남겨요
                        if (playerTurn != null) r.drawn += playerTurn.Draw(e.value);
                        break;
                    case CardEffectType.Energy:
                        if (player != null) player.AddEnergy(e.value);
                        r.energy += e.value;
                        Line(string.Format(energyFormat, e.value), BattleLogCategory.Player);
                        break;
                    case CardEffectType.Reflect:
                        if (player != null) player.AddReflect(e.value);
                        r.reflect += e.value;
                        Line(string.Format(reflectFormat, e.value), BattleLogCategory.Player);
                        break;
                    case CardEffectType.SourEachTurn:
                        if (playerTurn != null) playerTurn.AddSourAura(e.value);
                        r.aura = true;
                        Line(string.Format(auraFormat, e.value), BattleLogCategory.Player);
                        break;
                    case CardEffectType.NegateNextAttack:
                        if (player != null) player.AddNegate(1);
                        r.negate = true;
                        Line(negateFormat, BattleLogCategory.Player);
                        break;
                }
            }
            WriteHeadOnly(); // 기록할 효과가 하나도 없었어도 카드를 쓴 줄은 남김
            current = null;
            return r;
        }

        string CardName => current != null ? current.DisplayName : "카드";

        /// <summary>"카드 이름! 내용" 한 줄 — 로그 창에만 (메시지 창에는 PlayerTurn이 짧은 요약을 보여 줌)</summary>
        void Line(string body, BattleLogCategory category)
        {
            if (battleLog == null) return;
            battleLog.Add($"{CardName}! {body}", category);
            headWritten = true;
        }

        /// <summary>아직 이 카드 줄이 없으면 "카드 이름!"만 먼저 남김 (산미·카드 뽑기 줄보다 앞에 오게)</summary>
        void WriteHeadOnly()
        {
            if (headWritten || battleLog == null || current == null) return;
            battleLog.Add($"{CardName}!", BattleLogCategory.Player);
            headWritten = true;
        }

        int Sour => dragonStatus != null ? dragonStatus.Get(StatusType.Sour) : 0;

        CardEffect Effect(CardData card, int i) => calculator != null ? calculator.BaseEffect(card, i) : card.Effects[i];

        /// <summary>한 번 때리기. index·count = 연타에서 몇 번째 / 모두 몇 번 (한 번이면 0, 1)</summary>
        void Hit(CardData card, int raw, ref Result r, int index, int count)
        {
            if (dragon == null) return;
            int beforeStatus = calculator != null ? calculator.AttackBeforeStatus(card, raw) : raw;
            int afterFear = calculator != null ? calculator.AttackDamage(card, raw) : raw;
            bool fear = calculator != null && calculator.FearActive;
            int sour = Sour;
            int dmg = afterFear + sour; // 계산 순서는 그대로: (카드 피해 + 강화) → 공포 → + 산미
            var (blocked, lost) = dragon.TakeAttack(dmg);
            r.damage += lost;
            r.blocked += blocked;
            r.hits++;
            if (floating != null)
            {
                string main = lost > 0 ? $"-{lost}" : blocked > 0 ? "막음" : null;
                var kind = lost > 0 ? FloatingNumberUI.Kind.Damage : FloatingNumberUI.Kind.Block;
                if (main != null)
                {
                    if (showSourBonus && sour > 0) floating.OnDragonWithBonus(main, kind, $"+{sour}");
                    else floating.OnDragon(main, kind);
                }
            }
            if (motions != null && lost > 0) motions.DragonHurt();
            Line(DamageText(beforeStatus, fear, afterFear, sour, dmg, blocked, lost, index, count), BattleLogCategory.Player);
        }

        /// <summary>"6 → 공포 5 + 산미 3 = 8 피해 (방어 4 막힘, 4 들어감)"</summary>
        string DamageText(int beforeStatus, bool fear, int afterFear, int sour, int total, int blocked, int lost, int index, int count)
        {
            var sb = new System.Text.StringBuilder();
            if (count > 1) sb.AppendFormat(hitIndexFormat, index, count);
            sb.Append(beforeStatus);
            if (fear) sb.AppendFormat(fearPart, afterFear);
            if (sour > 0) sb.AppendFormat(sourPart, sour).AppendFormat(totalPart, total);
            else sb.Append(damageWord);
            if (blocked > 0) sb.AppendFormat(blockedPart, blocked, lost);
            return sb.ToString();
        }

        /// <summary>한 줄 요약: "검 베기! 드래곤에게 9 피해, 산미 2" (메시지 창용. 계산 과정까지 담은 전체 내용은 효과마다 결투 기록에)</summary>
        public static string Describe(CardData card, Result r)
        {
            var parts = new List<string>();
            if (r.hits > 0) parts.Add($"드래곤에게 {r.damage} 피해" + (r.hits > 1 ? $" ({r.hits}번)" : ""));
            if (r.sour > 0) parts.Add($"산미 {r.sour}");
            if (r.block > 0) parts.Add($"방어 {r.block}");
            if (r.healed > 0) parts.Add($"체력 {r.healed} 회복");
            if (r.reflect > 0) parts.Add($"반사 {r.reflect}");
            if (r.energy > 0) parts.Add($"에너지 +{r.energy}");
            if (r.drawn > 0) parts.Add($"카드 {r.drawn}장");
            if (r.negate) parts.Add("다음 공격 피해 무효");
            if (r.aura) parts.Add("내 턴마다 산미");
            string head = card != null ? card.DisplayName : "카드";
            return parts.Count > 0 ? $"{head}! {string.Join(", ", parts)}" : $"{head}!";
        }
    }
}
