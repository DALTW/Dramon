using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static Dramon.EditorTools.DramonEditorUtil;

namespace Dramon.EditorTools
{
    /// <summary>
    /// v4 2차 4단계: 강화를 비늘 + 골드로, 단계 제한 없이.
    /// - Settings/Shop/UpgradeCostRules.asset (비늘 3개, 판매가 낮은 비늘부터, 카드 골드 단계당 +10)
    /// - 카드 15종: +1 골드(시작 금액) 바꿈, 단계당 증가량 넣기, 레몬 폭발 설명에 "+ 추가 피해" 줄
    /// - Upgrade_MaxHealth: 단계 제한 없음, 비늘 3, 가격 증가 규칙 40 / +30 / +10
    /// - Managers/Shop/UpgradeScalePicker, ShopWindow/Panel/Window/ScaleTotal ("보유 비늘 N")
    /// - Prefabs/UI/Shop/ShopCardUpgradeRow (ShopCardRow의 Variant, 버튼 위 "사용될 비늘" 줄), ShopUpgradeRow 배치 바꿈
    /// - CardView 이름 글자 Best Fit ("드래곤 슬레이어 +3"이 한 줄에 들어가게)
    /// 이미 있는 오브젝트는 다시 만들지 않고, 사용자가 바꾼 연결·값은 덮어쓰지 않는다.
    /// </summary>
    public static class UpgradeV4Part2Installer
    {
        const string RulesPath = DramonAssetBuilder.SettingsFolder + "/Shop/UpgradeCostRules.asset";
        const string CardsFolder = DramonAssetBuilder.SettingsFolder + "/Cards";
        const string MaxHealthPath = DramonAssetBuilder.SettingsFolder + "/Shop/Upgrades/Upgrade_MaxHealth.asset";
        const string CatalogPath = DramonAssetBuilder.SettingsFolder + "/Shop/ShopCatalog.asset";
        const string BattleRulesPath = DramonAssetBuilder.SettingsFolder + "/Battle/BattleRules.asset";
        const string ShopPrefabFolder = DramonAssetBuilder.PrefabFolder + "/UI/Shop";
        const string CardRowPath = ShopPrefabFolder + "/ShopCardRow.prefab";
        const string CardUpgradeRowPath = ShopPrefabFolder + "/ShopCardUpgradeRow.prefab";
        const string UpgradeRowPath = ShopPrefabFolder + "/ShopUpgradeRow.prefab";
        const string CardViewPath = DramonAssetBuilder.PrefabFolder + "/UI/Battle/CardView.prefab";

        const string LemonBurstOldDescription = "드래곤의 산미 × {0} 피해\n(산미 유지)";
        const string LemonBurstNewDescription = "드래곤의 산미 × {0} 피해\n{?0b}+ 추가 피해 {0b}\n(산미 유지)";

