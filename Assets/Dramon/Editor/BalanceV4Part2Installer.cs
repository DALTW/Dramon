using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static Dramon.EditorTools.DramonEditorUtil;

namespace Dramon.EditorTools
{
    /// <summary>
    /// v4 2차 1단계 데이터·문구를 에셋과 지금 열린 Forest Scene에 넣는다.
    /// - StageRules: 2스테이지 종별 체력 직접 지정, 체력 결투당 +5% 끄기
    /// - 연막 구르기: 코스트 2 (강화해도 그대로), 강화 시 카드 1장 뽑기, 피해만 무효 문구
    /// - 상큼한 기운: 설명 문구
    /// - 무효 아이콘 설명·드래곤 예고 설명·결투 기록 문구
    /// - 상점 줄(ShopCardRow) 설명: 길어서 넘칠 때만 글씨를 줄이도록 Best Fit
    /// 값은 지금 값이 예전 기본값 그대로일 때만 바꾸고, 사용자가 바꾼 값은 그대로 둔다.
    /// </summary>
    public static class BalanceV4Part2Installer
    {
        const string StageRulesPath = DramonAssetBuilder.SettingsFolder + "/Stage/StageRules.asset";
        const string CardsFolder = DramonAssetBuilder.SettingsFolder + "/Cards";
        const string DragonsFolder = DramonAssetBuilder.SettingsFolder + "/Dragons";
        const string TooltipsFolder = DramonAssetBuilder.SettingsFolder + "/Battle/Tooltips";

        // 2스테이지 드래곤 체력 (문서 표)
        static readonly (string asset, int health)[] Stage2Health =
        {
            ("Dragon03_Storm", 80), ("Dragon04_Shadow", 84), ("Dragon06_Frost", 84), ("Dragon01_Ember", 85), ("Dragon07_Toxic", 85),
            ("Dragon08_Tide", 86), ("Dragon02_Forest", 87), ("Dragon10_Crystal", 88), ("Dragon05_Gold", 90), ("Dragon09_Stone", 90),
        };

        const string SmokeOldDescription = "다음 드래곤 공격\n1번 무효\n소멸";
        const string SmokeNewDescription = "다음 드래곤 공격\n피해 1번 무효\n(상태 효과는 못 막음)\n{?1}카드 {1}장 뽑기\n{?2}방어 {2}\n소멸";
        const string ZestOldDescription = "내 턴 시작마다\n드래곤에게 산미 {0}\n소멸";
        const string ZestNewDescription = "내 턴 시작마다\n산미 {0} 추가\n소멸";
        const string NegateOldEffect = "드래곤 공격을 통째로 피해요 (피해·숨결 상태 모두 없음). 남은 횟수 {value}번.";
        const string NegateNewEffect = "다음 드래곤 공격 1번의 피해를 막아요 (숨결의 상태 효과는 그대로 걸려요). 남은 횟수 {value}번.";
        const string IntentNegateOld = "연막 구르기로 이 공격을 통째로 피해요.";
        const string IntentNegateNew = "연막 구르기로 이 공격의 피해를 피해요 (숨결의 상태 효과는 못 막아요).";

        const string ShopRowPath = DramonAssetBuilder.PrefabFolder + "/UI/Shop/ShopCardRow.prefab";
        const int ShopRowMinFontSize = 7;

        static readonly List<string> report = new List<string>();

