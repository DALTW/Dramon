using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static Dramon.EditorTools.DramonEditorUtil;

namespace Dramon.EditorTools
{
    /// <summary>
    /// ESC 일시정지 메뉴를 지금 열린 Forest Scene에 추가한다.
    /// - Prefab: Prefabs/UI/ConfirmDialog (확인 창, 세 버튼이 같이 씀)
    /// - Managers/Pause: PauseState(일시정지 켜기·끄기), PauseInput(ESC 입력), GameExitAction(게임 종료)
    /// - HUD Canvas/PauseMenu (맨 앞): 반투명 배경 + 창 + 제목 + [다시하기] [메인으로] [게임 종료] + 확인 창 (평소 꺼짐)
    /// - 위 막대의 Restart 버튼(TopBar/RestartButton)은 일시정지 메뉴의 [다시하기]로 옮겨 가서 지운다
    /// 이미 있는 오브젝트는 다시 만들지 않고, 사용자가 바꾼 연결·값은 덮어쓰지 않는다.
    /// </summary>
    public static class PauseMenuInstaller
    {
        const string ConfirmPrefabPath = DramonAssetBuilder.PrefabFolder + "/UI/ConfirmDialog.prefab";

        [MenuItem("Dramon/기능 설치 - ESC 일시정지 메뉴 (현재 Scene)")]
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
                Debug.Log("[Dramon] ESC 일시정지 메뉴 설치 완료: " + scene.path);
            }
        }

        static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);

        public static bool Install()
        {
            var phase = Find<GamePhaseController>();
            var modeSelect = Find<ModeSelectUI>();
            var hud = GameObject.Find("HUD Canvas");
            var managers = GameObject.Find("Managers");
            if (phase == null || hud == null || managers == null)
            {
                EditorUtility.DisplayDialog("Dramon", "Forest Scene이 열려 있어야 해요 (Managers·HUD Canvas·GamePhaseController).", "확인");
                return false;
            }
            var buttonPrefab = DramonAssetBuilder.EnsureHudButtonPrefab();
            var confirmPrefab = EnsureConfirmDialogPrefab(buttonPrefab);

            // ── Managers/Pause ───────────────────
            var pauseGO = FindOrCreateChild(managers, "Pause");
            bool newState = pauseGO.GetComponent<PauseState>() == null;
            var state = GetOrAdd<PauseState>(pauseGO);
            bool newInput = pauseGO.GetComponent<PauseInput>() == null;
            var input = GetOrAdd<PauseInput>(pauseGO);
            var exit = GetOrAdd<GameExitAction>(pauseGO);
            if (newState) FillDisableList(state);

            // ── HUD Canvas/PauseMenu ─────────────
            var menu = BuildMenu(hud.transform, buttonPrefab, confirmPrefab);
            menu.transform.SetAsLastSibling(); // 다른 창보다 앞에

            // ── 위 막대 Restart 버튼 지우기 (다시하기는 ESC 메뉴에서) ──
            var topRestart = hud.transform.Find("TopBar/RestartButton");
            if (topRestart != null)
            {
                Undo.DestroyObjectImmediate(topRestart.gameObject);
                Debug.Log("[Dramon] 위 막대의 Restart 버튼을 지웠어요 (다시하기는 ESC 일시정지 메뉴에서).");
            }

            // ── 연결 (비어 있는 것만) ─────────────
            SetRefIfEmpty(menu, "pauseState", state);
            SetRefIfEmpty(menu, "phaseController", phase);
            SetRefIfEmpty(menu, "modeSelect", modeSelect);
            SetRefIfEmpty(menu, "exitAction", exit);
            SetRefIfEmpty(input, "phaseController", phase);
            SetRefIfEmpty(input, "menu", menu);
            if (newInput && modeSelect != null)
            {
                var modePanel = new SerializedObject(modeSelect).FindProperty("panel").objectReferenceValue as GameObject;
                if (modePanel != null) AddToList(input, "blockingScreens", modePanel);
            }
            return true;
        }

        /// <summary>일시정지 중 꺼 둘 입력·감지 스크립트 (처음 설치할 때만 채움)</summary>
        static void FillDisableList(PauseState state)
        {
            var targets = new List<Behaviour>();
            targets.AddRange(All<MarkingInput>());
            targets.AddRange(All<ForestInput>());
            targets.AddRange(All<ToolSwitcher>());
            targets.AddRange(All<SealedNestHoverDetector>());
            targets.AddRange(All<DragonEncounterTrigger>());
            targets.AddRange(All<ForestCameraPan>());
            foreach (var t in targets) AddToList(state, "disableWhilePaused", t);
        }

