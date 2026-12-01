using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Dramon.EditorTools
{
    /// <summary>
    /// 메뉴 Dramon/Localization/글자 넘침 검사.
    /// Text 칸에 글자가 다 들어가는지 Unity 글자 배치 계산으로 확인해요. (잘림 · 칸 밖으로 나감)
    /// - Play 중이 아닐 때: 열린 Scene과 Prefab의 고정 문구(LocalizedText)를 한국어·English 둘 다,
    ///   그리고 모든 카드의 이름·설명을 카드 Prefab(CardView) 칸에 넣어 봐요 (기본 숫자 + 두 자리 숫자).
    /// - Play 중일 때: 지금 화면에 보이는 모든 Text의 지금 글자를 확인해요. 넘침이 걱정되는 화면을 띄워 놓고 눌러요.
    /// 결과는 Console과 Logs/Dramon_OverflowCheck.txt
    /// </summary>
    public static class LocalizationOverflowChecker
    {
        const string PrefabFolder = "Assets/Dramon/Prefabs";
        const string LogPath = "Logs/Dramon_OverflowCheck.txt";
        /// <summary>Play가 아닐 때 쓰는 화면 배율 (640×360 기준 → 1920×1080 화면)</summary>
        const float EditScale = 3f;

        [MenuItem("Dramon/Localization/글자 넘침 검사")]
        public static void Check()
        {
            var report = new StringBuilder();
            int checkedCount = 0, problems = 0;

            if (Application.isPlaying)
            {
                report.AppendLine("== 지금 화면에 보이는 Text (" + Loc.Language + ")");
                foreach (var t in Object.FindObjectsByType<Text>(FindObjectsInactive.Exclude))
                {
                    if (!t.isActiveAndEnabled || string.IsNullOrEmpty(t.text)) continue;
                    checkedCount++;
                    float scale = t.canvas != null ? t.canvas.scaleFactor : EditScale;
                    string p = Problem(t, t.text, t.rectTransform.rect.size, scale, null, null);
                    if (p == null) continue;
                    problems++;
                    report.AppendLine($"- {PathOf(t.transform)} : {p}\n    \"{OneLine(t.text)}\"");
                }
            }
            else
            {
                var table = Loc.Table;
                report.AppendLine("== 고정 문구 (LocalizedText) — 열린 Scene");
                for (int s = 0; s < UnityEngine.SceneManagement.SceneManager.sceneCount; s++)
                {
                    var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(s);
                    if (!scene.isLoaded) continue;
                    foreach (var root in scene.GetRootGameObjects())
                        CheckFixed(root, table, report, ref checkedCount, ref problems);
                }
                report.AppendLine();
                report.AppendLine("== 고정 문구 (LocalizedText) — Prefab");
                foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder }))
                {
                    var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                    if (go != null) CheckFixed(go, table, report, ref checkedCount, ref problems);
                }
                report.AppendLine();
                report.AppendLine("== 카드 이름·설명 (CardView Prefab 칸)");
                CheckCards(report, ref checkedCount, ref problems);
            }

            report.Insert(0, $"글자 넘침 검사 · 확인 {checkedCount}개 · 넘침 {problems}개" +
                             (Application.isPlaying ? " (Play 중: 지금 화면)" : " (고정 문구 + 카드)") + "\n\n");
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
            File.WriteAllText(LogPath, report.ToString(), new UTF8Encoding(true));
            string head = $"[Dramon] 글자 넘침 검사: {problems}개 (확인 {checkedCount}개) · 자세한 목록: {LogPath}";
            if (problems > 0) Debug.LogWarning(head + "\n" + report);
            else Debug.Log(head);
        }

        static void CheckFixed(GameObject root, LocalizationTable table, StringBuilder report, ref int checkedCount, ref int problems)
        {
            foreach (var lt in root.GetComponentsInChildren<LocalizedText>(true))
            {
                var t = lt.GetComponent<Text>();
                if (t == null || string.IsNullOrEmpty(lt.Key) || !table.TryGetEntry(lt.Key, out var entry)) continue;
                var fitter = lt.GetComponent<ContentSizeFitter>();
                bool autoWidth = fitter != null && fitter.horizontalFit != ContentSizeFitter.FitMode.Unconstrained;
                bool autoHeight = fitter != null && fitter.verticalFit != ContentSizeFitter.FitMode.Unconstrained;
                var size = t.rectTransform.rect.size;
                foreach (var (lang, text) in new[] { ("ko", entry.ko), ("en", entry.en) })
                {
                    if (string.IsNullOrEmpty(text)) continue;
                    checkedCount++;
                    string p = Problem(t, text, size, EditScale, null, null, autoWidth, autoHeight);
                    if (p == null) continue;
                    problems++;
                    report.AppendLine($"- [{lang}] {PathOf(t.transform)} ({lt.Key}) : {p}\n    \"{OneLine(text)}\"");
                }
            }
        }

        static void CheckCards(StringBuilder report, ref int checkedCount, ref int problems)
        {
            CardView view = null;
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder }))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (go != null && go.TryGetComponent(out view)) break;
            }
            if (view == null) { report.AppendLine("(CardView Prefab을 못 찾았어요)"); return; }
            var so = new SerializedObject(view);
            var nameLabel = so.FindProperty("nameLabel").objectReferenceValue as Text;
            var descLabel = so.FindProperty("descriptionLabel").objectReferenceValue as Text;

            var cards = new List<CardData>();
            foreach (var guid in AssetDatabase.FindAssets("t:CardData"))
            {
                var c = AssetDatabase.LoadAssetAtPath<CardData>(AssetDatabase.GUIDToAssetPath(guid));
                if (c != null) cards.Add(c);
            }
            try
            {
                foreach (var lang in new[] { GameLanguage.Korean, GameLanguage.English })
                {
                    Loc.EditorPreviewLanguage(lang);
                    string tag = lang == GameLanguage.English ? "en" : "ko";
                    foreach (var card in cards)
                    {
                        if (nameLabel != null)
                        {
                            checkedCount++;
                            string p = Problem(nameLabel, card.LocalizedName + " +2", nameLabel.rectTransform.rect.size, EditScale, null, null);
                            if (p != null) { problems++; report.AppendLine($"- [{tag}] {card.name} 이름 (+2 강화 표시 포함) : {p}\n    \"{card.LocalizedName} +2\""); }
                        }
                        if (descLabel == null) continue;
                        int? size = card.DescriptionFontSize > 0 ? card.DescriptionFontSize : (int?)null;
                        float? spacing = card.DescriptionLineSpacing > 0f ? card.DescriptionLineSpacing : (float?)null;
                        var big = new List<int>();
                        foreach (var e in card.Effects) big.Add(e != null ? e.value + 10 : 10);
                        foreach (var (what, text) in new[] { ("설명", CardText.Format(card)), ("설명 (두 자리 숫자)", CardText.Format(card, big)) })
                        {
                            checkedCount++;
                            string p = Problem(descLabel, text, descLabel.rectTransform.rect.size, EditScale, size, spacing);
                            if (p == null) continue;
                            problems++;
                            report.AppendLine($"- [{tag}] {card.name} {what} : {p}\n    \"{OneLine(text)}\"");
                        }
                    }
                }
            }
            finally
            {
                Loc.EditorPreviewLanguage(GameLanguage.Korean);
            }
        }

        /// <summary>글자가 칸에 다 들어가면 null, 아니면 무엇이 얼마나 넘치는지</summary>
        static string Problem(Text t, string text, Vector2 size, float scale, int? fontSize, float? lineSpacing,
            bool autoWidth = false, bool autoHeight = false)
        {
            if (string.IsNullOrEmpty(text) || size.x <= 0f) return null;
            var st = t.GetGenerationSettings(size);
            st.scaleFactor = scale;
            if (fontSize.HasValue) st.fontSize = fontSize.Value;
            if (lineSpacing.HasValue) st.lineSpacing = lineSpacing.Value;
            string note = "";
            if (st.resizeTextForBestFit)
            {
                // Best Fit은 가장 작은 글자 크기로도 넘칠 때만 문제
                st.resizeTextForBestFit = false;
                st.fontSize = t.resizeTextMinSize;
                note = " (Best Fit 최소 크기 " + t.resizeTextMinSize + "로도)";
            }
            var issues = new List<string>();
            var gen = new TextGenerator();
            if (!autoWidth && st.horizontalOverflow == HorizontalWrapMode.Overflow)
            {
                var wide = st;
                wide.generationExtents = Vector2.zero;
                float w = gen.GetPreferredWidth(text, wide) / scale;
                if (w > size.x + 0.5f) issues.Add($"가로 {w:0.#} > 칸 {size.x:0.#}");
            }
            if (!autoHeight)
            {
                if (st.verticalOverflow == VerticalWrapMode.Truncate)
                {
                    gen.Populate(text, st);
                    int shown = gen.characterCountVisible;
                    var all = st;
                    all.verticalOverflow = VerticalWrapMode.Overflow;
                    var genAll = new TextGenerator();
                    genAll.Populate(text, all);
                    if (shown < genAll.characterCountVisible) issues.Add($"잘림 (보이는 글자 {shown}/{genAll.characterCountVisible})");
                }
                else
                {
                    var tall = st;
                    tall.generationExtents = new Vector2(size.x, 0f);
                    float h = gen.GetPreferredHeight(text, tall) / scale;
                    if (h > size.y + 1f) issues.Add($"세로 {h:0.#} > 칸 {size.y:0.#}");
                }
            }
            return issues.Count == 0 ? null : string.Join(", ", issues) + note;
        }

        static string OneLine(string s) => s.Replace("\n", "⏎");

        static string PathOf(Transform t)
        {
            var parts = new List<string>();
            for (var p = t; p != null; p = p.parent) parts.Add(p.name);
            parts.Reverse();
            return string.Join("/", parts);
        }
    }
}