        /// <summary>카드 파일 이름, 지금 +1 골드(바꾸기 전), 새 +1 골드, 단계당 증가량 (효과 번호, 확인할 효과 종류, 양, 몇 단계마다, 항목)</summary>
        static readonly (string file, int oldGold, int newGold, int effect, CardEffectType type, int amount, int every, CardGrowthTarget target)[] Cards =
        {
            ("SwordSlash",    120, 90, 0, CardEffectType.Damage,           1, 1, CardGrowthTarget.Value),
            ("ShieldBlock",   110, 90, 0, CardEffectType.Block,            1, 1, CardGrowthTarget.Value),
            ("ThrownLemon",    50, 30, 0, CardEffectType.Damage,           1, 1, CardGrowthTarget.Value),
            ("DodgeRoll",      50, 30, 0, CardEffectType.Block,            1, 1, CardGrowthTarget.Value),
            ("LemonJuice",     60, 45, 1, CardEffectType.Sour,             1, 1, CardGrowthTarget.Value),
            ("DoubleSlash",    70, 60, 0, CardEffectType.MultiDamage,      1, 2, CardGrowthTarget.Value),
            ("IronShield",     70, 60, 0, CardEffectType.Block,            2, 1, CardGrowthTarget.Value),
            ("QuickRoll",      60, 45, 0, CardEffectType.Block,            1, 1, CardGrowthTarget.Value),
            ("HealingHerb",    60, 45, 0, CardEffectType.Heal,             2, 1, CardGrowthTarget.Value),
            ("CounterStance",  70, 60, 1, CardEffectType.Reflect,          1, 1, CardGrowthTarget.Value),
            ("LemonBurst",     90, 75, 0, CardEffectType.SourScaledDamage, 1, 1, CardGrowthTarget.Bonus),
            ("ZestAura",      100, 75, 0, CardEffectType.SourEachTurn,     1, 3, CardGrowthTarget.Value),
            ("DragonSlayer",  120, 90, 0, CardEffectType.Damage,           3, 1, CardGrowthTarget.Value),
            ("LemonBomb",      60, 45, 0, CardEffectType.Damage,           1, 1, CardGrowthTarget.Value),
            ("SmokeRoll",      70, 60, 2, CardEffectType.Block,            2, 1, CardGrowthTarget.Value),
        };

        static readonly List<string> report = new List<string>();

        [MenuItem("Dramon/기능 설치 - v4 2차 4단계 (강화: 비늘 + 골드, 단계 제한 없음)")]
        public static void InstallFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Dramon", "Play 모드를 끈 뒤 실행해 주세요.", "확인");
                return;
            }
            var upgrader = Object.FindAnyObjectByType<CardUpgrader>(FindObjectsInactive.Include);
            if (upgrader == null) { Debug.LogError("[Dramon] CardUpgrader(Managers/Shop)가 없어요. Forest Scene을 열고 실행해 주세요."); return; }
            report.Clear();

            var rules = Rules();
            CardValues();
            MaxHealthUpgrade();
            var cardRow = CardUpgradeRowVariant();
            UpgradeRowLayout();
            CardViewNameFit();

            var picker = ScalePicker(upgrader.transform.parent, rules);
            Links(upgrader, rules, picker, cardRow);
            ScaleTotal(picker);

