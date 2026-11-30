using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static Dramon.EditorTools.DramonEditorUtil;

namespace Dramon.EditorTools
{
    /// <summary>
    /// v4 2단계: 전투 로그를 지금 열린 Forest Scene에 추가한다.
    /// - Prefabs/UI/Battle/BattleLogLine (로그 한 줄)
    /// - Managers/Battle/BattleLog (BattleLog 결투 기록 + BattleStatusLogger 상태 효과 기록)
    /// - DuelScreen/Panel/Battle/BattleLogPanel (접힌 창 Collapsed + 펼친 창 Expanded, 테두리는 TEMP_Frame)
    /// - 기록을 쓰는 곳 연결: CardBattleController·PlayerTurn·CardEffectResolver·DragonActionExecutor·BattleLogMessage, 손패 산미 숫자(HandView)
    /// 이미 있는 에셋·오브젝트는 다시 만들지 않고, 사용자가 바꾼 연결·값은 덮어쓰지 않는다 (비어 있는 연결만 채움).
    /// </summary>
    public static class BattleLogInstaller
    {
        const string PrefabFolder = DramonAssetBuilder.PrefabFolder + "/UI/Battle";
        const string LinePrefabPath = PrefabFolder + "/BattleLogLine.prefab";
        const int CollapsedLineCount = 3;

        // 640×360 기준 배치 (Scene에서 옮겨도 다시 설치할 때 덮어쓰지 않음)
        static readonly Vector2 PanelPosition = new Vector2(8, -84);
        static readonly Vector2 PanelSize = new Vector2(250, 170);
        static readonly Color FrameColor = new Color(0.07f, 0.05f, 0.04f, 0.72f);
        static readonly Color HeaderColor = new Color32(0xF0, 0xD8, 0x90, 0xFF);

