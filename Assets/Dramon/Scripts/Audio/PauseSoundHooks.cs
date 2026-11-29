using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 일시정지 소리: 메뉴 열기·닫기 소리, 일시정지 중 게임 효과음·환경음 멈춤(AudioListener.pause), 배경음악 작게(덕킹).
    /// UI 소리와 배경음악은 일시정지 중에도 들린다.
    /// </summary>
    public class PauseSoundHooks : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] SfxPlayer sfx;
        [SerializeField] PauseState pauseState;
        [SerializeField] BgmPlayer bgm;

        [Header("설정")]
        [Tooltip("켜면 일시정지 중 게임 효과음·환경음을 멈춰요")]
        [SerializeField] bool pauseGameSounds = true;
        [Tooltip("켜면 일시정지 중 배경음악을 작게 (크기는 BgmPlayer의 '일시정지 중 음악 크기')")]
        [SerializeField] bool duckMusic = true;

        [Header("소리 키")]
        [SerializeField] string pauseOpen = "SFX_UI_PauseOpen";
        [SerializeField] string pauseClose = "SFX_UI_PauseClose";

        void OnEnable()
        {
            if (pauseState == null) return;
            pauseState.Paused += HandlePaused;
            pauseState.Resumed += HandleResumed;
        }

        void OnDisable()
        {
            if (pauseState != null)
            {
                pauseState.Paused -= HandlePaused;
                pauseState.Resumed -= HandleResumed;
            }
            if (pauseGameSounds) AudioListener.pause = false;
        }

        void HandlePaused()
        {
            if (pauseGameSounds) AudioListener.pause = true;
            if (duckMusic && bgm != null) bgm.SetDucked(true);
            if (sfx != null) sfx.Play(pauseOpen);
        }

        void HandleResumed()
        {
            if (pauseGameSounds) AudioListener.pause = false;
            if (bgm != null) bgm.SetDucked(false);
            if (sfx != null) sfx.Play(pauseClose);
        }
    }
}
