using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>
    /// 한 줄 메시지 창: 결투 기록(BattleLog)의 짧은 문구만 보여 준다 (카드 요약 "검 베기! 드래곤에게 9 피해", 드래곤 예고·행동, 승패).
    /// 계산 과정까지 담은 전체 내용은 로그 창(BattleLogPanel)에만 남아요. 기록이 연결돼 있지 않으면 Show로 받은 문구를 바로 보여 줘요.
    /// </summary>
    public class BattleLogMessage : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("메시지 창 (DuelScreen/Panel/MessageWindow)")]
        [SerializeField] GameObject window;
        [Tooltip("문구를 쓸 Text")]
        [SerializeField] Text label;
        [Tooltip("같이 쓰는 결투 기록 (Managers/Battle/BattleLog)")]
        [SerializeField] BattleLog record;

        [Header("보여 줄 줄")]
        [Tooltip("켜면 짧은 대표 줄(카드 요약·드래곤 예고·드래곤 행동·화상/중독 피해·승패)만 보여 줘요. 끄면 기록되는 모든 줄 (계산 과정 포함, 길어요)")]
        [SerializeField] bool headlinesOnly = true;
        [Tooltip("다른 스크립트가 Show로 보낸 문구(예: 보스 분노)를 기록에 남길 때의 줄 종류")]
        [SerializeField] BattleLogCategory showCategory = BattleLogCategory.Dragon;

        void OnEnable()
        {
            if (record == null) return;
            record.Added += HandleAdded;
            record.Cleared += HandleCleared;
            record.Announced += Display;
        }

        void OnDisable()
        {
            if (record == null) return;
            record.Added -= HandleAdded;
            record.Cleared -= HandleCleared;
            record.Announced -= Display;
        }

        /// <summary>문구 한 줄: 기록이 연결돼 있으면 기록에 대표 줄로 남기고(→ 이 창과 로그 창에 보임), 아니면 바로 보여 줘요</summary>
        public void Show(string message)
        {
            if (record != null) record.Add(message, showCategory, true);
            else Display(message);
        }

        void HandleAdded(BattleLogEntry e)
        {
            if (e.separator) return;
            if (headlinesOnly && !e.headline) return;
            Display(e.text);
        }

        void HandleCleared()
        {
            if (label != null) label.text = "";
        }

        void Display(string message)
        {
            if (window != null && !window.activeSelf) window.SetActive(true);
            if (label != null) label.text = message;
        }
    }
}
