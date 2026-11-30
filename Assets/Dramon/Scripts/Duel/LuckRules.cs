using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 행운 강화가 재료 드랍에 더하는 양 (드랍을 굴릴 때 더해요. 드래곤마다의 드랍표는 그대로).
    /// 단계마다 희귀 +2%p · 고급 +5%p, 2단계마다 비늘(흔함 재료) 최대 개수 +1.
    /// </summary>
    [CreateAssetMenu(fileName = "LuckRules", menuName = "Dramon/Luck Rules")]
    public class LuckRules : ScriptableObject
    {
        [Header("행운 1단계마다 확률 증가 (0.05 = +5%p)")]
        [Tooltip("흔함 재료(비늘) 확률 증가")]
        [Range(0f, 1f)] [SerializeField] float commonChancePerLevel = 0f;
        [Tooltip("보통 재료(고급 재료) 확률 증가")]
        [Range(0f, 1f)] [SerializeField] float uncommonChancePerLevel = 0.05f;
        [Tooltip("희귀 재료 확률 증가")]
        [Range(0f, 1f)] [SerializeField] float rareChancePerLevel = 0.02f;

        [Header("비늘 개수")]
        [Tooltip("행운이 이 단계만큼 오를 때마다 비늘(흔함 재료) 최대 개수가 늘어나요 (2 = 2·4단계)")]
        [Min(1)] [SerializeField] int commonMaxCountEveryLevels = 2;
        [Tooltip("위 간격마다 늘어나는 비늘 최대 개수")]
        [Min(0)] [SerializeField] int commonMaxCountStep = 1;

        [Header("상점 표시")]
        [Tooltip("능력 강화 탭에 드랍 확률을 보여 줄 때 쓰는 드래곤 (지금은 모든 드래곤의 드랍표가 같아요)")]
        [SerializeField] DragonSpecies displaySpecies;

        public DragonSpecies DisplaySpecies => displaySpecies;

        public float ChanceBonus(MaterialRarity rarity, int luck)
        {
            int n = Mathf.Max(0, luck);
            switch (rarity)
            {
                case MaterialRarity.Common: return commonChancePerLevel * n;
                case MaterialRarity.Uncommon: return uncommonChancePerLevel * n;
                case MaterialRarity.Rare: return rareChancePerLevel * n;
                default: return 0f;
            }
        }

        public int MaxCountBonus(MaterialRarity rarity, int luck) =>
            rarity == MaterialRarity.Common ? Mathf.Max(0, luck) / Mathf.Max(1, commonMaxCountEveryLevels) * commonMaxCountStep : 0;

        /// <summary>드랍표 한 줄에 행운을 더한 확률·개수 (확률은 최대 100%)</summary>
        public void Apply(DragonSpecies.MaterialDrop drop, int luck, out float chance, out int min, out int max)
        {
            var rarity = drop.material != null ? drop.material.Rarity : MaterialRarity.Common;
            chance = Mathf.Clamp01(drop.chance + ChanceBonus(rarity, luck));
            min = Mathf.Max(1, drop.minCount);
            max = Mathf.Max(min, drop.maxCount + MaxCountBonus(rarity, luck));
        }

        /// <summary>표시용 드래곤에서 이 등급 재료 줄의 확률·개수 (행운 포함). 그 등급 줄이 없으면 false</summary>
        public bool TryGetDisplayRates(MaterialRarity rarity, int luck, out float chance, out int min, out int max)
        {
            chance = 0f; min = max = 0;
            if (displaySpecies == null) return false;
            foreach (var drop in displaySpecies.MaterialDrops)
            {
                if (drop == null || drop.material == null || drop.material.Rarity != rarity) continue;
                Apply(drop, luck, out chance, out min, out max);
                return true;
            }
            return false;
        }
    }
}
