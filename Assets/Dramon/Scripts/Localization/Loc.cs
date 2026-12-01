using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 번역 글자를 가져오는 곳 (모든 스크립트는 이것으로만 화면 글자를 가져와요).
    /// - Get(key) / Format(key, …): 번역 표에서 지금 언어 글자
    /// - GetOr(key, 원문) / FormatOr(key, 원문, …): 키가 번역 표에 없으면 원문(Inspector·에셋의 한국어)을 써요
    /// 지금 언어 칸이 비었으면 ko, ko도 비었으면 원문, 원문도 없으면 키 이름을 보여 줘요.
    /// LanguageManager가 없을 때(에디터에서 실행 전 등)는 한국어로 읽어요.
    /// </summary>
    public static class Loc
    {
        static LocalizationTable table;
        static TextAsset tableAsset;
        static GameLanguage language = GameLanguage.Korean;
        static bool warnMissing = true;
        static readonly HashSet<string> warned = new HashSet<string>();

        /// <summary>언어가 바뀌었을 때 (열려 있는 화면 글자를 다시 쓰는 곳들이 듣고 있어요)</summary>
        public static event Action Changed;

        /// <summary>지금 언어</summary>
        public static GameLanguage Language => language;
        public static bool IsKorean => language == GameLanguage.Korean;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            table = null;
            tableAsset = null;
            language = GameLanguage.Korean;
            warnMissing = true;
            warned.Clear();
            Changed = null;
        }

        /// <summary>LanguageManager가 시작할 때 부른다</summary>
        internal static void Init(LanguageSettings settings, GameLanguage startLanguage)
        {
            tableAsset = settings != null ? settings.Table : null;
            warnMissing = settings == null || settings.WarnMissingKeys;
            table = null;
            language = startLanguage;
        }

        /// <summary>LanguageManager가 언어를 바꿀 때 부른다</summary>
        internal static void SetLanguage(GameLanguage next)
        {
            if (language == next) return;
            language = next;
            Changed?.Invoke();
        }

        /// <summary>LanguageManager가 사라질 때 (한국어 원문 읽기로 돌아가요)</summary>
        internal static void Shutdown()
        {
            language = GameLanguage.Korean;
            tableAsset = null;
            table = null;
        }

#if UNITY_EDITOR
        /// <summary>에디터 검사 도구용: Play가 아닐 때만 잠깐 다른 언어로 읽어요 (이벤트 없음). 다 쓰면 Korean으로 돌려 놓아요</summary>
        public static void EditorPreviewLanguage(GameLanguage preview)
        {
            if (Application.isPlaying) return;
            language = preview;
        }
#endif

        /// <summary>번역 표를 다시 읽게 한다 (에디터에서 CSV를 저장했을 때). 실행 중이면 화면 글자도 다시 써요</summary>
        public static void ReloadTable()
        {
            table = null;
            warned.Clear();
            if (Application.isPlaying) Changed?.Invoke();
        }

        /// <summary>지금 쓰는 번역 표</summary>
        public static LocalizationTable Table
        {
            get
            {
                if (table != null) return table;
                var asset = tableAsset;
#if UNITY_EDITOR
                if (asset == null) asset = EditorFindTable();
#endif
                table = asset != null ? LocalizationTable.Parse(asset.text) : LocalizationTable.Empty;
                return table;
            }
        }

        public static bool Has(string key) => !string.IsNullOrEmpty(key) && Table.Contains(key);

        /// <summary>키의 지금 언어 글자 (없으면 키 이름)</summary>
        public static string Get(string key) => GetOr(key, null);

        /// <summary>키의 지금 언어 글자. 키가 번역 표에 없으면 원문(fallback)</summary>
        public static string GetOr(string key, string fallback)
        {
            if (string.IsNullOrEmpty(key)) return fallback ?? "";
            if (Table.TryGetEntry(key, out var entry))
            {
                string value = entry.Get(language);
                if (!string.IsNullOrEmpty(value)) return value;
                if (!string.IsNullOrEmpty(entry.ko)) return entry.ko;
                return fallback ?? key;
            }
            WarnMissing(key);
            return fallback ?? key;
        }

        /// <summary>키 글자에 {0}, {1} … 자리를 채운다</summary>
        public static string Format(string key, params object[] args) => SafeFormat(key, Get(key), args);

        /// <summary>키 글자에 {0}, {1} … 자리를 채운다. 키가 없으면 원문(fallback)으로</summary>
        public static string FormatOr(string key, string fallback, params object[] args) => SafeFormat(key, GetOr(key, fallback), args);

        /// <summary>
        /// 개수에 따라 key.one / key.other 중 있는 키를 고른다 (영어 "1 card" / "2 cards"처럼).
        /// 둘 다 없으면 key 그대로.
        /// </summary>
        public static string PluralKey(string key, int count)
        {
            if (string.IsNullOrEmpty(key)) return key;
            string pick = key + (count == 1 ? ".one" : ".other");
            return Has(pick) ? pick : key;
        }

        /// <summary>키 앞부분(prefix)과 뒷부분을 이어 키를 만든다. prefix가 비면 기본 앞부분을 써요</summary>
        public static string Key(string prefix, string defaultPrefix, string suffix)
        {
            string head = string.IsNullOrEmpty(prefix) ? defaultPrefix : prefix;
            if (string.IsNullOrEmpty(head)) return suffix;
            return string.IsNullOrEmpty(suffix) ? head : head + "." + suffix;
        }

        /// <summary>
        /// 데이터 에셋의 키 앞부분: locKey가 있으면 그것, 비었으면 "분류.에셋이름"
        /// (에셋 이름의 첫 '_' 앞은 떼요. 예: Card_SmokeRoll → card.SmokeRoll, Mode_Normal → mode.Normal)
        /// </summary>
        public static string AssetKey(string category, UnityEngine.Object asset, string locKey)
        {
            if (!string.IsNullOrEmpty(locKey)) return locKey;
            if (asset == null) return category;
            string name = asset.name;
            int bar = name.IndexOf('_');
            if (bar >= 0 && bar < name.Length - 1) name = name.Substring(bar + 1);
            return string.IsNullOrEmpty(category) ? name : category + "." + name;
        }

        static string SafeFormat(string key, string format, object[] args)
        {
            if (args == null || args.Length == 0) return format;
            try { return string.Format(format, args); }
            catch (FormatException)
            {
#if UNITY_EDITOR
                if (warned.Add("format:" + key))
                    Debug.LogWarning($"[Dramon] 번역 글자의 {{0}} 자리가 맞지 않아요: {key} → \"{format}\"");
#endif
                return format;
            }
        }

        static void WarnMissing(string key)
        {
#if UNITY_EDITOR
            if (!warnMissing || !Application.isPlaying || !warned.Add(key)) return;
            Debug.LogWarning($"[Dramon] 번역 표에 없는 키: {key} (원문을 보여 줘요)");
#endif
        }

#if UNITY_EDITOR
        static TextAsset EditorFindTable()
        {
            foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:LanguageSettings"))
            {
                var settings = UnityEditor.AssetDatabase.LoadAssetAtPath<LanguageSettings>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                if (settings != null && settings.Table != null)
                {
                    warnMissing = settings.WarnMissingKeys;
                    return settings.Table;
                }
            }
            return null;
        }
#endif
    }
}
