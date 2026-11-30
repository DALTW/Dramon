using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>기습 결투에서 이겼을 때 전리품 창 아래에 "기습당해 골드 −N"을 보여 준다. 다른 결투가 시작되면 숨겨요.</summary>
    public class AmbushNoteUI : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("기습 결투 벌칙 (잃은 골드를 알려줘요)")]
        [SerializeField] NestAmbushHandler ambush;
        [Tooltip("결투가 시작되면 안내를 숨겨요")]
        [SerializeField] DuelSession duelSession;
        [Tooltip("안내 창 (전리품 창 LootWindow 안, 평소에는 꺼져 있음)")]
        [SerializeField] GameObject note;
        [Tooltip("안내 문구 Text")]
        [SerializeField] Text label;

        [Header("문구")]
        [Tooltip("골드를 잃었을 때. {0} = 잃은 골드")]
        [SerializeField] string format = "기습당해 골드 −{0}";
        [Tooltip("골드가 없어서 잃지 않았을 때")]
        [SerializeField] string noGoldText = "기습당했지만 잃은 골드는 없다";

        void Awake()
        {
            if (note != null) note.SetActive(false);
        }

        void OnEnable()
        {
            if (ambush != null) ambush.PenaltyApplied += Show;
            if (duelSession != null) duelSession.EncounterStarted += HandleEncounterStarted;
        }

        void OnDisable()
        {
            if (ambush != null) ambush.PenaltyApplied -= Show;
            if (duelSession != null) duelSession.EncounterStarted -= HandleEncounterStarted;
        }

        void Show(int goldLost)
        {
            if (label != null) label.text = goldLost > 0 ? string.Format(format, goldLost) : noGoldText;
            if (note != null) note.SetActive(true);
        }

        void HandleEncounterStarted(DragonSpecies _)
        {
            if (note != null) note.SetActive(false);
        }
    }
}
