using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static Dramon.EditorTools.DramonEditorUtil;

namespace Dramon.EditorTools
{
    /// <summary>
    /// v5 2단계: 최대 에너지 3 고정 + 클리어 증표 + 에너지 강화 (에셋과 지금 열린 Forest Scene).
    /// - StageRules: "스테이지별 에너지 증가 사용" 끔 (예전 값 baseEnergy·fastEnergyUntilStage·stagesPerExtraEnergy는 그대로 보관)
    /// - Settings/Shop/Upgrades/Upgrade_MaxEnergy: 에너지 강화 (최대 3단계 = 에너지 6, 증표 1 + 희귀 재료 1·2·3, 골드 없음) → ShopCatalog 강화 목록
    /// - Managers/ClearTokenWallet (클리어 증표 보관), Managers/Stage/ClearTokenReward (클리어마다 +1)
    /// - HUD Canvas/TopBar/TokenPanel (재료 칸 옆 "증표 N", 마우스를 올리면 설명), 상점 창 위쪽 TokenTotal ("보유 증표 N")
    /// - ShopUpgradeRow Prefab: 사용될 재료 미리보기 칸 너비 192 → 320
    /// - 상점 탭 이름 "체력 증가" → "능력 강화" (체력·에너지 강화가 함께 있어서. 직접 바꾼 이름은 그대로)
    /// 이미 있으면 다시 만들지 않고, 사용자가 바꾼 연결·값은 덮어쓰지 않는다.
    /// </summary>
    public static class EnergyV5Installer
    {
        const string StageRulesPath = DramonAssetBuilder.SettingsFolder + "/Stage/StageRules.asset";
        const string UpgradesFolder = DramonAssetBuilder.SettingsFolder + "/Shop/Upgrades";
        const string MaxEnergyPath = UpgradesFolder + "/Upgrade_MaxEnergy.asset";
        const string MaxHealthPath = UpgradesFolder + "/Upgrade_MaxHealth.asset";
        const string CatalogPath = DramonAssetBuilder.SettingsFolder + "/Shop/ShopCatalog.asset";
        const string UpgradeRowPath = DramonAssetBuilder.PrefabFolder + "/UI/Shop/ShopUpgradeRow.prefab";
        const string EnergyIconArt = "Battle/Cards/Icons/Icon_LemonEnergy"; // 임시 (에너지 강화 아이콘)
        const string TokenIconArt = "Items/Shop/Shop_SwordTraining";        // 임시 (클리어 증표 아이콘)

        const string TokenTooltipTitle = "클리어 증표";
        const string TokenTooltipBody = "스테이지를 클리어할 때마다 1개 받아요.\n상점 능력 강화 탭의 에너지 강화에만 쓰고, 팔 수 없어요.";

        static readonly List<string> report = new List<string>();

        [MenuItem("Dramon/기능 설치 - v5 2단계 (에너지 3 고정·클리어 증표·에너지 강화)")]
        public static void InstallFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Dramon", "Play 모드를 끈 뒤 실행해 주세요.", "확인");
                return;
            }
            var managers = GameObject.Find("Managers");
            if (managers == null) { Debug.LogError("[Dramon] Managers가 없어요. Forest Scene을 열고 실행해 주세요."); return; }
            report.Clear();

            StageEnergy();
            var energyUpgrade = EnergyUpgradeAsset();
            AddToCatalog(energyUpgrade);
            WiderRowPreview();

            var wallet = TokenWallet(managers);
            var reward = TokenReward(managers, wallet);
            Links(wallet, reward);
            HudTokenPanel(wallet);
            ShopTokenTotal(wallet);
            UpgradeTabName();

