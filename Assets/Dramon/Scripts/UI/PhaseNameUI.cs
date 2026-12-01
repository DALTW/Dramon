using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>현재 단계 이름("레몬 표시" / "검 사냥" / "상점" …)을 표시한다.</summary>
    public class PhaseNameUI : MonoBehaviour, ILocalizedSource
    {
        [Header("연결")]
        [Tooltip("현재 단계를 알려주는 단계 관리자")]
        [SerializeField] GamePhaseController phaseController;
        [Tooltip("단계 이름을 표시할 Text")]
        [SerializeField] Text label;

        [Header("번역")]
        [Tooltip("번역 표(CSV)에서 찾을 키 앞부분. 비워 두면 hud.phase (hud.phase.swordHunt 등)")]
        [SerializeField] string locKey = "";

        [Header("단계별 이름 (원문 · 실제 글자는 번역 표)")]
        [SerializeField] string lemonMarkingName = "레몬 표시";
        [Tooltip("완료 안내 창이 떠 있는 동안 보여줄 이름")]
        [SerializeField] string markingCompleteName = "레몬 표시";
        [SerializeField] string swordHuntName = "검 사냥";
        [SerializeField] string duelName = "결투";
        [Tooltip("상점 창이 열려 있는 동안 보여줄 이름")]
        [SerializeField] string shopName = "상점";
        [SerializeField] string gameOverName = "게임 오버";
        [Tooltip("스테이지 클리어 창이 떠 있는 동안 보여줄 이름")]
        [SerializeField] string stageClearName = "스테이지 클리어";
        [SerializeField] string endingName = "엔딩";

        const string LocDefault = "hud.phase";

        void OnEnable()
        {
            if (phaseController != null) phaseController.PhaseChanged += Show;
            Loc.Changed += HandleLanguageChanged;
        }

        void HandleLanguageChanged()
        {
            if (phaseController != null) Show(phaseController.Phase);
        }

        string K(string suffix) => Loc.Key(locKey, LocDefault, suffix);
        string L(string suffix, string original) => Loc.GetOr(K(suffix), original);

        public void CollectLocEntries(List<LocEntry> into)
        {
            into.Add(new LocEntry(K("lemonMarking"), lemonMarkingName));
            into.Add(new LocEntry(K("markingComplete"), markingCompleteName));
            into.Add(new LocEntry(K("swordHunt"), swordHuntName));
            into.Add(new LocEntry(K("duel"), duelName));
            into.Add(new LocEntry(K("shop"), shopName));
            into.Add(new LocEntry(K("gameOver"), gameOverName));
            into.Add(new LocEntry(K("stageClear"), stageClearName));
            into.Add(new LocEntry(K("ending"), endingName));
        }

        void Start()
        {
            if (phaseController != null) Show(phaseController.Phase);
        }

        void OnDisable()
        {
            if (phaseController != null) phaseController.PhaseChanged -= Show;
            Loc.Changed -= HandleLanguageChanged;
        }

        void Show(GamePhase phase)
        {
            if (label == null) return;
            label.text = phase switch
            {
                GamePhase.LemonMarking => L("lemonMarking", lemonMarkingName),
                GamePhase.MarkingComplete => L("markingComplete", markingCompleteName),
                GamePhase.SwordHunt => L("swordHunt", swordHuntName),
                GamePhase.Duel => L("duel", duelName),
                GamePhase.Encounter => L("duel", duelName),
                GamePhase.Shop => L("shop", shopName),
                GamePhase.StageClear => L("stageClear", stageClearName),
                GamePhase.Ending => L("ending", endingName),
                _ => L("gameOver", gameOverName),
            };
        }
    }
}
