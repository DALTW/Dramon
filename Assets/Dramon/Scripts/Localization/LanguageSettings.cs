using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 다국어 설정 (Settings/Localization/LanguageSettings): 번역 표 CSV 연결, 첫 실행 기본 언어, 저장 키.
    /// Managers/Language의 LanguageManager가 이 설정을 읽어요.
    /// </summary>
    [CreateAssetMenu(fileName = "LanguageSettings", menuName = "Dramon/Localization/Language Settings")]
    public class LanguageSettings : ScriptableObject
    {
        [Header("번역 표")]
        [Tooltip("번역 표 CSV (Assets/Dramon/Localization/Dramon_Strings.csv). 열: key, ko, en, note. UTF-8로 저장해요")]
        [SerializeField] TextAsset table;

        [Header("언어")]
        [Tooltip("저장된 언어가 없을 때(처음 실행) 쓸 언어. PC 언어와 상관없어요")]
        [SerializeField] GameLanguage defaultLanguage = GameLanguage.English;
        [Tooltip("고른 언어를 저장할 PlayerPrefs 키 이름")]
        [SerializeField] string prefsKey = "Dramon.Language";

        [Header("에디터")]
        [Tooltip("켜면 번역 표에 없는 키를 쓸 때 Console에 경고를 키마다 한 번 적어요 (에디터에서만)")]
        [SerializeField] bool warnMissingKeys = true;

        public TextAsset Table => table;
        public GameLanguage DefaultLanguage => defaultLanguage;
        public string PrefsKey => string.IsNullOrEmpty(prefsKey) ? "Dramon.Language" : prefsKey;
        public bool WarnMissingKeys => warnMissingKeys;
    }
}
