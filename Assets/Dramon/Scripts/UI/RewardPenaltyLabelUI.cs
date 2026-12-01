using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>레몬 표시 중 빈칸 레몬으로 지금까지 줄어든 레몬 표시 보상 비율을 타이머 근처에 보여 준다 ("보상 −10%"). 0%면 숨겨요.</summary>
    public class RewardPenaltyLabelUI : MonoBehaviour, ILocalizedSource
    {
        [Header("연결")]
        [Tooltip("빈칸 레몬 벌칙 (줄어든 보상 비율)")]
        [SerializeField] WrongLemonPenalty penalty;
        [Tooltip("레몬 표시 중(완료 창 포함)에만 보여요")]
        [SerializeField] GamePhaseController phaseController;
        [Tooltip("보였다 숨겼다 할 표시 창 (이 오브젝트 자신이면 CanvasGroup으로 숨겨요)")]
        [SerializeField] CanvasGroup group;
        [Tooltip("비율을 쓸 Text")]
        [SerializeField] Text label;

        [Header("번역")]
        [Tooltip("번역 표(CSV)에서 찾을 키 앞부분. 비워 두면 hud.rewardPenalty (hud.rewardPenalty.format)")]
        [SerializeField] string locKey = "";

        [Header("문구 (원문 · 실제 글자는 번역 표)")]
        [Tooltip("{0} = 지금까지 줄어든 보상 비율(%)")]
        [SerializeField] string format = "보상 −{0}%";

        const string LocDefault = "hud.rewardPenalty";
        string K(string suffix) => Loc.Key(locKey, LocDefault, suffix);
        public void CollectLocEntries(List<LocEntry> into) => into.Add(new LocEntry(K("format"), format));

        void OnEnable()
        {
            if (penalty != null) penalty.Changed += Refresh;
            Loc.Changed += Refresh;
            if (phaseController != null) phaseController.PhaseChanged += HandlePhaseChanged;
            Refresh();
        }

        void OnDisable()
        {
            if (penalty != null) penalty.Changed -= Refresh;
            Loc.Changed -= Refresh;
            if (phaseController != null) phaseController.PhaseChanged -= HandlePhaseChanged;
        }

        void HandlePhaseChanged(GamePhase _) => Refresh();

        void Refresh()
        {
            int percent = penalty != null ? penalty.RewardPenaltyPercent : 0;
            var phase = phaseController != null ? phaseController.Phase : GamePhase.LemonMarking;
            bool show = percent > 0 && (phase == GamePhase.LemonMarking || phase == GamePhase.MarkingComplete);
            if (label != null && show) label.text = Loc.FormatOr(K("format"), format, percent);
            if (group != null)
            {
                group.alpha = show ? 1f : 0f;
                group.blocksRaycasts = false;
            }
        }
    }
}
