using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static Dramon.EditorTools.DramonEditorUtil;

namespace Dramon.EditorTools
{
    /// <summary>
    /// v4 2차 3단계: 레몬 표시 실수 처리 (둥지를 열면 기습 결투 / 빈칸에 레몬을 놓으면 칸이 열리고 벌칙).
    /// - Settings/Stage/MarkingMistakeRules.asset (수치·예전 게임 오버 방식 선택)
    /// - Managers/Marking/NestAmbushHandler, WrongLemonPenalty
    /// - HUD Canvas/RewardPenaltyLabel (보상 −N%), HUD Canvas/MarkingToast (빈칸 알림),
    ///   DuelScreen/Panel/LootWindow/AmbushNote (기습당해 골드 −N)
    /// 이미 있는 오브젝트는 다시 만들지 않고, 사용자가 바꾼 연결·값은 덮어쓰지 않는다.
    /// </summary>
    public static class MistakeV4Part2Installer
    {
        const string RulesPath = DramonAssetBuilder.SettingsFolder + "/Stage/MarkingMistakeRules.asset";

        static readonly List<string> report = new List<string>();

        [MenuItem("Dramon/기능 설치 - v4 2차 3단계 (둥지 실수: 기습 결투·빈칸 벌칙)")]
        public static void InstallFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Dramon", "Play 모드를 끈 뒤 실행해 주세요.", "확인");
                return;
            }
            report.Clear();
            var rules = Rules();
            var opener = Object.FindAnyObjectByType<TileOpener>(FindObjectsInactive.Include);
            if (opener == null) { Debug.LogError("[Dramon] TileOpener(Managers/Marking)가 없어요. Forest Scene을 열고 실행해 주세요."); return; }

            var ambush = Ambush(opener.transform.parent, rules);
            var penalty = Penalty(opener.transform.parent, rules);
            Links(opener, ambush, penalty);
            var hud = HudCanvas();
            if (hud != null)
            {
                RewardPenaltyLabel(hud, penalty);
                MarkingToast(hud, penalty);
            }
            AmbushNote(ambush);

