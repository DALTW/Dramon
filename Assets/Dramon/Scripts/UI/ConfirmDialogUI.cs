using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>
    /// "정말 다시 할까요?" 같은 확인 창 (Prefab). [예]를 누르면 넘겨받은 일을 하고, [아니오]·ESC면 그냥 닫는다.
    /// 일시정지 메뉴의 세 버튼(다시하기·메인으로·게임 종료)이 이 창 하나를 같이 쓴다.
    /// </summary>
    public class ConfirmDialogUI : MonoBehaviour, ILocalizedSource
    {
        [Header("연결")]
        [Tooltip("확인 창 (자식 Panel, 평소에는 꺼져 있음)")]
        [SerializeField] GameObject panel;
        [Tooltip("질문을 표시할 Text")]
        [SerializeField] Text messageLabel;
        [Tooltip("[예] 버튼 글자")]
        [SerializeField] Text yesLabel;
        [Tooltip("[아니오] 버튼 글자")]
        [SerializeField] Text noLabel;

        [Header("번역")]
        [Tooltip("번역 표(CSV)에서 찾을 키 앞부분. 비워 두면 ui.confirm (ui.confirm.yes, ui.confirm.no)")]
        [SerializeField] string locKey = "";

        [Header("문구 (원문 · 실제 글자는 번역 표)")]
        [Tooltip("[예] 버튼에 쓸 글자")]
        [SerializeField] string yesText = "예";
        [Tooltip("[아니오] 버튼에 쓸 글자")]
        [SerializeField] string noText = "아니오";

        Action onYes;
        Action onNo;

        public bool IsOpen => panel != null && panel.activeSelf;

        const string LocDefault = "ui.confirm";

        void Awake()
        {
            ApplyLabels();
            if (panel != null) panel.SetActive(false);
        }

        void OnEnable() => Loc.Changed += ApplyLabels;
        void OnDisable() => Loc.Changed -= ApplyLabels;

        string K(string suffix) => Loc.Key(locKey, LocDefault, suffix);

        public void CollectLocEntries(List<LocEntry> into)
        {
            into.Add(new LocEntry(K("yes"), yesText));
            into.Add(new LocEntry(K("no"), noText));
        }

        /// <summary>확인 창 열기: 질문 문구, [예]일 때 할 일, [아니오]일 때 할 일(없어도 됨)</summary>
        public void Show(string message, Action yes, Action no = null)
        {
            onYes = yes;
            onNo = no;
            if (messageLabel != null) messageLabel.text = message;
            if (panel != null) panel.SetActive(true);
            transform.SetAsLastSibling(); // 메뉴 창 위에
        }

        /// <summary>[예]를 눌렀을 때 (소리 연결용)</summary>
        public event Action Confirmed;

        /// <summary>[예] 버튼</summary>
        public void Confirm()
        {
            var action = onYes;
            Hide();
            Confirmed?.Invoke();
            action?.Invoke();
        }

        /// <summary>[아니오] 버튼 · ESC</summary>
        public void Cancel()
        {
            if (!IsOpen) return;
            var action = onNo;
            Hide();
            action?.Invoke();
        }

        void Hide()
        {
            onYes = null;
            onNo = null;
            if (panel != null) panel.SetActive(false);
        }

        void ApplyLabels()
        {
            SetText(yesLabel, Loc.GetOr(K("yes"), yesText));
            SetText(noLabel, Loc.GetOr(K("no"), noText));
        }

        static void SetText(Text label, string value)
        {
            if (label == null || label.text == value) return;
#if UNITY_EDITOR
            if (!Application.isPlaying) UnityEditor.Undo.RecordObject(label, "확인 창 글자"); // 에디터에서 바꾼 글자가 저장되게
#endif
            label.text = value;
        }

#if UNITY_EDITOR
        // Inspector에서 문구를 바꾸면 Scene의 버튼 글자도 바로 바뀌게
        void OnValidate() => UnityEditor.EditorApplication.delayCall += () => { if (this != null) ApplyLabels(); };
#endif
    }
}
