using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>
    /// 일시정지 메뉴 창: 열면 일시정지, 닫으면 하던 곳에서 이어서. 버튼 3개 [다시하기] [메인으로] [게임 종료].
    /// 다시하기·메인으로는 기존 흐름(GamePhaseController.Restart, ModeSelectUI.Open)을 그대로 부른다.
    /// 버튼 글자·확인 문구·배경 투명도는 여기 Inspector에서 바꾸면 Scene에도 바로 반영돼요.
    /// </summary>
    public class PauseMenuUI : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("일시정지 켜기·끄기")]
        [SerializeField] PauseState pauseState;
        [Tooltip("다시하기 (기존 Restart와 같은 처리)")]
        [SerializeField] GamePhaseController phaseController;
        [Tooltip("메인으로 (모드 선택 화면)")]
        [SerializeField] ModeSelectUI modeSelect;
        [Tooltip("게임 종료")]
        [SerializeField] GameExitAction exitAction;
        [Tooltip("확인 창 (Prefab: Prefabs/UI/ConfirmDialog)")]
        [SerializeField] ConfirmDialogUI confirmDialog;

        [Header("화면")]
        [Tooltip("일시정지 메뉴 (자식 Panel, 평소에는 꺼져 있음)")]
        [SerializeField] GameObject panel;
        [Tooltip("화면을 어둡게 하는 반투명 배경 Image (뒤쪽 클릭도 막아요)")]
        [SerializeField] Image dimBackground;
        [SerializeField] Text titleLabel;
        [SerializeField] Text restartLabel;
        [SerializeField] Text mainLabel;
        [SerializeField] Text quitLabel;

        [Header("모양")]
        [Tooltip("배경을 얼마나 어둡게 할지 (0 = 투명, 1 = 완전 검정)")]
        [Range(0f, 1f)]
        [SerializeField] float backgroundAlpha = 0.6f;

        [Header("글자")]
        [SerializeField] string titleText = "일시정지";
        [SerializeField] string restartText = "다시하기";
        [SerializeField] string mainText = "메인으로";
        [SerializeField] string quitText = "게임 종료";

        [Header("확인 창")]
        [Tooltip("끄면 확인 창 없이 바로 실행해요")]
        [SerializeField] bool useConfirm = true;
        [TextArea(1, 3)]
        [SerializeField] string restartConfirm = "진행 중인 판이 사라져요.\n정말 다시 할까요?";
        [TextArea(1, 3)]
        [SerializeField] string mainConfirm = "진행 중인 판이 사라져요.\n메인 화면으로 갈까요?";
        [TextArea(1, 3)]
        [SerializeField] string quitConfirm = "진행 중인 판이 사라져요.\n게임을 끌까요?";

        public bool IsOpen => panel != null && panel.activeSelf;

        void Awake()
        {
            ApplyLook();
            if (panel != null) panel.SetActive(false);
        }

        /// <summary>메뉴 열기 (일시정지)</summary>
        public void Open()
        {
            if (IsOpen) return;
            if (pauseState != null) pauseState.Pause();
            if (panel != null) panel.SetActive(true);
            transform.SetAsLastSibling(); // 다른 창보다 앞에
        }

        /// <summary>메뉴 닫기 (하던 곳에서 이어서)</summary>
        public void Close()
        {
            if (confirmDialog != null && confirmDialog.IsOpen) confirmDialog.Cancel();
            if (panel != null) panel.SetActive(false);
            if (pauseState != null) pauseState.Resume();
        }

        /// <summary>메뉴가 열린 상태에서 ESC: 확인 창이 있으면 [아니오], 없으면 메뉴 닫기</summary>
        public void HandleEscape()
        {
            if (confirmDialog != null && confirmDialog.IsOpen) confirmDialog.Cancel();
            else Close();
        }

        /// <summary>[다시하기] 버튼</summary>
        public void ClickRestart() => Ask(restartConfirm, DoRestart);
        /// <summary>[메인으로] 버튼</summary>
        public void ClickMain() => Ask(mainConfirm, DoMain);
        /// <summary>[게임 종료] 버튼</summary>
        public void ClickQuit() => Ask(quitConfirm, DoQuit);

        void Ask(string message, System.Action action)
        {
            if (useConfirm && confirmDialog != null) confirmDialog.Show(message, action);
            else action();
        }

        void DoRestart()
        {
            Close();
            if (phaseController != null) phaseController.Restart();
        }

        void DoMain()
        {
            Close();
            if (phaseController != null) phaseController.Restart(); // 진행 중인 판 끝내기 (저장된 기록은 그대로)
            if (modeSelect != null) modeSelect.Open();
        }

        void DoQuit()
        {
            Close();
            if (exitAction != null) exitAction.Quit();
        }

        void ApplyLook()
        {
            SetText(titleLabel, titleText);
            SetText(restartLabel, restartText);
            SetText(mainLabel, mainText);
            SetText(quitLabel, quitText);
            if (dimBackground != null)
            {
                var c = dimBackground.color;
                if (!Mathf.Approximately(c.a, backgroundAlpha))
                {
                    MarkForEdit(dimBackground);
                    c.a = backgroundAlpha;
                    dimBackground.color = c;
                }
            }
        }

        static void SetText(Text label, string value)
        {
            if (label == null || label.text == value) return;
            MarkForEdit(label);
            label.text = value;
        }

        /// <summary>에디터에서 바꾼 값이 Scene에 저장되게 표시 (실행 중에는 아무것도 안 함)</summary>
        static void MarkForEdit(Object target)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying) UnityEditor.Undo.RecordObject(target, "일시정지 메뉴 글자");
#endif
        }

#if UNITY_EDITOR
        // Inspector에서 글자·투명도를 바꾸면 Scene에도 바로 바뀌게
        void OnValidate() => UnityEditor.EditorApplication.delayCall += () => { if (this != null) ApplyLook(); };
#endif
    }
}
