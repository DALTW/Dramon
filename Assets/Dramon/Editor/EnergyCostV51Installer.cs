using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Dramon.EditorTools
{
    /// <summary>
    /// v5.1 3단계: 최대 에너지 강화 비용 (에셋만, Scene은 바꾸지 않음).
    /// Settings/Shop/Upgrades/Upgrade_MaxEnergy: 희귀 재료 2 · 4 · 6 → 1 · 2 · 3 (시작 1, 단계마다 +1), 클리어 증표 1씩·최대 6은 그대로.
    /// v5 값(2, +2) 그대로일 때만 바꾸고, 사용자가 바꾼 값은 덮어쓰지 않는다.
    /// </summary>
    public static class EnergyCostV51Installer
    {
        const string UpgradePath = DramonAssetBuilder.SettingsFolder + "/Shop/Upgrades/Upgrade_MaxEnergy.asset";

        [MenuItem("Dramon/기능 설치 - v5.1 3단계 (에너지 강화 비용)")]
        public static void InstallFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Dramon", "Play 모드를 끈 뒤 실행해 주세요.", "확인");
                return;
            }
            var up = AssetDatabase.LoadAssetAtPath<ShopUpgradeData>(UpgradePath);
            if (up == null) { Debug.LogError("[Dramon] " + UpgradePath + " 가 없어요. v5 2단계 설치를 먼저 해 주세요."); return; }

            var report = new List<string>();
            var so = new SerializedObject(up);
            var start = so.FindProperty("materialCost");
            var step = so.FindProperty("materialCostPerLevel");
            if (start.intValue == 2 && step.intValue == 2)
            {
                start.intValue = 1;
                step.intValue = 1;
                report.Add("- 희귀 재료: 2 · 4 · 6 → 1 · 2 · 3 (시작 1, 단계마다 +1)");
            }
            else if (start.intValue != 1 || step.intValue != 1)
                report.Add($"- 희귀 재료 값이 직접 바뀌어 있어 그대로 (시작 {start.intValue}, 단계마다 +{step.intValue})");
            report.Add($"- 확인: 클리어 증표 {so.FindProperty("tokenCost").intValue}개씩, 최대 {so.FindProperty("maxLevel").intValue}단계 (에너지 3 → {3 + so.FindProperty("maxLevel").intValue}), 재료 등급 {(MaterialRarity)so.FindProperty("materialRarity").enumValueIndex}");

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(up);
            AssetDatabase.SaveAssets();
            Debug.Log("[Dramon] v5.1 3단계 (에너지 강화 비용) 설치 완료\n" + string.Join("\n", report));
        }
    }
}
