using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 카드 종류별 강화 단계 (0 = 강화 전, +1, +2 … 제한 없음). 강화하면 덱의 같은 카드와 앞으로 살 카드까지 모두 적용된다.
    /// 다시 시작(Restart)하면 비운다.
    /// </summary>
    public class CardUpgradeState : MonoBehaviour
    {
        /// <summary>카드 하나의 강화 단계 (Inspector 확인용 목록)</summary>
        [Serializable]
        public class Entry
        {
            public CardData card;
            public int level;
        }

        [Header("연결")]
        [Tooltip("다시 시작을 알려 주는 단계 관리자")]
        [SerializeField] GamePhaseController phaseController;

        [Header("초기화")]
        [Tooltip("켜면 다시 시작할 때 카드 강화를 비워요")]
        [SerializeField] bool clearOnRestart = true;

        [Header("확인용 (실행 중 카드별 강화 단계)")]
        [Tooltip("실행 중 강화 단계가 여기에 보여요. 확인용이라 여기서 고쳐도 게임에는 반영되지 않아요")]
        [SerializeField] List<Entry> currentLevels = new List<Entry>();

        public event Action Changed;

        readonly Dictionary<CardData, int> levels = new Dictionary<CardData, int>();

        void Awake() => currentLevels.Clear();

        void OnEnable()
        {
            if (phaseController != null) phaseController.Restarted += HandleRestarted;
        }

        void OnDisable()
        {
            if (phaseController != null) phaseController.Restarted -= HandleRestarted;
        }

        /// <summary>강화 단계 (0 = 강화 전)</summary>
        public int GetLevel(CardData card) => card != null && levels.TryGetValue(card, out int n) ? n : 0;

        public bool IsUpgraded(CardData card) => GetLevel(card) > 0;

        /// <summary>한 단계 올린다 (카드의 최대 강화 단계까지)</summary>
        public void Upgrade(CardData card)
        {
            if (card == null || card.IsMaxLevel(GetLevel(card))) return;
            levels[card] = GetLevel(card) + 1;
            Mirror();
            Changed?.Invoke();
        }

        public void ClearAll()
        {
            if (levels.Count == 0) return;
            levels.Clear();
            Mirror();
            Changed?.Invoke();
        }

        void HandleRestarted()
        {
            if (clearOnRestart) ClearAll();
        }

        void Mirror()
        {
            currentLevels.Clear();
            foreach (var pair in levels) currentLevels.Add(new Entry { card = pair.Key, level = pair.Value });
        }
    }
}
