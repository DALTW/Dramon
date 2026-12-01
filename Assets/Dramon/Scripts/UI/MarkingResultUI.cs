using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>레몬 표시 완료 안내 창: 걸린 시간과 받은 보상금. 확인 버튼은 GamePhaseController.BeginSwordHunt에 연결.</summary>
    public class MarkingResultUI : MonoBehaviour, ILocalizedSource
    {
        [Header("번역")]
        [Tooltip("번역 표(CSV)에서 찾을 키 앞부분. 비워 두면 marking.result. 아래 문구 칸은 원문(한국어)이고, 화면에는 번역 표의 글자가 나와요")]
        [SerializeField] string locKey = "";

        [Header("연결")]
        [Tooltip("보상금 지급을 알려주는 계산기")]
        [SerializeField] MarkingRewardCalculator rewardCalculator;
        [Tooltip("창을 닫을 때를 알려주는 단계 관리자")]
        [SerializeField] GamePhaseController phaseController;
        [Tooltip("완료 안내 창 (자식 Panel, 평소에는 꺼져 있음)")]
        [SerializeField] GameObject panel;
        [Tooltip("걸린 시간을 표시할 Text")]
        [SerializeField] Text timeLabel;
        [Tooltip("받은 보상금을 표시할 Text")]
        [SerializeField] Text rewardLabel;

        [Header("표시")]
        [Tooltip("걸린 시간 문구. {0}=분, {1}=초")]
        [SerializeField] string timeFormat = "걸린 시간  {0:00}:{1:00}";
        [Tooltip("보상금 문구. {0}=보상금")]
        [SerializeField] string rewardFormat = "보상금  {0}";
        [Tooltip("빈칸에 레몬을 놓아 보상이 줄었을 때 보상금 뒤에 붙는 문구. {0}=줄어든 비율(%)")]
        [SerializeField] string penaltySuffixFormat = "  (보상 −{0}%)";

        void OnEnable()
        {
            if (rewardCalculator != null) rewardCalculator.RewardGranted += Show;
            if (phaseController != null) phaseController.PhaseChanged += HandlePhaseChanged;
            Loc.Changed += HandleLanguageChanged;
            if (panel != null) panel.SetActive(false);
        }

        void OnDisable()
        {
            if (rewardCalculator != null) rewardCalculator.RewardGranted -= Show;
            if (phaseController != null) phaseController.PhaseChanged -= HandlePhaseChanged;
            Loc.Changed -= HandleLanguageChanged;
        }

        float lastSeconds;
        int lastReward;

        // 창이 떠 있을 때 언어를 바꾸면 그 언어로 다시 써요
        void HandleLanguageChanged()
        {
            if (panel != null && panel.activeSelf) Show(lastSeconds, lastReward);
        }

        void Show(float seconds, int reward)
        {
            lastSeconds = seconds;
            lastReward = reward;
            int s = Mathf.FloorToInt(seconds);
            if (timeLabel != null) timeLabel.text = F("time", timeFormat, s / 60, s % 60);
            if (rewardLabel != null)
            {
                string text = F("reward", rewardFormat, reward);
                int penalty = rewardCalculator != null ? rewardCalculator.LastPenaltyPercent : 0;
                if (penalty > 0) text += F("penaltySuffix", penaltySuffixFormat, penalty);
                rewardLabel.text = text;
            }
            if (panel != null) panel.SetActive(true);
        }

        void HandlePhaseChanged(GamePhase phase)
        {
            if (phase != GamePhase.MarkingComplete && panel != null) panel.SetActive(false);
        }

        // ── 번역 ──
        const string LocDefault = "marking.result";
        string K(string suffix) => Loc.Key(locKey, LocDefault, suffix);
        string L(string suffix, string original) => Loc.GetOr(K(suffix), original);
        string F(string suffix, string original, params object[] args) => Loc.FormatOr(K(suffix), original, args);

        public void CollectLocEntries(List<LocEntry> into)
        {
            into.Add(new LocEntry(K("time"), timeFormat));
            into.Add(new LocEntry(K("reward"), rewardFormat));
            into.Add(new LocEntry(K("penaltySuffix"), penaltySuffixFormat));
        }
    }
}
