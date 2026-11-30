using System;
using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>
    /// "정말 팔까요?" 같은 확인 창. [예]를 누르면 넘겨받은 일을 하고, [아니요]·Esc면 그냥 닫는다.
    /// 부르는 쪽이 버튼 글자를 바꿀 수 있다 ([판다] [취소]). 안 바꾸면 Scene에 적힌 글자 그대로.
    /// </summary>
    public class ShopConfirmDialog : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("확인 창 (평소에는 꺼져 있음)")]
        [SerializeField] GameObject window;
        [Tooltip("질문을 표시할 Text")]
        [SerializeField] Text messageLabel;
        [Tooltip("[예] 버튼 글자 (비우면 바꾸지 않음)")]
        [SerializeField] Text yesLabel;
        [Tooltip("[아니요] 버튼 글자 (비우면 바꾸지 않음)")]
        [SerializeField] Text noLabel;

        Action onYes;
        string defaultYes, defaultNo;

        public bool IsOpen => window != null && window.activeSelf;

        void Awake()
        {
            // Scene에 적힌 버튼 글자를 기본으로 기억
            if (yesLabel != null) defaultYes = yesLabel.text;
            if (noLabel != null) defaultNo = noLabel.text;
            if (window != null) window.SetActive(false);
        }

        /// <summary>확인 창을 띄운다. yesText·noText를 주면 그 창에서만 버튼 글자를 바꿔요</summary>
        public void Show(string message, Action yes, string yesText = null, string noText = null)
        {
            onYes = yes;
            if (messageLabel != null) messageLabel.text = message;
            if (yesLabel != null) yesLabel.text = string.IsNullOrEmpty(yesText) ? defaultYes : yesText;
            if (noLabel != null) noLabel.text = string.IsNullOrEmpty(noText) ? defaultNo : noText;
            if (window != null)
            {
                window.SetActive(true);
                window.transform.SetAsLastSibling(); // 상점 창 위에
            }
        }

        /// <summary>[예] 버튼</summary>
        public void Confirm()
        {
            var action = onYes;
            Hide();
            action?.Invoke();
        }

        /// <summary>[아니요] 버튼 · Esc · 상점 닫기</summary>
        public void Cancel() => Hide();

        void Hide()
        {
            onYes = null;
            if (window != null) window.SetActive(false);
        }
    }
}
