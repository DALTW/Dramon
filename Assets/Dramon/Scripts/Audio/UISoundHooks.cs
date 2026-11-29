using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>
    /// UI 소리: 버튼(누를 수 있는 UI)에 마우스를 올리거나 누를 때, 확인 창 [예], 무한 모드가 처음 열릴 때.
    /// 버튼마다 따로 붙이지 않고 마우스 아래 UI를 보고 소리를 낸다 (일시정지 중에도 동작).
    /// </summary>
    public class UISoundHooks : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] SfxPlayer sfx;
        [Tooltip("확인 창 [예] 소리")]
        [SerializeField] ConfirmDialogUI confirmDialog;
        [Tooltip("무한 모드가 처음 열렸는지 확인용")]
        [SerializeField] StageProgress stageProgress;

        [Header("소리 키")]
        [SerializeField] string click = "SFX_UI_Click";
        [SerializeField] string hover = "SFX_UI_Hover";
        [SerializeField] string confirm = "SFX_UI_Confirm";
        [SerializeField] string unlock = "SFX_UI_Unlock";

        [Header("설정")]
        [Tooltip("켜면 버튼에 마우스를 올릴 때도 소리를 내요")]
        [SerializeField] bool playHover = true;

        readonly List<RaycastResult> hits = new List<RaycastResult>();
        PointerEventData pointer;
        Selectable hovered;
        Vector2 lastPos = new Vector2(float.NaN, float.NaN);

        void OnEnable()
        {
            if (confirmDialog != null) confirmDialog.Confirmed += HandleConfirm;
            if (stageProgress != null) stageProgress.RunCleared += HandleRunCleared;
        }

        void OnDisable()
        {
            if (confirmDialog != null) confirmDialog.Confirmed -= HandleConfirm;
            if (stageProgress != null) stageProgress.RunCleared -= HandleRunCleared;
            hovered = null;
        }

        void Play(string key) { if (sfx != null) sfx.Play(key); }

        void HandleConfirm() => Play(confirm);
        void HandleRunCleared() { if (stageProgress != null && stageProgress.LastClearUnlocked) Play(unlock); }

        void Update()
        {
            var mouse = Mouse.current;
            var es = EventSystem.current;
            if (mouse == null || es == null) return;
            Vector2 pos = mouse.position.ReadValue();
            bool pressed = mouse.leftButton.wasPressedThisFrame;
            if (pos != lastPos || pressed)
            {
                lastPos = pos;
                var now = SelectableUnder(es, pos);
                if (now != hovered)
                {
                    hovered = now;
                    if (playHover && hovered != null) Play(hover);
                }
            }
            if (pressed && hovered != null && hovered.IsInteractable()) Play(click);
        }

        Selectable SelectableUnder(EventSystem es, Vector2 pos)
        {
            pointer ??= new PointerEventData(es);
            pointer.position = pos;
            hits.Clear();
            es.RaycastAll(pointer, hits);
            if (hits.Count == 0) return null;
            var sel = hits[0].gameObject.GetComponentInParent<Selectable>();
            return sel != null && sel.IsActive() && sel.IsInteractable() ? sel : null;
        }
    }
}
