using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dramon
{
    /// <summary>얻은 재료 한 줄 (재료, 개수)</summary>
    [Serializable]
    public struct LootEntry
    {
        public MaterialData material;
        public int count;

        public LootEntry(MaterialData material, int count)
        {
            this.material = material;
            this.count = count;
        }
    }

    /// <summary>
    /// 드래곤의 재료 드랍표로 이번 승리에서 얻을 재료를 굴린다 (일반·기습·보스 결투 모두).
    /// 줄마다 확률을 따로 굴리고, 나오면 최소~최대 개수 중 하나. 아무것도 안 나오면 흔함 재료 1개를 보장할 수 있다.
    /// 행운 강화 단계만큼 확률·비늘 개수를 더한다 (LuckRules, 드랍표 자체는 그대로).
    /// </summary>
    public class LootRoller : MonoBehaviour
    {
        [Header("드랍 규칙")]
        [Tooltip("켜면 아무 재료도 안 나왔을 때 흔함 재료 1개를 보장해요")]
        [SerializeField] bool guaranteeCommonWhenEmpty = true;

        [Header("행운")]
        [Tooltip("행운 강화 단계를 가져올 곳")]
        [SerializeField] PlayerUpgrades upgrades;
        [Tooltip("행운 1단계마다 더할 확률·비늘 개수 (비우면 행운이 드랍에 영향 없음)")]
        [SerializeField] LuckRules luckRules;

        /// <summary>지금 행운 단계 (행운 강화 보너스 합)</summary>
        public int Luck => upgrades != null ? upgrades.GetBonus(UpgradeStat.Luck) : 0;
        public LuckRules LuckRules => luckRules;

        /// <summary>얻을 재료 목록을 정한다 (지금 행운 적용). dropEverything이면 확률을 무시하고 모든 줄이 나온다 (테스트용).</summary>
        public List<LootEntry> Roll(DragonSpecies species, bool dropEverything = false) => Roll(species, Luck, dropEverything);

        /// <summary>행운 단계를 정해서 굴린다 (Inspector 시뮬레이션 버튼도 씀)</summary>
        public List<LootEntry> Roll(DragonSpecies species, int luck, bool dropEverything)
        {
            var result = new List<LootEntry>();
            if (species == null) return result;

            foreach (var drop in species.MaterialDrops)
            {
                if (drop == null || drop.material == null) continue;
                float chance;
                int min, max;
                if (luckRules != null) luckRules.Apply(drop, luck, out chance, out min, out max);
                else
                {
                    chance = drop.chance;
                    min = Mathf.Max(1, drop.minCount);
                    max = Mathf.Max(min, drop.maxCount);
                }
                if (!dropEverything && UnityEngine.Random.value >= chance) continue;
                AddTo(result, drop.material, UnityEngine.Random.Range(min, max + 1));
            }

            if (result.Count == 0 && guaranteeCommonWhenEmpty)
            {
                var common = FindCommon(species);
                if (common != null) AddTo(result, common, 1);
            }
            return result;
        }

        /// <summary>드랍표에서 흔함 재료를 찾는다 (없으면 첫 재료).</summary>
        static MaterialData FindCommon(DragonSpecies species)
        {
            MaterialData first = null;
            foreach (var drop in species.MaterialDrops)
            {
                if (drop == null || drop.material == null) continue;
                if (drop.material.Rarity == MaterialRarity.Common) return drop.material;
                if (first == null) first = drop.material;
            }
            return first;
        }

        /// <summary>같은 재료가 여러 줄에 있으면 개수를 합친다.</summary>
        static void AddTo(List<LootEntry> list, MaterialData material, int count)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].material != material) continue;
                list[i] = new LootEntry(material, list[i].count + count);
                return;
            }
            list.Add(new LootEntry(material, count));
        }
    }
}
