using System.Collections.Generic;
using UnityEngine;

namespace Dramon
{
    /// <summary>상태 효과가 걸리고·줄고·풀릴 때 결투 기록에 남긴다 ("드래곤 산미 +3 (지금 5)", "내 공포 2 → 1", "내 감전 풀림")</summary>
    public class BattleStatusLogger : MonoBehaviour, ILocalizedSource
    {
        [Header("번역")]
        [Tooltip("번역 표(CSV)에서 찾을 키 앞부분. 비워 두면 log.status. 아래 문구 칸은 원문(한국어)이고, 화면에는 번역 표의 글자가 나와요")]
        [SerializeField] string locKey = "";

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

        void HandlePlayer(StatusType type, int before, int after) => Write(L("player", playerLabel), type, before, after);
        void HandleDragon(StatusType type, int before, int after) => Write(L("dragon", dragonLabel), type, before, after);

        void Write(string who, StatusType type, int before, int after)
        {
            if (log == null || before == after) return;
            string name = StatusNames.Localized(type);
            string text;
            if (after > before) text = F("added", addedFormat, who, name, after - before, after);
            else if (after <= 0) text = F("cleared", clearedFormat, who, name);
            else text = string.Format(reducedFormat, who, name, before, after);
            log.Add(text, BattleLogCategory.StatusHeal);
        }

        // ── 번역 ──
        const string LocDefault = "log.status";
        string K(string suffix) => Loc.Key(locKey, LocDefault, suffix);
        string L(string suffix, string original) => Loc.GetOr(K(suffix), original);
        string F(string suffix, string original, params object[] args) => Loc.FormatOr(K(suffix), original, args);

        public void CollectLocEntries(List<LocEntry> into)
        {
            into.Add(new LocEntry(K("player"), playerLabel));
            into.Add(new LocEntry(K("dragon"), dragonLabel));
            into.Add(new LocEntry(K("added"), addedFormat));
            into.Add(new LocEntry(K("cleared"), clearedFormat));
        }
    }
}
