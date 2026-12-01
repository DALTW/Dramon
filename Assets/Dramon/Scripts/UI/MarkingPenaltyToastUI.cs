using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>빈칸에 레몬을 놓았을 때 잠깐 보여 주는 알림 ("빈칸이었다! 골드 −N, 레몬 표시 보상 −5%"). 레몬 표시가 끝나면 숨겨요.</summary>
    public class MarkingPenaltyToastUI : MonoBehaviour, ILocalizedSource
    {
        [Header("번역")]
        [Tooltip("번역 표(CSV)에서 찾을 키 앞부분. 비워 두면 marking.penalty. 아래 문구 칸은 원문(한국어)이고, 화면에는 번역 표의 글자가 나와요")]
        [SerializeField] string locKey = "";

        [Header("연결")]
        [Tooltip("빈칸 레몬 벌칙 (벌칙을 받으면 알림)")]
        [SerializeField] WrongLemonPenalty penalty;
        [Tooltip("레몬 표시가 끝나거나 게임 오버면 알림을 숨겨요")]
        [SerializeField] GamePhaseController phaseController;
        [Tooltip("알림 창 (평소에는 꺼져 있음)")]
        [SerializeField] GameObject window;
        [Tooltip("알림 문구 Text")]
        [SerializeField] Text label;
        [Tooltip("사라질 때 투명도를 줄일 CanvasGroup (비우면 바로 꺼짐)")]
        [SerializeField] CanvasGroup group;

        [Header("문구")]
        [Tooltip("골드를 잃었을 때. {0} = 잃은 골드, {1} = 이번에 줄어든 보상(%), {2} = 지금까지 줄어든 보상(%)")]
        [SerializeField] string format = "빈칸이었다! 골드 −{0}, 레몬 표시 보상 −{1}%";
        [Tooltip("골드가 없어서 잃지 않았을 때. {1} = 이번에 줄어든 보상(%), {2} = 지금까지 줄어든 보상(%)")]
        [SerializeField] string noGoldFormat = "빈칸이었다! 레몬 표시 보상 −{1}%";

        [Header("표시")]
        [Tooltip("알림이 보이는 시간(초)")]
        [Min(0.1f)]
        [SerializeField] float showDuration = 2.2f;
        [Tooltip("사라지는 시간(초)")]
        [Min(0f)]
        [SerializeField] float fadeDuration = 0.4f;

        Coroutine routine;

        void Awake() => Hide();

        void OnEnable()
        {
            if (penalty != null) penalty.Penalized += Show;
            if (phaseController != null) phaseController.PhaseChanged += HandlePhaseChanged;
        }

        void OnDisable()
        {
            if (penalty != null) penalty.Penalized -= Show;
            if (phaseController != null) phaseController.PhaseChanged -= HandlePhaseChanged;
            Hide();
        }

        void Show(int goldLost, int percentNow, int percentTotal)
        {
            if (label != null) label.text = goldLost > 0 ? F("format", format, goldLost, percentNow, percentTotal) : F("noGold", noGoldFormat, goldLost, percentNow, percentTotal);
            if (routine != null) StopCoroutine(routine);
            if (window != null) window.SetActive(true);
            if (group != null) group.alpha = 1f;
            if (isActiveAndEnabled) routine = StartCoroutine(HideLater());
        }

        IEnumerator HideLater()
        {
            yield return new WaitForSeconds(showDuration);
            if (group != null && fadeDuration > 0f)
            {
                for (float t = 0f; t < fadeDuration; t += Time.deltaTime)
                {
                    group.alpha = 1f - t / fadeDuration;
                    yield return null;
                }
            }
            routine = null;
            Hide();
        }

        void Hide()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
            if (window != null) window.SetActive(false);
            if (group != null) group.alpha = 1f;
        }

        void HandlePhaseChanged(GamePhase phase)
        {
            if (phase != GamePhase.LemonMarking) Hide();
        }

        // ── 번역 ──
        const string LocDefault = "marking.penalty";
        string K(string suffix) => Loc.Key(locKey, LocDefault, suffix);
        string L(string suffix, string original) => Loc.GetOr(K(suffix), original);
        string F(string suffix, string original, params object[] args) => Loc.FormatOr(K(suffix), original, args);

        public void CollectLocEntries(List<LocEntry> into)
        {
            into.Add(new LocEntry(K("format"), format));
            into.Add(new LocEntry(K("noGold"), noGoldFormat));
        }
    }
}
