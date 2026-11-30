using System;
using UnityEngine;

namespace Dramon
{
    /// <summary>강화 +2부터 단계마다 더 오르는 항목</summary>
    public enum CardGrowthTarget
    {
        [InspectorName("수치")] Value,
        [InspectorName("횟수")] Count,
        [InspectorName("추가 수치 (산미 비례 피해의 + 추가 피해)")] Bonus,
    }

    /// <summary>
    /// 카드 강화 "단계당 증가량" 한 줄: +2부터 everyLevels 단계마다 효과 effectIndex의 항목이 amount만큼 오른다.
    /// (+2부터 세어서 everyLevels 단계에 도달할 때마다: 1 = +2·+3·+4…, 2 = +3·+5·+7…, 3 = +4·+7·+10…)
    /// </summary>
    [Serializable]
    public class CardLevelGrowth
    {
        [Tooltip("효과 목록 번호 (0부터)")]
        [Min(0)]
        public int effectIndex;
        [Tooltip("올릴 항목 (수치·횟수·추가 수치)")]
        public CardGrowthTarget target = CardGrowthTarget.Value;
        [Tooltip("한 번 오를 때의 양")]
        public int amount = 1;
        [Tooltip("몇 단계마다 오르는지 (1 = +2부터 매 단계, 2 = +3·+5·+7…, 3 = +4·+7·+10…)")]
        [Min(1)]
        public int everyLevels = 1;

        public CardLevelGrowth() { }
        public CardLevelGrowth(int effectIndex, int amount, int everyLevels = 1, CardGrowthTarget target = CardGrowthTarget.Value)
        {
            this.effectIndex = effectIndex;
            this.amount = amount;
            this.everyLevels = everyLevels;
            this.target = target;
        }

        /// <summary>level 단계에서 지금까지 오른 횟수 (+1까지는 0)</summary>
        public int StepsAt(int level) => level < 2 ? 0 : (level - 1) / Mathf.Max(1, everyLevels);
    }
}
