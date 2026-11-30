using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static Dramon.EditorTools.DramonEditorUtil;

namespace Dramon.EditorTools
{
    /// <summary>
    /// v5 5단계: 골드 수급 + [재료 전부 팔기] (지금 열린 Forest Scene).
    /// - Managers/SwordHunt/DuelWinGoldReward: 드래곤을 이길 때마다 20골드 (일반·기습·보스, 기습은 골드 손실 뒤)
    /// - 전리품 창(LootWindow) 위쪽 오른편 GoldText "골드 +20"
    /// - 판매 탭 [흔함 재료 전부 팔기] → [재료 전부 팔기] (버튼 글자 + On Click을 SellAllMaterials로), 확인 창 [판다] [취소]
    /// - 상점 확인 창(ShopConfirmDialog)에 버튼 글자 연결 (부르는 쪽이 글자를 바꿀 수 있게)
    /// 이미 있으면 다시 만들지 않고, 사용자가 바꾼 연결·값은 덮어쓰지 않는다.
    /// </summary>
    public static class GoldSellV5Installer
    {
        const string OldSellLabel = "흔함 재료 전부 팔기";
        const string NewSellLabel = "재료 전부 팔기";

        static readonly List<string> report = new List<string>();

        [MenuItem("Dramon/기능 설치 - v5 5단계 (승리 골드·재료 전부 팔기)")]
        public static void InstallFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Dramon", "Play 모드를 끈 뒤 실행해 주세요.", "확인");
                return;
            }
            var session = Object.FindAnyObjectByType<DuelSession>(FindObjectsInactive.Include);
            if (session == null) { Debug.LogError("[Dramon] DuelSession이 없어요. Forest Scene을 열고 실행해 주세요."); return; }
            report.Clear();

            var reward = GoldReward(session);
            LootWindowGold(reward);
            SellAllButton();
            ConfirmDialogLabels();

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            if (report.Count == 0) report.Add("- 바꿀 것 없음 (이미 설치됐거나 직접 바꾼 값)");
            Debug.Log("[Dramon] v5 5단계 (승리 골드·재료 전부 팔기) 설치 완료\n" + string.Join("\n", report));
        }

        // ── 승리 골드 ─────────────────────────
        static DuelWinGoldReward GoldReward(DuelSession session)
        {
            var reward = Object.FindAnyObjectByType<DuelWinGoldReward>(FindObjectsInactive.Include);
            if (reward == null)
            {
                var roller = Object.FindAnyObjectByType<LootRoller>(FindObjectsInactive.Include);
                var parent = roller != null ? roller.transform.parent.gameObject : session.transform.parent.gameObject;
                var go = NewChild(parent, "DuelWinGoldReward");
                if (roller != null) go.transform.SetSiblingIndex(roller.transform.GetSiblingIndex() + 1);
                reward = go.AddComponent<DuelWinGoldReward>();
                report.Add($"- 만듦: {parent.transform.parent.name}/{parent.name}/DuelWinGoldReward (드래곤을 이길 때마다 20골드, 기습 결투는 골드 손실 뒤에)");
            }
            LinkIfEmpty(reward, "duelSession", session);
            LinkIfEmpty(reward, "wallet", Object.FindAnyObjectByType<PlayerWallet>(FindObjectsInactive.Include));
            return reward;
        }

        static void LootWindowGold(DuelWinGoldReward reward)
        {
            var loot = Object.FindAnyObjectByType<LootResultUI>(FindObjectsInactive.Include);
            if (loot == null) { report.Add("- LootResultUI를 못 찾아서 전리품 창 골드 줄을 만들지 않았어요"); return; }
            var window = new SerializedObject(loot).FindProperty("window").objectReferenceValue as GameObject;
            if (window == null) { report.Add("- 전리품 창(LootResultUI의 Window)이 비어 있어 골드 줄을 만들지 않았어요"); return; }
            var t = window.transform.Find("GoldText");
            if (t == null)
            {
                var text = NewText("GoldText", window.transform, Vector2.one, Vector2.one, new Vector2(-8, -8), new Vector2(64, 16),
                    TextAnchor.MiddleRight, 11, "골드 +20");
                var title = window.transform.Find("Title");
                var titleText = title != null ? title.GetComponent<Text>() : null;
                if (titleText != null)
                {
                    text.font = titleText.font;
                    text.fontSize = titleText.fontSize;
                    text.fontStyle = titleText.fontStyle;
                    text.color = titleText.color;
                    text.transform.SetSiblingIndex(title.GetSiblingIndex() + 1);
                }
                t = text.transform;
                report.Add($"- 만듦: {window.name}/GoldText (전리품 창 위쪽 오른편 \"골드 +20\", 받은 골드가 없으면 숨김)");
            }
            LinkIfEmpty(loot, "goldReward", reward, "전리품 창 → DuelWinGoldReward");
            LinkIfEmpty(loot, "goldLabel", t.GetComponent<Text>(), "전리품 창 → GoldText");
        }

        // ── 판매 탭 ───────────────────────────
        static void SellAllButton()
        {
            var sellList = Object.FindAnyObjectByType<ShopSellListUI>(FindObjectsInactive.Include);
            if (sellList == null) { report.Add("- ShopSellListUI(판매 탭)를 못 찾음"); return; }
            var button = new SerializedObject(sellList).FindProperty("sellCommonButton").objectReferenceValue as Button;
            if (button == null) { report.Add("- 판매 탭 전부 팔기 버튼이 연결돼 있지 않아 건너뜀"); return; }

            var label = button.GetComponentInChildren<Text>(true);
            if (label != null && label.text == OldSellLabel)
            {
                label.text = NewSellLabel;
                if (PrefabUtility.IsPartOfPrefabInstance(label)) PrefabUtility.RecordPrefabInstancePropertyModifications(label);
                report.Add($"- 판매 탭 버튼 글자: {OldSellLabel} → {NewSellLabel}");
            }

            // On Click: SellAllCommon → SellAllMaterials (다른 연결은 그대로)
            var so = new SerializedObject(button);
            var calls = so.FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
            bool changed = false;
            for (int i = 0; i < calls.arraySize; i++)
            {
                var call = calls.GetArrayElementAtIndex(i);
                if (call.FindPropertyRelative("m_Target").objectReferenceValue != sellList) continue;
                var method = call.FindPropertyRelative("m_MethodName");
                if (method.stringValue != "SellAllCommon") continue;
                method.stringValue = "SellAllMaterials";
                changed = true;
            }
            if (changed)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                report.Add($"- {button.name} On Click: ShopSellListUI.SellAllCommon → SellAllMaterials (등급 상관없이 모두, 확인 창)");
            }
        }

        static void ConfirmDialogLabels()
        {
            var dialog = Object.FindAnyObjectByType<ShopConfirmDialog>(FindObjectsInactive.Include);
            if (dialog == null) return;
            var window = new SerializedObject(dialog).FindProperty("window").objectReferenceValue as GameObject;
            if (window == null) return;
            Text Label(string button)
            {
                var t = window.transform.Find("Window/" + button);
                return t != null ? t.GetComponentInChildren<Text>(true) : null;
            }
            LinkIfEmpty(dialog, "yesLabel", Label("YesButton"), "상점 확인 창 → [예] 버튼 글자 (전부 팔기에서는 [판다])");
            LinkIfEmpty(dialog, "noLabel", Label("NoButton"), "상점 확인 창 → [아니요] 버튼 글자 (전부 팔기에서는 [취소])");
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