            AssetDatabase.SaveAssets();
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            if (report.Count == 0) report.Add("- 바꿀 것 없음 (이미 설치됐거나 직접 바꾼 값)");
            Debug.Log("[Dramon] v5 2단계 (에너지 3 고정·클리어 증표·에너지 강화) 설치 완료\n" + string.Join("\n", report));
        }

        // ── 최대 에너지 3 고정 ────────────────
        static void StageEnergy()
        {
            var rules = AssetDatabase.LoadAssetAtPath<StageRules>(StageRulesPath);
            if (rules == null) { report.Add("- StageRules 없음"); return; }
            var so = new SerializedObject(rules);
            // 새 칸이라 기본값이 꺼짐. 켜져 있으면 사용자가 켠 것이니 그대로 둬요
            bool on = so.FindProperty("useStageEnergyIncrease").boolValue;
            int baseEnergy = so.FindProperty("baseEnergy").intValue;
            report.Add(on
                ? "- StageRules: 스테이지별 에너지 증가가 켜져 있어 그대로 둠"
                : $"- StageRules: 스테이지별 에너지 증가 끔 → 기본 최대 에너지 {baseEnergy} 고정 (예전 증가 값은 그대로 보관)");
            var overrides = so.FindProperty("overrides");
            var used = new List<string>();
            for (int i = 0; i < overrides.arraySize; i++)
            {
                var o = overrides.GetArrayElementAtIndex(i);
                int e = o.FindPropertyRelative("maxEnergy").intValue;
                if (e > 0) used.Add($"{o.FindPropertyRelative("stage").intValue}스테이지 {e}");
            }
            report.Add(used.Count == 0
                ? "- 스테이지 덮어쓰기 maxEnergy: 모두 0 (충돌 없음. 에너지 증가를 끄면 덮어쓰기 maxEnergy도 쓰지 않아요)"
                : "- 스테이지 덮어쓰기 maxEnergy (에너지 증가를 끈 동안은 쓰지 않음): " + string.Join(", ", used));
        }

        // ── 에너지 강화 에셋 ──────────────────
        static ShopUpgradeData EnergyUpgradeAsset()
        {
            var existing = AssetDatabase.LoadAssetAtPath<ShopUpgradeData>(MaxEnergyPath);
            if (existing != null) return existing;
            var up = ScriptableObject.CreateInstance<ShopUpgradeData>();
            AssetDatabase.CreateAsset(up, MaxEnergyPath);
            var so = new SerializedObject(up);
            so.FindProperty("displayName").stringValue = "에너지 강화";
            so.FindProperty("icon").objectReferenceValue = DramonAssetBuilder.LoadSprite(EnergyIconArt);
            so.FindProperty("description").stringValue = "결투의 최대 에너지가 1 늘어나요. (최대 6)";
            so.FindProperty("stat").enumValueIndex = (int)UpgradeStat.MaxEnergy;
            so.FindProperty("amountPerLevel").intValue = 1;
            so.FindProperty("maxLevel").intValue = 3;
            so.FindProperty("unlimitedLevels").boolValue = false;
            so.FindProperty("materialRarity").enumValueIndex = (int)MaterialRarity.Rare;
            so.FindProperty("materialCost").intValue = 1;          // v5.1: 희귀 1 · 2 · 3
            so.FindProperty("materialCostPerLevel").intValue = 1;
            so.FindProperty("tokenCost").intValue = 1;
            so.FindProperty("useGrowthRule").boolValue = false;
            var prices = so.FindProperty("pricesPerLevel");
            prices.arraySize = 1;
            prices.GetArrayElementAtIndex(0).intValue = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(up);
            report.Add("- 만듦: " + MaxEnergyPath + " (에너지 강화: 최대 3단계 = 에너지 3 → 6, 단계마다 증표 1 + 희귀 재료 1 · 2 · 3, 골드 0, 아이콘 임시 Icon_LemonEnergy)");
            return up;
        }

        static void AddToCatalog(ShopUpgradeData energy)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ShopCatalog>(CatalogPath);
            if (catalog == null || energy == null) { report.Add("- ShopCatalog 없음 (에너지 강화를 목록에 넣지 못함)"); return; }
            var so = new SerializedObject(catalog);
            var ups = so.FindProperty("upgrades");
            int healthIndex = -1;
            for (int i = 0; i < ups.arraySize; i++)
            {
                var u = ups.GetArrayElementAtIndex(i).objectReferenceValue;
                if (u == energy) return;
                if (u != null && AssetDatabase.GetAssetPath(u) == MaxHealthPath) healthIndex = i;
            }
            int at = healthIndex >= 0 ? healthIndex + 1 : ups.arraySize;
            ups.InsertArrayElementAtIndex(at);
            ups.GetArrayElementAtIndex(at).objectReferenceValue = energy;
            so.ApplyModifiedPropertiesWithoutUndo();
            report.Add("- ShopCatalog 능력 강화 목록: 체력 증가 아래에 에너지 강화 추가");
        }

        /// <summary>능력 강화 줄의 "사용될 희귀 재료: …"는 재료 이름이 길어서 칸을 왼쪽으로 넓힘 (처음 크기 그대로일 때만)</summary>
        static void WiderRowPreview()
        {
            var root = PrefabUtility.LoadPrefabContents(UpgradeRowPath);
            if (root == null) { report.Add("- ShopUpgradeRow Prefab 없음"); return; }
            try
            {
                var t = root.transform.Find("ScalePreview") as RectTransform;
                if (t == null || t.sizeDelta != new Vector2(192, 14) || t.anchoredPosition != new Vector2(-4, -24)) return;
                t.sizeDelta = new Vector2(320, 14);
                PrefabUtility.SaveAsPrefabAsset(root, UpgradeRowPath);
                report.Add("- ShopUpgradeRow Prefab: ScalePreview 너비 192 → 320 (희귀 재료 이름이 길어서, 오른쪽 맞춤 그대로)");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ── 클리어 증표 (Managers) ────────────
        static ClearTokenWallet TokenWallet(GameObject managers)
        {
            var wallet = Object.FindAnyObjectByType<ClearTokenWallet>(FindObjectsInactive.Include);
            if (wallet == null)
            {
                var go = NewChild(managers, "ClearTokenWallet");
                var inventory = managers.transform.Find("PlayerInventory");
                if (inventory != null) go.transform.SetSiblingIndex(inventory.GetSiblingIndex() + 1);
                wallet = go.AddComponent<ClearTokenWallet>();
                report.Add("- 만듦: Managers/ClearTokenWallet (클리어 증표 보관, 시작 0개, 다시 시작하면 0개로)");
            }
            LinkIfEmpty(wallet, "phaseController", Object.FindAnyObjectByType<GamePhaseController>(FindObjectsInactive.Include));
            return wallet;
        }

        static ClearTokenReward TokenReward(GameObject managers, ClearTokenWallet wallet)
        {
            var reward = Object.FindAnyObjectByType<ClearTokenReward>(FindObjectsInactive.Include);
            var progress = Object.FindAnyObjectByType<StageProgress>(FindObjectsInactive.Include);
            if (reward == null)
            {
                var parent = progress != null ? progress.transform.parent.gameObject : managers;
                var go = NewChild(parent, "ClearTokenReward");
                if (progress != null) go.transform.SetSiblingIndex(progress.transform.GetSiblingIndex() + 1);
                reward = go.AddComponent<ClearTokenReward>();
                report.Add($"- 만듦: {(progress != null ? "Managers/Stage" : "Managers")}/ClearTokenReward (스테이지 클리어마다 증표 +1, 일반·무한 모드 모두)");
            }
            LinkIfEmpty(reward, "stageProgress", progress);
            LinkIfEmpty(reward, "tokens", wallet);
            return reward;
        }

        static void Links(ClearTokenWallet wallet, ClearTokenReward reward)
        {
            var purchaser = Object.FindAnyObjectByType<UpgradePurchaser>(FindObjectsInactive.Include);
            LinkIfEmpty(purchaser, "tokens", wallet, "UpgradePurchaser → ClearTokenWallet (에너지 강화에 증표 냄)");
            var upList = Object.FindAnyObjectByType<ShopUpgradeListUI>(FindObjectsInactive.Include);
            LinkIfEmpty(upList, "battle", Object.FindAnyObjectByType<CardBattleController>(FindObjectsInactive.Include),
                "능력 강화 탭 → CardBattleController (\"최대 에너지 3 → 4\" 표시)");
            var clear = Object.FindAnyObjectByType<StageClearUI>(FindObjectsInactive.Include);
            LinkIfEmpty(clear, "tokenReward", reward, "스테이지 클리어 창 → ClearTokenReward (\"클리어 증표 +1\")");
            LinkIfEmpty(clear, "playerUpgrades", Object.FindAnyObjectByType<PlayerUpgrades>(FindObjectsInactive.Include),
                "스테이지 클리어 창 → PlayerUpgrades (다음 스테이지 에너지에 에너지 강화 포함)");
        }

        // ── HUD: TopBar/TokenPanel ────────────
        static void HudTokenPanel(ClearTokenWallet wallet)
        {
            var materialUI = Object.FindAnyObjectByType<MaterialCountUI>(FindObjectsInactive.Include);
            if (materialUI == null) { report.Add("- HUD 재료 칸(TopBar/MaterialPanel)을 못 찾아서 증표 칸을 만들지 않았어요"); return; }
            var materialPanel = (RectTransform)materialUI.transform;
            var topBar = materialPanel.parent;
            var existing = topBar.Find("TokenPanel") as RectTransform;
            if (existing != null)
            {
                PackRight(topBar, materialPanel, existing);
                return;
            }

            var materialImage = materialPanel.GetComponent<Image>();
            var panel = NewWindow("TokenPanel", topBar);
            if (materialImage != null)
            {
                panel.sprite = materialImage.sprite;
                panel.type = materialImage.type;
                panel.pixelsPerUnitMultiplier = materialImage.pixelsPerUnitMultiplier;
                panel.color = materialImage.color;
            }
            panel.raycastTarget = true; // 마우스를 올리면 설명 창
            SetAnchored(panel.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), TokenPos, new Vector2(60, 28));
            panel.transform.SetSiblingIndex(materialPanel.GetSiblingIndex() + 1);
            PackRight(topBar, materialPanel, panel.rectTransform);

            var iconGO = NewUI("TEMP_TokenIcon", panel.transform);
            SetAnchored((RectTransform)iconGO.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(4, 0), new Vector2(14, 14));
            var icon = iconGO.AddComponent<Image>();
            icon.sprite = DramonAssetBuilder.LoadSprite(TokenIconArt);
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            var label = NewText("CountText", panel.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(38, 20),
                TextAnchor.MiddleLeft, 11, "증표 0");
            var materialLabel = materialPanel.Find("CountText") != null ? materialPanel.Find("CountText").GetComponent<Text>() : null;
            if (materialLabel != null)
            {
                label.font = materialLabel.font;
                label.fontSize = materialLabel.fontSize;
                label.fontStyle = materialLabel.fontStyle;
                label.color = materialLabel.color;
            }
            label.horizontalOverflow = HorizontalWrapMode.Overflow;

            var ui = panel.gameObject.AddComponent<ClearTokenCountUI>();
            SetRef(ui, "tokens", wallet);
            SetRef(ui, "label", label);

            var source = panel.gameObject.AddComponent<TextTooltipSource>();
            var sso = new SerializedObject(source);
            sso.FindProperty("title").stringValue = TokenTooltipTitle;
            sso.FindProperty("body").stringValue = TokenTooltipBody;
            sso.ApplyModifiedPropertiesWithoutUndo();
            var trigger = panel.gameObject.AddComponent<TooltipTrigger>();
            SetRef(trigger, "source", source);

            report.Add("- 만듦: HUD Canvas/TopBar/TokenPanel (재료 칸 오른쪽 \"증표 N\", 마우스를 올리면 설명 창. 아이콘 임시 TEMP_TokenIcon = Shop_SwordTraining)");
        }

        // 위쪽 막대 오른쪽: [재료] [증표] [상점] 을 4px 간격으로 오른쪽에 붙임 (오른쪽 여백 8).
        // 16:10 화면(캔버스 너비 576)에서도 가운데 단계 이름 칸(끝 344)과 겹치지 않게: 재료 칸 왼쪽 끝 360.
        static readonly Vector2 ShopPos = new Vector2(-8, 0);
        static readonly Vector2 TokenPos = new Vector2(-76, 0);
        static readonly Vector2 MaterialPos = new Vector2(-140, 0);

        /// <summary>처음 자리(또는 v5 2단계 첫 배치)일 때만 옮김. 직접 옮긴 칸은 그대로</summary>
        static void PackRight(Transform topBar, RectTransform materialPanel, RectTransform tokenPanel)
        {
            var moved = new List<string>();
            var shop = topBar.Find("ShopButton") as RectTransform;
            if (shop != null && shop.anchoredPosition == new Vector2(-52, 0))
            {
                shop.anchoredPosition = ShopPos;
                if (PrefabUtility.IsPartOfPrefabInstance(shop)) PrefabUtility.RecordPrefabInstancePropertyModifications(shop);
                moved.Add("ShopButton x -52 → -8");
            }
            if (tokenPanel.anchoredPosition == new Vector2(-120, 0))
            {
                tokenPanel.anchoredPosition = TokenPos;
                moved.Add("TokenPanel x -120 → -76");
            }
            var m = materialPanel.anchoredPosition;
            if (m == new Vector2(-152, 0) || m == new Vector2(-180, 0) || m == new Vector2(-184, 0))
            {
                materialPanel.anchoredPosition = MaterialPos;
                moved.Add($"MaterialPanel x {m.x} → {MaterialPos.x}");
            }
            if (moved.Count > 0)
                report.Add("- 위쪽 막대 오른쪽 [재료][증표][상점] 4px 간격으로 붙임 (16:10 화면에서 단계 이름 칸과 겹치지 않게): " + string.Join(", ", moved));
        }

        // ── 상점 창 위쪽: TokenTotal ──────────
        static void ShopTokenTotal(ClearTokenWallet wallet)
        {
            var money = Object.FindAnyObjectByType<ShopMoneyUI>(FindObjectsInactive.Include);
            if (money == null) { report.Add("- 상점 돈 표시(ShopMoneyUI)를 못 찾아서 보유 증표를 만들지 않았어요"); return; }
            var window = money.transform.parent;
            if (window.Find("TokenTotal") != null) return;
            var scaleTotal = window.Find("ScaleTotal");
            var text = NewText("TokenTotal", window, Vector2.one, Vector2.one, new Vector2(-332, -12), new Vector2(86, 22),
                TextAnchor.MiddleRight, 12, "보유 증표 0");
            var scaleText = scaleTotal != null ? scaleTotal.GetComponent<Text>() : null;
            if (scaleText != null)
            {
                text.font = scaleText.font;
                text.fontSize = scaleText.fontSize;
                text.fontStyle = scaleText.fontStyle;
                text.color = scaleText.color;
                text.transform.SetSiblingIndex(scaleTotal.GetSiblingIndex() + 1);
            }
            var ui = text.gameObject.AddComponent<ClearTokenCountUI>();
            SetRef(ui, "tokens", wallet);
            SetRef(ui, "label", text);
            var so = new SerializedObject(ui);
            so.FindProperty("format").stringValue = "보유 증표 {0}";
            so.ApplyModifiedPropertiesWithoutUndo();
            report.Add($"- 만듦: {window.parent.parent.name}/{window.parent.name}/{window.name}/TokenTotal (상점 창 위쪽, 보유 비늘 왼쪽 \"보유 증표 N\")");
        }

        // ── 상점 탭 이름 ──────────────────────
        static void UpgradeTabName()
        {
            var shop = Object.FindAnyObjectByType<ShopWindowUI>(FindObjectsInactive.Include);
            if (shop == null) return;
            foreach (var t in shop.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "UpgradeTab" || t.parent == null || t.parent.name != "Tabs") continue;
                var label = t.GetComponentInChildren<Text>(true);
                if (label == null || label.text != "체력 증가") return;
                label.text = "능력 강화";
                if (PrefabUtility.IsPartOfPrefabInstance(label)) PrefabUtility.RecordPrefabInstancePropertyModifications(label);
                report.Add("- 상점 탭 이름: 체력 증가 → 능력 강화 (체력 증가·에너지 강화가 함께 있어요)");
                return;
            }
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
