using System.Text;
using UnityEngine;

namespace Dramon
{
    /// <summary>드래곤 머리 위 예고 아이콘의 설명 내용: 다음 행동과 실제로 들어갈 수치 (배율·강화 반영)</summary>
    public class DragonIntentTooltipSource : MonoBehaviour, ITooltipSource
    {
        [Header("연결")]
        [Tooltip("설명 문구 (Settings/Battle/Tooltips/DragonIntentTexts)")]
        [SerializeField] DragonIntentTexts texts;
        [SerializeField] DragonIntentPicker intent;
        [Tooltip("배율·강화가 반영된 피해 계산")]
        [SerializeField] DragonActionExecutor executor;
        [Tooltip("연막 구르기(무효)가 준비돼 있는지 보려고 써요")]
        [SerializeField] PlayerBattleStats player;
        [Tooltip("보스의 필살 숨결인지 알려 줘요 (비워도 돼요)")]
        [SerializeField] BossFight bossFight;

        public bool TryGetTooltip(out string title, out string body)
        {
            title = body = null;
            var action = intent != null ? intent.Current : null;
            if (texts == null || action == null) return false;

            int perHit = executor != null ? executor.BaseDamageOf(action) : action.Value;
            int bonus = action.IsAttack && executor != null ? executor.PendingAttackBonus : 0;
            int hits = Mathf.Max(1, action.Hits);
            string status = StatusNames.Korean(action.Status);
            int ignore = Mathf.RoundToInt(Mathf.Clamp01(action.BlockIgnoreRatio) * 100f);

            DragonIntentTexts.Entry entry;
            switch (action.Type)
            {
                case DragonActionType.MultiHit: entry = texts.multiHit; break;
                case DragonActionType.Breath:
                    entry = action.Status != StatusType.None && action.StatusAmount > 0 ? texts.breath : texts.claw;
                    break;
                case DragonActionType.Defend: entry = texts.defend; break;
                case DragonActionType.Heal: entry = texts.heal; break;
                case DragonActionType.Buff: entry = texts.buff; break;
                default: entry = texts.claw; break;
            }

            string Fill(string s) => string.IsNullOrEmpty(s) ? "" : s
                .Replace("{name}", action.DisplayName)
                .Replace("{damage}", (perHit + bonus).ToString())
                .Replace("{perHit}", perHit.ToString())
                .Replace("{hits}", hits.ToString())
                .Replace("{bonus}", bonus.ToString())
                .Replace("{status}", status)
                .Replace("{amount}", action.StatusAmount.ToString())
                .Replace("{ignore}", ignore.ToString())
                .Replace("{value}", action.Value.ToString());

            title = Fill(entry.title);
            var sb = new StringBuilder(Fill(entry.body));
            if (action.IsAttack)
            {
                if (bonus > 0) AppendLine(sb, Fill(texts.bonusLine));
                if (ignore > 0) AppendLine(sb, Fill(texts.ignoreLine));
                if (bossFight != null && bossFight.IsFinisher(action)) AppendLine(sb, Fill(texts.finisherLine));
                if (player != null && player.NegateCharges > 0) AppendLine(sb, Fill(texts.negateLine));
            }
            body = sb.ToString();
            return true;
        }

        static void AppendLine(StringBuilder sb, string line)
        {
            if (string.IsNullOrEmpty(line)) return;
            if (sb.Length > 0) sb.Append('\n');
            sb.Append(line);
        }
    }
}