        [MenuItem("Dramon/기능 설치 - v4 2차 1단계 (2스테이지 체력·연막 구르기·카드 문구)")]
        public static void InstallFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Dramon", "Play 모드를 끈 뒤 실행해 주세요.", "확인");
                return;
            }
            report.Clear();
            StageRulesData();
            SmokeRoll();
            ZestAura();
            Texts();
            SceneTexts();
            ShopRowDescriptionFit();
            AssetDatabase.SaveAssets();
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            if (report.Count == 0) report.Add("- 바꿀 것 없음 (이미 반영됐거나 직접 바꾼 값)");
            Debug.Log("[Dramon] v4 2차 1단계 데이터 설치 완료\n" + string.Join("\n", report));
        }

        // ── 2스테이지 체력 ─────────────────────
        static void StageRulesData()
        {
            var rules = AssetDatabase.LoadAssetAtPath<StageRules>(StageRulesPath);
            if (rules == null) { report.Add("- StageRules 없음: " + StageRulesPath); return; }
            var so = new SerializedObject(rules);
            var overrides = so.FindProperty("overrides");
            SerializedProperty stage2 = null;
            for (int i = 0; i < overrides.arraySize; i++)
            {
                var o = overrides.GetArrayElementAtIndex(i);
                if (o.FindPropertyRelative("stage").intValue == 2) { stage2 = o; break; }
            }
            if (stage2 == null)
            {
                overrides.arraySize++;
                stage2 = overrides.GetArrayElementAtIndex(overrides.arraySize - 1);
                stage2.FindPropertyRelative("stage").intValue = 2;
                foreach (var name in new[] { "width", "height", "nests", "awakened", "maxEnergy" }) stage2.FindPropertyRelative(name).intValue = 0;
                stage2.FindPropertyRelative("speciesHealth").arraySize = 0;
                stage2.FindPropertyRelative("noHealthIncreasePerDuel").boolValue = false;
                stage2.FindPropertyRelative("noAttackIncreasePerDuel").boolValue = false;
                report.Add("- StageRules: 2스테이지 덮어쓰기 칸 추가");
            }
            var list = stage2.FindPropertyRelative("speciesHealth");
            if (list.arraySize > 0) return; // 이미 채워 둠 (사용자 값 그대로)
            foreach (var (asset, health) in Stage2Health)
            {
                var species = AssetDatabase.LoadAssetAtPath<DragonSpecies>($"{DragonsFolder}/{asset}.asset");
                if (species == null) { report.Add("- 드래곤 에셋 없음: " + asset); continue; }
                list.arraySize++;
                var e = list.GetArrayElementAtIndex(list.arraySize - 1);
                e.FindPropertyRelative("species").objectReferenceValue = species;
                e.FindPropertyRelative("health").intValue = health;
            }
            stage2.FindPropertyRelative("noHealthIncreasePerDuel").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            report.Add("- StageRules 2스테이지: 종별 체력 10종 (폭풍 80 … 바위 90), 체력 결투당 +5% 끔 (공격은 그대로)");
        }

        // ── 연막 구르기 ───────────────────────
        static void SmokeRoll()
        {
            var card = AssetDatabase.LoadAssetAtPath<CardData>($"{CardsFolder}/Card_SmokeRoll.asset");
            if (card == null) { report.Add("- Card_SmokeRoll 없음"); return; }
            var so = new SerializedObject(card);
            var cost = so.FindProperty("cost");
            if (cost.intValue == 1) { cost.intValue = 2; report.Add("- 연막 구르기 코스트 1 → 2"); }
            var upCost = so.FindProperty("upgradedCost");
            if (upCost.intValue == 0) { upCost.intValue = -1; report.Add("- 연막 구르기 강화 후 코스트 0 → 변화 없음(-1)"); }

            var effects = so.FindProperty("effects");
            if (effects.arraySize == 1 && effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex == (int)CardEffectType.NegateNextAttack)
            {
                AddEffect(effects, CardEffectType.Draw, 0);
                AddEffect(effects, CardEffectType.Block, 0);
                var up = so.FindProperty("upgradedEffects");
                up.arraySize = 0;
                AddEffect(up, CardEffectType.NegateNextAttack, 1);
                AddEffect(up, CardEffectType.Draw, 1);
                AddEffect(up, CardEffectType.Block, 0);
                report.Add("- 연막 구르기 효과: [무효 1, 카드 뽑기 0, 방어 0] → 강화 [무효 1, 카드 뽑기 1, 방어 0] (방어는 +2 단계부터, 4단계 작업)");
            }
            var desc = so.FindProperty("description");
            if (desc.stringValue == SmokeOldDescription)
            {
                desc.stringValue = SmokeNewDescription;
                so.FindProperty("descriptionFontSize").intValue = 15;
                so.FindProperty("descriptionLineSpacing").floatValue = 0.85f;
                report.Add("- 연막 구르기 설명 문구 바꿈, 이 카드만 설명 글자 15 · 줄 간격 0.85");
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void AddEffect(SerializedProperty list, CardEffectType type, int value)
        {
            list.arraySize++;
            var e = list.GetArrayElementAtIndex(list.arraySize - 1);
            e.FindPropertyRelative("type").enumValueIndex = (int)type;
            e.FindPropertyRelative("value").intValue = value;
            e.FindPropertyRelative("count").intValue = 1;
        }

        // ── 상큼한 기운 ───────────────────────
        static void ZestAura()
        {
            var card = AssetDatabase.LoadAssetAtPath<CardData>($"{CardsFolder}/Card_ZestAura.asset");
            if (card == null) { report.Add("- Card_ZestAura 없음"); return; }
            var so = new SerializedObject(card);
            var desc = so.FindProperty("description");
            if (desc.stringValue != ZestOldDescription) return;
            desc.stringValue = ZestNewDescription;
            so.ApplyModifiedPropertiesWithoutUndo();
            report.Add("- 상큼한 기운 설명: \"내 턴 시작마다 / 산미 {0} 추가 / 소멸\"");
        }

        // ── 설명 창 문구 ──────────────────────
        static void Texts()
        {
            var negate = AssetDatabase.LoadAssetAtPath<StatusDefinition>($"{TooltipsFolder}/Status_Negate.asset");
            if (negate != null)
            {
                var so = new SerializedObject(negate);
                var effect = so.FindProperty("effect");
                if (effect.stringValue == NegateOldEffect)
                {
                    effect.stringValue = NegateNewEffect;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    report.Add("- 무효 아이콘 설명: 피해만 막고 숨결 상태는 걸림");
                }
            }
            var intent = AssetDatabase.LoadAssetAtPath<DragonIntentTexts>($"{TooltipsFolder}/DragonIntentTexts.asset");
            if (intent != null)
            {
                var so = new SerializedObject(intent);
                var line = so.FindProperty("negateLine");
                if (line != null && line.stringValue == IntentNegateOld)
                {
                    line.stringValue = IntentNegateNew;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    report.Add("- 드래곤 예고 설명의 연막 줄 문구");
                }
            }
        }

        // ── 결투 기록 문구 (Scene) ─────────────
        static void SceneTexts()
        {
            var resolver = Object.FindAnyObjectByType<CardEffectResolver>(FindObjectsInactive.Include);
            if (resolver != null) ReplaceIf(resolver, "negateFormat", "다음 드래곤 공격 1번 무효", "다음 드래곤 공격 피해 1번 무효");
            var executor = Object.FindAnyObjectByType<DragonActionExecutor>(FindObjectsInactive.Include);
            if (executor != null) ReplaceIf(executor, "negatedFormat", "연막 속으로 피했다! {0}의 {1} 무효", "연막으로 {1}의 피해를 피했다!");
        }

        // ── 상점 줄 설명 넘침 (연막 구르기 강화 "지금 → 강화 후"가 길어 잘림) ─────────────
        // 글이 칸을 넘칠 때만 글씨를 줄이도록 Best Fit을 켠다 (짧은 글은 지금 크기 그대로). 이미 켜 뒀으면 건드리지 않음.
        static void ShopRowDescriptionFit()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ShopRowPath) == null) { report.Add("- 상점 줄 프리팹 없음: " + ShopRowPath); return; }
            var root = PrefabUtility.LoadPrefabContents(ShopRowPath);
            try
            {
                var row = root.GetComponent<ShopCardRow>();
                var so = row != null ? new SerializedObject(row) : null;
                var text = so != null ? so.FindProperty("descriptionLabel").objectReferenceValue as UnityEngine.UI.Text : null;
                if (text == null) { report.Add("- 상점 줄 설명 글자 연결 없음"); return; }
                if (text.resizeTextForBestFit) return;
                text.resizeTextForBestFit = true;
                text.resizeTextMaxSize = text.fontSize;
                text.resizeTextMinSize = Mathf.Min(ShopRowMinFontSize, text.fontSize);
                PrefabUtility.SaveAsPrefabAsset(root, ShopRowPath);
                report.Add($"- 상점 줄(ShopCardRow) 설명: 넘칠 때만 글씨 줄이기 켬 (최대 {text.resizeTextMaxSize}, 최소 {text.resizeTextMinSize})");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static void ReplaceIf(Object target, string property, string from, string to)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(property);
            if (p == null || p.stringValue != from) return;
            p.stringValue = to;
            so.ApplyModifiedPropertiesWithoutUndo();
            report.Add($"- {target.GetType().Name}.{property}: \"{to}\"");
        }
    }
}