            AssetDatabase.SaveAssets();
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            if (report.Count == 0) report.Add("- 바꿀 것 없음 (이미 반영됐거나 직접 바꾼 값)");
            Debug.Log("[Dramon] v4 2차 3단계 둥지 실수 처리 설치 완료\n" + string.Join("\n", report));
        }

        // ── 규칙 에셋 ─────────────────────────
        static MarkingMistakeRules Rules()
        {
            var rules = AssetDatabase.LoadAssetAtPath<MarkingMistakeRules>(RulesPath);
            if (rules != null) return rules;
            rules = ScriptableObject.CreateInstance<MarkingMistakeRules>();
            AssetDatabase.CreateAsset(rules, RulesPath);
            report.Add("- 만듦: " + RulesPath + " (기습 승리 골드 −50%, 빈칸 골드 −20%, 보상 −5%, 깨어난 둥지 −1 켬, 드래곤 선공 켬)");
            return rules;
        }

        // ── Managers/Marking ─────────────────
        static NestAmbushHandler Ambush(Transform marking, MarkingMistakeRules rules)
        {
            var handler = Object.FindAnyObjectByType<NestAmbushHandler>(FindObjectsInactive.Include);
            if (handler == null)
            {
                var go = NewChild(marking.gameObject, "NestAmbushHandler");
                handler = go.AddComponent<NestAmbushHandler>();
                report.Add($"- 만듦: {marking.parent.name}/{marking.name}/NestAmbushHandler (둥지를 열면 기습 결투)");
            }
            LinkIfEmpty(handler, "rules", rules);
            LinkIfEmpty(handler, "board", Object.FindAnyObjectByType<ForestBoard>(FindObjectsInactive.Include));
            LinkIfEmpty(handler, "phaseController", Object.FindAnyObjectByType<GamePhaseController>(FindObjectsInactive.Include));
            LinkIfEmpty(handler, "duelSession", Object.FindAnyObjectByType<DuelSession>(FindObjectsInactive.Include));
            LinkIfEmpty(handler, "wallet", Object.FindAnyObjectByType<PlayerWallet>(FindObjectsInactive.Include));
            LinkIfEmpty(handler, "stageProgress", Object.FindAnyObjectByType<StageProgress>(FindObjectsInactive.Include));
            return handler;
        }

        static WrongLemonPenalty Penalty(Transform marking, MarkingMistakeRules rules)
        {
            var penalty = Object.FindAnyObjectByType<WrongLemonPenalty>(FindObjectsInactive.Include);
            if (penalty == null)
            {
                var go = NewChild(marking.gameObject, "WrongLemonPenalty");
                penalty = go.AddComponent<WrongLemonPenalty>();
                report.Add($"- 만듦: {marking.parent.name}/{marking.name}/WrongLemonPenalty (빈칸에 레몬 → 칸 열기 + 벌칙)");
            }
            LinkIfEmpty(penalty, "rules", rules);
            LinkIfEmpty(penalty, "wallet", Object.FindAnyObjectByType<PlayerWallet>(FindObjectsInactive.Include));
            LinkIfEmpty(penalty, "stageProgress", Object.FindAnyObjectByType<StageProgress>(FindObjectsInactive.Include));
            LinkIfEmpty(penalty, "phaseController", Object.FindAnyObjectByType<GamePhaseController>(FindObjectsInactive.Include));
            return penalty;
        }

        static void Links(TileOpener opener, NestAmbushHandler ambush, WrongLemonPenalty penalty)
        {
            LinkIfEmpty(opener, "nestAmbush", ambush, "TileOpener → NestAmbushHandler");
            var marker = Object.FindAnyObjectByType<LemonMarker>(FindObjectsInactive.Include);
            if (marker != null) LinkIfEmpty(marker, "wrongLemonPenalty", penalty, "LemonMarker → WrongLemonPenalty");
            var reward = Object.FindAnyObjectByType<MarkingRewardCalculator>(FindObjectsInactive.Include);
            if (reward != null) LinkIfEmpty(reward, "wrongLemonPenalty", penalty, "MarkingRewardCalculator → WrongLemonPenalty (보상 감소)");
        }

        // ── HUD ───────────────────────────────
        static Transform HudCanvas()
        {
            var stageLabel = Object.FindAnyObjectByType<StageLabelUI>(FindObjectsInactive.Include);
            if (stageLabel != null) return stageLabel.transform.parent;
            report.Add("- HUD Canvas(StageLabel)를 못 찾아서 보상 감소 표시·빈칸 알림을 만들지 않았어요");
            return null;
        }

        /// <summary>HUD Canvas/RewardPenaltyLabel: 스테이지 표시 오른쪽 (타이머 아래) "보상 −10%"</summary>
        static void RewardPenaltyLabel(Transform hud, WrongLemonPenalty penalty)
        {
            if (hud.Find("RewardPenaltyLabel") != null) return;
            var window = NewWindow("RewardPenaltyLabel", hud);
            window.pixelsPerUnitMultiplier = 2f;
            window.raycastTarget = false;
            SetAnchored(window.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(104, -44), new Vector2(84, 24));
            var stageLabel = hud.Find("StageLabel");
            if (stageLabel != null) window.transform.SetSiblingIndex(stageLabel.GetSiblingIndex() + 1);
            var text = NewText("Text", window.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80, 20),
                TextAnchor.MiddleCenter, 12, "보상 −5%");
            text.color = new Color(0.62f, 0.14f, 0.1f, 1f);
            var group = window.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.alpha = 0f; // 줄어든 보상이 있을 때만 보여요
            var ui = window.gameObject.AddComponent<RewardPenaltyLabelUI>();
            SetRef(ui, "penalty", penalty);
            SetRef(ui, "phaseController", Object.FindAnyObjectByType<GamePhaseController>(FindObjectsInactive.Include));
            SetRef(ui, "group", group);
            SetRef(ui, "label", text);
            report.Add("- 만듦: HUD Canvas/RewardPenaltyLabel (스테이지 표시 오른쪽, \"보상 −N%\", 0%면 숨김)");
        }

        /// <summary>HUD Canvas/MarkingToast/Window: 위쪽 가운데 "빈칸이었다! 골드 −N, 레몬 표시 보상 −5%"</summary>
        static void MarkingToast(Transform hud, WrongLemonPenalty penalty)
        {
            if (hud.Find("MarkingToast") != null) return;
            var root = NewUI("MarkingToast", hud);
            var rootRt = (RectTransform)root.transform;
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = rootRt.offsetMax = Vector2.zero;
            var label = hud.Find("RewardPenaltyLabel") ?? hud.Find("StageLabel");
            if (label != null) root.transform.SetSiblingIndex(label.GetSiblingIndex() + 1);

            var window = NewWindow("Window", root.transform);
            window.pixelsPerUnitMultiplier = 2f;
            window.raycastTarget = false;
            SetAnchored(window.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -72), new Vector2(260, 26));
            var text = NewText("Text", window.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(252, 20),
                TextAnchor.MiddleCenter, 12, "빈칸이었다! 골드 −20, 레몬 표시 보상 −5%");
            var group = window.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            window.gameObject.SetActive(false);

            var ui = root.AddComponent<MarkingPenaltyToastUI>();
            SetRef(ui, "penalty", penalty);
            SetRef(ui, "phaseController", Object.FindAnyObjectByType<GamePhaseController>(FindObjectsInactive.Include));
            SetRef(ui, "window", window.gameObject);
            SetRef(ui, "label", text);
            SetRef(ui, "group", group);
            report.Add("- 만듦: HUD Canvas/MarkingToast (+ Window, 위쪽 가운데 빈칸 레몬 알림, 평소에는 꺼짐)");
        }

        /// <summary>DuelScreen/Panel/LootWindow/AmbushNote: 전리품 창 바로 아래 "기습당해 골드 −N" (AmbushNoteUI는 DuelScreen에)</summary>
        static void AmbushNote(NestAmbushHandler ambush)
        {
            var loot = Object.FindAnyObjectByType<LootResultUI>(FindObjectsInactive.Include);
            if (loot == null) { report.Add("- LootResultUI(전리품 창)를 못 찾아서 기습 안내를 만들지 않았어요"); return; }
            var windowGo = new SerializedObject(loot).FindProperty("window").objectReferenceValue as GameObject;
            if (windowGo == null) { report.Add("- 전리품 창(LootWindow) 연결이 비어 있어 기습 안내를 만들지 않았어요"); return; }

            var noteT = windowGo.transform.Find("AmbushNote");
            if (noteT == null)
            {
                var note = NewWindow("AmbushNote", windowGo.transform);
                note.pixelsPerUnitMultiplier = 2f;
                note.raycastTarget = false;
                SetAnchored(note.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0, -4), new Vector2(200, 24));
                var text = NewText("Text", note.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(192, 20),
                    TextAnchor.MiddleCenter, 12, "기습당해 골드 −50");
                text.color = new Color(0.62f, 0.14f, 0.1f, 1f);
                note.gameObject.SetActive(false);
                noteT = note.transform;
                report.Add($"- 만듦: {windowGo.transform.parent.name}/{windowGo.name}/AmbushNote (전리품 창 바로 아래, 기습 결투에서 이겼을 때만)");
            }

            var ui = loot.GetComponent<AmbushNoteUI>();
            if (ui == null)
            {
                ui = loot.gameObject.AddComponent<AmbushNoteUI>();
                report.Add($"- {loot.gameObject.name}에 AmbushNoteUI 붙임");
            }
            LinkIfEmpty(ui, "ambush", ambush);
            LinkIfEmpty(ui, "duelSession", Object.FindAnyObjectByType<DuelSession>(FindObjectsInactive.Include));
            LinkIfEmpty(ui, "note", noteT.gameObject);
            LinkIfEmpty(ui, "label", noteT.GetComponentInChildren<Text>(true));
        }

        static void LinkIfEmpty(Object target, string property, Object value, string label = null)
        {
            if (target == null || value == null) return;
            var so = new SerializedObject(target);
            var p = so.FindProperty(property);
            if (p == null) { Debug.LogError($"[Dramon] {target.GetType().Name}에 '{property}' 항목이 없어요."); return; }
            if (p.objectReferenceValue != null) return;
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            if (label != null) report.Add("- 연결: " + label);
        }
    }
}
