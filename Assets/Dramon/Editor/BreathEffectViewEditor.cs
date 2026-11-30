using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Dramon.EditorTools
{
    /// <summary>
    /// BreathEffectView Inspector 아래에 Play 중 테스트 버튼: 드래곤을 골라 그 둥지 배경·발판 자리로 바꾸고
    /// 공격 모션 + 숨결 + 검사 반응을 본다 (피해 없음). 드래곤마다 입 위치를 맞출 때 써요.
    /// </summary>
    [CustomEditor(typeof(BreathEffectView))]
    public class BreathEffectViewEditor : Editor
    {
        static DragonSpecies previewSpecies;

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("테스트 버튼", EditorStyles.boldLabel);
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Play 중 결투 화면에서 눌러요. 고른 드래곤의 둥지 자리로 바꿔서 숨결을 보여 줘요 (피해 없음, 그림만 바뀌고 전투는 그대로). 입 위치는 그 드래곤 에셋(DragonSpecies)의 '숨결 입 위치'에서 맞춰요.", MessageType.Info);
                return;
            }
            var view = (BreathEffectView)target;
            previewSpecies = (DragonSpecies)EditorGUILayout.ObjectField("미리볼 드래곤", previewSpecies, typeof(DragonSpecies), false);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("◀ 이전 드래곤")) Step(view, -1);
                if (GUILayout.Button("숨결 보기")) Preview(view, previewSpecies);
                if (GUILayout.Button("다음 드래곤 ▶")) Step(view, 1);
            }
            if (previewSpecies != null && GUILayout.Button("이 드래곤 에셋 선택 (입 위치 고치기)"))
                Selection.activeObject = previewSpecies;
        }

        static void Step(BreathEffectView view, int delta)
        {
            var list = AllSpecies();
            if (list.Count == 0) return;
            int i = list.IndexOf(previewSpecies);
            i = i < 0 ? (delta > 0 ? 0 : list.Count - 1) : (i + delta + list.Count) % list.Count;
            previewSpecies = list[i];
            Preview(view, previewSpecies);
        }

        static void Preview(BreathEffectView view, DragonSpecies species)
        {
            if (species == null) return;
            var intro = Object.FindAnyObjectByType<EncounterIntroSequence>(FindObjectsInactive.Include);
            if (intro != null) intro.TestPreviewNestStage(species);
            view.TestPreview(species);
        }

        static List<DragonSpecies> AllSpecies() =>
            AssetDatabase.FindAssets("t:DragonSpecies")
                .Select(g => AssetDatabase.LoadAssetAtPath<DragonSpecies>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(s => s != null)
                .OrderBy(s => s.Number)
                .ToList();
    }
}