            AssetDatabase.SaveAssets();
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            if (report.Count == 0) report.Add("- 바꿀 것 없음 (이미 반영됐거나 직접 바꾼 값)");
            Debug.Log("[Dramon] v4 2차 4단계 강화(비늘 + 골드, 단계 제한 없음) 설치 완료\n" + string.Join("\n", report));
        }

        // ── 규칙 에셋 ─────────────────────────
        static UpgradeCostRules Rules()
        {
            var rules = AssetDatabase.LoadAssetAtPath<UpgradeCostRules>(RulesPath);
            if (rules != null) return rules;
            rules = ScriptableObject.CreateInstance<UpgradeCostRules>();
            AssetDatabase.CreateAsset(rules, RulesPath);
            report.Add("- 만듦: " + RulesPath + " (일반 등급 비늘, 카드 강화 비늘 3, 판매가 낮은 비늘부터, 카드 골드 단계당 +10)");
            return rules;
        }

        // ── 카드 ─────────────────────────────
        static void CardValues()
        {
            foreach (var c in Cards)
            {
                var card = AssetDatabase.LoadAssetAtPath<CardData>($"{CardsFolder}/Card_{c.file}.asset");
                if (card == null) { report.Add($"- Card_{c.file} 없음 (건너뜀)"); continue; }
                var so = new SerializedObject(card);
                var price = so.FindProperty("upgradePrice");
                if (price.intValue == c.oldGold)
                {
                    price.intValue = c.newGold;
                    report.Add($"- {card.DisplayName}: +1 골드 {c.oldGold} → {c.newGold}");
                }
                else if (price.intValue != c.newGold)
                    report.Add($"- {card.DisplayName}: +1 골드가 {price.intValue}로 바뀌어 있어 그대로 둠 (문서 값 {c.newGold})");

                var growth = so.FindProperty("levelGrowth");
                if (growth.arraySize == 0)
                {
                    var effects = so.FindProperty("effects");
                    bool typeOk = c.effect < effects.arraySize &&
                                  effects.GetArrayElementAtIndex(c.effect).FindPropertyRelative("type").enumValueIndex == (int)c.type;
                    if (!typeOk) report.Add($"- {card.DisplayName}: 효과 {c.effect}번이 예상한 종류가 아니라 단계당 증가량을 넣지 않음");
                    else
                    {
                        growth.arraySize = 1;
                        var g = growth.GetArrayElementAtIndex(0);
                        g.FindPropertyRelative("effectIndex").intValue = c.effect;
                        g.FindPropertyRelative("target").enumValueIndex = (int)c.target;
                        g.FindPropertyRelative("amount").intValue = c.amount;
                        g.FindPropertyRelative("everyLevels").intValue = c.every;
                        string what = c.target == CardGrowthTarget.Bonus ? "추가 피해" : TypeName(c.type);
                        report.Add($"- {card.DisplayName}: 단계당 증가량 = 효과 {c.effect} {what} +{c.amount}" + (c.every > 1 ? $" ({c.every}단계마다)" : ""));
                    }
                }

                if (c.file == "LemonBurst")
                {
                    var desc = so.FindProperty("description");
                    if (desc.stringValue == LemonBurstOldDescription)
                    {
                        desc.stringValue = LemonBurstNewDescription;
                        report.Add("- 레몬 폭발 설명에 \"+ 추가 피해 N\" 줄 추가 (+2부터 보임, 공식 = 산미 × 배수 + 추가 피해)");
                    }
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static string TypeName(CardEffectType t)
        {
            switch (t)
            {
                case CardEffectType.Damage: return "피해";
                case CardEffectType.MultiDamage: return "한 번당 피해";
                case CardEffectType.Block: return "방어";
                case CardEffectType.Sour: return "산미";
                case CardEffectType.Heal: return "회복";
                case CardEffectType.Reflect: return "반사";
                case CardEffectType.SourEachTurn: return "매 턴 산미";
                default: return t.ToString();
            }
        }

        // ── 체력 증가 ─────────────────────────
        static void MaxHealthUpgrade()
        {
            var up = AssetDatabase.LoadAssetAtPath<ShopUpgradeData>(MaxHealthPath);
            if (up == null) { report.Add("- Upgrade_MaxHealth 없음 (체력 증가 규칙 건너뜀)"); return; }
            var so = new SerializedObject(up);
            var unlimited = so.FindProperty("unlimitedLevels");
            var rule = so.FindProperty("useGrowthRule");
            var scales = so.FindProperty("materialCost");
            // 처음 설치할 때만 (새 칸이 모두 기본값일 때). 그 뒤로 바꾼 값은 그대로 둬요
            if (unlimited.boolValue || rule.boolValue || scales.intValue != 0) return;
            unlimited.boolValue = true;
            rule.boolValue = true;
            so.FindProperty("firstPrice").intValue = 40;
            so.FindProperty("firstIncrease").intValue = 30;
            so.FindProperty("increaseGrowth").intValue = 10;
            scales.intValue = 3;
            so.ApplyModifiedPropertiesWithoutUndo();
            report.Add("- 체력 증가: 단계 제한 없음, 비늘 3, 가격 증가 규칙 켬 (40, 70, 110, 160, 220, 290, 370, 460, 560 …), 단계마다 최대 체력 +10 그대로");
        }

        // ── 카드 강화 줄 Prefab Variant ───────
        static ShopCardRow CardUpgradeRowVariant()
        {
            var existing = AssetDatabase.LoadAssetAtPath<ShopCardRow>(CardUpgradeRowPath);
            if (existing != null) return existing;
            var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CardRowPath);
            if (basePrefab == null) { report.Add("- ShopCardRow Prefab이 없어 카드 강화 줄을 만들지 않았어요"); return null; }

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            try
            {
                inst.name = "ShopCardUpgradeRow";
                ((RectTransform)inst.transform).sizeDelta = new Vector2(500, 64);
                var le = inst.GetComponent<LayoutElement>();
                if (le != null) { le.minHeight = 64; le.preferredHeight = 64; }

                var top = new Vector2(0, 1);
                Place(inst.transform, "Name", top, top, new Vector2(40, -4), new Vector2(128, 18));
                Place(inst.transform, "Cost", top, top, new Vector2(172, -4), new Vector2(74, 18));
                Place(inst.transform, "Info", top, top, new Vector2(248, -4), new Vector2(56, 18));
                Place(inst.transform, "Description", Vector2.zero, Vector2.zero, new Vector2(40, 4), new Vector2(260, 36));
                var price = Place(inst.transform, "Price", Vector2.one, Vector2.one, new Vector2(-4, -4), new Vector2(192, 18));
                FitText(price, 8);
                Place(inst.transform, "Reason", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-72, 4), new Vector2(124, 18));
                Place(inst.transform, "ActionButton", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-4, 4), new Vector2(64, 22));
                var preview = Preview(inst.transform);

                var so = new SerializedObject(inst.GetComponent<ShopCardRow>());
                so.FindProperty("previewLabel").objectReferenceValue = preview;
                so.ApplyModifiedPropertiesWithoutUndo();

                var saved = PrefabUtility.SaveAsPrefabAsset(inst, CardUpgradeRowPath);
                report.Add("- 만듦: " + CardUpgradeRowPath + " (ShopCardRow의 Variant, 500×64: 위쪽 오른편 비늘·골드, 버튼 위 \"사용될 비늘\" ScalePreview, 아래 설명 2~3줄)");
                return saved != null ? saved.GetComponent<ShopCardRow>() : null;
            }
            finally
            {
                Object.DestroyImmediate(inst);
            }
        }

        /// <summary>"사용될 비늘: …" 작은 글 (오른쪽 위 가격 바로 아래, 버튼 위)</summary>
        static Text Preview(Transform parent)
        {
            var text = NewText("ScalePreview", parent, Vector2.one, Vector2.one, new Vector2(-4, -24), new Vector2(192, 14),
                TextAnchor.MiddleRight, 9, "사용될 비늘: 불꽃 비늘 ×2, 이끼 비늘 ×1");
            text.supportRichText = true;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 7;
            text.resizeTextMaxSize = 9;
            return text;
        }

        static Text Place(Transform root, string child, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var t = root.Find(child);
            if (t == null) { report.Add($"- {root.name}에 {child}가 없어 배치를 건너뜀"); return null; }
            SetAnchored((RectTransform)t, anchor, pivot, pos, size);
            return t.GetComponent<Text>();
        }

        static void FitText(Text text, int min)
        {
            if (text == null) return;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = min;
            text.resizeTextMaxSize = text.fontSize;
        }

        // ── 능력 강화 줄 Prefab ───────────────
        static void UpgradeRowLayout()
        {
            var root = PrefabUtility.LoadPrefabContents(UpgradeRowPath);
            if (root == null) { report.Add("- ShopUpgradeRow Prefab이 없어요"); return; }
            try
            {
                bool changed = false;
                var rt = (RectTransform)root.transform;
                if (rt.sizeDelta == new Vector2(500, 46)) // 처음 배치일 때만 (직접 바꿨으면 그대로)
                {
                    rt.sizeDelta = new Vector2(500, 64);
                    var le = root.GetComponent<LayoutElement>();
                    if (le != null) { le.minHeight = 64; le.preferredHeight = 64; }
                    var top = new Vector2(0, 1);
                    Place(root.transform, "Name", top, top, new Vector2(48, -4), new Vector2(120, 18));
                    Place(root.transform, "Level", top, top, new Vector2(172, -4), new Vector2(120, 18));
                    Place(root.transform, "Effect", top, top, new Vector2(48, -23), new Vector2(250, 18));
                    Place(root.transform, "Description", Vector2.zero, Vector2.zero, new Vector2(48, 4), new Vector2(250, 18));
                    var price = Place(root.transform, "Price", Vector2.one, Vector2.one, new Vector2(-4, -4), new Vector2(192, 18));
                    FitText(price, 8);
                    Place(root.transform, "Reason", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-72, 4), new Vector2(124, 18));
                    Place(root.transform, "UpgradeButton", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-4, 4), new Vector2(64, 22));
                    var effect = root.transform.Find("Effect")?.GetComponent<Text>();
                    if (effect != null) effect.supportRichText = true;
                    changed = true;
                    report.Add("- ShopUpgradeRow 배치 바꿈 (500×64: 이름·단계 / 최대 체력 지금 → 다음 / 설명, 오른쪽 위 비늘·골드, 버튼 위 사용될 비늘)");
                }
                var row = root.GetComponent<ShopUpgradeRow>();
                var so = new SerializedObject(row);
                var p = so.FindProperty("previewLabel");
                if (p.objectReferenceValue == null)
                {
                    var t = root.transform.Find("ScalePreview");
                    var preview = t != null ? t.GetComponent<Text>() : Preview(root.transform);
                    p.objectReferenceValue = preview;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    changed = true;
                    report.Add("- ShopUpgradeRow에 ScalePreview (\"사용될 비늘: …\") 추가");
                }
                if (changed) PrefabUtility.SaveAsPrefabAsset(root, UpgradeRowPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ── 손패 카드 이름 ───────────────────
        static void CardViewNameFit()
        {
            var root = PrefabUtility.LoadPrefabContents(CardViewPath);
            if (root == null) return;
            try
            {
                var t = root.transform.Find("Name");
                var text = t != null ? t.GetComponent<Text>() : null;
                if (text == null || text.resizeTextForBestFit) return;
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 12;
                text.resizeTextMaxSize = text.fontSize;
                PrefabUtility.SaveAsPrefabAsset(root, CardViewPath);
                report.Add($"- CardView Prefab 이름 글자 Best Fit (최소 12 ~ 최대 {text.fontSize}, \"드래곤 슬레이어 +3\"처럼 길어지면 조금 작아짐)");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ── Managers/Shop/UpgradeScalePicker ──
        static UpgradeScalePicker ScalePicker(Transform shopManagers, UpgradeCostRules rules)
        {
            var picker = Object.FindAnyObjectByType<UpgradeScalePicker>(FindObjectsInactive.Include);
            if (picker == null)
            {
                var go = NewChild(shopManagers.gameObject, "UpgradeScalePicker");
                picker = go.AddComponent<UpgradeScalePicker>();
                report.Add($"- 만듦: {shopManagers.parent.name}/{shopManagers.name}/UpgradeScalePicker (강화에 낼 비늘 고르기·빼기, 보유 비늘 합계)");
            }
            LinkIfEmpty(picker, "inventory", Object.FindAnyObjectByType<PlayerInventory>(FindObjectsInactive.Include));
            LinkIfEmpty(picker, "rules", rules);
            LinkIfEmpty(picker, "catalog", AssetDatabase.LoadAssetAtPath<ShopCatalog>(CatalogPath));
            return picker;
        }

        static void Links(CardUpgrader upgrader, UpgradeCostRules rules, UpgradeScalePicker picker, ShopCardRow cardRow)
        {
            LinkIfEmpty(upgrader, "costRules", rules, "CardUpgrader → UpgradeCostRules");
            LinkIfEmpty(upgrader, "scalePicker", picker, "CardUpgrader → UpgradeScalePicker");
            var purchaser = Object.FindAnyObjectByType<UpgradePurchaser>(FindObjectsInactive.Include);
            if (purchaser != null) LinkIfEmpty(purchaser, "scalePicker", picker, "UpgradePurchaser → UpgradeScalePicker");

            var cardList = Object.FindAnyObjectByType<ShopCardUpgradeListUI>(FindObjectsInactive.Include);
            if (cardList != null)
            {
                LinkIfEmpty(cardList, "scalePicker", picker, "카드 강화 탭 → UpgradeScalePicker");
                // 줄 Prefab이 기본 ShopCardRow 그대로면 강화 줄 Variant로 바꿈 (직접 다른 Prefab을 넣었으면 그대로)
                var so = new SerializedObject(cardList);
                var p = so.FindProperty("rowPrefab");
                var baseRow = AssetDatabase.LoadAssetAtPath<ShopCardRow>(CardRowPath);
                if (cardRow != null && (p.objectReferenceValue == null || p.objectReferenceValue == baseRow))
                {
                    p.objectReferenceValue = cardRow;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    report.Add("- 카드 강화 탭 줄 Prefab: ShopCardRow → ShopCardUpgradeRow");
                }
            }
            var upList = Object.FindAnyObjectByType<ShopUpgradeListUI>(FindObjectsInactive.Include);
            if (upList != null)
            {
                LinkIfEmpty(upList, "scalePicker", picker, "능력 강화 탭 → UpgradeScalePicker");
                LinkIfEmpty(upList, "battleRules", AssetDatabase.LoadAssetAtPath<BattleRules>(BattleRulesPath), "능력 강화 탭 → BattleRules (최대 체력 표시)");
            }
            var sellList = Object.FindAnyObjectByType<ShopSellListUI>(FindObjectsInactive.Include);
            if (sellList != null) LinkIfEmpty(sellList, "scalePicker", picker, "재료 판매 탭 → UpgradeScalePicker (\"강화 재료\" 표시)");
        }

        /// <summary>ShopWindow/Panel/Window/ScaleTotal: 상점 창 위쪽, 돈 왼쪽 "보유 비늘 12"</summary>
        static void ScaleTotal(UpgradeScalePicker picker)
        {
            var money = Object.FindAnyObjectByType<ShopMoneyUI>(FindObjectsInactive.Include);
            if (money == null) { report.Add("- ShopMoneyUI(상점 돈 표시)를 못 찾아서 보유 비늘 합계를 만들지 않았어요"); return; }
            var window = money.transform.parent;
            var t = window.Find("ScaleTotal");
            if (t == null)
            {
                var text = NewText("ScaleTotal", window, Vector2.one, Vector2.one, new Vector2(-216, -12), new Vector2(110, 22),
                    TextAnchor.MiddleRight, 12, "보유 비늘 0");
                text.transform.SetSiblingIndex(money.transform.GetSiblingIndex() + 1);
                text.gameObject.AddComponent<ShopScaleTotalUI>();
                t = text.transform;
                report.Add($"- 만듦: {window.parent.parent.name}/{window.parent.name}/{window.name}/ScaleTotal (탭 위, 돈 왼쪽 \"보유 비늘 N\")");
            }
            else
            {
                // 처음 만든 자리(-200)는 돈 아이콘에 너무 붙어 있어 조금 왼쪽으로 (직접 옮겼으면 그대로)
                var rt = (RectTransform)t;
                if (rt.anchoredPosition == new Vector2(-200, -12))
                {
                    rt.anchoredPosition = new Vector2(-216, -12);
                    report.Add("- ScaleTotal 위치 x -200 → -216 (돈 아이콘과 간격)");
                }
            }
            var ui = t.GetComponent<ShopScaleTotalUI>();
            if (ui == null) ui = t.gameObject.AddComponent<ShopScaleTotalUI>();
            LinkIfEmpty(ui, "scalePicker", picker);
            LinkIfEmpty(ui, "label", t.GetComponent<Text>());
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
