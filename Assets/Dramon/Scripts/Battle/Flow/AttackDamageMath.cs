using System.Collections.Generic;
using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 공격 피해 계산 한 곳. 실제 피해(CardEffectResolver)·손패 설명(CardStatCalculator)·검증 계산표가 모두 이 함수를 써요.
    /// 순서: (카드 피해 + 능력 강화 + 산미 보너스) → 공포(내림) → + 산미. 드래곤 방어는 이 값을 받은 뒤 DragonBattleStats가 막아요.
    /// 산미 비례 피해(레몬 폭발)는 "산미 × 배수 + 추가 피해"가 카드 피해 자리에 들어가고, 때릴 때마다 붙는 +산미는 더하지 않아요 (설정으로 켤 수 있음).
    /// </summary>
    public static class AttackDamageMath
    {
        /// <summary>계산에 필요한 그때의 상황</summary>
        public struct Context
        {
            /// <summary>드래곤 산미 (카드를 내기 시작할 때 값)</summary>
            public int sour;
            /// <summary>공포가 걸려 있는지</summary>
            public bool fear;
            /// <summary>공포 배율 (0.75 = −25%, 내림)</summary>
            public float fearMultiplier;
            /// <summary>능력 강화로 더해지는 공격 피해 (검 단련·공격력 증가)</summary>
            public int upgradeBonus;
            /// <summary>산미 비례 피해에도 때릴 때마다 +산미를 더할지 (기본 끔)</summary>
            public bool addSourToScaled;
        }

        /// <summary>한 번 때린 피해를 단계별로 나눈 값</summary>
        public struct Hit
        {
            /// <summary>카드 피해 (강화 단계까지 반영. 산미 비례 피해면 산미 × 배수 + 추가 피해)</summary>
            public int baseDamage;
            /// <summary>능력 강화로 더한 피해</summary>
            public int upgradeBonus;
            /// <summary>산미가 있을 때 더하는 피해 (드래곤 슬레이어 +10)</summary>
            public int slayerBonus;
            /// <summary>산미 보너스가 공포를 거친 뒤 실제로 늘린 양 (공포가 없으면 slayerBonus와 같음)</summary>
            public int slayerAfterFear;
            /// <summary>공포 전 합계 = 카드 피해 + 능력 강화 + 산미 보너스</summary>
            public int beforeFear;
            public bool fear;
            /// <summary>공포를 거친 값 (공포가 없으면 beforeFear)</summary>
            public int afterFear;
            /// <summary>때릴 때 더한 산미</summary>
            public int sourAdded;
            /// <summary>최종 피해 (드래곤 방어 전)</summary>
            public int total;
            /// <summary>산미 비례 피해인지 (레몬 폭발)</summary>
            public bool scaled;
            /// <summary>산미 비례 피해의 산미 수 · 배수 · 추가 피해</summary>
            public int scaledSour, scaledMultiplier, scaledBonus;
        }

        /// <summary>공포 배율 적용 (내림, 0 아래로는 안 감)</summary>
        public static int ApplyFear(int value, bool fear, float multiplier) =>
            Mathf.Max(0, fear ? Mathf.FloorToInt(value * multiplier) : value);

        /// <summary>보통 공격 한 번 (검 베기·연속 베기 한 타·레몬 던지기 등). slayerBonus = 산미 보너스 (없으면 0)</summary>
        public static Hit Normal(int cardDamage, int slayerBonus, Context c)
        {
            var h = new Hit { baseDamage = cardDamage };
            Finish(ref h, slayerBonus, c, true);
            return h;
        }

        /// <summary>산미 비례 피해 한 번 (레몬 폭발): 산미 × 배수 + 추가 피해</summary>
        public static Hit Scaled(int multiplier, int bonus, Context c)
        {
            int sour = Mathf.Max(0, c.sour);
            var h = new Hit
            {
                scaled = true,
                scaledSour = sour,
                scaledMultiplier = multiplier,
                scaledBonus = bonus,
                baseDamage = sour * multiplier + bonus,
            };
            Finish(ref h, 0, c, c.addSourToScaled);
            return h;
        }

        static void Finish(ref Hit h, int slayerBonus, Context c, bool addSour)
        {
            h.upgradeBonus = c.upgradeBonus;
            h.slayerBonus = Mathf.Max(0, slayerBonus);
            h.beforeFear = h.baseDamage + h.upgradeBonus + h.slayerBonus;
            h.fear = c.fear;
            h.afterFear = ApplyFear(h.beforeFear, c.fear, c.fearMultiplier);
            h.slayerAfterFear = h.slayerBonus > 0 ? h.afterFear - ApplyFear(h.beforeFear - h.slayerBonus, c.fear, c.fearMultiplier) : 0;
            h.sourAdded = addSour ? Mathf.Max(0, c.sour) : 0;
            h.total = h.afterFear + h.sourAdded;
        }

        /// <summary>산미가 있을 때 더해지는 피해의 합 (BonusDamageIfSour 효과들). 산미가 없으면 0</summary>
        public static int SlayerBonus(IReadOnlyList<CardEffect> effects, int sour)
        {
            if (effects == null || sour <= 0) return 0;
            int sum = 0;
            foreach (var e in effects)
                if (e != null && e.type == CardEffectType.BonusDamageIfSour) sum += e.value;
            return sum;
        }

        /// <summary>산미 보너스가 붙는 효과 번호: 카드의 첫 번째 "피해" 효과 (없으면 −1)</summary>
        public static int SlayerTarget(IReadOnlyList<CardEffect> effects)
        {
            if (effects == null) return -1;
            for (int i = 0; i < effects.Count; i++)
                if (effects[i] != null && effects[i].type == CardEffectType.Damage) return i;
            return -1;
        }

        /// <summary>
        /// 카드 한 장의 때리기 목록 (효과 순서대로, 연타는 한 번씩). effects는 강화 단계를 반영한 효과.
        /// 실제 결투는 CardEffectResolver가 효과마다 Normal/Scaled를 부르고, 이 함수는 검증 계산표가 써요 (같은 규칙).
        /// </summary>
        public static List<Hit> CardHits(IReadOnlyList<CardEffect> effects, Context c)
        {
            var hits = new List<Hit>();
            if (effects == null) return hits;
            int slayer = SlayerBonus(effects, c.sour);
            int target = SlayerTarget(effects);
            for (int i = 0; i < effects.Count; i++)
            {
                var e = effects[i];
                if (e == null) continue;
                switch (e.type)
                {
                    case CardEffectType.Damage:
                        hits.Add(Normal(e.value, i == target ? slayer : 0, c));
                        break;
                    case CardEffectType.MultiDamage:
                        for (int k = 0; k < Mathf.Max(1, e.count); k++) hits.Add(Normal(e.value, 0, c));
                        break;
                    case CardEffectType.SourScaledDamage:
                        hits.Add(Scaled(e.value, e.bonus, c));
                        break;
                }
            }
            return hits;
        }

        /// <summary>때리기 목록의 최종 피해 합 (드래곤 방어 0일 때)</summary>
        public static int Total(List<Hit> hits)
        {
            int sum = 0;
            foreach (var h in hits) sum += h.total;
            return sum;
        }
    }
}
