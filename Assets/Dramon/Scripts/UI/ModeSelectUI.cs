using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>
    /// 모드 선택 화면: [일반 모드] [무한 모드]. 무한 모드는 일반 모드를 클리어해야 열려요 (잠금 표시).
    /// 고르면 그 모드의 1 스테이지로 새로 시작한다. 게임을 켤 때와 엔딩·기록 창의 [모드 선택]에서 열린다.
    /// </summary>
    public class ModeSelectUI : MonoBehaviour, ILocalizedSource
    {
        [Header("연결")]
        [SerializeField] StageProgress stageProgress;
        [SerializeField] ProgressSave save;
        [Tooltip("모드 선택 화면 (자식 Panel)")]
        [SerializeField] GameObject panel;
        [SerializeField] GameModeData normalMode;
        [SerializeField] GameModeData endlessMode;

        [Header("화면 글자")]
        [SerializeField] Text normalDescription;
        [SerializeField] Text endlessDescription;
        [Tooltip("무한 모드 버튼 (잠겼으면 흐리게)")]
        [SerializeField] Button endlessButton;
        [Tooltip("잠금 아이콘 칸 (그림이 비어 있으면 숨겨요)")]
        [SerializeField] Image lockIcon;
        [SerializeField] Text recordLabel;
        [Tooltip("잠긴 모드를 눌렀을 때 문구")]
        [SerializeField] Text messageLabel;

        [Header("그림 칸 (그림이 비어 있으면 숨겨요)")]
        [Tooltip("모드 선택 화면 배경 그림 (Panel/TEMP_Background, 화면 전체)")]
        [SerializeField] Image backgroundPicture;
        [Tooltip("제목 그림 (Window/TEMP_TitleLogo). 그림을 넣으면 아래 제목 글자는 숨겨요")]
        [SerializeField] Image titlePicture;
        [Tooltip("제목 글자 \"Dramon\" (제목 그림이 있으면 숨김)")]
        [SerializeField] Text titleLabel;

        [Header("진행")]
        [Tooltip("켜면 게임을 켤 때 모드 선택 화면부터 보여요")]
        [SerializeField] bool showOnStart = true;
        [Tooltip("잠긴 버튼 색")]
        [SerializeField] Color lockedButtonColor = new Color(0.55f, 0.52f, 0.48f, 1f);

        [Header("번역")]
        [Tooltip("번역 표(CSV)에서 찾을 키 앞부분. 비워 두면 ui.mode (ui.mode.record 등). 모드 이름·설명은 모드 데이터(mode.*)에서 읽어요")]
        [SerializeField] string locKey = "";

        [Header("문구 (원문 · 실제 글자는 번역 표)")]
        [Tooltip("{0} = 일반 모드 클리어 표시, {1} = 최고 클리어 시간, {2} = 무한 모드 최고 스테이지")]
        [SerializeField] string recordFormat = "일반 모드 {0} · 최고 {1}    무한 모드 최고 {2} 스테이지";
        [SerializeField] string clearedMark = "클리어!";
        [SerializeField] string notClearedMark = "아직";
        [SerializeField] string noTimeText = "--:--";

        [Header("임시 에셋 표시")]
        [TextArea(1, 3)]
        [SerializeField] string tempAssetNote = "임시: 기본 창과 글자 버튼만 씀. 모드 선택 화면 그림(Background Picture·Title Picture 칸)과 잠금 아이콘(Lock Icon 칸)이 비어 있음";

        const string LocDefault = "ui.mode";

        Color endlessButtonColor = Color.white;
        GameModeData shownLockedMode;

        public bool IsOpen => panel != null && panel.activeSelf;
        public string TempAssetNote => tempAssetNote;

        void Awake()
        {
            if (endlessButton != null && endlessButton.image != null) endlessButtonColor = endlessButton.image.color;
        }

        void Start()
        {
            if (showOnStart) Open();
            else if (panel != null) panel.SetActive(false);
        }

        void OnEnable() => Loc.Changed += HandleLanguageChanged;
        void OnDisable() => Loc.Changed -= HandleLanguageChanged;

        string K(string suffix) => Loc.Key(locKey, LocDefault, suffix);

        public void CollectLocEntries(List<LocEntry> into)
        {
            into.Add(new LocEntry(K("record"), recordFormat));
            into.Add(new LocEntry(K("cleared"), clearedMark));
            into.Add(new LocEntry(K("notCleared"), notClearedMark));
        }

        // 언어를 바꾸면 열려 있는 화면 글자를 다시 쓴다 (잠금 문구가 떠 있었으면 그것도)
        void HandleLanguageChanged()
        {
            if (!IsOpen) return;
            Refresh();
            if (messageLabel != null && shownLockedMode != null) messageLabel.text = shownLockedMode.LocalizedLockedMessage;
        }

        /// <summary>모드 선택 화면 열기</summary>
        public void Open()
        {
            Refresh();
            shownLockedMode = null;
            if (messageLabel != null) messageLabel.text = "";
            if (panel != null)
            {
                panel.SetActive(true);
                transform.SetAsLastSibling(); // 다른 창 위에
            }
        }

        public void ChooseNormal() => Choose(normalMode);
        public void ChooseEndless() => Choose(endlessMode);

        void Choose(GameModeData mode)
        {
            if (mode == null || stageProgress == null) return;
            if (save != null && !save.IsUnlocked(mode))
            {
                shownLockedMode = mode;
                if (messageLabel != null) messageLabel.text = mode.LocalizedLockedMessage;
                return;
            }
            if (panel != null) panel.SetActive(false);
            stageProgress.StartMode(mode);
        }

        void Refresh()
        {
            if (normalDescription != null && normalMode != null) normalDescription.text = normalMode.LocalizedDescription;
            bool endlessOpen = save == null || save.IsUnlocked(endlessMode);
            if (endlessDescription != null && endlessMode != null)
                endlessDescription.text = endlessOpen ? endlessMode.LocalizedDescription : endlessMode.LocalizedLockedMessage;
            if (endlessButton != null && endlessButton.image != null)
                endlessButton.image.color = endlessOpen ? endlessButtonColor : lockedButtonColor;
            if (lockIcon != null) lockIcon.gameObject.SetActive(!endlessOpen && lockIcon.sprite != null);
            if (backgroundPicture != null) backgroundPicture.gameObject.SetActive(backgroundPicture.sprite != null);
            if (titlePicture != null)
            {
                bool hasTitle = titlePicture.sprite != null;
                titlePicture.gameObject.SetActive(hasTitle);
                if (titleLabel != null) titleLabel.gameObject.SetActive(!hasTitle);
            }
            if (recordLabel != null && save != null)
            {
                float best = save.BestClearSeconds;
                string time = best > 0f ? FormatTime(best) : noTimeText;
                string mark = save.NormalCleared ? Loc.GetOr(K("cleared"), clearedMark) : Loc.GetOr(K("notCleared"), notClearedMark);
                recordLabel.text = Loc.FormatOr(K("record"), recordFormat, mark, time, save.EndlessBestStage);
            }
        }

        public static string FormatTime(float seconds)
        {
            int s = Mathf.FloorToInt(seconds);
            return s >= 3600 ? $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}" : $"{s / 60:00}:{s % 60:00}";
        }
    }
}
