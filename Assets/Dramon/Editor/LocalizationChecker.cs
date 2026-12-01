using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Dramon.EditorTools
{
    /// <summary>
    /// 다국어 점검 메뉴.
    /// - 빠진 번역 검사: en 빈칸 / 쓰는데 CSV에 없는 키 / CSV에만 있고 안 쓰는 키를 Console에 적는다.
    ///   (참고로 한국어 원문과 다른 ko, 겹치는 키, {0}·{?1} 자리가 ko와 en에서 다른 줄도 적어요)
    ///   자세한 목록은 Logs/Dramon_LocalizationCheck.txt
    /// - 저장된 언어 초기화: PlayerPrefs의 언어를 지워 다음 실행을 "처음 실행"처럼 (기본 언어 English)
    /// 키를 모으는 곳: 열린 Scene과 Prefab의 ILocalizedSource 컴포넌트, Settings의 ILocalizedSource 에셋,
    /// 스크립트의 Loc.Get("…")·Loc.GetOr("…", "…") 같은 글자 키 (키를 이어 붙여 만드는 곳은 빼고), [LocKeyProvider] 메서드
    /// </summary>
    public static class LocalizationChecker
    {
        const string ScriptsFolder = "Assets/Dramon/Scripts";
        const string PrefabFolder = "Assets/Dramon/Prefabs";
        const string SettingsFolder = "Assets/Dramon/Settings";
        const string LogPath = "Logs/Dramon_LocalizationCheck.txt";

        static readonly Regex CodeKey = new Regex(
            @"Loc\.(Get|GetOr|Format|FormatOr|Has|PluralKey)\(\s*""((?:[^""\\]|\\.)+)""(?=\s*[,)])(?:\s*,\s*(@?""(?:[^""\\]|\\.|"""")*""))?",
            RegexOptions.Compiled);
        static readonly Regex Token = new Regex(@"\{\??\d+(?::[^}]*)?\}|\{\w+\}", RegexOptions.Compiled);

        class Use
        {
            public string key;
            public string original;
            public string where;
        }

        [MenuItem("Dramon/Localization/빠진 번역 검사")]
        public static void Check()
        {
            var settings = FindSettings();
            if (settings == null || settings.Table == null)
            {
                Debug.LogError("[Dramon] LanguageSettings 또는 번역 표 CSV가 없어요. 다국어 설치 메뉴를 먼저 실행해 주세요.");
                return;
            }
            var table = LocalizationTable.Parse(settings.Table.text);
            var uses = new List<Use>();
            CollectScenes(uses);
            CollectPrefabs(uses);
            CollectAssets(uses);
            CollectCode(uses);
            CollectProviders(uses);

            var report = new StringBuilder();
            var used = new HashSet<string>();
            foreach (var u in uses) if (!string.IsNullOrEmpty(u.key)) used.Add(u.key);

            // 1) en 빈칸
            var emptyEn = table.Keys.Where(k => table.TryGetEntry(k, out var e) && string.IsNullOrEmpty(e.en)).ToList();
            // 2) 쓰는데 CSV에 없는 키 (key.one/.other가 있으면 있는 것으로)
            var missing = uses.Where(u => !string.IsNullOrEmpty(u.key) && !table.Contains(u.key)
                                          && !table.Contains(u.key + ".one") && !table.Contains(u.key + ".other"))
                              .GroupBy(u => u.key).OrderBy(g => g.Key).ToList();
            var emptyKeyUses = uses.Where(u => string.IsNullOrEmpty(u.key)).ToList();
            // 3) CSV에만 있는 키
            var unused = table.Keys.Where(k => !used.Contains(k) && !used.Contains(StripPlural(k))).ToList();
            // 참고: 원문과 다른 ko
            var koDiff = uses.Where(u => u.original != null && table.TryGetEntry(u.key, out var e) && Normalize(e.ko) != Normalize(u.original))
                             .GroupBy(u => u.key).OrderBy(g => g.Key).ToList();
            // 참고: 자리표시 다름
            var tokenDiff = new List<string>();
            foreach (var k in table.Keys)
            {
                if (!table.TryGetEntry(k, out var e) || string.IsNullOrEmpty(e.en)) continue;
                string a = Tokens(e.ko), b = Tokens(e.en);
                if (a != b) tokenDiff.Add($"{k}  ko[{a}] en[{b}]");
            }

            report.AppendLine($"번역 표: {AssetDatabase.GetAssetPath(settings.Table)} · 키 {table.Count}개 · 쓰는 곳 {uses.Count}곳");
            Section(report, "en 빈칸", emptyEn.Select(k => k));
            Section(report, "쓰는데 CSV에 없는 키", missing.Select(g => $"{g.Key}  ← {string.Join(", ", g.Select(u => u.where).Distinct().Take(4))}"));
            Section(report, "키가 비어 있는 곳", emptyKeyUses.Select(u => $"{u.where}  (원문 \"{Short(u.original)}\")"));
            Section(report, "CSV에만 있고 안 쓰는 키", unused);
            Section(report, "(참고) 한국어 원문과 다른 ko", koDiff.Select(g =>
            {
                table.TryGetEntry(g.Key, out var e);
                return $"{g.Key}  ko \"{Short(e.ko)}\" ≠ 원문 \"{Short(g.First().original)}\"  ← {g.First().where}";
            }));
            Section(report, "(참고) 겹치는 키", table.DuplicateKeys);
            Section(report, "(참고) {0}·{?1} 자리가 ko와 en에서 다름", tokenDiff);

            Directory.CreateDirectory("Logs");
            File.WriteAllText(LogPath, report.ToString(), new UTF8Encoding(true));

            int problems = emptyEn.Count + missing.Count + unused.Count + emptyKeyUses.Count;
            string summary = $"[Dramon] 빠진 번역 검사: {problems}건 (en 빈칸 {emptyEn.Count} · CSV에 없는 키 {missing.Count} · 키 빈칸 {emptyKeyUses.Count} · 안 쓰는 키 {unused.Count}) " +
                             $"/ 참고: 원문과 다른 ko {koDiff.Count} · 겹치는 키 {table.DuplicateKeys.Count} · 자리표시 다름 {tokenDiff.Count}\n" +
                             $"키 {table.Count}개 · 자세한 목록: {LogPath}\n\n" + Clip(report.ToString(), 12000);
            if (problems == 0 && koDiff.Count == 0 && table.DuplicateKeys.Count == 0 && tokenDiff.Count == 0) Debug.Log(summary);
            else Debug.LogWarning(summary);
        }

        [MenuItem("Dramon/Localization/저장된 언어 초기화")]
        public static void ClearSavedLanguage()
        {
            var settings = FindSettings();
            string key = settings != null ? settings.PrefsKey : "Dramon.Language";
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            Debug.Log($"[Dramon] 저장된 언어를 지웠어요 ({key}). 다음 실행은 기본 언어({(settings != null ? settings.DefaultLanguage : GameLanguage.English)})로 시작해요.");
        }

        static LanguageSettings FindSettings()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:LanguageSettings"))
            {
                var s = AssetDatabase.LoadAssetAtPath<LanguageSettings>(AssetDatabase.GUIDToAssetPath(guid));
                if (s != null) return s;
            }
            return null;
        }

        // ---- 모으기 ----

        static void Add(List<Use> uses, List<LocEntry> entries, string where)
        {
            foreach (var e in entries) uses.Add(new Use { key = e.key, original = e.original, where = where });
            entries.Clear();
        }

        static void CollectScenes(List<Use> uses)
        {
            var buffer = new List<LocEntry>();
            for (int s = 0; s < UnityEngine.SceneManagement.SceneManager.sceneCount; s++)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(s);
                if (!scene.isLoaded) continue;
                foreach (var root in scene.GetRootGameObjects())
                foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (!(mb is ILocalizedSource src)) continue;
                    src.CollectLocEntries(buffer);
                    Add(uses, buffer, $"{scene.name}:{PathOf(mb.transform)} ({mb.GetType().Name})");
                }
            }
        }

        static void CollectPrefabs(List<Use> uses)
        {
            var buffer = new List<LocEntry>();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) continue;
                foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (!(mb is ILocalizedSource src)) continue;
                    src.CollectLocEntries(buffer);
                    Add(uses, buffer, $"{Path.GetFileName(path)}:{PathOf(mb.transform)} ({mb.GetType().Name})");
                }
            }
        }

        static void CollectAssets(List<Use> uses)
        {
            var buffer = new List<LocEntry>();
            foreach (var guid in AssetDatabase.FindAssets("t:ScriptableObject", new[] { SettingsFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (!(obj is ILocalizedSource src)) continue;
                    src.CollectLocEntries(buffer);
                    Add(uses, buffer, path.Replace(SettingsFolder + "/", "Settings/"));
                }
            }
        }

        static void CollectCode(List<Use> uses)
        {
            foreach (var file in Directory.GetFiles(ScriptsFolder, "*.cs", SearchOption.AllDirectories))
            {
                string text = File.ReadAllText(file);
                foreach (Match m in CodeKey.Matches(text))
                {
                    string key = Unescape(m.Groups[2].Value);
                    string original = null;
                    if ((m.Groups[1].Value == "GetOr" || m.Groups[1].Value == "FormatOr") && m.Groups[3].Success)
                        original = Literal(m.Groups[3].Value);
                    int line = text.Take(m.Index).Count(c => c == '\n') + 1;
                    uses.Add(new Use { key = key, original = original, where = $"{Path.GetFileName(file)}:{line}" });
                }
            }
        }

        static void CollectProviders(List<Use> uses)
        {
            var buffer = new List<LocEntry>();
            foreach (var method in TypeCache.GetMethodsWithAttribute<LocKeyProviderAttribute>())
            {
                if (!method.IsStatic) continue;
                var ps = method.GetParameters();
                if (ps.Length != 1 || ps[0].ParameterType != typeof(List<LocEntry>)) continue;
                try { method.Invoke(null, new object[] { buffer }); }
                catch (TargetInvocationException e) { Debug.LogException(e.InnerException ?? e); }
                Add(uses, buffer, $"{method.DeclaringType?.Name}.{method.Name}");
            }
        }

        // ---- 도움 ----

        static string PathOf(Transform t)
        {
            var parts = new List<string>();
            for (var p = t; p != null; p = p.parent) parts.Add(p.name);
            parts.Reverse();
            return string.Join("/", parts);
        }

        static string StripPlural(string key)
        {
            if (key.EndsWith(".one")) return key.Substring(0, key.Length - 4);
            if (key.EndsWith(".other")) return key.Substring(0, key.Length - 6);
            return key;
        }

        static string Normalize(string s) => (s ?? "").Replace("\r\n", "\n");

        static string Tokens(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return string.Join(" ", Token.Matches(s).Cast<Match>().Select(m => m.Value).Distinct().OrderBy(x => x));
        }

        static string Short(string s)
        {
            s = (s ?? "").Replace("\n", "⏎");
            return s.Length > 40 ? s.Substring(0, 40) + "…" : s;
        }

        static string Unescape(string s) => Regex.Unescape(s);

        static string Literal(string lit)
        {
            if (lit.StartsWith("@\"")) return lit.Substring(2, lit.Length - 3).Replace("\"\"", "\"");
            return Regex.Unescape(lit.Substring(1, lit.Length - 2));
        }

        static void Section(StringBuilder sb, string title, IEnumerable<string> lines)
        {
            var list = lines.ToList();
            sb.AppendLine();
            sb.AppendLine($"== {title}: {list.Count}");
            foreach (var l in list) sb.AppendLine("  " + l);
        }

        static string Clip(string s, int max) => s.Length <= max ? s : s.Substring(0, max) + "\n… (나머지는 로그 파일)";
    }
}
