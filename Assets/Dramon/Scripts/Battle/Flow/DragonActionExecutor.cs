using System.Collections.Generic;
using System.Collections;
using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 드래곤 행동 실행: 할퀴기·연타·숨결(피해 + 상태)·방어·회복·강화.
    /// 공격 피해 = 행동 수치 × 스테이지 배율 (+ 강화 보너스). 연막 구르기(무효)·반격 자세(반사)도 여기서 처리.
    /// </summary>
    public class DragonActionExecutor : MonoBehaviour, ILocalizedSource
    {
        [Header("번역")]
        [Tooltip("번역 표(CSV)에서 찾을 키 앞부분. 비워 두면 log.dragon. 아래 문구 칸은 원문(한국어)이고, 화면에는 번역 표의 글자가 나와요")]
        [SerializeField] string locKey = "";

        [Header("연결")]
        [SerializeField] PlayerBattleStats player;
        [SerializeField] DragonBattleStats dragon;
        [Tooltip("플레이어 상태 효과 (숨결로 받는 상태)")]
        [SerializeField] StatusEffects playerStatus;
        [Tooltip("스테이지·결투 순서 배율")]
        [SerializeField] DragonScaling scaling;
        [Tooltip("드래곤 공격·검사 피격 모션")]
        [SerializeField] BattleMotionLink motions;
        [Tooltip("떠오르는 숫자")]
        [SerializeField] FloatingNumberUI floating;
        [Tooltip("결투 기록 (로그 창·메시지 창이 같이 씀)")]
        [SerializeField] BattleLog battleLog;
        [Tooltip("숨결 공격 때 보여 줄 숨결 이펙트 (비우면 이펙트 없음)")]
        [SerializeField] BreathEffectView breathEffect;

        [Header("연출 시간")]
        [Tooltip("공격 모션이 시작되고 피해가 들어가기까지(초). 숨결은 숨결 이펙트(BreathFX의 BreathEffectView 타이밍)가 검사에게 닿는 순간을 써요")]
        [Min(0f)]
        [SerializeField] float attackLead = 0.25f;
        [Tooltip("연타에서 한 번 때리고 다음까지 기다리는 시간(초)")]
        [Min(0f)]
        [SerializeField] float hitInterval = 0.35f;

        [Header("문구")]
        [Tooltip("{0} = 드래곤 이름, {1} = 행동 이름, {2} = 체력 피해")]
        [SerializeField] string attackFormat = "{0}의 {1}! {2} 피해";
        [Tooltip("방어로 막은 양이 있을 때 덧붙는 문구. {0} = 막은 양")]
        [SerializeField] string blockedSuffix = " ({0} 막음)";
        [Tooltip("숨결 상태가 붙을 때 덧붙는 문구. {0} = 상태 이름, {1} = 수치")]
        [SerializeField] string statusSuffix = ", {0} {1}";
        [Tooltip("연막 구르기로 피해를 무효로 했을 때. {0} = 드래곤 이름, {1} = 행동 이름")]
        [SerializeField] string negatedFormat = "연막으로 {1}의 피해를 피했다!";
        [Tooltip("연막으로 피해는 막았지만 숨결 상태는 걸렸을 때 덧붙는 문구. {0} = 상태 이름, {1} = 수치")]
        [SerializeField] string negatedStatusSuffix = " {0} {1}는 걸렸다";
        [Tooltip("반사 피해 문구. {0} = 반사 피해")]
        [SerializeField] string reflectSuffix = ", 반사 {0}";
        [Tooltip("{0} = 드래곤 이름, {1} = 방어")]
        [SerializeField] string defendFormat = "{0}이(가) 몸을 웅크렸다! 방어 {1}";
        [Tooltip("{0} = 드래곤 이름, {1} = 회복량")]
        [SerializeField] string healFormat = "{0}이(가) 상처를 핥았다! 체력 {1} 회복";
        [Tooltip("{0} = 드래곤 이름, {1} = 강화량")]
        [SerializeField] string buffFormat = "{0}이(가) 힘을 모은다! 다음 공격 +{1}";

        [Header("기록 문구 — 연타·강화 공격의 한 번마다 (로그 창에만)")]
        [Tooltip("{0} = 드래곤 이름, {1} = 행동 이름, {2} = 몇 번째/모두 (연타일 때만), {3} = 피해 계산")]
        [SerializeField] string hitDetailFormat = "{0}의 {1}{2}! {3}";
        [Tooltip("연타에서 몇 번째인지. {0} = 몇 번째, {1} = 모두 몇 번")]
        [SerializeField] string hitIndexFormat = " [{0}/{1}]";
        [Tooltip("강화로 늘어난 부분. {0} = 강화량, {1} = 합계")]
        [SerializeField] string bonusPart = " + 강화 {0} = {1}";
        [Tooltip("피해 끝말")]
        [SerializeField] string damageWord = " 피해";
        [Tooltip("내 방어에 막혔을 때. {0} = 막힌 양, {1} = 들어간 피해")]
        [SerializeField] string blockedPart = " (방어 {0} 막힘, {1} 들어감)";
        [Tooltip("반사 피해. {0} = 반사로 드래곤이 받은 피해")]
        [SerializeField] string reflectPart = ", 반사 {0}";

        /// <summary>그 행동 한 번의 피해·수치 (공격이면 배율, 강화 보너스 포함)</summary>
        public int DamageOf(DragonActionData action)
        {
            if (action == null) return 0;
            int v = scaling != null ? scaling.Value(action) : action.Value;
            if (action.IsAttack && dragon != null) v += dragon.NextAttackBonus;
            return v;
        }

        /// <summary>강화 전 한 번의 수치 (배율 반영) — 예고 표시용</summary>
        public int BaseDamageOf(DragonActionData action) => action == null ? 0 : scaling != null ? scaling.Value(action) : action.Value;

        /// <summary>다음 공격의 첫 번째 타격에 붙을 강화 — 예고 표시용</summary>
        public int PendingAttackBonus => dragon != null ? dragon.NextAttackBonus : 0;

        /// <summary>연타 예고 숫자: "16×2" (강화가 있으면 첫 번째에만 붙으니 "16×2+3")</summary>
        public string MultiHitLabel(DragonActionData action)
        {
            if (action == null) return "";
            int bonus = PendingAttackBonus;
            string s = $"{BaseDamageOf(action)}×{Mathf.Max(1, action.Hits)}";
            return bonus > 0 ? $"{s}+{bonus}" : s;
        }

        /// <summary>드래곤이 행동을 시작할 때 (종, 행동) — 소리 연결용</summary>
        public event System.Action<DragonSpecies, DragonActionData> ActionStarted;

        public IEnumerator Execute(DragonSpecies species, DragonActionData action)
        {
            if (action == null) yield break;
            ActionStarted?.Invoke(species, action);
            string dragonName = species != null ? species.LocalizedName : Loc.GetOr("ui.common.dragon", "드래곤");
            switch (action.Type)
            {
                case DragonActionType.Claw:
                case DragonActionType.MultiHit:
                case DragonActionType.Breath:
                    yield return Attack(species, dragonName, action);
                    break;
                case DragonActionType.Defend:
                    dragon.GainBlock(action.Value);
                    if (floating != null) floating.OnDragon($"+{action.Value}", FloatingNumberUI.Kind.Block);
                    Log(F("defend", defendFormat, dragonName, action.Value), BattleLogCategory.Dragon);
                    break;
                case DragonActionType.Heal:
                {
                    int h = dragon.Heal(action.Value);
                    if (floating != null) floating.OnDragon($"+{h}", FloatingNumberUI.Kind.Heal);
                    Log(F("heal", healFormat, dragonName, h), BattleLogCategory.StatusHeal);
                    break;
                }
                case DragonActionType.Buff:
                    dragon.AddAttackBonus(action.Value);
                    if (floating != null) floating.OnDragon(Loc.FormatOr("battle.float.attackUp", "공격 +{0}", action.Value), FloatingNumberUI.Kind.Status);
                    Log(F("buff", buffFormat, dragonName, action.Value), BattleLogCategory.Dragon);
                    break;
            }
        }

        IEnumerator Attack(DragonSpecies species, string dragonName, DragonActionData action)
        {
            int perHit = scaling != null ? scaling.Value(action) : action.Value;
            int bonus = dragon != null ? dragon.ConsumeAttackBonus() : 0; // 강화는 첫 번째 타격에 한 번
            int hits = action.Type == DragonActionType.MultiHit ? Mathf.Max(1, action.Hits) : 1;
            bool breath = action.Type == DragonActionType.Breath;

            if (action.PlayAttackMotion && motions != null) motions.DragonAttack();
            // 숨결: 입에서 나온 이펙트가 검사에게 닿는 프레임까지 기다린 뒤 피해·검사 반응 (이펙트가 없으면 다른 공격처럼 attackLead)
            if (breath && breathEffect != null)
            {
                breathEffect.Play(species, action.PlayAttackMotion);
                yield return breathEffect.WaitForHit(species, action.PlayAttackMotion);
            }
            else if (attackLead > 0f) yield return new WaitForSeconds(attackLead);

            // 연막 구르기: 이 공격 행동의 피해만 무효 (연타면 모든 타격). 숨결의 상태 효과는 막지 못해요
            if (player.TryConsumeNegate())
            {
                if (motions != null) motions.HeroDodge();
                if (floating != null) floating.OnPlayer(Loc.GetOr("battle.float.negated", "무효"), FloatingNumberUI.Kind.Block);
                string negated = F("negated", negatedFormat, dragonName, action.LocalizedName);
                if (breath && action.Status != StatusType.None && action.StatusAmount > 0 && playerStatus != null && !player.IsDead)
                {
                    playerStatus.Add(action.Status, action.StatusAmount);
                    string statusName = StatusNames.Localized(action.Status);
                    if (floating != null) floating.OnPlayer($"{statusName} +{action.StatusAmount}", FloatingNumberUI.Kind.Status);
                    negated += F("negatedStatus", negatedStatusSuffix, statusName, action.StatusAmount);
                }
                Log(negated, BattleLogCategory.Dragon);
                yield break;
            }

            int lost = 0, blocked = 0, reflected = 0;
            bool detail = hits > 1 || bonus > 0; // 한 번마다 계산 과정을 로그 창에 (한 번짜리는 아래 요약 줄로 충분)
            for (int i = 0; i < hits; i++)
            {
                int hitBonus = i == 0 ? bonus : 0;
                int dmg = perHit + hitBonus;
                int reflectedBefore = reflected;
                var (b, l) = player.TakeAttack(dmg, action.BlockIgnoreRatio);
                lost += l;
                blocked += b;
                if (floating != null)
                {
                    if (l > 0) floating.OnPlayer($"-{l}", FloatingNumberUI.Kind.Damage);
                    else if (b > 0) floating.OnPlayer(Loc.GetOr("battle.float.blocked", "막음"), FloatingNumberUI.Kind.Block);
                }
                if (motions != null)
                {
                    if (breath && action.PlayAttackMotion) motions.HeroBreath(species);
                    else motions.HeroHit(l == 0);
                }
                // 반격 자세: 맞을 때마다 반사
                if (player.Reflect > 0 && dragon != null && !dragon.IsDead)
                {
                    var (_, rl) = dragon.TakeAttack(player.Reflect);
                    reflected += rl;
                    if (floating != null && rl > 0) floating.OnDragon($"-{rl}", FloatingNumberUI.Kind.Damage);
                    if (motions != null && rl > 0) motions.DragonHurt();
                }
                if (detail) LogHit(dragonName, action, i + 1, hits, perHit, hitBonus, dmg, b, l, reflected - reflectedBefore);
                if (player.IsDead || (dragon != null && dragon.IsDead)) break;
                if (i < hits - 1 && hitInterval > 0f) yield return new WaitForSeconds(hitInterval);
            }

            string text = F("attack", attackFormat, dragonName, action.LocalizedName, lost);
            if (blocked > 0) text += F("blockedSuffix", blockedSuffix, blocked);

            // 숨결 상태
            if (breath && action.Status != StatusType.None && action.StatusAmount > 0 && playerStatus != null && !player.IsDead)
            {
                playerStatus.Add(action.Status, action.StatusAmount);
                string name = StatusNames.Localized(action.Status);
                if (floating != null) floating.OnPlayer($"{name} +{action.StatusAmount}", FloatingNumberUI.Kind.Status);
                text += string.Format(statusSuffix, name, action.StatusAmount);
            }
            if (reflected > 0) text += F("reflectSuffix", reflectSuffix, reflected);
            Log(text, BattleLogCategory.Dragon);
        }

        /// <summary>연타·강화 공격 한 번: "화염룡의 연타 [1/3]! 4 피해 (방어 4 막힘, 0 들어감)"</summary>
        void LogHit(string dragonName, DragonActionData action, int index, int count, int perHit, int hitBonus, int dmg, int blocked, int lost, int reflected)
        {
            if (battleLog == null) return;
            var sb = new System.Text.StringBuilder();
            sb.Append(perHit);
            if (hitBonus > 0) sb.Append(F("bonusPart", bonusPart, hitBonus, dmg));
            sb.Append(L("damageWord", damageWord));
            if (blocked > 0) sb.Append(F("blockedPart", blockedPart, blocked, lost));
            if (reflected > 0) sb.Append(F("reflectPart", reflectPart, reflected));
            string index_ = count > 1 ? string.Format(hitIndexFormat, index, count) : "";
            battleLog.Add(F("hitDetail", hitDetailFormat, dragonName, action.LocalizedName, index_, sb), BattleLogCategory.Dragon);
        }

        /// <summary>대표 줄 (메시지 창에도 보임)</summary>
        void Log(string text, BattleLogCategory category)
        {
            if (battleLog != null) battleLog.Add(text, category, true);
        }

        // ── 번역 ──
        const string LocDefault = "log.dragon";
        string K(string suffix) => Loc.Key(locKey, LocDefault, suffix);
        string L(string suffix, string original) => Loc.GetOr(K(suffix), original);
        string F(string suffix, string original, params object[] args) => Loc.FormatOr(K(suffix), original, args);

        public void CollectLocEntries(List<LocEntry> into)
        {
            into.Add(new LocEntry(K("attack"), attackFormat));
            into.Add(new LocEntry(K("blockedSuffix"), blockedSuffix));
            into.Add(new LocEntry(K("negated"), negatedFormat));
            into.Add(new LocEntry(K("negatedStatus"), negatedStatusSuffix));
            into.Add(new LocEntry(K("reflectSuffix"), reflectSuffix));
            into.Add(new LocEntry(K("defend"), defendFormat));
            into.Add(new LocEntry(K("heal"), healFormat));
            into.Add(new LocEntry(K("buff"), buffFormat));
            into.Add(new LocEntry(K("hitDetail"), hitDetailFormat));
            into.Add(new LocEntry(K("bonusPart"), bonusPart));
            into.Add(new LocEntry(K("damageWord"), damageWord));
            into.Add(new LocEntry(K("blockedPart"), blockedPart));
            into.Add(new LocEntry(K("reflectPart"), reflectPart));
        }
    }
}
