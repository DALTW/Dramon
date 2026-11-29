using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dramon
{
    /// <summary>게임 단계 → 배경음악·징글·환경음 연결표</summary>
    [CreateAssetMenu(fileName = "PhaseMusicMap", menuName = "Dramon/Phase Music Map")]
    public class PhaseMusicMap : ScriptableObject
    {
        [Serializable]
        public class PhaseMusic
        {
            [Tooltip("게임 단계")]
            public GamePhase phase;
            [Tooltip("이 단계의 배경음악 키 (비우면 음악 없음)")]
            public string music;
            [Tooltip("이 단계에 들어갈 때 한 번 낼 징글 키 (비우면 없음)")]
            public string jingleOnEnter;
            [Tooltip("켜면 숲 환경음을 같이 깔아요")]
            public bool ambient;
        }

        [Header("단계별")]
        [SerializeField] List<PhaseMusic> phases = new List<PhaseMusic>();

        [Header("특별한 경우")]
        [Tooltip("모드 선택(메인) 화면 음악")]
        [SerializeField] string titleMusic = "BGM_Title";
        [Tooltip("일반 모드 보스전 음악 (등장 연출·결투 음악 대신)")]
        [SerializeField] string bossMusic = "BGM_Boss";
        [Tooltip("결투에서 이겼을 때 징글 (끝나면 검 사냥 음악으로)")]
        [SerializeField] string duelWinJingle = "Jingle_DuelWin";
        [Tooltip("결투에서 이긴 뒤 숲으로 돌아갈 때까지 틀 음악이 나올 단계")]
        [SerializeField] GamePhase afterDuelWinPhase = GamePhase.SwordHunt;
        [Tooltip("숲 환경음 키")]
        [SerializeField] string ambientKey = "AMB_ForestNight";

        public string TitleMusic => titleMusic;
        public string BossMusic => bossMusic;
        public string DuelWinJingle => duelWinJingle;
        public GamePhase AfterDuelWinPhase => afterDuelWinPhase;
        public string AmbientKey => ambientKey;
        public IReadOnlyList<PhaseMusic> Phases => phases;

        public PhaseMusic Get(GamePhase phase)
        {
            foreach (var p in phases) if (p != null && p.phase == phase) return p;
            return null;
        }

#if UNITY_EDITOR
        /// <summary>에디터 설치용: 단계 줄이 없으면 추가 (이미 있으면 그대로)</summary>
        public void EditorEnsure(GamePhase phase, string music, string jingle, bool ambient)
        {
            if (Get(phase) != null) return;
            phases.Add(new PhaseMusic { phase = phase, music = music, jingleOnEnter = jingle, ambient = ambient });
        }
#endif
    }
}
