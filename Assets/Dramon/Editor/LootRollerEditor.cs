using System.Text;
using UnityEditor;
using UnityEngine;

namespace Dramon.EditorTools
{
    /// <summary>LootRoller Inspector 아래 테스트: 행운 단계를 정해 드랍을 여러 번 굴려 실제로 나온 비율을 본다 (Play 없이도 됨).</summary>
    [CustomEditor(typeof(LootRoller))]
    public class LootRollerEditor : Editor
    {
        DragonSpecies species;
        int luck;
        bool useCurrentLuck = true;
        int rolls = 2000;
        string result = "";

        static readonly string[] RarityNames = { "비늘(흔함)", "고급(보통)", "희귀" };

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var roller = (LootRoller)target;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("테스트: 드랍 시뮬레이션", EditorStyles.boldLabel);
            if (species == null && roller.LuckRules != null) species = roller.LuckRules.DisplaySpecies;
            species = (DragonSpecies)EditorGUILayout.ObjectField("드래곤", species, typeof(DragonSpecies), false);
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
                useCurrentLuck = EditorGUILayout.Toggle("지금 행운 단계 쓰기 (Play 중)", useCurrentLuck);
            bool current = Application.isPlaying && useCurrentLuck;
            using (new EditorGUI.DisabledScope(current))
                luck = EditorGUILayout.IntSlider("행운 단계", current ? roller.Luck : luck, 0, 10);
            rolls = Mathf.Clamp(EditorGUILayout.IntField("굴릴 횟수", rolls), 100, 100000);
            using (new EditorGUI.DisabledScope(species == null))
                if (GUILayout.Button($"드랍 {rolls}번 굴려 보기"))
                {
                    result = Simulate(roller, species, current ? roller.Luck : luck, rolls);
                    Debug.Log("[Dramon] 드랍 시뮬레이션\n" + result);
                }
            if (!string.IsNullOrEmpty(result)) EditorGUILayout.HelpBox(result, MessageType.None);
        }

        static string Simulate(LootRoller roller, DragonSpecies species, int luck, int rolls)
        {
            var hits = new int[3];
            var total = new int[3];
            var minSeen = new[] { int.MaxValue, int.MaxValue, int.MaxValue };
            var maxSeen = new int[3];
            for (int i = 0; i < rolls; i++)
            {
                var got = new int[3];
                foreach (var e in roller.Roll(species, luck, false))
                    if (e.material != null) got[(int)e.material.Rarity] += e.count;
                for (int r = 0; r < 3; r++)
                {
                    if (got[r] <= 0) continue;
                    hits[r]++;
                    total[r] += got[r];
                    minSeen[r] = Mathf.Min(minSeen[r], got[r]);
                    maxSeen[r] = Mathf.Max(maxSeen[r], got[r]);
                }
            }

            var sb = new StringBuilder();
            sb.Append($"{species.DisplayName} · 행운 {luck} · {rolls}번\n");
            for (int r = 0; r < 3; r++)
            {
                var rarity = (MaterialRarity)r;
                string table = "";
                if (roller.LuckRules != null && FindDrop(species, rarity, out var drop))
                {
                    roller.LuckRules.Apply(drop, luck, out float chance, out int min, out int max);
                    table = rarity == MaterialRarity.Common ? $"표 {chance * 100f:0.#}% {min}~{max}개" : $"표 {chance * 100f:0.#}%";
                }
                string seen = hits[r] > 0
                    ? $"나옴 {hits[r] * 100f / rolls:0.0}% · {minSeen[r]}~{maxSeen[r]}개 (평균 {(float)total[r] / hits[r]:0.0})"
                    : "나옴 0%";
                sb.Append($"\n{RarityNames[r]}: {table} → {seen}");
            }
            sb.Append("\n(비늘은 아무것도 안 나올 때 1개 보장 규칙 때문에 표보다 조금 높게 나와요)");
            return sb.ToString();
        }

        static bool FindDrop(DragonSpecies species, MaterialRarity rarity, out DragonSpecies.MaterialDrop found)
        {
            foreach (var d in species.MaterialDrops)
                if (d != null && d.material != null && d.material.Rarity == rarity) { found = d; return true; }
            found = null;
            return false;
        }
    }
}
