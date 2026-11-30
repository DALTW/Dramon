using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dramon
{
    /// <summary>결투 기록 줄의 종류 (로그 창에서 색이 달라요)</summary>
    public enum BattleLogCategory
    {
        [InspectorName("내 행동")] Player,
        [InspectorName("드래곤 행동")] Dragon,
        [InspectorName("상태 효과·회복")] StatusHeal,
        [InspectorName("시스템 (턴·승패·카드 뽑기)")] System,
    }

    /// <summary>결투 기록 한 줄</summary>
    public struct BattleLogEntry
    {
        public string text;
        public BattleLogCategory category;
        /// <summary>대표 줄: 한 줄 메시지 창(BattleLogMessage)에도 보여 줄 짧은 줄 (드래곤 예고·드래곤 행동·화상/중독 피해·승패)</summary>
        public bool headline;
        /// <summary>턴 구분 줄 ("── 3턴 · 내 차례 ──")</summary>
        public bool separator;
    }

    /// <summary>
    /// 결투 기록: 결투 동안 일어난 일을 줄 단위로 쌓아 둔다 (결투가 시작되면 비움).
    /// 로그 창(BattleLogPanel)과 한 줄 메시지 창(BattleLogMessage)이 이 기록을 같이 보여 준다.
    /// </summary>
    public class BattleLog : MonoBehaviour
    {
        [Header("기록")]
        [Tooltip("남겨 둘 최대 줄 수. 넘으면 오래된 줄부터 지워요")]
        [Min(10)]
        [SerializeField] int maxLines = 300;
        [Tooltip("켜면 기록하는 줄을 Console에도 적어요 (확인용)")]
        [SerializeField] bool alsoWriteToConsole = false;

        readonly List<BattleLogEntry> entries = new List<BattleLogEntry>();

        public IReadOnlyList<BattleLogEntry> Entries => entries;
        public int MaxLines => maxLines;

        /// <summary>줄이 하나 늘었을 때</summary>
        public event Action<BattleLogEntry> Added;
        /// <summary>기록을 비웠을 때 (결투 시작)</summary>
        public event Action Cleared;
        /// <summary>메시지 창에만 보여 줄 짧은 문구 (기록에는 남지 않음)</summary>
        public event Action<string> Announced;

        /// <summary>기록 비우기 (결투 시작)</summary>
        public void Clear()
        {
            entries.Clear();
            Cleared?.Invoke();
        }

        /// <summary>한 줄 남기기</summary>
        public void Add(string text, BattleLogCategory category, bool headline = false)
        {
            Push(new BattleLogEntry { text = text, category = category, headline = headline });
        }

        /// <summary>
        /// 메시지 창(BattleLogMessage)에만 짧게 보여 주기. 기록에는 남지 않아요
        /// (예: 카드를 쓴 뒤 "검 베기! 드래곤에게 9 피해" — 계산 과정까지 담은 전체 내용은 로그 창에만)
        /// </summary>
        public void Announce(string brief)
        {
            if (!string.IsNullOrEmpty(brief)) Announced?.Invoke(brief);
        }

        /// <summary>턴 구분 줄 남기기</summary>
        public void AddSeparator(string text)
        {
            Push(new BattleLogEntry { text = text, category = BattleLogCategory.System, separator = true });
        }

        void Push(BattleLogEntry e)
        {
            if (string.IsNullOrEmpty(e.text)) return;
            entries.Add(e);
            while (entries.Count > maxLines) entries.RemoveAt(0);
            if (alsoWriteToConsole) Debug.Log("[결투 기록] " + e.text);
            Added?.Invoke(e);
        }
    }
}
