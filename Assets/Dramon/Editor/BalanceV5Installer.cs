using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Dramon.EditorTools
{
    /// <summary>
    /// v5 1단계: 데이터 밸런스 (에셋과 지금 열린 Forest Scene).
    /// - StageRules: 드래곤 공격 배율 1 · 1.0 · 1.1 · 1.15 · 1.2 (+0.05씩), 체력 배율 3~5스테이지 2.4 · 2.6 · 2.8 (+0.2씩)
    /// - 바위 숨결(Act09_Stone_3): 플레이어 방어 무시 50% → 25%
    /// - 카드: 연속 베기 3 × 2 · 질풍 구르기 방어 3 · 강철 방패 방어 8 · 레몬 폭발 산미 × 2,
    ///   상점 카드 11종 코스트 +1 · 강화 방식 "+1은 코스트 −1, 수치는 +2부터", 시작 덱 4종 "+1부터 수치 증가",
    ///   단계당 증가량은 모두 1씩, 산미는 +3 · +6 · +9
    /// - 카드 제거: 항상 20골드 (Managers/Shop/CardRemover)
    /// - 체력 증가: 비늘 없이 골드만 40, 70, 100, 130 …
    /// - 카드 강화 비늘: +1·+2는 1개, 그 뒤 2단계마다 1개씩 (UpgradeCostRules)
    /// - CardView Prefab: 에너지가 모자란 카드에 마우스를 올리면 "에너지 N 필요" 설명 창
    /// 값은 지금 값이 예전 값 그대로일 때만 바꾸고, 사용자가 바꾼 값은 그대로 둔다.
    /// </summary>
    public static class BalanceV5Installer
    {
        const string StageRulesPath = DramonAssetBuilder.SettingsFolder + "/Stage/StageRules.asset";
        const string CardsFolder = DramonAssetBuilder.SettingsFolder + "/Cards";
        const string StoneBreathPath = DramonAssetBuilder.SettingsFolder + "/Dragons/Actions/Act09_Stone_3.asset";
        const string MaxHealthPath = DramonAssetBuilder.SettingsFolder + "/Shop/Upgrades/Upgrade_MaxHealth.asset";
        const string CostRulesPath = DramonAssetBuilder.SettingsFolder + "/Shop/UpgradeCostRules.asset";
        const string CardViewPath = DramonAssetBuilder.PrefabFolder + "/UI/Battle/CardView.prefab";

        static readonly float[] OldAttack = { 1f, 1.2f, 1.5f, 2f, 2.2f };
        static readonly float[] NewAttack = { 1f, 1.0f, 1.1f, 1.15f, 1.2f };
        static readonly float[] OldHealth = { 1f, 3f, 3.5f, 4f, 4.5f };
        static readonly float[] NewHealth = { 1f, 3f, 2.4f, 2.6f, 2.8f }; // 2스테이지(3)는 종별 체력 직접 지정이라 그대로

        const string OldRemoveSummary = "덱 {0}장 · 카드 제거 {1} G (뺄 때마다 +25, 최소 {2}장)";
        const string NewRemoveSummary = "덱 {0}장 · 카드 제거 {1} G (뺄 때마다 +{3}, 최소 {2}장)";

        /// <summary>단계당 증가량 한 줄 (효과 번호, 항목, 양, 몇 단계마다, 처음 단계 0 = 자동)</summary>
        struct Growth
        {
            public int effect, amount, every, first;
            public CardGrowthTarget target;
            public Growth(int effect, int amount = 1, int every = 1, int first = 0, CardGrowthTarget target = CardGrowthTarget.Value)
            { this.effect = effect; this.amount = amount; this.every = every; this.first = first; this.target = target; }
        }

        static Growth V(int effect) => new Growth(effect);
        static Growth Sour(int effect) => new Growth(effect, 1, 3, 3); // +3·+6·+9
        static Growth Bonus(int effect) => new Growth(effect, 1, 1, 0, CardGrowthTarget.Bonus);

        /// <summary>카드 한 장의 바꿀 값</summary>
        class CardPlan
        {
            public string file;
            public int oldCost, newCost;
            public (int effect, int oldValue, int newValue)[] values = new (int, int, int)[0];
            public CardUpgradeStyle style;
            public Growth[] oldGrowth; // v4 2차 4단계 설치 값 (이 값 그대로일 때만 바꿈)
            public Growth[] newGrowth;
        }

        static readonly CardPlan[] Plans =
        {
            // 시작 덱 4종: 코스트 그대로, +1부터 수치 증가
            new CardPlan { file = "SwordSlash", oldCost = 1, newCost = 1, style = CardUpgradeStyle.GrowFromFirst,
                oldGrowth = new[] { V(0) }, newGrowth = new[] { V(0) } },
            new CardPlan { file = "ShieldBlock", oldCost = 1, newCost = 1, style = CardUpgradeStyle.GrowFromFirst,
                oldGrowth = new[] { V(0) }, newGrowth = new[] { V(0) } },
            new CardPlan { file = "ThrownLemon", oldCost = 1, newCost = 1, style = CardUpgradeStyle.GrowFromFirst,
                oldGrowth = new[] { V(0) }, newGrowth = new[] { V(0), Sour(1) } },
            new CardPlan { file = "DodgeRoll", oldCost = 1, newCost = 1, style = CardUpgradeStyle.GrowFromFirst,
                oldGrowth = new[] { V(0) }, newGrowth = new[] { V(0) } },
            // 상점 카드 11종: 코스트 +1, +1은 코스트 −1, 수치는 +2부터
            new CardPlan { file = "LemonJuice", oldCost = 1, newCost = 2, style = CardUpgradeStyle.CostDownFirst,
                oldGrowth = new[] { V(1) }, newGrowth = new[] { V(0), Sour(1) } },
            new CardPlan { file = "DoubleSlash", oldCost = 1, newCost = 2, style = CardUpgradeStyle.CostDownFirst,
                values = new[] { (0, 4, 3) },
                oldGrowth = new[] { new Growth(0, 1, 2) }, newGrowth = new[] { V(0) } },
            new CardPlan { file = "IronShield", oldCost = 2, newCost = 2, style = CardUpgradeStyle.CostDownFirst,
                values = new[] { (0, 12, 8) },
                oldGrowth = new[] { new Growth(0, 2) }, newGrowth = new[] { V(0) } },
            new CardPlan { file = "QuickRoll", oldCost = 0, newCost = 1, style = CardUpgradeStyle.CostDownFirst,
                values = new[] { (0, 4, 3) },
                oldGrowth = new[] { V(0) }, newGrowth = new[] { V(0) } },
            new CardPlan { file = "HealingHerb", oldCost = 1, newCost = 2, style = CardUpgradeStyle.CostDownFirst,
                oldGrowth = new[] { new Growth(0, 2) }, newGrowth = new[] { V(0) } },
            new CardPlan { file = "CounterStance", oldCost = 1, newCost = 2, style = CardUpgradeStyle.CostDownFirst,
                oldGrowth = new[] { V(1) }, newGrowth = new[] { V(1) } },
            new CardPlan { file = "LemonBurst", oldCost = 2, newCost = 2, style = CardUpgradeStyle.CostDownFirst,
                values = new[] { (0, 3, 2) },
                oldGrowth = new[] { Bonus(0) }, newGrowth = new[] { Bonus(0) } },
            new CardPlan { file = "ZestAura", oldCost = 1, newCost = 2, style = CardUpgradeStyle.CostDownFirst,
                oldGrowth = new[] { new Growth(0, 1, 3) }, newGrowth = new[] { Sour(0) } },
            // v5.1: 드래곤 슬레이어는 코스트 3 그대로, 강화해도 3 (+1부터 수치) — 다시 실행해도 4로 돌아가지 않게
            new CardPlan { file = "DragonSlayer", oldCost = 3, newCost = 3, style = CardUpgradeStyle.GrowFromFirst,
                oldGrowth = new[] { new Growth(0, 3) }, newGrowth = new[] { V(0) } },
            new CardPlan { file = "LemonBomb", oldCost = 1, newCost = 2, style = CardUpgradeStyle.CostDownFirst,
                oldGrowth = new[] { V(0) }, newGrowth = new[] { V(0), Sour(1) } },
            new CardPlan { file = "SmokeRoll", oldCost = 2, newCost = 3, style = CardUpgradeStyle.CostDownFirst,
                oldGrowth = new[] { new Growth(2, 2) }, newGrowth = new[] { V(2) } },
        };

        static readonly List<string> report = new List<string>();

        [MenuItem("Dramon/기능 설치 - v5 1단계 (드래곤·카드 밸런스, 강화 비용)")]
        public static void InstallFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Dramon", "Play 모드를 끈 뒤 실행해 주세요.", "확인");
                return;
            }
            report.Clear();
            StageRulesData();
            StoneBreath();
            foreach (var plan in Plans) Card(plan);
            MaxHealth();
            CostRules();
            CardRemoverPrice();
            CardViewEnergyTooltip();

            AssetDatabase.SaveAssets();
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            if (report.Count == 0) report.Add("- 바꿀 것 없음 (이미 반영됐거나 직접 바꾼 값)");
            Debug.Log("[Dramon] v5 1단계 밸런스 설치 완료\n" + string.Join("\n", report));
        }

        // ── 드래곤 ───────────────────────────
        static void StageRulesData()
        {
            var rules = AssetDatabase.LoadAssetAtPath<StageRules>(StageRulesPath);
            if (rules == null) { report.Add("- StageRules 없음"); return; }
            var so = new SerializedObject(rules);
            if (SetFloats(so.FindProperty("attackMultipliers"), OldAttack, NewAttack))
                report.Add("- 공격 배율: 1 · 1.2 · 1.5 · 2 · 2.2 → 1 · 1.0 · 1.1 · 1.15 · 1.2");
            if (SetFloat(so.FindProperty("attackMultiplierPerStageAfter"), 0.2f, 0.05f))
                report.Add("- 6스테이지부터 공격 배율 +0.2 → +0.05씩");
            if (SetFloats(so.FindProperty("healthMultipliers"), OldHealth, NewHealth))
                report.Add("- 체력 배율 3~5스테이지: 3.5 · 4 · 4.5 → 2.4 · 2.6 · 2.8 (2스테이지는 종별 체력 그대로)");
            if (SetFloat(so.FindProperty("healthMultiplierPerStageAfter"), 0.5f, 0.2f))
                report.Add("- 6스테이지부터 체력 배율 +0.5 → +0.2씩");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void StoneBreath()
        {
            var act = AssetDatabase.LoadAssetAtPath<DragonActionData>(StoneBreathPath);
            if (act == null) { report.Add("- Act09_Stone_3 없음"); return; }
            var so = new SerializedObject(act);
            if (SetFloat(so.FindProperty("blockIgnoreRatio"), 0.5f, 0.25f))
                report.Add("- 바위 숨결 플레이어 방어 무시 50% → 25%");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ── 카드 ─────────────────────────────
        static void Card(CardPlan plan)
        {
            var card = AssetDatabase.LoadAssetAtPath<CardData>($"{CardsFolder}/Card_{plan.file}.asset");
            if (card == null) { report.Add($"- Card_{plan.file} 없음 (건너뜀)"); return; }
            var so = new SerializedObject(card);
            var parts = new List<string>();

            var cost = so.FindProperty("cost");
            if (plan.oldCost != plan.newCost)
            {
                if (cost.intValue == plan.oldCost) { cost.intValue = plan.newCost; parts.Add($"코스트 {plan.oldCost} → {plan.newCost}"); }
                else if (cost.intValue != plan.newCost) parts.Add($"코스트가 {cost.intValue}로 바뀌어 있어 그대로 (문서 값 {plan.newCost})");
            }

            var effects = so.FindProperty("effects");
            foreach (var (i, oldValue, newValue) in plan.values)
            {
                if (i >= effects.arraySize) continue;
                var v = effects.GetArrayElementAtIndex(i).FindPropertyRelative("value");
                if (v.intValue == oldValue) { v.intValue = newValue; parts.Add($"효과 {i} 수치 {oldValue} → {newValue}"); }
                else if (v.intValue != newValue) parts.Add($"효과 {i} 수치가 {v.intValue}로 바뀌어 있어 그대로 (문서 값 {newValue})");
            }

            var style = so.FindProperty("upgradeStyle");
            if (style.enumValueIndex == (int)CardUpgradeStyle.Legacy && plan.style != CardUpgradeStyle.Legacy)
            {
                style.enumValueIndex = (int)plan.style;
                parts.Add(plan.style == CardUpgradeStyle.CostDownFirst ? "강화 방식 = +1은 코스트 −1, 수치는 +2부터" : "강화 방식 = +1부터 수치 증가");
            }

            var growth = so.FindProperty("levelGrowth");
            if (Matches(growth, plan.oldGrowth))
            {
                Write(growth, plan.newGrowth);
                parts.Add("단계당 증가량 = " + string.Join(", ", plan.newGrowth.Select(Describe)));
            }
            else if (!Matches(growth, plan.newGrowth))
                parts.Add("단계당 증가량이 바뀌어 있어 그대로 둠");

            so.ApplyModifiedPropertiesWithoutUndo();
            if (parts.Count > 0) report.Add($"- {card.DisplayName}: " + string.Join(" / ", parts));
        }

        static string Describe(Growth g)
        {
            string what = g.target == CardGrowthTarget.Bonus ? "추가 피해" : g.target == CardGrowthTarget.Count ? "횟수" : "수치";
            string when = g.first > 0 ? $" (+{g.first}부터 {g.every}단계마다)" : g.every > 1 ? $" ({g.every}단계마다)" : "";
            return $"효과 {g.effect} {what} +{g.amount}{when}";
        }

        static bool Matches(SerializedProperty list, Growth[] rows)
        {
            if (list.arraySize != rows.Length) return false;
            for (int i = 0; i < rows.Length; i++)
            {
                var p = list.GetArrayElementAtIndex(i);
                if (p.FindPropertyRelative("effectIndex").intValue != rows[i].effect ||
                    p.FindPropertyRelative("target").enumValueIndex != (int)rows[i].target ||
                    p.FindPropertyRelative("amount").intValue != rows[i].amount ||
                    p.FindPropertyRelative("everyLevels").intValue != rows[i].every ||
                    p.FindPropertyRelative("firstLevel").intValue != rows[i].first) return false;
            }
            return true;
        }

        static void Write(SerializedProperty list, Growth[] rows)
        {
            list.arraySize = rows.Length;
            for (int i = 0; i < rows.Length; i++)
            {
                var p = list.GetArrayElementAtIndex(i);
                p.FindPropertyRelative("effectIndex").intValue = rows[i].effect;
                p.FindPropertyRelative("target").enumValueIndex = (int)rows[i].target;
                p.FindPropertyRelative("amount").intValue = rows[i].amount;
                p.FindPropertyRelative("everyLevels").intValue = rows[i].every;
                p.FindPropertyRelative("firstLevel").intValue = rows[i].first;
            }
        }

        // ── 강화 비용 ─────────────────────────
        static void MaxHealth()
        {
            var up = AssetDatabase.LoadAssetAtPath<ShopUpgradeData>(MaxHealthPath);
            if (up == null) { report.Add("- Upgrade_MaxHealth 없음"); return; }
            var so = new SerializedObject(up);
            var parts = new List<string>();
            var scales = so.FindProperty("materialCost");
            if (scales.intValue == 3) { scales.intValue = 0; parts.Add("비늘 3 → 0 (골드만)"); }
            var growth = so.FindProperty("increaseGrowth");
            if (growth.intValue == 10) { growth.intValue = 0; parts.Add("가격 40에서 단계마다 +30 (40, 70, 100, 130 …)"); }
            so.ApplyModifiedPropertiesWithoutUndo();
            if (parts.Count > 0) report.Add("- 체력 증가: " + string.Join(", ", parts));
        }

        static void CostRules()
        {
            var rules = AssetDatabase.LoadAssetAtPath<UpgradeCostRules>(CostRulesPath);
            if (rules == null) { report.Add("- UpgradeCostRules 없음 (v4 2차 4단계를 먼저 설치)"); return; }
            var so = new SerializedObject(rules);
            var start = so.FindProperty("cardScaleStart");
            if (start.intValue == 3)
            {
                start.intValue = 1;
                so.FindProperty("cardScaleEveryLevels").intValue = 2;
                so.ApplyModifiedPropertiesWithoutUndo();
                report.Add("- 카드 강화 비늘: 고정 3 → +1·+2는 1개, 2단계마다 1개씩 (1, 1, 2, 2, 3, 3 …)");
            }
        }

        static void CardRemoverPrice()
        {
            var remover = Object.FindAnyObjectByType<CardRemover>(FindObjectsInactive.Include);
            if (remover == null) { report.Add("- CardRemover를 못 찾음 (Forest Scene을 열고 실행)"); return; }
            var so = new SerializedObject(remover);
            var basePrice = so.FindProperty("basePrice");
            var step = so.FindProperty("priceStep");
            if (basePrice.intValue == 50 && step.intValue == 25)
            {
                basePrice.intValue = 20;
                step.intValue = 0;
                so.ApplyModifiedPropertiesWithoutUndo();
                report.Add("- 카드 제거: 50 G (+25씩) → 항상 20 G");
            }
            var deckList = Object.FindAnyObjectByType<ShopDeckListUI>(FindObjectsInactive.Include);
            if (deckList != null)
            {
                var dso = new SerializedObject(deckList);
                var summary = dso.FindProperty("summaryFormat");
                if (summary.stringValue == OldRemoveSummary)
                {
                    summary.stringValue = NewRemoveSummary;
                    dso.ApplyModifiedPropertiesWithoutUndo();
                    report.Add("- 덱 탭 안내: \"+25\" 고정 글자 → 오르는 가격 자리 {3} (오르지 않으면 \"(최소 N장)\"만)");
                }
            }
        }

        // ── 손패 카드 "에너지 N 필요" ─────────
        static void CardViewEnergyTooltip()
        {
            var root = PrefabUtility.LoadPrefabContents(CardViewPath);
            if (root == null) { report.Add("- CardView Prefab 없음"); return; }
            try
            {
                if (root.GetComponent<CardEnergyTooltipSource>() != null) return;
                var source = root.AddComponent<CardEnergyTooltipSource>();
                var trigger = root.GetComponent<TooltipTrigger>();
                if (trigger == null) trigger = root.AddComponent<TooltipTrigger>();
                var so = new SerializedObject(trigger);
                if (so.FindProperty("source").objectReferenceValue == null)
                {
                    so.FindProperty("source").objectReferenceValue = source;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                var sso = new SerializedObject(source);
                sso.FindProperty("card").objectReferenceValue = root.GetComponent<CardView>();
                sso.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, CardViewPath);
                report.Add("- CardView Prefab: CardEnergyTooltipSource + TooltipTrigger (에너지가 모자란 카드에 마우스를 올리면 \"에너지 N 필요\")");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ── 공통 ─────────────────────────────
        static bool SetFloat(SerializedProperty p, float oldValue, float newValue)
        {
            if (p == null || !Mathf.Approximately(p.floatValue, oldValue)) return false;
            p.floatValue = newValue;
            return true;
        }

        static bool SetFloats(SerializedProperty p, float[] oldValues, float[] newValues)
        {
            if (p == null || !p.isArray || p.arraySize != oldValues.Length) return false;
            for (int i = 0; i < oldValues.Length; i++)
                if (!Mathf.Approximately(p.GetArrayElementAtIndex(i).floatValue, oldValues[i])) return false;
            p.arraySize = newValues.Length;
            for (int i = 0; i < newValues.Length; i++) p.GetArrayElementAtIndex(i).floatValue = newValues[i];
            return true;
        }
    }
}
