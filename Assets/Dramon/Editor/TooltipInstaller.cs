using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static Dramon.EditorTools.DramonEditorUtil;

namespace Dramon.EditorTools
{
    /// <summary>
    /// v4 3단계: 상태·예고 아이콘 설명 창을 지금 열린 Forest Scene에 추가한다.
    /// - Settings/Battle/Tooltips: 상태별 설명 문구(StatusDefinition 12개) + 드래곤 예고 문구(DragonIntentTexts)
    /// - Prefabs/UI/Tooltip (공용 설명 창, 기존 UI 창 그림 UI_Window_9Slice 재사용)
    /// - UI/Tooltip Canvas (HUD보다 앞, 커서보다 뒤) 아래에 설명 창 하나
    /// - 상태 아이콘 Prefab·방어 아이콘·예고 아이콘에 TooltipTrigger와 내용 스크립트 연결
    /// 이미 있는 에셋·오브젝트는 다시 만들지 않고, 사용자가 바꾼 연결·값은 덮어쓰지 않는다 (비어 있는 연결만 채움).
    /// </summary>
    public static class TooltipInstaller
    {
        const string SettingsFolder = DramonAssetBuilder.SettingsFolder + "/Battle/Tooltips";
        const string TooltipPrefabPath = DramonAssetBuilder.PrefabFolder + "/UI/Tooltip.prefab";
        const string StatusIconPrefabPath = DramonAssetBuilder.PrefabFolder + "/UI/Battle/StatusIconView.prefab";
        const int TooltipSortingOrder = 500; // HUD Canvas(0)보다 앞, Cursor Canvas(1000)보다 뒤
        static readonly Color TitleColor = new Color32(0x7A, 0x24, 0x10, 0xFF);

