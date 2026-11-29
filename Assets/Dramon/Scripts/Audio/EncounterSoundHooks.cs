using UnityEngine;

namespace Dramon
{
    /// <summary>등장 연출 소리: 번쩍임, 화면 덮기, 둥지가 깨어남, 보스 등장. 드래곤 울음은 DragonBattlerView가 그대로 낸다</summary>
    public class EncounterSoundHooks : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] SfxPlayer sfx;
        [SerializeField] ScreenFlashUI flash;
        [SerializeField] ScreenWipeTransition wipe;
        [SerializeField] NestWakeSpriteView nestWake;
        [Tooltip("보스 등장 확인용")]
        [SerializeField] DuelSession duelSession;

        [Header("소리 키")]
        [SerializeField] string flashKey = "SFX_Encounter_Flash";
        [SerializeField] string wipeKey = "SFX_Encounter_Wipe";
        [SerializeField] string rumbleKey = "SFX_Nest_Rumble";
        [SerializeField] string bossAppear = "SFX_Boss_Appear";

        void OnEnable()
        {
            if (flash != null) flash.Flashed += HandleFlash;
            if (wipe != null) wipe.CoverStarted += HandleWipe;
            if (nestWake != null) nestWake.Shown += HandleWake;
            if (duelSession != null) duelSession.EncounterStarted += HandleStarted;
        }

        void OnDisable()
        {
            if (flash != null) flash.Flashed -= HandleFlash;
            if (wipe != null) wipe.CoverStarted -= HandleWipe;
            if (nestWake != null) nestWake.Shown -= HandleWake;
            if (duelSession != null) duelSession.EncounterStarted -= HandleStarted;
        }

        void Play(string key) { if (sfx != null) sfx.Play(key); }

        void HandleFlash() => Play(flashKey);
        void HandleWipe() => Play(wipeKey);
        void HandleWake() => Play(rumbleKey);
        void HandleStarted(DragonSpecies species) { if (duelSession != null && duelSession.IsBossDuel) Play(bossAppear); }
    }
}
