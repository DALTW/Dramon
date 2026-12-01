using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>게임 오버 창: 이유 문구 표시. 다시 시작 버튼은 GamePhaseController.Restart에 연결.</summary>
    public class GameOverUI : MonoBehaviour, ILocalizedSource
    {
        [Header("번역")]
        [Tooltip("번역 표(CSV)에서 찾을 키 앞부분. 비워 두면 gameover. 아래 문구 칸은 원문(한국어)이고, 화면에는 번역 표의 글자가 나와요")]
        [SerializeField] string locKey = "";

        [Header("연결")]
        [Tooltip("게임 오버를 알려주는 단계 관리자")]
        [SerializeField] GamePhaseController phaseController;
        [Tooltip("게임 오버 창 (자식 Panel, 평소에는 꺼져 있음)")]
        [SerializeField] GameObject panel;
        [Tooltip("게임 오버 이유를 표시할 Text")]
        [SerializeField] Text reasonLabel;

        [Header("이유별 문구")]
        [Tooltip("드래곤 굴을 직접 열었을 때")]
        [SerializeField] string openedNestText = "드래곤 굴을 열어 버렸어요!";
        [Tooltip("굴이 아닌 칸에 레몬을 놓았을 때")]
        [SerializeField] string wrongLemonText = "굴이 아닌 곳에 레몬을 놓았어요!";
        [Tooltip("검 사냥 결투에서 드래곤에게 졌을 때")]
        [SerializeField] string lostDuelText = "드래곤에게 지고 말았어요!";

        void OnEnable()
        {
            if (phaseController != null) phaseController.PhaseChanged += HandlePhaseChanged;
            if (panel != null) panel.SetActive(false);
        }

        void OnDisable()
        {
            if (phaseController != null) phaseController.PhaseChanged -= HandlePhaseChanged;
        }

        void HandlePhaseChanged(GamePhase phase)
        {
            bool show = phase == GamePhase.GameOver;
            if (show && reasonLabel != null)
                reasonLabel.text = phaseController.LastGameOverReason switch
                {
                    GameOverReason.WrongLemon => L("wrongLemon", wrongLemonText),
                    GameOverReason.LostDuel => L("lostDuel", lostDuelText),
                    _ => L("openedNest", openedNestText),
                };
            if (panel != null) panel.SetActive(show);
        }

        // ── 번역 ──
        const string LocDefault = "gameover";
        string K(string suffix) => Loc.Key(locKey, LocDefault, suffix);
        string L(string suffix, string original) => Loc.GetOr(K(suffix), original);
        string F(string suffix, string original, params object[] args) => Loc.FormatOr(K(suffix), original, args);

        public void CollectLocEntries(List<LocEntry> into)
        {
            into.Add(new LocEntry(K("openedNest"), openedNestText));
            into.Add(new LocEntry(K("wrongLemon"), wrongLemonText));
            into.Add(new LocEntry(K("lostDuel"), lostDuelText));
        }
    }
}
