using System;
using UnityEngine;

namespace Dramon
{
    /// <summary>강화 단계마다 오르는 항목</summary>
    public enum CardGrowthTarget
    {
        [InspectorName("수치")] Value,
        [InspectorName("횟수")] Count,
        [InspectorName("추가 수치 (산미 비례 피해의 + 추가 피해)")] Bonus,
    }

    /// <summary>
    /// 카드 강화 "단계당 증가량" 한 줄: 처음 오르는 단계(firstLevel)부터 everyLevels 단계마다 효과 effectIndex의 항목이 amount만큼 오른다.
    /// firstLevel 0 = 자동 (카드의 강화 방식에 따라: +1부터 수치 증가 → +1, 코스트 −1 방식 → +2, 예전 방식 → +1 + 몇 단계마다).
    /// 예: 산미를 +3·+6·+9에서 올리려면 firstLevel 3, everyLevels 3.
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
        [Tooltip("몇 단계마다 오르는지 (1 = 매 단계, 3 = 3단계마다)")]
        [Min(1)]
        public int everyLevels = 1;
        [Tooltip("처음 오르는 강화 단계 (0 = 자동: +1부터 수치 증가 카드는 +1, 코스트 −1 방식 카드는 +2). 산미처럼 +3·+6·+9에서 오르게 하려면 3")]
        [Min(0)]
        public int firstLevel;

        public CardLevelGrowth() { }
        public CardLevelGrowth(int effectIndex, int amount, int everyLevels = 1, CardGrowthTarget target = CardGrowthTarget.Value, int firstLevel = 0)
        {
            this.effectIndex = effectIndex;
            this.amount = amount;
            this.everyLevels = everyLevels;
            this.target = target;
            this.firstLevel = firstLevel;
        }

        /// <summary>level 단계에서 지금까지 오른 횟수. autoFirst = firstLevel이 0(자동)일 때 쓸 처음 단계</summary>
        public int StepsAt(int level, int autoFirst)
        {
            int first = Mathf.Max(1, firstLevel > 0 ? firstLevel : autoFirst);
            return level < first ? 0 : (level - first) / Mathf.Max(1, everyLevels) + 1;
        }
    }
}
