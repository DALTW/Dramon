using UnityEngine;

namespace Dramon
{
    /// <summary>상태 효과가 걸리고·줄고·풀릴 때 결투 기록에 남긴다 ("드래곤 산미 +3 (지금 5)", "내 공포 2 → 1", "내 감전 풀림")</summary>
    public class BattleStatusLogger : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("남길 결투 기록")]
        [SerializeField] BattleLog log;
        [Tooltip("플레이어 상태 효과")]
        [SerializeField] StatusEffects playerStatus;
        [Tooltip("드래곤 상태 효과")]
        [SerializeField] StatusEffects dragonStatus;

        [Header("문구")]
        [Tooltip("플레이어 쪽을 부르는 말")]
        [SerializeField] string playerLabel = "내";
        [Tooltip("드래곤 쪽을 부르는 말")]
        [SerializeField] string dragonLabel = "드래곤";
        [Tooltip("걸렸을 때. {0} = 누구, {1} = 상태 이름, {2} = 더해진 양, {3} = 지금 수치")]
        [SerializeField] string addedFormat = "{0} {1} +{2} (지금 {3})";
        [Tooltip("줄었을 때. {0} = 누구, {1} = 상태 이름, {2} = 전, {3} = 후")]
        [SerializeField] string reducedFormat = "{0} {1} {2} → {3}";
        [Tooltip("풀렸을 때. {0} = 누구, {1} = 상태 이름")]
        [SerializeField] string clearedFormat = "{0} {1} 풀림";

        void OnEnable()
        {
            if (playerStatus != null) playerStatus.ValueChanged += HandlePlayer;
            if (dragonStatus != null) dragonStatus.ValueChanged += HandleDragon;
        }

        void OnDisable()
        {
            if (playerStatus != null) playerStatus.ValueChanged -= HandlePlayer;
            if (dragonStatus != null) dragonStatus.ValueChanged -= HandleDragon;
        }

        void HandlePlayer(StatusType type, int before, int after) => Write(playerLabel, type, before, after);
        void HandleDragon(StatusType type, int before, int after) => Write(dragonLabel, type, before, after);

        void Write(string who, StatusType type, int before, int after)
        {
            if (log == null || before == after) return;
            string name = StatusNames.Korean(type);
            string text;
            if (after > before) text = string.Format(addedFormat, who, name, after - before, after);
            else if (after <= 0) text = string.Format(clearedFormat, who, name);
            else text = string.Format(reducedFormat, who, name, before, after);
            log.Add(text, BattleLogCategory.StatusHeal);
        }
    }
}
