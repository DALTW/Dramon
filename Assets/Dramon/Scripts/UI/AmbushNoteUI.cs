using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>기습 결투에서 이겼을 때 전리품 창 아래에 "기습당해 골드 −N"을 보여 준다. 다른 결투가 시작되면 숨겨요.</summary>
    public class AmbushNoteUI : MonoBehaviour, ILocalizedSource
    {
        [Header("번역")]
        [Tooltip("번역 표(CSV)에서 찾을 키 앞부분. 비워 두면 loot.ambush. 아래 문구 칸은 원문(한국어)이고, 화면에는 번역 표의 글자가 나와요")]
        [SerializeField] string locKey = "";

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

        int lastGoldLost;

        void OnEnable()
        {
            if (ambush != null) ambush.PenaltyApplied += Show;
            if (duelSession != null) duelSession.EncounterStarted += HandleEncounterStarted;
            Loc.Changed += RefreshText;
        }

        void OnDisable()
        {
            if (ambush != null) ambush.PenaltyApplied -= Show;
            if (duelSession != null) duelSession.EncounterStarted -= HandleEncounterStarted;
            Loc.Changed -= RefreshText;
        }

        void Show(int goldLost)
        {
            lastGoldLost = goldLost;
            RefreshText();
            if (note != null) note.SetActive(true);
        }

        /// <summary>언어를 바꾸면 보이고 있는 안내 문구를 다시 써요</summary>
        void RefreshText()
        {
            if (label != null) label.text = lastGoldLost > 0 ? F("format", format, lastGoldLost) : L("noGold", noGoldText);
        }

        void HandleEncounterStarted(DragonSpecies _)
        {
            if (note != null) note.SetActive(false);
        }

        // ── 번역 ──
        const string LocDefault = "loot.ambush";
        string K(string suffix) => Loc.Key(locKey, LocDefault, suffix);
        string L(string suffix, string original) => Loc.GetOr(K(suffix), original);
        string F(string suffix, string original, params object[] args) => Loc.FormatOr(K(suffix), original, args);

        public void CollectLocEntries(List<LocEntry> into)
        {
            into.Add(new LocEntry(K("format"), format));
            into.Add(new LocEntry(K("noGold"), noGoldText));
        }
    }
}
