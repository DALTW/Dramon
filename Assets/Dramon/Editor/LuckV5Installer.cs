using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Dramon.EditorTools
{
    /// <summary>
    /// v5 3단계: 행운 강화 (에셋과 지금 열린 Forest Scene).
    /// - Settings/Shop/LuckRules: 행운 1단계마다 희귀 +2%p · 고급 +5%p, 2단계마다 비늘 최대 개수 +1 (드래곤 드랍표는 그대로)
    /// - Settings/Shop/Upgrades/Upgrade_Luck: 골드만, 최대 5단계 (50 · 80 · 120 · 170 · 230) → ShopCatalog 강화 목록 (에너지 강화 아래)
    /// - Managers/SwordHunt/LootRoller: PlayerUpgrades·LuckRules 연결 (일반·기습·보스 결투 드랍 모두 같은 곳에서 굴림)
    /// - 상점 능력 강화 탭: LuckRules 연결 (지금 드랍 확률 "비늘 80% 1~3개 · 고급 40% · 희귀 10%" 표시)
    /// 이미 있으면 다시 만들지 않고, 사용자가 바꾼 연결·값은 덮어쓰지 않는다.
    /// </summary>
    public static class LuckV5Installer
    {
        const string LuckRulesPath = DramonAssetBuilder.SettingsFolder + "/Shop/LuckRules.asset";
        const string UpgradesFolder = DramonAssetBuilder.SettingsFolder + "/Shop/Upgrades";
        const string LuckPath = UpgradesFolder + "/Upgrade_Luck.asset";
        const string MaxEnergyPath = UpgradesFolder + "/Upgrade_MaxEnergy.asset";
        const string MaxHealthPath = UpgradesFolder + "/Upgrade_MaxHealth.asset";
        const string CatalogPath = DramonAssetBuilder.SettingsFolder + "/Shop/ShopCatalog.asset";
        const string DisplaySpeciesPath = DramonAssetBuilder.SettingsFolder + "/Dragons/Dragon01_Ember.asset";
        const string LuckIconArt = "Items/Shop/Shop_AttackPower"; // 임시 (행운 아이콘)

        static readonly int[] Prices = { 50, 80, 120, 170, 230 };
        static readonly List<string> report = new List<string>();

        [MenuItem("Dramon/기능 설치 - v5 3단계 (행운 강화)")]
        public static void InstallFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Dramon", "Play 모드를 끈 뒤 실행해 주세요.", "확인");
                return;
            }
            var roller = Object.FindAnyObjectByType<LootRoller>(FindObjectsInactive.Include);
            if (roller == null) { Debug.LogError("[Dramon] LootRoller(Managers/SwordHunt)가 없어요. Forest Scene을 열고 실행해 주세요."); return; }
            report.Clear();

            var rules = Rules();
            var luck = LuckUpgrade();
            AddToCatalog(luck);
            LinkIfEmpty(roller, "upgrades", Object.FindAnyObjectByType<PlayerUpgrades>(FindObjectsInactive.Include),
                "LootRoller → PlayerUpgrades (행운 단계)");
            LinkIfEmpty(roller, "luckRules", rules, "LootRoller → LuckRules (드랍을 굴릴 때 행운 보너스)");
            LinkIfEmpty(Object.FindAnyObjectByType<ShopUpgradeListUI>(FindObjectsInactive.Include), "luckRules", rules,
                "능력 강화 탭 → LuckRules (지금·다음 단계 드랍 확률 표시)");

            AssetDatabase.SaveAssets();
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            if (report.Count == 0) report.Add("- 바꿀 것 없음 (이미 설치됐거나 직접 바꾼 값)");
            Debug.Log("[Dramon] v5 3단계 (행운 강화) 설치 완료\n" + string.Join("\n", report));
        }

        static LuckRules Rules()
        {
            var rules = AssetDatabase.LoadAssetAtPath<LuckRules>(LuckRulesPath);
            if (rules != null) return rules;
            rules = ScriptableObject.CreateInstance<LuckRules>();
            AssetDatabase.CreateAsset(rules, LuckRulesPath);
            var so = new SerializedObject(rules);
            so.FindProperty("displaySpecies").objectReferenceValue = AssetDatabase.LoadAssetAtPath<DragonSpecies>(DisplaySpeciesPath);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rules);
            report.Add("- 만듦: " + LuckRulesPath + " (1단계마다 희귀 +2%p · 고급 +5%p, 2단계마다 비늘 최대 +1, 상점 표시는 불씨 드래곤 드랍표 기준)");
            return rules;
        }

        static ShopUpgradeData LuckUpgrade()
        {
            var existing = AssetDatabase.LoadAssetAtPath<ShopUpgradeData>(LuckPath);
            if (existing != null) return existing;
            var up = ScriptableObject.CreateInstance<ShopUpgradeData>();
            AssetDatabase.CreateAsset(up, LuckPath);
            var so = new SerializedObject(up);
            so.FindProperty("displayName").stringValue = "행운";
            so.FindProperty("icon").objectReferenceValue = DramonAssetBuilder.LoadSprite(LuckIconArt);
            so.FindProperty("description").stringValue = "드래곤을 이기면 좋은 재료가 더 잘 나와요.";
            so.FindProperty("stat").enumValueIndex = (int)UpgradeStat.Luck;
            so.FindProperty("amountPerLevel").intValue = 1;
            so.FindProperty("maxLevel").intValue = 5;
            so.FindProperty("unlimitedLevels").boolValue = false;
            so.FindProperty("materialCost").intValue = 0;
            so.FindProperty("materialCostPerLevel").intValue = 0;
            so.FindProperty("tokenCost").intValue = 0;
            so.FindProperty("useGrowthRule").boolValue = false;
            var prices = so.FindProperty("pricesPerLevel");
            prices.arraySize = Prices.Length;
            for (int i = 0; i < Prices.Length; i++) prices.GetArrayElementAtIndex(i).intValue = Prices[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(up);
            report.Add("- 만듦: " + LuckPath + " (행운: 골드만, 최대 5단계 50 · 80 · 120 · 170 · 230, 아이콘 임시 Shop_AttackPower)");
            return up;
        }

        static void AddToCatalog(ShopUpgradeData luck)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ShopCatalog>(CatalogPath);
            if (catalog == null || luck == null) { report.Add("- ShopCatalog 없음 (행운을 목록에 넣지 못함)"); return; }
            var so = new SerializedObject(catalog);
            var ups = so.FindProperty("upgrades");
            int after = -1;
            for (int i = 0; i < ups.arraySize; i++)
            {
                var u = ups.GetArrayElementAtIndex(i).objectReferenceValue;
                if (u == luck) return;
                string path = u != null ? AssetDatabase.GetAssetPath(u) : "";
                if (path == MaxEnergyPath || (path == MaxHealthPath && after < 0)) after = i;
            }
            int at = after >= 0 ? after + 1 : ups.arraySize;
            ups.InsertArrayElementAtIndex(at);
            ups.GetArrayElementAtIndex(at).objectReferenceValue = luck;
            so.ApplyModifiedPropertiesWithoutUndo();
            report.Add("- ShopCatalog 능력 강화 목록: 에너지 강화 아래에 행운 추가");
        }

        static void LinkIfEmpty(Object target, string property, Object value, string label)
        {
            if (target == null || value == null) return;
            var so = new SerializedObject(target);
            var p = so.FindProperty(property);
            if (p == null) { Debug.LogError($"[Dramon] {target.GetType().Name}에 '{property}' 항목이 없어요."); return; }
            if (p.objectReferenceValue != null) return;
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            report.Add("- 연결: " + label);
        }
    }
}
