using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static Dramon.EditorTools.DramonEditorUtil;

namespace Dramon.EditorTools
{
    /// <summary>
    /// v4 2차 2단계: 숨결 이펙트가 드래곤 입에서 검사 쪽으로 나가게.
    /// - DragonSpecies 10종: 숨결 입 위치 (공격 그림 2번에서 숨결이 나오는 입, 그림 안 비율)
    /// - DuelScreen/Panel/PlayerSide/BreathTarget: 숨결이 날아갈 검사 쪽 지점 (빈 오브젝트, Scene에서 옮겨서 맞춤)
    /// - BreathFX(BreathEffectView): 드래곤 그림·검사 지점·테스트용 드래곤 연결
    /// 이미 있는 오브젝트는 다시 만들지 않고, 사용자가 바꾼 값·연결은 덮어쓰지 않는다.
    /// </summary>
    public static class BreathV4Part2Installer
    {
        const string DragonsFolder = DramonAssetBuilder.SettingsFolder + "/Dragons";
        const string TargetName = "BreathTarget";

        // 공격 그림 2번(숨결을 뿜는 그림)에서 잰 입 위치 (그림 왼쪽 아래 0,0 / 오른쪽 위 1,1)
        static readonly (string asset, Vector2 mouth)[] Mouths =
        {
            ("Dragon01_Ember", new Vector2(0.29f, 0.48f)),
            ("Dragon02_Forest", new Vector2(0.16f, 0.47f)),
            ("Dragon03_Storm", new Vector2(0.31f, 0.52f)),
            ("Dragon04_Shadow", new Vector2(0.35f, 0.52f)),
            ("Dragon05_Gold", new Vector2(0.27f, 0.53f)),
            ("Dragon06_Frost", new Vector2(0.21f, 0.47f)),
            ("Dragon07_Toxic", new Vector2(0.23f, 0.49f)),
            ("Dragon08_Tide", new Vector2(0.27f, 0.49f)),
            ("Dragon09_Stone", new Vector2(0.30f, 0.44f)),
            ("Dragon10_Crystal", new Vector2(0.27f, 0.51f)),
        };

        // 검사 칸(PlayerSide) 안에서 숨결이 닿을 지점: 가운데, 가슴 높이
        static readonly Vector2 TargetAnchor = new Vector2(0.5f, 0.45f);

        static readonly List<string> report = new List<string>();

        [MenuItem("Dramon/기능 설치 - v4 2차 2단계 (숨결 이펙트: 드래곤 입 → 검사)")]
        public static void InstallFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Dramon", "Play 모드를 끈 뒤 실행해 주세요.", "확인");
                return;
            }
            report.Clear();
            MouthPoints();
            SceneLinks();
            AssetDatabase.SaveAssets();
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            if (report.Count == 0) report.Add("- 바꿀 것 없음 (이미 반영됐거나 직접 바꾼 값)");
            Debug.Log("[Dramon] v4 2차 2단계 숨결 이펙트 설치 완료\n" + string.Join("\n", report));
        }

        // ── 드래곤 10종 입 위치 ─────────────────
        static void MouthPoints()
        {
            int changed = 0;
            foreach (var (asset, mouth) in Mouths)
            {
                var species = AssetDatabase.LoadAssetAtPath<DragonSpecies>($"{DragonsFolder}/{asset}.asset");
                if (species == null) { report.Add("- 드래곤 에셋 없음: " + asset); continue; }
                var so = new SerializedObject(species);
                var p = so.FindProperty("breathMouthPoint");
                if (p == null || p.vector2Value != DragonSpecies.DefaultBreathMouthPoint) continue; // 이미 맞춘 값은 그대로
                p.vector2Value = mouth;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(species);
                changed++;
            }
            if (changed > 0) report.Add($"- DragonSpecies 숨결 입 위치 {changed}종 (공격 그림 2번의 입, 그림 안 비율)");
        }

        // ── Scene: 검사 쪽 지점 + 연결 ────────────
        static void SceneLinks()
        {
            var breath = Object.FindAnyObjectByType<BreathEffectView>(FindObjectsInactive.Include);
            if (breath == null) { report.Add("- BreathEffectView(DuelScreen/Panel/BreathFX)가 Scene에 없어요"); return; }
            var panel = breath.transform.parent;
            var playerSide = panel != null ? panel.Find("PlayerSide") : null;
            if (playerSide == null) { report.Add("- DuelScreen/Panel/PlayerSide를 못 찾았어요"); return; }

            var targetT = playerSide.Find(TargetName);
            if (targetT == null)
            {
                var go = NewUI(TargetName, playerSide);
                SetAnchored((RectTransform)go.transform, TargetAnchor, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8f, 8f));
                targetT = go.transform;
                report.Add($"- 만듦: {panel.parent.name}/{panel.name}/PlayerSide/{TargetName} (검사 칸 가운데·가슴 높이 {TargetAnchor.x}, {TargetAnchor.y})");
            }

            var so = new SerializedObject(breath);
            var dragonView = panel.GetComponentInChildren<DragonBattlerView>(true);
            Image dragonImage = null;
            if (dragonView != null)
                dragonImage = new SerializedObject(dragonView).FindProperty("image").objectReferenceValue as Image;
            LinkIfEmpty(so, "dragonImage", dragonImage, "드래곤 그림 (DragonSide/Dragon/Motion/Sprite)");
            LinkIfEmpty(so, "target", targetT as RectTransform, "검사 쪽 지점 (PlayerSide/BreathTarget)");
            LinkIfEmpty(so, "dragonView", dragonView, "테스트용 결투 드래곤 (DragonSide/Dragon)");
            LinkIfEmpty(so, "testHero", panel.GetComponentInChildren<HeroBattlerView>(true), "테스트용 검사 (PlayerSide/Hero)");
            // 숨결 그림의 시작점: 처음 넣은 값(0.27)이면 0.35로 (첫 프레임 불꽃이 입에 더 가깝게). 직접 바꾼 값은 그대로
            var nozzle = so.FindProperty("nozzlePoint");
            if (nozzle != null && nozzle.vector2Value == new Vector2(0.27f, 0.5f))
            {
                nozzle.vector2Value = new Vector2(0.35f, 0.5f);
                report.Add("- BreathFX 숨결 시작점(Nozzle Point) 0.27 → 0.35");
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void LinkIfEmpty(SerializedObject so, string property, Object value, string label)
        {
            var p = so.FindProperty(property);
            if (p == null || p.objectReferenceValue != null) return;
            if (value == null) { report.Add($"- {label}: 못 찾아서 비워 둠"); return; }
            p.objectReferenceValue = value;
            report.Add($"- BreathFX 연결: {label}");
        }
    }
}
