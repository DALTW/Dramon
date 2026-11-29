using UnityEngine;

namespace Dramon
{
    /// <summary>숲·레몬 표시·검 사냥 소리: 칸 열기, 연쇄 열림, 레몬 놓기, 틀린 레몬, 표시 완료, 도구 전환, 둥지에 검 대기, 둥지 클릭</summary>
    public class BoardSoundHooks : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] SfxPlayer sfx;
        [SerializeField] TileOpener tileOpener;
        [SerializeField] LemonMarker lemonMarker;
        [SerializeField] NestMarkCounter nestMarkCounter;
        [Tooltip("(예전 방식) R키 도구 전환. 꺼져 있으면 소리도 안 나요")]
        [SerializeField] ToolSwitcher toolSwitcher;
        [SerializeField] SealedNestHoverDetector nestHover;
        [Tooltip("둥지를 클릭해 결투를 준비할 때")]
        [SerializeField] DuelSession duelSession;

        [Header("소리 키")]
        [SerializeField] string tileOpen = "SFX_Tile_Open";
        [Tooltip("한 번에 이 수 이상 열리면 연쇄 소리")]
        [Min(2)] [SerializeField] int chainThreshold = 2;
        [SerializeField] string tileOpenChain = "SFX_Tile_OpenChain";
        [SerializeField] string lemonPlace = "SFX_Lemon_Place";
        [SerializeField] string lemonWrong = "SFX_Lemon_Wrong";
        [SerializeField] string markingComplete = "SFX_Marking_Complete";
        [SerializeField] string toolSwitch = "SFX_Tool_Switch";
        [SerializeField] string nestHoverGlow = "SFX_Nest_HoverGlow";
        [SerializeField] string nestEnter = "SFX_Nest_Enter";

        void OnEnable()
        {
            if (tileOpener != null) tileOpener.Opened += HandleOpened;
            if (lemonMarker != null) lemonMarker.Placed += HandleLemon;
            if (nestMarkCounter != null) nestMarkCounter.MarkingCompleted += HandleComplete;
            if (toolSwitcher != null) toolSwitcher.ToolChanged += HandleTool;
            if (nestHover != null) nestHover.HoveredNestChanged += HandleHover;
            if (duelSession != null) duelSession.EncounterPreparing += HandleEnter;
        }

        void OnDisable()
        {
            if (tileOpener != null) tileOpener.Opened -= HandleOpened;
            if (lemonMarker != null) lemonMarker.Placed -= HandleLemon;
            if (nestMarkCounter != null) nestMarkCounter.MarkingCompleted -= HandleComplete;
            if (toolSwitcher != null) toolSwitcher.ToolChanged -= HandleTool;
            if (nestHover != null) nestHover.HoveredNestChanged -= HandleHover;
            if (duelSession != null) duelSession.EncounterPreparing -= HandleEnter;
        }

        void Play(string key) { if (sfx != null) sfx.Play(key); }

        void HandleOpened(int count) => Play(count >= chainThreshold ? tileOpenChain : tileOpen);
        void HandleLemon(Vector2Int pos, bool correct) => Play(correct ? lemonPlace : lemonWrong);
        void HandleComplete() => Play(markingComplete);
        void HandleTool(PlayerTool tool) => Play(toolSwitch);
        void HandleHover(ForestTile tile) { if (tile != null) Play(nestHoverGlow); }
        void HandleEnter(DragonSpecies species) => Play(nestEnter);
    }
}
