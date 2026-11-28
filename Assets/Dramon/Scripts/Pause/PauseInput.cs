using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Dramon
{
    /// <summary>
    /// 일시정지 키(기본 ESC)를 받아 일시정지 메뉴를 연다. 메뉴가 열려 있으면 닫고(확인 창이 떠 있으면 [아니오]),
    /// 열지 않을 단계(게임 오버·엔딩)나 열지 않을 화면(모드 선택)이 떠 있으면 아무것도 하지 않는다.
    /// 다른 스크립트보다 먼저 키를 읽어요 (상점의 ESC 닫기와 겹치지 않게).
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class PauseInput : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("현재 단계를 알려주는 단계 관리자")]
        [SerializeField] GamePhaseController phaseController;
        [Tooltip("열고 닫을 일시정지 메뉴")]
        [SerializeField] PauseMenuUI menu;

        [Header("입력")]
        [Tooltip("일시정지 메뉴를 여닫는 키. 'Use Reference'를 끄면 여기서 키를 바로 바꿀 수 있고, 켜면 Input Action 에셋의 액션을 연결할 수 있어요")]
        [SerializeField] InputActionProperty pauseAction = new InputActionProperty(
            new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape"));

        [Header("열지 않는 경우")]
        [Tooltip("이 단계에서는 일시정지 메뉴를 열지 않아요")]
        [SerializeField] List<GamePhase> blockedPhases = new List<GamePhase> { GamePhase.GameOver, GamePhase.Ending };
        [Tooltip("이 화면(오브젝트)이 켜져 있으면 일시정지 메뉴를 열지 않아요 (예: 모드 선택 화면의 Panel)")]
        [SerializeField] List<GameObject> blockingScreens = new List<GameObject>();

        static int handledFrame = -1;

        /// <summary>이번 프레임의 일시정지 키를 이 스크립트가 처리했는지 (상점 ESC 닫기 등이 겹치지 않게 확인용)</summary>
        public static bool HandledThisFrame => handledFrame == Time.frameCount;

        void OnEnable() => pauseAction.action?.Enable();

        void Update()
        {
            var action = pauseAction.action;
            if (action == null || menu == null || !action.WasPressedThisFrame()) return;

            if (menu.IsOpen)
            {
                menu.HandleEscape();
                handledFrame = Time.frameCount;
            }
            else if (CanOpen())
            {
                menu.Open();
                handledFrame = Time.frameCount;
            }
        }

        /// <summary>지금 일시정지 메뉴를 열 수 있는지</summary>
        public bool CanOpen()
        {
            if (phaseController != null && blockedPhases.Contains(phaseController.Phase)) return false;
            foreach (var screen in blockingScreens)
                if (screen != null && screen.activeInHierarchy) return false;
            return true;
        }
    }
}
