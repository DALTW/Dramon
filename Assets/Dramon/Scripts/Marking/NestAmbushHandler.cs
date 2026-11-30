using System;
using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 레몬 표시 중 둥지 칸을 열었을 때: 규칙(MarkingMistakeRules)에 따라 기습 결투를 시작하거나 예전처럼 바로 게임 오버.
    /// 기습 결투에서 이기면 가진 골드의 일부를 잃고, 이번 스테이지의 깨어난 둥지 수가 1 줄어요.
    /// (둥지 정화·레몬 표시로 돌아가기는 DuelSession이 해요)
    /// </summary>
    public class NestAmbushHandler : MonoBehaviour
    {
        [Header("규칙")]
        [Tooltip("실수 규칙 (Settings/Stage/MarkingMistakeRules). 비우면 예전처럼 바로 게임 오버")]
        [SerializeField] MarkingMistakeRules rules;

        [Header("연결")]
        [SerializeField] ForestBoard board;
        [SerializeField] GamePhaseController phaseController;
        [Tooltip("기습 결투를 시작·진행해요")]
        [SerializeField] DuelSession duelSession;
        [Tooltip("기습 결투에서 이기면 골드를 잃어요")]
        [SerializeField] PlayerWallet wallet;
        [Tooltip("기습 결투에서 이기면 이번 스테이지의 깨어난 둥지 수를 줄여요")]
        [SerializeField] StageProgress stageProgress;

        /// <summary>기습 결투에서 이겨서 벌칙을 적용했을 때 (잃은 골드)</summary>
        public event Action<int> PenaltyApplied;

        public int LastGoldLost { get; private set; }
        public MarkingMistakeRules Rules => rules;

        void OnEnable()
        {
            if (duelSession != null) duelSession.AmbushWon += HandleAmbushWon;
        }

        void OnDisable()
        {
            if (duelSession != null) duelSession.AmbushWon -= HandleAmbushWon;
        }

        /// <summary>둥지 칸을 열었을 때 (TileOpener가 호출). 기습 결투를 못 하면 예전처럼 게임 오버</summary>
        public void HandleOpenedNest(Vector2Int pos)
        {
            bool ambush = rules != null && rules.OpenedNest == OpenedNestOutcome.AmbushDuel;
            if (ambush && duelSession != null && board != null &&
                duelSession.TryStartAmbush(board.TileAt(pos), rules.DragonStrikesFirst))
                return;

            if (board != null) board.ActivateNest(pos); // Nest_Active 프레임 반복
            if (phaseController != null) phaseController.TriggerGameOver(GameOverReason.OpenedNest);
        }

        void HandleAmbushWon()
        {
            LastGoldLost = 0;
            if (rules == null) return;
            if (wallet != null)
            {
                LastGoldLost = MarkingMistakeRules.GoldLoss(wallet.Money, rules.AmbushWinGoldLossPercent);
                if (LastGoldLost > 0 && !wallet.TrySpend(LastGoldLost)) LastGoldLost = 0;
            }
            if (rules.AmbushReducesAwakened && stageProgress != null) stageProgress.ReduceAwakenedByAmbush();
            PenaltyApplied?.Invoke(LastGoldLost);
        }

        // ── 테스트 (에디터에서만) ─────────────
        /// <summary>테스트: 레몬 표시 중 아직 열지 않은 둥지 하나를 연 것처럼 기습 결투를 바로 시작 (첫 칸도 안 열었으면 가운데 칸을 먼저 열어요)</summary>
        public void TestAmbush()
        {
            if (!Application.isEditor || board == null || phaseController == null) return;
            if (phaseController.Phase != GamePhase.LemonMarking)
            {
                Debug.LogWarning("[Dramon] 테스트 기습 결투: 레몬 표시 중에 눌러요.", this);
                return;
            }
            if (!board.NestsPlaced)
            {
                var center = CenterTile();
                if (center == null) return;
                board.EnsureNestsPlaced(center.GridPosition);
                board.RevealSafe(center.GridPosition);
            }
            foreach (var t in board.Tiles)
            {
                if (t == null) continue;
                var p = t.GridPosition;
                if (!board.IsNest(p) || !board.IsUntouched(p)) continue;
                HandleOpenedNest(p);
                return;
            }
            Debug.LogWarning("[Dramon] 테스트 기습 결투: 아직 열지 않은 둥지가 없어요.", this);
        }

        ForestTile CenterTile()
        {
            ForestTile best = null;
            float bestD = float.MaxValue;
            var center = new Vector2(board.Width - 1, board.Height - 1) * 0.5f;
            foreach (var t in board.Tiles)
            {
                if (t == null) continue;
                float d = Vector2.SqrMagnitude((Vector2)t.GridPosition - center);
                if (d < bestD) { bestD = d; best = t; }
            }
            return best;
        }
    }
}