#pragma warning disable 0618 // Unity 6.6에서 정렬 인자 버전이 구식 표시됨 (동작은 같음)
        static T[] All<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#pragma warning restore 0618

        // ── 일시정지 메뉴 ───────────────────────
        static PauseMenuUI BuildMenu(Transform hud, Button buttonPrefab, ConfirmDialogUI confirmPrefab)
        {
            var existing = hud.Find("PauseMenu");
            if (existing != null)
            {
                var ui = existing.GetComponent<PauseMenuUI>();
                if (ui != null) return ui;
            }
            var root = NewUI("PauseMenu", hud);
            Stretch((RectTransform)root.transform);
            var panel = NewUI("Panel", root.transform);
            Stretch((RectTransform)panel.transform);
            var dim = panel.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.6f); // 화면 어둡게 + 뒤쪽 클릭 막기

            var window = NewWindow("Window", panel.transform);
            SetAnchored(window.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200, 152));
            var top = new Vector2(0.5f, 1f);
            var title = NewText("Title", window.transform, top, top, new Vector2(0, -12), new Vector2(180, 26), TextAnchor.MiddleCenter, 17, "일시정지");

            var menuUI = root.AddComponent<PauseMenuUI>();
            var restart = MenuButton(buttonPrefab, window.transform, "RestartButton", "다시하기", -48, new UnityAction(menuUI.ClickRestart));
            var main = MenuButton(buttonPrefab, window.transform, "MainButton", "메인으로", -80, new UnityAction(menuUI.ClickMain));
            var quit = MenuButton(buttonPrefab, window.transform, "QuitButton", "게임 종료", -112, new UnityAction(menuUI.ClickQuit));

            var dialogGO = (GameObject)PrefabUtility.InstantiatePrefab(confirmPrefab.gameObject, panel.transform);
            dialogGO.name = "ConfirmDialog";
            dialogGO.transform.SetAsLastSibling(); // 메뉴 창 위에

            SetRef(menuUI, "panel", panel);
            SetRef(menuUI, "dimBackground", dim);
            SetRef(menuUI, "titleLabel", title);
            SetRef(menuUI, "restartLabel", restart.GetComponentInChildren<Text>());
            SetRef(menuUI, "mainLabel", main.GetComponentInChildren<Text>());
            SetRef(menuUI, "quitLabel", quit.GetComponentInChildren<Text>());
            SetRef(menuUI, "confirmDialog", dialogGO.GetComponent<ConfirmDialogUI>());
            panel.SetActive(false); // 평소엔 꺼짐 (ESC로 열림)
            return menuUI;
        }

        static Button MenuButton(Button prefab, Transform window, string name, string label, float y, UnityAction onClick)
        {
            var button = NewButton(prefab, window, name, label);
            var top = new Vector2(0.5f, 1f);
            SetAnchored((RectTransform)button.transform, top, top, new Vector2(0, y), new Vector2(120, 26));
            RecordInstance(button.transform);
            UnityEventTools.AddPersistentListener(button.onClick, onClick);
            RecordInstance(button);
            return button;
        }

        // ── 확인 창 Prefab ──────────────────────
        static ConfirmDialogUI EnsureConfirmDialogPrefab(Button buttonPrefab)
        {
            var existing = AssetDatabase.LoadAssetAtPath<ConfirmDialogUI>(ConfirmPrefabPath);
            if (existing != null) return existing;

            var root = new GameObject("ConfirmDialog", typeof(RectTransform));
            root.layer = LayerMask.NameToLayer("UI");
            Stretch((RectTransform)root.transform);
            var panel = NewUI("Panel", root.transform);
            Stretch((RectTransform)panel.transform);
            var blocker = panel.AddComponent<Image>();
            blocker.color = new Color(0f, 0f, 0f, 0.35f); // 메뉴 버튼 클릭 막기

            var window = NewWindow("Window", panel.transform);
            SetAnchored(window.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260, 100));
            var top = new Vector2(0.5f, 1f);
            var message = NewText("Message", window.transform, top, top, new Vector2(0, -10), new Vector2(236, 46), TextAnchor.MiddleCenter, 12,
                "진행 중인 판이 사라져요.\n정말 다시 할까요?");
            message.horizontalOverflow = HorizontalWrapMode.Wrap;

            var bottom = new Vector2(0.5f, 0f);
            var yes = NewButton(buttonPrefab, window.transform, "YesButton", "예");
            SetAnchored((RectTransform)yes.transform, bottom, bottom, new Vector2(-50, 12), new Vector2(80, 24));
            var no = NewButton(buttonPrefab, window.transform, "NoButton", "아니오");
            SetAnchored((RectTransform)no.transform, bottom, bottom, new Vector2(50, 12), new Vector2(80, 24));

            var ui = root.AddComponent<ConfirmDialogUI>();
            UnityEventTools.AddPersistentListener(yes.onClick, new UnityAction(ui.Confirm));
            UnityEventTools.AddPersistentListener(no.onClick, new UnityAction(ui.Cancel));
            SetRef(ui, "panel", panel);
            SetRef(ui, "messageLabel", message);
            SetRef(ui, "yesLabel", yes.GetComponentInChildren<Text>());
            SetRef(ui, "noLabel", no.GetComponentInChildren<Text>());
            panel.SetActive(false);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, ConfirmPrefabPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<ConfirmDialogUI>();
        }

        // ── 도우미 ──────────────────────────────
        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static void RecordInstance(Object o)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(o)) PrefabUtility.RecordPrefabInstancePropertyModifications(o);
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

        static void AddToList(Object target, string property, Object value)
        {
            var so = new SerializedObject(target);
            var list = so.FindProperty(property);
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == value) return;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
