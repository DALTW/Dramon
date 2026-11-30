using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>
    /// 공용 설명 창 (Prefabs/UI/Tooltip): 아이콘에 마우스를 올리고 잠시 뒤 아이콘 옆에 띄운다.
    /// 화면 밖으로 나가지 않게 자리를 고치고, ESC 메뉴가 열리면 숨긴다.
    /// 설명 창의 크기·글꼴·그림은 Prefab에서 정하고, 이 스크립트는 글자와 위치만 바꿔요.
    /// </summary>
    public class TooltipUI : MonoBehaviour
    {
        /// <summary>지금 Scene에서 쓰는 설명 창 (아이콘들이 같이 씀)</summary>
        public static TooltipUI Current { get; private set; }

        [Header("연결")]
        [Tooltip("움직이고 켜고 끄는 설명 창 (Tooltip/Window)")]
        [SerializeField] RectTransform window;
        [Tooltip("제목 (이름과 지금 수치)")]
        [SerializeField] Text titleLabel;
        [Tooltip("본문 (효과, 언제 줄어드는지)")]
        [SerializeField] Text bodyLabel;
        [Tooltip("ESC 메뉴(일시정지)가 열리면 숨겨요")]
        [SerializeField] PauseState pauseState;

        [Header("보이기")]
        [Tooltip("마우스를 올린 뒤 설명 창이 뜨기까지 시간(초)")]
        [Min(0f)]
        [SerializeField] float showDelay = 0.3f;
        [Tooltip("아이콘과 설명 창 사이 거리(px)")]
        [SerializeField] float gap = 4f;
        [Tooltip("화면 가장자리에서 띄울 거리(px)")]
        [SerializeField] float screenMargin = 4f;

        TooltipTrigger pending;
        TooltipTrigger shown;
        float pendingSince;
        string lastTitle, lastBody;

        RectTransform Area => (RectTransform)transform;

        void OnEnable()
        {
            Current = this;
            if (pauseState != null) pauseState.Paused += Cancel;
            HideWindow();
        }

        void OnDisable()
        {
            if (Current == this) Current = null;
            if (pauseState != null) pauseState.Paused -= Cancel;
        }

        /// <summary>마우스가 아이콘에 올라감</summary>
        public void Request(TooltipTrigger trigger)
        {
            if (trigger == null || PauseState.IsPaused) return;
            if (shown != null && shown != trigger) { shown = null; HideWindow(); }
            pending = trigger;
            pendingSince = Time.unscaledTime;
        }

        /// <summary>마우스가 아이콘에서 벗어남 (바로 닫음)</summary>
        public void Release(TooltipTrigger trigger)
        {
            if (pending == trigger) pending = null;
            if (shown == trigger) { shown = null; HideWindow(); }
        }

        /// <summary>모두 닫기 (ESC 메뉴가 열릴 때)</summary>
        public void Cancel()
        {
            pending = null;
            shown = null;
            HideWindow();
        }

        void Update()
        {
            if (PauseState.IsPaused) { if (pending != null || shown != null) Cancel(); return; }
            if (pending != null && shown == null && Time.unscaledTime - pendingSince >= showDelay)
            {
                shown = pending;
                pending = null;
            }
            if (shown == null) return;
            if (!shown.isActiveAndEnabled || !shown.TryGetContent(out var title, out var body))
            {
                shown = null;
                HideWindow();
                return;
            }
            ShowWindow(title, body);
            Place(shown.Target);
        }

        void ShowWindow(string title, string body)
        {
            if (window == null) return;
            bool changed = title != lastTitle || body != lastBody || !window.gameObject.activeSelf;
            if (!window.gameObject.activeSelf) window.gameObject.SetActive(true);
            if (!changed) return;
            lastTitle = title;
            lastBody = body;
            if (titleLabel != null) titleLabel.text = title;
            if (bodyLabel != null)
            {
                bodyLabel.text = body;
                bodyLabel.gameObject.SetActive(!string.IsNullOrEmpty(body));
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(window);
        }

        void HideWindow()
        {
            lastTitle = lastBody = null;
            if (window != null && window.gameObject.activeSelf) window.gameObject.SetActive(false);
        }

        /// <summary>아이콘 오른쪽(모자라면 왼쪽)에 위쪽을 맞춰 놓고, 화면 안으로 밀어 넣는다</summary>
        void Place(RectTransform target)
        {
            if (window == null || target == null) return;
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            var targetCam = CameraOf(target);
            var ownCam = CameraOf(Area);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Area, RectTransformUtility.WorldToScreenPoint(targetCam, corners[0]), ownCam, out var min);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Area, RectTransformUtility.WorldToScreenPoint(targetCam, corners[2]), ownCam, out var max);

            var r = Area.rect;
            float w = window.rect.width, h = window.rect.height;
            float x = max.x + gap;
            if (x + w > r.xMax - screenMargin) x = min.x - gap - w;
            x = Mathf.Clamp(x, r.xMin + screenMargin, Mathf.Max(r.xMin + screenMargin, r.xMax - screenMargin - w));
            float y = Mathf.Clamp(max.y, Mathf.Min(r.yMax - screenMargin, r.yMin + screenMargin + h), r.yMax - screenMargin);

            // (x, y) = 설명 창의 왼쪽 위. 창의 피벗이 어디든 그 자리에 오도록 옮김
            var pivot = window.pivot;
            var local = new Vector3(Mathf.Round(x) + w * pivot.x, Mathf.Round(y) - h * (1f - pivot.y), 0f);
            window.position = Area.TransformPoint(local);
        }

        static Camera CameraOf(RectTransform rt)
        {
            var canvas = rt.GetComponentInParent<Canvas>();
            if (canvas == null) return null;
            canvas = canvas.rootCanvas;
            return canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        }
    }
}
