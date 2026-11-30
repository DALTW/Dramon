using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Dramon.EditorTools
{
    /// <summary>
    /// v5.1 1단계: 드래곤 슬레이어 조정 (카드 에셋만, Scene은 바꾸지 않음).
    /// - 코스트 4 → 3, 강화해도 3 그대로: 이 카드만 강화 방식 "+1 강화하면 코스트 −1"(CostDownFirst) → "+1부터 수치"(GrowFromFirst)
    ///   (다른 상점 카드는 v5 그대로 CostDownFirst)
    /// - 피해 20, 산미가 있으면 +10 그대로, +1부터 단계마다 피해 +1
    /// - "에너지 N 필요" 설명 창: 이 카드만 끔 (흐리게 표시는 그대로)
    /// v5 값 그대로일 때만 바꾸고, 사용자가 바꾼 값은 덮어쓰지 않는다.
    /// </summary>
    public static class DragonSlayerV51Installer
    {
        const string CardPath = DramonAssetBuilder.SettingsFolder + "/Cards/Card_DragonSlayer.asset";

        [MenuItem("Dramon/기능 설치 - v5.1 1단계 (드래곤 슬레이어)")]
        public static void InstallFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Dramon", "Play 모드를 끈 뒤 실행해 주세요.", "확인");
                return;
            }
            var card = AssetDatabase.LoadAssetAtPath<CardData>(CardPath);
            if (card == null) { Debug.LogError("[Dramon] " + CardPath + " 가 없어요."); return; }

            var report = new List<string>();
            var so = new SerializedObject(card);

            var cost = so.FindProperty("cost");
            if (cost.intValue == 4) { cost.intValue = 3; report.Add("- 코스트 4 → 3"); }

            var style = so.FindProperty("upgradeStyle");
            if (style.enumValueIndex == (int)CardUpgradeStyle.CostDownFirst)
            {
                style.enumValueIndex = (int)CardUpgradeStyle.GrowFromFirst;
                report.Add("- 강화 방식: +1 강화하면 코스트 −1 → +1부터 수치 (강화해도 코스트 3 그대로, 이 카드만)");
            }

            // 피해 20 · 산미 추가 +10 · 설명은 v5 그대로라 바꾸지 않고 확인만
            var effects = so.FindProperty("effects");
            if (effects.arraySize >= 2)
                report.Add($"- 확인: 피해 {effects.GetArrayElementAtIndex(0).FindPropertyRelative("value").intValue}, " +
                    $"산미가 있으면 +{effects.GetArrayElementAtIndex(1).FindPropertyRelative("value").intValue} (그대로)");

            // 강화: 효과 0번(피해) 단계마다 +1 — 없으면 넣음
            var growth = so.FindProperty("levelGrowth");
            bool hasDamageGrowth = false;
            for (int i = 0; i < growth.arraySize; i++)
                if (growth.GetArrayElementAtIndex(i).FindPropertyRelative("effectIndex").intValue == 0) hasDamageGrowth = true;
            if (!hasDamageGrowth)
            {
                growth.arraySize++;
                var g = growth.GetArrayElementAtIndex(growth.arraySize - 1);
                g.FindPropertyRelative("effectIndex").intValue = 0;
                g.FindPropertyRelative("target").enumValueIndex = (int)CardGrowthTarget.Value;
                g.FindPropertyRelative("amount").intValue = 1;
                g.FindPropertyRelative("everyLevels").intValue = 1;
                g.FindPropertyRelative("firstLevel").intValue = 0;
                report.Add("- 강화: 단계마다 피해 +1 추가");
            }

            var tip = so.FindProperty("showEnergyShortTooltip");
            if (tip.boolValue) { tip.boolValue = false; report.Add("- \"에너지 N 필요\" 설명 창: 이 카드만 끔 (흐리게 표시는 그대로)"); }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(card);
            AssetDatabase.SaveAssets();
            if (report.Count == 0) report.Add("- 바꿀 것 없음 (이미 설치됐거나 직접 바꾼 값)");
            Debug.Log("[Dramon] v5.1 1단계 (드래곤 슬레이어) 설치 완료\n" + string.Join("\n", report));
        }
    }
}
