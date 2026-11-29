using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 단계에 맞는 배경음악·환경음 고르기 (PhaseMusicMap 표대로).
    /// 매 프레임 끝에 "지금 나와야 할 음악"을 계산해서 바뀔 때만 BgmPlayer에 알려 준다
    /// → 다시하기·메인으로처럼 한 프레임에 여러 번 바뀌어도 두 곡이 겹치거나 끊기지 않는다.
    /// 징글(결투 승리·스테이지 클리어·게임 오버)은 그 일이 생길 때 한 번 낸다.
    /// </summary>
    public class PhaseMusicHooks : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] PhaseMusicMap map;
        [SerializeField] BgmPlayer bgm;
        [SerializeField] AmbientPlayer ambient;
        [SerializeField] GamePhaseController phaseController;
        [Tooltip("모드 선택(메인) 화면이 열려 있으면 메인 음악")]
        [SerializeField] ModeSelectUI modeSelect;
        [Tooltip("보스전 확인 · 결투 승리 징글 (전리품 창이 뜰 때)")]
        [SerializeField] DuelSession duelSession;

        bool duelWonPending;

        void OnEnable()
        {
            if (phaseController != null) phaseController.PhaseChanged += HandlePhase;
            if (duelSession != null) duelSession.LootGranted += HandleDuelWon;
        }

        void OnDisable()
        {
            if (phaseController != null) phaseController.PhaseChanged -= HandlePhase;
            if (duelSession != null) duelSession.LootGranted -= HandleDuelWon;
        }

        void HandlePhase(GamePhase phase)
        {
            if (phase != GamePhase.Duel && phase != GamePhase.Encounter) duelWonPending = false;
            var entry = map != null ? map.Get(phase) : null;
            if (entry == null || string.IsNullOrEmpty(entry.jingleOnEnter) || bgm == null) return;
            // 단계 음악부터 정한 뒤 징글 (징글이 끝나면 그 음악으로)
            bgm.SetMusic(DesiredMusic());
            bgm.PlayJingle(entry.jingleOnEnter);
        }

        // 드래곤이 쓰러지고 전리품 창이 뜰 때 = 결투 승리
        void HandleDuelWon(DragonSpecies species, System.Collections.Generic.IReadOnlyList<LootEntry> loot)
        {
            if (map == null || bgm == null) return;
            duelWonPending = true;
            bgm.SetMusic(DesiredMusic());
            bgm.PlayJingle(map.DuelWinJingle);
        }

        void LateUpdate()
        {
            if (map == null) return;
            if (bgm != null) bgm.SetMusic(DesiredMusic());
            if (ambient != null) ambient.SetAmbient(DesiredAmbient() ? map.AmbientKey : "");
        }

        bool ModeSelectOpen => modeSelect != null && modeSelect.IsOpen;

        string DesiredMusic()
        {
            if (map == null) return "";
            if (ModeSelectOpen) return map.TitleMusic;
            if (phaseController == null) return "";
            var phase = phaseController.Phase;
            if (duelWonPending && (phase == GamePhase.Duel || phase == GamePhase.Encounter)) phase = map.AfterDuelWinPhase;
            if ((phase == GamePhase.Encounter || phase == GamePhase.Duel) && duelSession != null && duelSession.IsBossDuel)
                return map.BossMusic;
            var entry = map.Get(phase);
            return entry != null ? entry.music ?? "" : "";
        }

        bool DesiredAmbient()
        {
            if (ModeSelectOpen || phaseController == null || map == null) return false;
            var entry = map.Get(phaseController.Phase);
            return entry != null && entry.ambient;
        }
    }
}
