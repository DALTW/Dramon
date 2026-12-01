using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Dramon.EditorTools
{
    /// <summary>
    /// 다국어 1단계: 기반 · 언어 선택 · 고정 문구 (에셋과 지금 열린 Forest Scene).
    /// - Settings/Localization/LanguageSettings (번역 표 Localization/Dramon_Strings.csv 연결, 첫 실행 English)
    /// - Managers/Language (LanguageManager)
    /// - Prefabs/UI/LanguageSelector ("Language / 언어" + [한국어] [English])
    ///   → 모드 선택 화면(ModeSelect/Panel) 오른쪽 위, ESC 메뉴(PauseMenu/Panel/Window) 버튼 아래 (소리 칸·창을 한 줄만큼 아래로)
    /// - 고정 문구 Text에 LocalizedText + 키 (창 제목, 버튼 글자 등. 스크립트가 글자를 넣는 Text는 빼고)
    /// - 상점 행 Prefab 버튼 글자(모두 팔기·1개 팔기·강화·구매)에 LocalizedText
    /// - 같은 스크립트를 두 곳에서 쓰는 곳의 키: 상점 창 위쪽 증표 = shop.tokenTotal, HUD 증표 설명 창 = hud.token.tooltip
    /// 이미 있으면 다시 만들지 않고, 사용자가 바꾼 값·위치는 덮어쓰지 않는다.
    /// </summary>
    public static class LocalizationV1Installer
    {
        const string CsvPath = "Assets/Dramon/Localization/Dramon_Strings.csv";
        const string SettingsFolder = DramonAssetBuilder.SettingsFolder + "/Localization";
        const string SettingsPath = SettingsFolder + "/LanguageSettings.asset";
        const string SelectorPath = DramonAssetBuilder.PrefabFolder + "/UI/LanguageSelector.prefab";
        const string WindowSpriteArt = "UI/UI_Window_9Slice";
        const string Hud = "UI/HUD Canvas/";

        static readonly List<string> report = new List<string>();

        // 고정 문구 Text (Hud 아래 경로 → 키)
        static readonly (string path, string key)[] SceneTexts =
        {
            ("ModeSelect/Panel/Window/Subtitle", "ui.mode.subtitle"),
            ("ModeSelect/Panel/Window/NormalButton/Label", "mode.Normal.name"),
            ("ModeSelect/Panel/Window/EndlessButton/Label", "mode.Endless.name"),
            ("PauseMenu/Panel/Window/Volume/Title", "ui.pause.sound"),
            ("TopBar/ShopButton/Label", "hud.shop"),
            ("MarkingResult/Panel/Title", "marking.result.title"),
            ("MarkingResult/Panel/ConfirmButton/Label", "ui.common.ok"),
            ("GameOver/Panel/Title", "gameover.title"),
            ("GameOver/Panel/RestartButton/Label", "gameover.restart"),
            ("StageClear/Panel/ShopButton/Label", "hud.shop"),
            ("StageClear/Panel/NextStageButton/Label", "stageClear.next"),
            ("Ending/Panel/Window/RetryButton/Label", "ending.retry"),
            ("Ending/Panel/Window/ModeButton/Label", "ui.common.modeSelect"),
            ("RunRecord/Panel/ModeButton/Label", "ui.common.modeSelect"),
            ("DuelScreen/Panel/PlayerHealthWindow/Title", "duel.player.title"),
            ("DuelScreen/Panel/Battle/EndTurnButton/Label", "battle.endTurn"),
            ("DuelScreen/Panel/Battle/BattleLogPanel/Expanded/Header", "log.panel.header"),
            ("DuelScreen/Panel/LootWindow/Title", "loot.title"),
            ("DuelScreen/Panel/LootWindow/EmptyLabel", "loot.empty"),
            ("DuelScreen/Panel/LootWindow/ConfirmButton/Label", "ui.common.ok"),
            ("DuelScreen/Panel/Buttons/TempNote", "duel.temp.note"),
            ("DuelScreen/Panel/Buttons/WinButton/Label", "duel.temp.win"),
            ("DuelScreen/Panel/Buttons/LoseButton/Label", "duel.temp.lose"),
            ("DuelPlaceholder/Panel/Title", "duel.placeholder.title"),
            ("DuelPlaceholder/Panel/WinButton/Label", "duel.temp.win"),
            ("DuelPlaceholder/Panel/LoseButton/Label", "duel.temp.lose"),
            ("ShopWindow/Panel/Window/Title", "shop.title"),
            ("ShopWindow/Panel/Window/CloseButton/Label", "shop.close"),
            ("ShopWindow/Panel/Window/Tabs/SellTab/Label", "shop.tab.sell"),
            ("ShopWindow/Panel/Window/Tabs/CardBuyTab/Label", "shop.tab.cardBuy"),
            ("ShopWindow/Panel/Window/Tabs/CardUpgradeTab/Label", "shop.tab.cardUpgrade"),
            ("ShopWindow/Panel/Window/Tabs/DeckTab/Label", "shop.tab.deck"),
            ("ShopWindow/Panel/Window/Tabs/UpgradeTab/Label", "shop.tab.ability"),
            ("ShopWindow/Panel/Window/Tabs/BuyTab/Label", "shop.tab.items"),
            ("ShopWindow/Panel/Window/Pages/SellPage/EmptyLabel", "shop.sell.empty"),
            ("ShopWindow/Panel/Window/Pages/SellPage/SellAllCommonButton/Label", "shop.sell.all"),
            ("ShopWindow/Panel/Window/Pages/CardUpgradePage/EmptyLabel", "shop.cardUpgrade.empty"),
        };

        // Prefab 안 고정 문구 (Prefab 경로, Prefab 안 경로 → 키)
        static readonly (string prefab, string path, string key)[] PrefabTexts =
        {
            ("Shop/ShopSellRow", "SellAllButton/Label", "shop.sell.row.all"),
            ("Shop/ShopSellRow", "SellOneButton/Label", "shop.sell.row.one"),
            ("Shop/ShopUpgradeRow", "UpgradeButton/Label", "shop.ability.row.upgrade"),
            ("Shop/ShopBuyRow", "BuyButton/Label", "shop.items.row.buy"),
        };

        [MenuItem("Dramon/기능 설치 - 다국어 1단계 (기반·언어 선택·고정 문구)")]
        public static void InstallFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Dramon", "Play 모드를 끈 뒤 실행해 주세요.", "확인");
                return;
            }
            var managers = GameObject.Find("Managers");
            if (managers == null) { Debug.LogError("[Dramon] Managers가 없어요. Forest Scene을 열고 실행해 주세요."); return; }
            var csv = AssetDatabase.LoadAssetAtPath<TextAsset>(CsvPath);
            if (csv == null) { Debug.LogError("[Dramon] 번역 표가 없어요: " + CsvPath); return; }
            report.Clear();

            var settings = SettingsAsset(csv);
            var manager = Manager(managers, settings);
            var selector = SelectorPrefab();
            PlaceInModeSelect(selector, manager);
            PlaceInPauseMenu(selector, manager);
            SceneFixedTexts();
            PrefabFixedTexts();
            SharedScriptKeys();

            AssetDatabase.SaveAssets();
            Loc.ReloadTable();
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            if (report.Count == 0) report.Add("- 바꿀 것 없음 (이미 설치됐거나 직접 바꾼 값)");
            Debug.Log("[Dramon] 다국어 1단계 (기반·언어 선택·고정 문구) 설치 완료\n" + string.Join("\n", report));
        }

        // ── 설정 · 관리자 ──────────────────────
        static LanguageSettings SettingsAsset(TextAsset csv)
        {
            var settings = AssetDatabase.LoadAssetAtPath<LanguageSettings>(SettingsPath);
            if (settings == null)
            {
                DramonAssetBuilder.EnsureFolder(SettingsFolder);
                settings = ScriptableObject.CreateInstance<LanguageSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
                report.Add("- 만듦: " + SettingsPath + " (첫 실행 English, 저장 키 Dramon.Language)");
            }
            var so = new SerializedObject(settings);
            var table = so.FindProperty("table");
            if (table.objectReferenceValue == null)
            {
                table.objectReferenceValue = csv;
                so.ApplyModifiedPropertiesWithoutUndo();
                report.Add("- LanguageSettings: 번역 표 연결 " + CsvPath);
            }
            EditorUtility.SetDirty(settings);
            return settings;
        }

        static LanguageManager Manager(GameObject managers, LanguageSettings settings)
        {
            var existing = Object.FindAnyObjectByType<LanguageManager>(FindObjectsInactive.Include);
            if (existing == null)
            {
                var go = DramonEditorUtil.FindOrCreateChild(managers, "Language");
                existing = go.AddComponent<LanguageManager>();
                report.Add("- 만듦: Managers/Language (LanguageManager)");
            }
            SetRefIfEmpty(existing, "settings", settings);
            return existing;
        }

        // ── 언어 선택 Prefab ───────────────────
        static GameObject SelectorPrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(SelectorPath);
            if (existing != null) return existing;

            var buttonPrefab = DramonAssetBuilder.EnsureHudButtonPrefab();
            var root = new GameObject("LanguageSelector", typeof(RectTransform), typeof(Image), typeof(LanguageSelectorUI));
            root.layer = LayerMask.NameToLayer("UI");
            var rt = (RectTransform)root.transform;
            rt.sizeDelta = new Vector2(200, 24);
            var bg = root.GetComponent<Image>();
            bg.sprite = DramonAssetBuilder.LoadSprite(WindowSpriteArt);
            bg.type = Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 2;
            bg.raycastTarget = true;

            var labelGO = DramonEditorUtil.NewUI("Label", root.transform);
            var lrt = (RectTransform)labelGO.transform;
            lrt.anchorMin = new Vector2(0, 0); lrt.anchorMax = new Vector2(0, 1);
            lrt.pivot = new Vector2(0, 0.5f);
            lrt.anchoredPosition = new Vector2(6, 0);
            lrt.sizeDelta = new Vector2(80, 0);
            var label = labelGO.AddComponent<Text>();
            label.font = DramonAssetBuilder.UIFont;
            label.fontSize = 10;
            label.color = DramonAssetBuilder.TextBrown;
            label.alignment = TextAnchor.MiddleLeft;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.raycastTarget = false;
            label.text = "Language / 언어"; // 언어 이름·이 라벨은 번역하지 않아요

            var korean = LanguageButton(buttonPrefab, root.transform, "KoreanButton", 88, "한국어");
            var english = LanguageButton(buttonPrefab, root.transform, "EnglishButton", 142, "English");

            var ui = root.GetComponent<LanguageSelectorUI>();
            var so = new SerializedObject(ui);
            so.FindProperty("koreanButton").objectReferenceValue = korean;
            so.FindProperty("englishButton").objectReferenceValue = english;
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, SelectorPath);
            Object.DestroyImmediate(root);
            report.Add("- 만듦: " + SelectorPath + " (200×24: \"Language / 언어\" + [한국어] [English], 지금 언어 버튼은 레몬 노랑·다른 버튼은 흐린 색)");
            return prefab;
        }

        static Button LanguageButton(Button prefab, Transform parent, string name, float x, string text)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject, parent);
            go.name = name;
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 0.5f);
            rt.pivot = new Vector2(0, 0.5f);
            rt.anchoredPosition = new Vector2(x, 0);
            rt.sizeDelta = new Vector2(50, 20);
            var le = go.GetComponent<LayoutElement>();
            if (le != null) { le.preferredWidth = 50; le.preferredHeight = 20; }
            var label = go.GetComponentInChildren<Text>(true);
            if (label != null) label.text = text;
            return go.GetComponent<Button>();
        }

        static void PlaceInModeSelect(GameObject prefab, LanguageManager manager)
        {
            var panel = At(Hud + "ModeSelect/Panel");
            if (panel == null) { report.Add("- 모드 선택 화면(ModeSelect/Panel)을 못 찾아서 언어 선택을 넣지 않았어요"); return; }
            if (panel.Find("LanguageSelector") != null) { LinkManager(panel.Find("LanguageSelector"), manager); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, panel);
            go.name = "LanguageSelector";
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(1, 1);
            rt.anchoredPosition = new Vector2(-8, -8);
            go.transform.SetAsLastSibling();
            LinkManager(go.transform, manager);
            report.Add("- 만듦: HUD Canvas/ModeSelect/Panel/LanguageSelector (화면 오른쪽 위, 모드 창 바깥)");
        }

        static void PlaceInPauseMenu(GameObject prefab, LanguageManager manager)
        {
            var window = At(Hud + "PauseMenu/Panel/Window") as RectTransform;
            if (window == null) { report.Add("- ESC 메뉴 창(PauseMenu/Panel/Window)을 못 찾아서 언어 선택을 넣지 않았어요"); return; }
            if (window.Find("LanguageSelector") != null) { LinkManager(window.Find("LanguageSelector"), manager); return; }

            const float rowTop = -144f, rowStep = 32f;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, window);
            go.name = "LanguageSelector";
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.anchoredPosition = new Vector2(0, rowTop);
            var bg = go.GetComponent<Image>();
            if (bg != null) bg.enabled = false; // 메뉴 창 안이라 배경 없이 (Image는 남겨 둬서 다시 켤 수 있어요)
            var quit = window.Find("QuitButton");
            go.transform.SetSiblingIndex(quit != null ? quit.GetSiblingIndex() + 1 : window.childCount - 1);
            LinkManager(go.transform, manager);
            report.Add("- 만듦: HUD Canvas/PauseMenu/Panel/Window/LanguageSelector (게임 종료 버튼 아래 y −144, 배경 Image 끔)");

            var volume = window.Find("Volume") as RectTransform;
            if (volume != null && Mathf.Approximately(volume.anchoredPosition.y, rowTop))
            {
                volume.anchoredPosition = new Vector2(volume.anchoredPosition.x, rowTop - rowStep);
                report.Add($"- PauseMenu/Panel/Window/Volume: y {rowTop} → {rowTop - rowStep} (언어 줄 자리)");
            }
            if (Mathf.Approximately(window.sizeDelta.y, 250f))
            {
                window.sizeDelta = new Vector2(window.sizeDelta.x, 250f + rowStep);
                report.Add($"- PauseMenu/Panel/Window: 높이 250 → {250f + rowStep}");
            }
        }

        static void LinkManager(Transform selector, LanguageManager manager)
        {
            var ui = selector.GetComponent<LanguageSelectorUI>();
            if (ui != null) SetRefIfEmpty(ui, "manager", manager);
        }

        // ── 고정 문구 ──────────────────────────
        static void SceneFixedTexts()
        {
            int added = 0;
            var notFound = new List<string>();
            foreach (var (path, key) in SceneTexts)
            {
                var t = At(Hud + path);
                var text = t != null ? t.GetComponent<Text>() : null;
                if (text == null) { notFound.Add(path); continue; }
                if (AddLocalized(text.gameObject, key)) added++;
            }
            if (added > 0) report.Add($"- 고정 문구 Text {added}개에 LocalizedText (키 연결, Text 칸 글자는 한국어 그대로)");
            if (notFound.Count > 0) report.Add("- 못 찾은 고정 문구: " + string.Join(", ", notFound));
        }

        static void PrefabFixedTexts()
        {
            var byPrefab = new Dictionary<string, List<(string path, string key)>>();
            foreach (var (prefab, path, key) in PrefabTexts)
            {
                if (!byPrefab.TryGetValue(prefab, out var list)) byPrefab[prefab] = list = new List<(string, string)>();
                list.Add((path, key));
            }
            foreach (var pair in byPrefab)
            {
                string assetPath = DramonAssetBuilder.PrefabFolder + "/UI/" + pair.Key + ".prefab";
                var root = PrefabUtility.LoadPrefabContents(assetPath);
                if (root == null) { report.Add("- Prefab 없음: " + assetPath); continue; }
                try
                {
                    var added = new List<string>();
                    foreach (var (path, key) in pair.Value)
                    {
                        var t = root.transform.Find(path);
                        var text = t != null ? t.GetComponent<Text>() : null;
                        if (text == null) { report.Add($"- {pair.Key}: {path} 없음"); continue; }
                        if (AddLocalized(text.gameObject, key)) added.Add(key);
                    }
                    if (added.Count > 0)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, assetPath);
                        report.Add($"- {pair.Key} Prefab: 버튼 글자에 LocalizedText ({string.Join(", ", added)})");
                    }
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
        }

        static bool AddLocalized(GameObject go, string key)
        {
            var loc = go.GetComponent<LocalizedText>();
            if (loc != null) return false;
            loc = go.AddComponent<LocalizedText>();
            var so = new SerializedObject(loc);
            so.FindProperty("key").stringValue = key;
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        // ── 같은 스크립트를 두 곳에서 쓰는 곳 ──────
        static void SharedScriptKeys()
        {
            foreach (var ui in Object.FindObjectsByType<ClearTokenCountUI>(FindObjectsInactive.Include))
            {
                if (ui.GetComponentInParent<ShopWindowUI>(true) == null) continue;
                if (SetStringIfEmpty(ui, "locKey", "shop.tokenTotal")) report.Add("- 상점 창 위쪽 보유 증표 (ClearTokenCountUI) 키: shop.tokenTotal");
            }
            foreach (var src in Object.FindObjectsByType<TextTooltipSource>(FindObjectsInactive.Include))
            {
                if (src.GetComponent<ClearTokenCountUI>() == null) continue;
                if (SetStringIfEmpty(src, "locKey", "hud.token.tooltip")) report.Add("- HUD 증표 설명 창 (TextTooltipSource) 키: hud.token.tooltip");
            }
        }

        // ── 도우미 ─────────────────────────────
        static Transform At(string path)
        {
            int slash = path.IndexOf('/');
            string rootName = slash < 0 ? path : path.Substring(0, slash);
            foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name != rootName) continue;
                if (slash < 0) return root.transform;
                var found = root.transform.Find(path.Substring(slash + 1));
                if (found != null) return found;
            }
            return null;
        }

        static void SetRefIfEmpty(Object target, string property, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(property);
            if (p == null || p.objectReferenceValue != null || value == null) return;
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static bool SetStringIfEmpty(Object target, string property, string value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(property);
            if (p == null || !string.IsNullOrEmpty(p.stringValue)) return false;
            p.stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }
    }
}
