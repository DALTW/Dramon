using System;
using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 지금 언어를 정하고 바꾸는 곳 (Managers/Language).
    /// 시작할 때 저장된 언어를 불러오고(없으면 LanguageSettings의 기본 언어 = English), 바꾸면 PlayerPrefs에 저장한 뒤
    /// "언어 바뀜"을 알려서 열려 있는 화면 글자를 바로 다시 쓰게 한다. 게임 진행 상태는 건드리지 않아요.
    /// 다른 스크립트보다 먼저 시작해요 (Script Execution Order −1000).
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class LanguageManager : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("언어 설정 (Settings/Localization/LanguageSettings): 번역 표 CSV, 첫 실행 기본 언어, 저장 키")]
        [SerializeField] LanguageSettings settings;

        [Header("확인용 (실행 중)")]
        [Tooltip("지금 언어. 실행 중에 여기서 바꿔도 바로 적용돼요")]
        [SerializeField] GameLanguage current = GameLanguage.English;

        /// <summary>Scene에 있는 언어 관리자 (없으면 null)</summary>
        public static LanguageManager Instance { get; private set; }

        /// <summary>언어가 바뀌었을 때 (Loc.Changed와 같은 때)</summary>
        public event Action<GameLanguage> LanguageChanged;

        public GameLanguage Current => Loc.Language;
        public LanguageSettings Settings => settings;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[Dramon] LanguageManager가 두 개 있어요. 먼저 있던 것을 써요.", this);
                enabled = false;
                return;
            }
            Instance = this;
            current = LoadSaved();
            Loc.Init(settings, current);
        }

        void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            Loc.Shutdown();
        }

        /// <summary>언어 바꾸기 (저장하고, 열려 있는 화면 글자를 바로 다시 써요)</summary>
        public void SetLanguage(GameLanguage language)
        {
            current = language;
            PlayerPrefs.SetInt(PrefsKey, (int)language);
            PlayerPrefs.Save();
            if (Loc.Language == language) return;
            Loc.SetLanguage(language);
            LanguageChanged?.Invoke(language);
        }

        /// <summary>버튼 On Click용: 0 = 한국어, 1 = English</summary>
        public void SetLanguageIndex(int index) => SetLanguage(index == 0 ? GameLanguage.Korean : GameLanguage.English);
        public void SetKorean() => SetLanguage(GameLanguage.Korean);
        public void SetEnglish() => SetLanguage(GameLanguage.English);

        string PrefsKey => settings != null ? settings.PrefsKey : "Dramon.Language";

        GameLanguage LoadSaved()
        {
            var fallback = settings != null ? settings.DefaultLanguage : GameLanguage.English;
            if (!PlayerPrefs.HasKey(PrefsKey)) return fallback;
            int saved = PlayerPrefs.GetInt(PrefsKey, (int)fallback);
            return Enum.IsDefined(typeof(GameLanguage), saved) ? (GameLanguage)saved : fallback;
        }

#if UNITY_EDITOR
        // 실행 중에 Inspector의 "지금 언어"를 바꾸면 바로 적용
        void OnValidate()
        {
            if (!Application.isPlaying || Instance != this || current == Loc.Language) return;
            var next = current;
            UnityEditor.EditorApplication.delayCall += () => { if (this != null) SetLanguage(next); };
        }
#endif
    }
}
