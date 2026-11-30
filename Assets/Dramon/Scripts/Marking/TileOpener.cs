using System;
using UnityEngine;

namespace Dramon
{
    /// <summary>왼쪽 클릭으로 칸을 연다 (지뢰찾기와 같음). 굴을 직접 열면 기습 결투 (NestAmbushHandler가 없으면 게임 오버).</summary>
    public class TileOpener : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("숲 보드")]
        [SerializeField] ForestBoard board;
        [Tooltip("게임 오버를 알릴 단계 관리자")]
        [SerializeField] GamePhaseController phaseController;
        [Tooltip("둥지 칸을 열었을 때 기습 결투·게임 오버를 정해요 (비우면 예전처럼 바로 게임 오버)")]
        [SerializeField] NestAmbushHandler nestAmbush;

        /// <summary>안전한 칸이 열렸을 때 (이번에 열린 칸 수, 연쇄면 2 이상)</summary>
        public event Action<int> Opened;

        /// <summary>가려진 칸 하나를 연다. 첫 번째로 여는 칸과 주변은 항상 안전.</summary>
        public void Open(Vector2Int pos)
        {
            if (board == null || board.IsLocked || !board.IsUntouched(pos)) return;

            board.EnsureNestsPlaced(pos);
            if (board.IsNest(pos))
            {
                if (nestAmbush != null)
                {
                    nestAmbush.HandleOpenedNest(pos); // 기습 결투 (또는 규칙에 따라 게임 오버)
                    return;
                }
                board.ActivateNest(pos); // Nest_Active 프레임 반복
                if (phaseController != null) phaseController.TriggerGameOver(GameOverReason.OpenedNest);
                return;
            }
            int before = board.RevealedSafeCount;
            board.RevealSafe(pos);
            int opened = board.RevealedSafeCount - before;
            if (opened > 0) Opened?.Invoke(opened);
        }

        /// <summary>열린 숫자 칸 주변의 레몬 수가 숫자와 같으면, 남은 주변 칸을 한꺼번에 연다.</summary>
        public void OpenAround(Vector2Int pos)
        {
            if (board == null || board.IsLocked || !board.CanActAround(pos)) return;
            foreach (var offset in ForestBoard.NeighborOffsets)
            {
                if (board.IsLocked) return;
                var np = pos + offset;
                if (board.IsUntouched(np)) Open(np);
            }
        }
    }
}
