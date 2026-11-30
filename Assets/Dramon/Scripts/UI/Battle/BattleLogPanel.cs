using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>
    /// 전투 로그 창: 평소에는 결투 기록의 최근 몇 줄만 작게(접힘), 클릭하거나 L키를 누르면 전체 기록을 스크롤로(펼침).
    /// 펼친 상태에서 다시 클릭·L키를 누르거나 ESC 메뉴가 열리면 접힌다.
    /// 새 줄이 생기면 맨 아래로 따라 내려가고, 위로 스크롤해 읽는 중이면 멈춘다.
    /// 창의 위치·크기·글자 크기는 Scene에서 정하고, 이 스크립트는 켜고 끄기와 줄 내용만 바꿔요.
    /// </summary>
    public class BattleLogPanel : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("보여 줄 결투 기록 (Managers/Battle/BattleLog)")]
        [SerializeField] BattleLog record;
        [Tooltip("접힌 창 (최근 몇 줄만)")]
        [SerializeField] GameObject collapsedRoot;
        [Tooltip("접힌 창의 줄 Text들 (위에서 아래 순서, 맨 아래 줄이 가장 최근). 줄 수 = 보여 줄 최근 줄 수")]
        [SerializeField] List<Text> collapsedLines = new List<Text>();
        [Tooltip("펼친 창 (전체 기록 + 스크롤)")]
        [SerializeField] GameObject expandedRoot;
        [Tooltip("펼친 창의 스크롤")]
        [SerializeField] ScrollRect scroll;
        [Tooltip("펼친 창에서 줄이 쌓이는 곳 (Scroll/Viewport/Content)")]
        [SerializeField] RectTransform content;
        [Tooltip("펼친 창의 줄 한 개 Prefab (Prefabs/UI/Battle/BattleLogLine)")]
        [SerializeField] Text linePrefab;
        [Tooltip("ESC 메뉴(일시정지)가 열리면 접어요")]
        [SerializeField] PauseState pauseState;

        [Header("입력")]
        [Tooltip("로그 창을 펼치고 접는 키. 'Use Reference'를 끄면 여기서 키를 바로 바꿀 수 있어요")]
        [SerializeField] InputActionProperty toggleAction = new InputActionProperty(
            new InputAction("ToggleBattleLog", InputActionType.Button, "<Keyboard>/l"));

        [Header("줄 색")]
        [Tooltip("내 행동 (카드 사용·내 공격·방어)")]
        [SerializeField] Color playerColor = new Color32(0x9C, 0xD8, 0xFF, 0xFF);
        [Tooltip("드래곤 행동 (예고·공격·방어·강화)")]
        [SerializeField] Color dragonColor = new Color32(0xFF, 0xA2, 0x86, 0xFF);
        [Tooltip("상태 효과·회복 (걸림·줄어듦·풀림, 화상·중독·출혈 피해, 회복)")]
        [SerializeField] Color statusColor = new Color32(0xC6, 0xEE, 0x8C, 0xFF);
        [Tooltip("시스템 (결투 시작·카드 뽑기·섞기·소멸·승패)")]
        [SerializeField] Color systemColor = new Color32(0xD2, 0xCC, 0xC4, 0xFF);
        [Tooltip("턴 구분 줄")]
        [SerializeField] Color separatorColor = new Color32(0xF0, 0xD8, 0x90, 0xFF);

        [Header("보여 주기")]
        [Tooltip("켜면 접힌 창에서는 턴 구분 줄을 빼고 보여 줘요")]
        [SerializeField] bool hideSeparatorsWhenCollapsed = false;
        [Tooltip("맨 아래에서 이만큼(0~1) 안쪽이면 '맨 아래를 보는 중'으로 보고, 새 줄이 생길 때 따라 내려가요")]
        [Range(0f, 0.2f)]
        [SerializeField] float bottomTolerance = 0.02f;

        readonly List<Text> lines = new List<Text>();
        bool expanded;
        bool followBottom = true;
        bool settingScroll;

        public bool IsExpanded => expanded;

        void OnEnable()
        {
            if (record != null)
            {
                record.Added += HandleAdded;
                record.Cleared += HandleCleared;
            }
            if (pauseState != null) pauseState.Paused += Collapse;
            if (scroll != null) scroll.onValueChanged.AddListener(HandleScrolled);
            toggleAction.action?.Enable();
            RebuildAll();
            SetExpanded(false);
        }

        void OnDisable()
        {
            if (record != null)
            {
                record.Added -= HandleAdded;
                record.Cleared -= HandleCleared;
            }
            if (pauseState != null) pauseState.Paused -= Collapse;
            if (scroll != null) scroll.onValueChanged.RemoveListener(HandleScrolled);
        }

        void Update()
        {
            var action = toggleAction.action;
            if (action != null && action.WasPressedThisFrame() && !PauseState.IsPaused) Toggle();
        }

        /// <summary>펼치기·접기 (창 클릭 버튼에 연결)</summary>
        public void Toggle() => SetExpanded(!expanded);

        /// <summary>접기 (ESC 메뉴가 열릴 때)</summary>
        public void Collapse() => SetExpanded(false);

        public void SetExpanded(bool on)
        {
            expanded = on;
            if (expandedRoot != null) expandedRoot.SetActive(on);
            if (collapsedRoot != null) collapsedRoot.SetActive(!on);
            if (on)
            {
                followBottom = true;
                ScrollToBottom();
            }
        }

        void HandleAdded(BattleLogEntry e)
        {
            RefreshCollapsed();
            bool stick = followBottom;
            AddLine(e);
            int max = record != null ? record.MaxLines : int.MaxValue;
            while (lines.Count > max)
            {
                if (lines[0] != null) Destroy(lines[0].gameObject);
                lines.RemoveAt(0);
            }
            if (stick) ScrollToBottom();
        }

        void HandleCleared()
        {
            ClearLines();
            RefreshCollapsed();
            followBottom = true;
        }

        void HandleScrolled(Vector2 position)
        {
            if (settingScroll || scroll == null || content == null) return;
            var viewport = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
            followBottom = position.y <= bottomTolerance || content.rect.height <= viewport.rect.height + 0.5f;
        }

        void RebuildAll()
        {
            ClearLines();
            if (record != null)
                foreach (var e in record.Entries) AddLine(e);
            RefreshCollapsed();
        }

        void AddLine(BattleLogEntry e)
        {
            if (linePrefab == null || content == null) return;
            var t = Instantiate(linePrefab, content);
            t.text = e.text;
            t.color = ColorOf(e);
            if (e.separator) t.alignment = TextAnchor.MiddleCenter;
            lines.Add(t);
        }

        void ClearLines()
        {
            foreach (var t in lines) if (t != null) Destroy(t.gameObject);
            lines.Clear();
        }

        void RefreshCollapsed()
        {
            int n = collapsedLines.Count;
            if (n == 0) return;
            var picked = new List<BattleLogEntry>(n);
            if (record != null)
            {
                for (int i = record.Entries.Count - 1; i >= 0 && picked.Count < n; i--)
                {
                    var e = record.Entries[i];
                    if (hideSeparatorsWhenCollapsed && e.separator) continue;
                    picked.Add(e);
                }
            }
            // 맨 아래 줄이 가장 최근
            for (int k = 0; k < n; k++)
            {
                var label = collapsedLines[n - 1 - k];
                if (label == null) continue;
                bool has = k < picked.Count;
                label.text = has ? picked[k].text : "";
                if (has) label.color = ColorOf(picked[k]);
                label.gameObject.SetActive(has);
            }
        }

        void ScrollToBottom()
        {
            if (scroll == null || content == null || !scroll.gameObject.activeInHierarchy) return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            settingScroll = true;
            scroll.verticalNormalizedPosition = 0f;
            scroll.velocity = Vector2.zero;
            settingScroll = false;
        }

        Color ColorOf(BattleLogEntry e)
        {
            if (e.separator) return separatorColor;
            switch (e.category)
            {
                case BattleLogCategory.Player: return playerColor;
                case BattleLogCategory.Dragon: return dragonColor;
                case BattleLogCategory.StatusHeal: return statusColor;
                default: return systemColor;
            }
        }
    }
}