        [MenuItem("Dramon/기능 설치 - v4 전투 로그 (현재 Scene)")]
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
                Debug.Log("[Dramon] v4 전투 로그 설치 완료: " + scene.path);
            }
        }

        public static bool Install()
        {
            var managers = GameObject.Find("Managers");
            var battleT = managers != null ? managers.transform.Find("Battle") : null;
            var screen = Object.FindAnyObjectByType<DuelScreenUI>(FindObjectsInactive.Include);
            var panel = screen != null ? screen.transform.Find("Panel") : null;
            var battleRoot = panel != null ? panel.Find("Battle") : null;
            var controller = Object.FindAnyObjectByType<CardBattleController>(FindObjectsInactive.Include);
            if (battleT == null || battleRoot == null || controller == null)
            {
                EditorUtility.DisplayDialog("Dramon", "Forest Scene이 열려 있어야 하고 카드 결투(v3 1단계까지)가 설치돼 있어야 해요.", "확인");
                return false;
            }
            var battle = battleT.gameObject;
            var playerStatus = FindStatus(battleT, "Stats/PlayerStatus");
            var dragonStatus = FindStatus(battleT, "Stats/DragonStatus");
            var playerTurn = battle.GetComponentInChildren<PlayerTurn>(true);
            var resolver = battle.GetComponentInChildren<CardEffectResolver>(true);
            var executor = battle.GetComponentInChildren<DragonActionExecutor>(true);
            var message = screen.GetComponent<BattleLogMessage>();
            var handView = battleRoot.GetComponentInChildren<HandView>(true);
            var pause = Object.FindAnyObjectByType<PauseState>(FindObjectsInactive.Include);

            // ── Prefab ──────────────────────────
            DramonAssetBuilder.EnsureFolder(PrefabFolder);
            var linePrefab = EnsureLinePrefab();

            // ── Managers/Battle/BattleLog ────────
            var logGO = FindOrCreateChild(battle, "BattleLog");
            var log = GetOrAdd<BattleLog>(logGO);
            var statusLogger = GetOrAdd<BattleStatusLogger>(logGO);
            SetRefIfEmpty(statusLogger, "log", log);
            SetRefIfEmpty(statusLogger, "playerStatus", playerStatus);
            SetRefIfEmpty(statusLogger, "dragonStatus", dragonStatus);

            // ── 화면 ─────────────────────────────
            var logPanel = battleRoot.Find("BattleLogPanel")?.GetComponent<BattleLogPanel>();
            if (logPanel == null) logPanel = BuildPanel(battleRoot, linePrefab);
            SetRefIfEmpty(logPanel, "record", log);
            SetRefIfEmpty(logPanel, "linePrefab", linePrefab);
            SetRefIfEmpty(logPanel, "pauseState", pause);

            // ── 기록을 쓰는 곳 (비어 있는 것만) ───
            SetRefIfEmpty(controller, "battleLog", log);
            SetRefIfEmpty(playerTurn, "battleLog", log);
            SetRefIfEmpty(resolver, "battleLog", log);
            SetRefIfEmpty(executor, "battleLog", log);
            SetRefIfEmpty(message, "record", log);
            SetRefIfEmpty(handView, "dragonStatus", dragonStatus);

            if (pause == null) Debug.LogWarning("[Dramon] PauseState를 찾지 못해 'ESC 메뉴가 열리면 로그 창 접기' 연결을 건너뛰었어요.");
            AssetDatabase.SaveAssets();
            return true;
        }

        static StatusEffects FindStatus(Transform battle, string path)
        {
            var t = battle.Find(path);
            return t != null ? t.GetComponent<StatusEffects>() : null;
        }

        // ── Prefab: 로그 한 줄 ────────────────────
        static Text EnsureLinePrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Text>(LinePrefabPath);
            if (existing != null) return existing;
            var root = new GameObject("BattleLogLine", typeof(RectTransform));
            root.layer = LayerMask.NameToLayer("UI");
            ((RectTransform)root.transform).sizeDelta = new Vector2(230, 13);
            var text = root.AddComponent<Text>();
            text.font = DramonAssetBuilder.UIFont;
            text.fontSize = 10;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.UpperLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; // 긴 줄은 다음 줄로 (잘리지 않게)
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.lineSpacing = 1f;
            text.supportRichText = true;
            text.raycastTarget = false;
            text.color = Color.white;
            text.text = "검 베기! 6 + 산미 3 = 9 피해";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, LinePrefabPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Text>();
        }

        // ── 화면: DuelScreen/Panel/Battle/BattleLogPanel ──
        static BattleLogPanel BuildPanel(Transform battleRoot, Text linePrefab)
        {
            var go = NewUI("BattleLogPanel", battleRoot);
            go.transform.SetAsFirstSibling(); // 손패·떠오르는 숫자보다 뒤에 그려지게
            SetAnchored((RectTransform)go.transform, new Vector2(0, 1), new Vector2(0, 1), PanelPosition, PanelSize);
            var panel = go.AddComponent<BattleLogPanel>();

            // 접힌 창: 최근 3줄, 줄이 길면 아래로 늘어남
            var collapsed = NewUI("Collapsed", go.transform);
            var crt = (RectTransform)collapsed.transform;
            crt.anchorMin = new Vector2(0, 1); crt.anchorMax = new Vector2(1, 1); crt.pivot = new Vector2(0.5f, 1);
            crt.anchoredPosition = Vector2.zero; crt.sizeDelta = new Vector2(0, 44);
            var cLayout = collapsed.AddComponent<VerticalLayoutGroup>();
            cLayout.padding = new RectOffset(5, 5, 3, 4);
            cLayout.spacing = 1;
            cLayout.childAlignment = TextAnchor.UpperLeft;
            cLayout.childControlWidth = cLayout.childControlHeight = true;
            cLayout.childForceExpandWidth = true;
            cLayout.childForceExpandHeight = false;
            var cFit = collapsed.AddComponent<ContentSizeFitter>();
            cFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var cFrame = NewFrame(collapsed.transform, true);
            var cButton = collapsed.AddComponent<Button>();
            cButton.targetGraphic = cFrame;
            cButton.navigation = new Navigation { mode = Navigation.Mode.None };
            UnityEventTools.AddPersistentListener(cButton.onClick, panel.Toggle);
            // 에디터에서 배치를 보기 위한 예시 문구 (실행하면 실제 기록으로 바뀜)
            string[] samples = { "── 1턴 · 내 차례 ──", "검 베기! 6 + 산미 3 = 9 피해", "드래곤 산미 3 → 2" };
            var collapsedLines = new Text[CollapsedLineCount];
            for (int i = 0; i < CollapsedLineCount; i++)
            {
                var lineGO = (GameObject)PrefabUtility.InstantiatePrefab(linePrefab.gameObject, collapsed.transform);
                lineGO.name = "Line" + (i + 1);
                collapsedLines[i] = lineGO.GetComponent<Text>();
                collapsedLines[i].text = i < samples.Length ? samples[i] : "";
                PrefabUtility.RecordPrefabInstancePropertyModifications(collapsedLines[i]);
            }

            // 펼친 창: 머리글 + 스크롤 + 스크롤바
            var expanded = NewUI("Expanded", go.transform);
            Stretch((RectTransform)expanded.transform, Vector2.zero, Vector2.zero);
            NewFrame(expanded.transform, false);

            var header = NewText("Header", expanded.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(6, -2), new Vector2(PanelSize.x - 12, 14),
                TextAnchor.MiddleLeft, 10, "전투 기록  (클릭·L키: 접기)");
            var hrt = header.rectTransform;
            hrt.anchorMax = new Vector2(1, 1);
            hrt.sizeDelta = new Vector2(-12, 14);
            header.color = HeaderColor;
            header.raycastTarget = true;
            var hButton = header.gameObject.AddComponent<Button>();
            hButton.transition = Selectable.Transition.None;
            hButton.navigation = new Navigation { mode = Navigation.Mode.None };
            UnityEventTools.AddPersistentListener(hButton.onClick, panel.Toggle);

            var scrollGO = NewUI("Scroll", expanded.transform);
            Stretch((RectTransform)scrollGO.transform, new Vector2(5, 4), new Vector2(-13, -18));
            var scroll = scrollGO.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 15f;

            var viewport = NewUI("Viewport", scrollGO.transform);
            var vrt = (RectTransform)viewport.transform;
            Stretch(vrt, Vector2.zero, Vector2.zero);
            var vImg = viewport.AddComponent<Image>();
            vImg.color = new Color(0, 0, 0, 0); // 클릭·끌기를 받기 위한 투명 판
            viewport.AddComponent<RectMask2D>();
            var vButton = viewport.AddComponent<Button>();
            vButton.transition = Selectable.Transition.None;
            vButton.navigation = new Navigation { mode = Navigation.Mode.None };
            UnityEventTools.AddPersistentListener(vButton.onClick, panel.Toggle);

            var contentGO = NewUI("Content", viewport.transform);
            var content = (RectTransform)contentGO.transform;
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            content.anchoredPosition = Vector2.zero; content.sizeDelta = new Vector2(0, 0);
            var layout = contentGO.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 1;
            layout.padding = new RectOffset(0, 0, 0, 2);
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fit = contentGO.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // 스크롤바 (오른쪽, 임시 단색)
            var barGO = NewUI("Scrollbar", expanded.transform);
            var brt = (RectTransform)barGO.transform;
            brt.anchorMin = new Vector2(1, 0); brt.anchorMax = new Vector2(1, 1); brt.pivot = new Vector2(1, 0.5f);
            brt.anchoredPosition = new Vector2(-4, -7); brt.sizeDelta = new Vector2(6, -22);
            var track = barGO.AddComponent<Image>();
            track.color = new Color(1f, 1f, 1f, 0.12f);
            var area = NewUI("Sliding Area", barGO.transform);
            Stretch((RectTransform)area.transform, Vector2.zero, Vector2.zero);
            var handle = NewUI("Handle", area.transform);
            Stretch((RectTransform)handle.transform, Vector2.zero, Vector2.zero);
            var handleImg = handle.AddComponent<Image>();
            handleImg.color = new Color32(0xF0, 0xD8, 0x90, 0xC0);
            var bar = barGO.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = (RectTransform)handle.transform;
            bar.targetGraphic = handleImg;
            bar.navigation = new Navigation { mode = Navigation.Mode.None };

            scroll.viewport = vrt;
            scroll.content = content;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            expanded.SetActive(false);

            SetRef(panel, "collapsedRoot", collapsed);
            SetRef(panel, "expandedRoot", expanded);
            SetRef(panel, "scroll", scroll);
            SetRef(panel, "content", content);
            SetRef(panel, "linePrefab", linePrefab);
            var so = new SerializedObject(panel);
            var list = so.FindProperty("collapsedLines");
            list.arraySize = collapsedLines.Length;
            for (int i = 0; i < collapsedLines.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = collapsedLines[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return panel;
        }

        /// <summary>임시 테두리 (단색 반투명). 마땅한 창 그림이 생기면 이 Image의 Sprite만 바꾸면 돼요</summary>
        static Image NewFrame(Transform parent, bool ignoreLayout)
        {
            var go = NewUI("TEMP_Frame", parent);
            go.transform.SetAsFirstSibling();
            Stretch((RectTransform)go.transform, Vector2.zero, Vector2.zero);
            var img = go.AddComponent<Image>();
            img.color = FrameColor;
            if (ignoreLayout) go.AddComponent<LayoutElement>().ignoreLayout = true;
            return img;
        }

        static void Stretch(RectTransform rt, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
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