        [MenuItem("Dramon/기능 설치 - v4 아이콘 설명 (현재 Scene)")]
        public static void InstallFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Dramon", "Play 모드를 끈 뒤 실행해 주세요.", "확인");
                return;
            }
            if (Install())
            {
                var scene = EditorSceneManager.GetActiveScene();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[Dramon] v4 아이콘 설명 설치 완료: " + scene.path);
            }
        }

        public static bool Install()
        {
            var ui = GameObject.Find("UI");
            var hud = ui != null ? ui.transform.Find("HUD Canvas") : null;
            var managers = GameObject.Find("Managers");
            var battle = managers != null ? managers.transform.Find("Battle") : null;
            var intentUI = Object.FindAnyObjectByType<DragonIntentUI>(FindObjectsInactive.Include);
            if (hud == null || battle == null || intentUI == null)
            {
                EditorUtility.DisplayDialog("Dramon", "Forest Scene이 열려 있어야 하고 카드 결투(v3)가 설치돼 있어야 해요.", "확인");
                return false;
            }

            // ── 설명 문구 데이터 ─────────────────
            DramonAssetBuilder.EnsureFolder(SettingsFolder);
            var sour = Status("Sour", "산미", true, "드래곤이 받는 공격 피해 +{value} (한 번 때릴 때마다).", "드래곤 턴이 끝나면 1 줄어들어요.");
            var burn = Status("Burn", "화상", true, "내 턴이 끝날 때 {value} 피해를 받아요. 방어로 막을 수 있어요.", "그다음 1 줄어들어요.");
            var poison = Status("Poison", "중독", true, "내 턴이 끝날 때 방어를 무시하고 {value} 피해를 받아요.", "그다음 1 줄어들어요.");
            var shock = Status("Shock", "감전", false, "내 턴이 시작될 때 에너지 −1.", "내 턴이 끝나면 풀려요.");
            var frozen = Status("Frozen", "빙결", false, "내 턴이 시작될 때 카드를 1장 덜 뽑아요.", "내 턴이 끝나면 풀려요.");
            var drenched = Status("Drenched", "젖음", false, "카드로 얻는 방어가 절반이 돼요 (내림).", "내 턴이 끝나면 풀려요.");
            var fear = Status("Fear", "공포", true, "내 공격 피해 −25% (내림).", "내 턴이 끝날 때마다 1 줄어들어요.");
            var bleed = Status("Bleed", "출혈", true, "카드를 낼 때마다 방어를 무시하고 1 피해를 받아요.", "내 턴이 끝날 때마다 1 줄어들어요.");
            var reflect = Status("Reflect", "반사", true, "이번 드래곤 턴에 공격받을 때마다 드래곤에게 {value} 피해를 되돌려요.", "드래곤 턴이 끝나면 사라져요.");
            var negate = Status("Negate", "무효", true, "다음 드래곤 공격 1번의 피해를 막아요 (숨결의 상태 효과는 그대로 걸려요). 남은 횟수 {value}번.", "공격을 피할 때마다 1 줄어들어요.");
            var dragonBlock = Status("DragonBlock", "드래곤 방어", true, "내 공격 피해를 {value}만큼 먼저 막아요.", "다음 드래곤 턴이 시작되면 사라져요.");
            var playerBlock = Status("PlayerBlock", "방어", true, "받는 공격 피해를 {value}만큼 먼저 막아요. 중독·출혈은 못 막아요.", "다음 내 턴이 시작되면 사라져요.");
            var intentTexts = EnsureAsset<DragonIntentTexts>(SettingsFolder + "/DragonIntentTexts.asset");

            // ── 공용 설명 창 Prefab + Scene 배치 ─────
            var tooltipPrefab = EnsureTooltipPrefab();
            var pause = Object.FindAnyObjectByType<PauseState>(FindObjectsInactive.Include);
            var tooltip = Object.FindAnyObjectByType<TooltipUI>(FindObjectsInactive.Include);
            if (tooltip == null)
            {
                var canvas = EnsureTooltipCanvas(ui.transform, hud);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(tooltipPrefab.gameObject, canvas.transform);
                go.name = "Tooltip";
                tooltip = go.GetComponent<TooltipUI>();
            }
            SetRefIfEmpty(tooltip, "pauseState", pause);

            // ── 상태 아이콘 (Prefab: 마우스 감지 + 내용) ──
            UpgradeStatusIconPrefab();
            foreach (var row in Object.FindObjectsByType<StatusIconsUI>(FindObjectsInactive.Include))
            {
                var so = new SerializedObject(row);
                var icons = so.FindProperty("icons");
                for (int i = 0; i < icons.arraySize; i++)
                {
                    var e = icons.GetArrayElementAtIndex(i);
                    var def = e.FindPropertyRelative("definition");
                    if (def.objectReferenceValue != null) continue;
                    def.objectReferenceValue = ForType((StatusType)e.FindPropertyRelative("type").enumValueIndex,
                        sour, burn, poison, shock, frozen, drenched, fear, bleed);
                }
                SetIfEmpty(so, "reflectDefinition", reflect);
                SetIfEmpty(so, "negateDefinition", negate);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // ── 방어 아이콘 (드래곤·플레이어) ──
            var stats = battle.Find("Stats");
            var dragonStats = stats != null ? stats.GetComponentInChildren<DragonBattleStats>(true) : null;
            var playerStats = stats != null ? stats.GetComponentInChildren<PlayerBattleStats>(true) : null;
            var dragonBlockUI = Object.FindAnyObjectByType<DragonBlockUI>(FindObjectsInactive.Include);
            var playerHealthUI = Object.FindAnyObjectByType<PlayerHealthUI>(FindObjectsInactive.Include);
            SetupBlock(RootOf(dragonBlockUI, "root"), dragonBlock, dragonStats, null);
            SetupBlock(RootOf(playerHealthUI, "blockRoot"), playerBlock, null, playerStats);

            // ── 예고 아이콘 ──
            var intentGO = intentUI.gameObject;
            var intentSource = GetOrAdd<DragonIntentTooltipSource>(intentGO);
            var intentSO = new SerializedObject(intentUI);
            SetRefIfEmpty(intentSource, "texts", intentTexts);
            SetRefIfEmpty(intentSource, "intent", intentSO.FindProperty("intent").objectReferenceValue);
            SetRefIfEmpty(intentSource, "executor", intentSO.FindProperty("executor").objectReferenceValue);
            SetRefIfEmpty(intentSource, "bossFight", intentSO.FindProperty("bossFight").objectReferenceValue);
            SetRefIfEmpty(intentSource, "player", playerStats);
            var intentTrigger = GetOrAdd<TooltipTrigger>(intentGO);
            SetRefIfEmpty(intentTrigger, "source", intentSource);
            var intentRoot = intentSO.FindProperty("root").objectReferenceValue as GameObject;
            if (intentRoot != null && intentRoot.TryGetComponent<Image>(out var intentBg)) EnableRaycast(intentBg);

            AssetDatabase.SaveAssets();
            return true;
        }

        // ── 데이터 ────────────────────────────
        static StatusDefinition Status(string key, string name, bool showValue, string effect, string timing)
        {
            string path = $"{SettingsFolder}/Status_{key}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<StatusDefinition>(path);
            if (existing != null) return existing; // 이미 있으면 사용자가 고친 문구를 그대로 둠
            var def = ScriptableObject.CreateInstance<StatusDefinition>();
            def.EditorSetup(name, showValue, effect, timing);
            AssetDatabase.CreateAsset(def, path);
            return def;
        }

        static T EnsureAsset<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static StatusDefinition ForType(StatusType type, StatusDefinition sour, StatusDefinition burn, StatusDefinition poison,
            StatusDefinition shock, StatusDefinition frozen, StatusDefinition drenched, StatusDefinition fear, StatusDefinition bleed)
        {
            switch (type)
            {
                case StatusType.Sour: return sour;
                case StatusType.Burn: return burn;
                case StatusType.Poison: return poison;
                case StatusType.Shock: return shock;
                case StatusType.Frozen: return frozen;
                case StatusType.Drenched: return drenched;
                case StatusType.Fear: return fear;
                case StatusType.Bleed: return bleed;
                default: return null;
            }
        }

        // ── 공용 설명 창 ──────────────────────
        static TooltipUI EnsureTooltipPrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TooltipUI>(TooltipPrefabPath);
            if (existing != null) return existing;

            var root = new GameObject("Tooltip", typeof(RectTransform));
            root.layer = LayerMask.NameToLayer("UI");
            var rrt = (RectTransform)root.transform;
            rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one; rrt.pivot = new Vector2(0.5f, 0.5f);
            rrt.offsetMin = rrt.offsetMax = Vector2.zero;
            var tooltip = root.AddComponent<TooltipUI>();

            var window = NewWindow("Window", root.transform);
            window.pixelsPerUnitMultiplier = 2f;
            window.raycastTarget = false;
            var wrt = window.rectTransform;
            wrt.anchorMin = wrt.anchorMax = new Vector2(0.5f, 0.5f);
            wrt.pivot = new Vector2(0f, 1f);
            wrt.sizeDelta = new Vector2(170, 40); // 너비는 여기서, 높이는 글 길이에 맞춰 늘어남
            var layout = window.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(7, 7, 5, 6);
            layout.spacing = 2;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            window.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var title = NewLabel("Title", window.transform, 11, TitleColor, "산미 3");
            var body = NewLabel("Body", window.transform, 10, DramonAssetBuilder.TextBrown,
                "드래곤이 받는 공격 피해 +3 (한 번 때릴 때마다).\n드래곤 턴이 끝나면 1 줄어들어요.");
            body.lineSpacing = 1.05f;

            SetRef(tooltip, "window", wrt);
            SetRef(tooltip, "titleLabel", title);
            SetRef(tooltip, "bodyLabel", body);
            window.gameObject.SetActive(false);

            DramonAssetBuilder.EnsureFolder(DramonAssetBuilder.PrefabFolder + "/UI");
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, TooltipPrefabPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<TooltipUI>();
        }

        static Text NewLabel(string name, Transform parent, int size, Color color, string sample)
        {
            var go = NewUI(name, parent);
            var t = go.AddComponent<Text>();
            t.font = DramonAssetBuilder.UIFont;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = TextAnchor.UpperLeft;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; // 긴 문구는 다음 줄로
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            t.raycastTarget = false; // 설명 창이 마우스를 가로채지 않게
            t.text = sample;
            return t;
        }

        static Canvas EnsureTooltipCanvas(Transform ui, Transform hud)
        {
            var existing = ui.Find("Tooltip Canvas");
            if (existing != null && existing.TryGetComponent<Canvas>(out var c)) return c;
            var go = new GameObject("Tooltip Canvas", typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(ui, false);
            int cursorIndex = ui.Find("Cursor Canvas") != null ? ui.Find("Cursor Canvas").GetSiblingIndex() : -1;
            if (cursorIndex >= 0) go.transform.SetSiblingIndex(cursorIndex);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = TooltipSortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            if (hud.TryGetComponent<CanvasScaler>(out var hudScaler)) // HUD와 같은 크기 기준
            {
                scaler.uiScaleMode = hudScaler.uiScaleMode;
                scaler.referenceResolution = hudScaler.referenceResolution;
                scaler.screenMatchMode = hudScaler.screenMatchMode;
                scaler.matchWidthOrHeight = hudScaler.matchWidthOrHeight;
                scaler.referencePixelsPerUnit = hudScaler.referencePixelsPerUnit;
            }
            // GraphicRaycaster는 넣지 않음: 설명 창은 마우스를 받지 않아요
            return canvas;
        }

        // ── 아이콘 ────────────────────────────
        static void UpgradeStatusIconPrefab()
        {
            var root = PrefabUtility.LoadPrefabContents(StatusIconPrefabPath);
            try
            {
                var view = root.GetComponent<StatusIconView>();
                bool changed = false;
                if (!root.TryGetComponent<TooltipTrigger>(out var trigger))
                {
                    trigger = root.AddComponent<TooltipTrigger>();
                    changed = true;
                }
                var so = new SerializedObject(trigger);
                var src = so.FindProperty("source");
                if (src.objectReferenceValue == null && view != null)
                {
                    src.objectReferenceValue = view;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    changed = true;
                }
                if (view != null)
                {
                    var icon = new SerializedObject(view).FindProperty("icon").objectReferenceValue as Image;
                    if (icon != null && !icon.raycastTarget) { icon.raycastTarget = true; changed = true; } // 마우스를 알아채게
                }
                if (changed) PrefabUtility.SaveAsPrefabAsset(root, StatusIconPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static GameObject RootOf(Object component, string property)
        {
            if (component == null) return null;
            return new SerializedObject(component).FindProperty(property)?.objectReferenceValue as GameObject;
        }

        static void SetupBlock(GameObject blockRoot, StatusDefinition definition, DragonBattleStats dragon, PlayerBattleStats player)
        {
            if (blockRoot == null) { Debug.LogWarning("[Dramon] 방어 아이콘을 찾지 못해 설명 창 연결을 건너뛰었어요."); return; }
            var source = GetOrAdd<BlockTooltipSource>(blockRoot);
            SetRefIfEmpty(source, "definition", definition);
            if (dragon != null) SetRefIfEmpty(source, "dragon", dragon);
            if (player != null) SetRefIfEmpty(source, "player", player);
            var trigger = GetOrAdd<TooltipTrigger>(blockRoot);
            SetRefIfEmpty(trigger, "source", source);
            if (blockRoot.TryGetComponent<Image>(out var img)) EnableRaycast(img);
        }

        static void EnableRaycast(Image img)
        {
            if (img.raycastTarget) return;
            Undo.RecordObject(img, "Raycast Target");
            img.raycastTarget = true;
            EditorUtility.SetDirty(img);
        }

        static void SetIfEmpty(SerializedObject so, string property, Object value)
        {
            var p = so.FindProperty(property);
            if (p != null && p.objectReferenceValue == null) p.objectReferenceValue = value;
        }

        static void SetRefIfEmpty(Object target, string property, Object value)
        {
            if (target == null || value == null) return;
            var so = new SerializedObject(target);
            var prop = so.FindProperty(property);
            if (prop == null) { Debug.LogError($"[Dramon] {target.GetType().Name}에 '{property}' 항목이 없어요."); return; }
            if (prop.objectReferenceValue != null) return;
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
