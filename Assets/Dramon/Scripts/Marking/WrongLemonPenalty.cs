using System;
using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 레몬 표시 중 빈칸에 레몬을 놓았을 때의 벌칙: 가진 골드의 일부를 잃고, 이번 스테이지 레몬 표시 보상이 틀린 횟수만큼 줄어요.
    /// 보상 감소는 다음 스테이지·다시 시작 때 처음으로. (칸 열기는 ForestBoard, 판정은 LemonMarker가 해요)
    /// </summary>
    public class WrongLemonPenalty : MonoBehaviour
    {
        [Header("규칙")]
        [Tooltip("실수 규칙 (Settings/Stage/MarkingMistakeRules). 비우면 예전처럼 바로 게임 오버")]
        [SerializeField] MarkingMistakeRules rules;

        [Header("연결")]
        [Tooltip("골드를 잃을 지갑")]
        [SerializeField] PlayerWallet wallet;
        [Tooltip("다음 스테이지가 시작되면 보상 감소를 처음으로")]
        [SerializeField] StageProgress stageProgress;
        [Tooltip("다시 시작하면 보상 감소를 처음으로")]
        [SerializeField] GamePhaseController phaseController;

        /// <summary>벌칙을 받았을 때 (잃은 골드, 이번에 줄어든 보상 %, 지금까지 줄어든 보상 %)</summary>
        public event Action<int, int, int> Penalized;
        /// <summary>틀린 횟수가 바뀌었을 때 (벌칙·초기화)</summary>
        public event Action Changed;

        /// <summary>이번 스테이지에서 빈칸에 레몬을 놓은 횟수</summary>
        public int Mistakes { get; private set; }
        /// <summary>켜져 있으면 빈칸 레몬 = 칸 열기 + 벌칙, 꺼져 있으면 예전처럼 게임 오버</summary>
        public bool UsePenalty => rules != null && rules.WrongLemon == WrongLemonOutcome.Penalty;
        /// <summary>지금까지 줄어든 레몬 표시 보상 비율 (0~100)</summary>
        public int RewardPenaltyPercent => rules != null ? Mathf.Clamp(Mistakes * rules.RewardPenaltyPercentPerMistake, 0, 100) : 0;
        /// <summary>레몬 표시 보상에 곱할 값 (1 = 그대로)</summary>
        public float RewardMultiplier => 1f - RewardPenaltyPercent / 100f;

        void OnEnable()
        {
            if (stageProgress != null) stageProgress.StageStarted += ResetStage;
            if (phaseController != null) phaseController.Restarted += ResetStage;
        }

        void OnDisable()
        {
            if (stageProgress != null) stageProgress.StageStarted -= ResetStage;
            if (phaseController != null) phaseController.Restarted -= ResetStage;
        }

        /// <summary>빈칸에 레몬을 놓았을 때 벌칙 (LemonMarker가 호출)</summary>
        public void Apply()
        {
            if (rules == null) return;
            int lost = 0;
            if (wallet != null)
            {
                lost = MarkingMistakeRules.GoldLoss(wallet.Money, rules.WrongLemonGoldLossPercent);
                if (lost > 0 && !wallet.TrySpend(lost)) lost = 0;
            }
            int before = RewardPenaltyPercent;
            Mistakes++;
            Penalized?.Invoke(lost, RewardPenaltyPercent - before, RewardPenaltyPercent);
            Changed?.Invoke();
        }

        void ResetStage()
        {
            if (Mistakes == 0) return;
            Mistakes = 0;
            Changed?.Invoke();
        }
    }
}
