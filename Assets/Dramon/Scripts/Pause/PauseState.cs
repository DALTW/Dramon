using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Dramon
{
    /// <summary>
    /// 일시정지 켜기·끄기: Time.timeScale을 0으로 (레몬 표시 타이머·애니메이션·등장 연출·떠오르는 숫자가 멈춤),
    /// timeScale과 관계없이 도는 입력·감지 스크립트를 꺼 두기, 일반 마우스 커서 보이기.
    /// 칼·레몬 커서는 PhaseCursorView·ToolCursorView가 timeScale 0을 보고 알아서 숨겨요.
    /// </summary>
    public class PauseState : MonoBehaviour
    {
        [Header("일시정지 중 끌 스크립트")]
        [Tooltip("일시정지 동안 꺼 둘 입력·감지 스크립트 (숲 칸 클릭·우클릭, R키 도구 전환, 카메라 이동, 둥지 올려두기 등). 끝나면 원래 켜져 있던 것만 다시 켜요")]
        [SerializeField] List<Behaviour> disableWhilePaused = new List<Behaviour>();

        [Header("설정")]
        [Tooltip("켜면 일시정지할 때 선택된 UI 버튼을 풀어 줘요 (Enter·Space로 뒤쪽 버튼이 눌리는 것 막기)")]
        [SerializeField] bool clearUISelection = true;
        [Tooltip("켜면 일시정지 중에는 일반 마우스 커서를 보여줘요")]
        [SerializeField] bool showSystemCursor = true;

        /// <summary>지금 일시정지 중인지 (다른 스크립트에서 확인용)</summary>
        public static bool IsPaused { get; private set; }

        public event Action Paused;
        public event Action Resumed;

        float savedTimeScale = 1f;
        readonly List<Behaviour> disabledByPause = new List<Behaviour>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() => IsPaused = false;

        /// <summary>일시정지 켜기</summary>
        public void Pause()
        {
            if (IsPaused) return;
            IsPaused = true;
            savedTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;

            disabledByPause.Clear();
            foreach (var b in disableWhilePaused)
            {
                if (b == null || !b.enabled) continue;
                b.enabled = false;
                disabledByPause.Add(b);
            }
            if (clearUISelection && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            if (showSystemCursor) Cursor.visible = true;
            Paused?.Invoke();
        }

        /// <summary>일시정지 끄기 (하던 곳에서 그대로 이어서)</summary>
        public void Resume()
        {
            if (!IsPaused) return;
            IsPaused = false;
            Time.timeScale = savedTimeScale;
            foreach (var b in disabledByPause)
                if (b != null) b.enabled = true;
            disabledByPause.Clear();
            Resumed?.Invoke();
        }

        // 일시정지 중에 오브젝트가 꺼지거나 Scene이 바뀌어도 시간이 멈춘 채로 남지 않게
        void OnDisable() => Resume();
    }
}
