using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Dramon
{
    /// <summary>
    /// 상점의 능력 강화 한 종류: 이름·아이콘·설명, 올릴 능력, 단계마다 오르는 양, 최대 단계(또는 제한 없음),
    /// 재료(등급·개수)·클리어 증표 수, 단계별 가격(목록 또는 증가 규칙, 0이면 골드 안 듦).
    /// 강화 단계는 PlayerUpgrades에 보관한다.
    /// </summary>
    [CreateAssetMenu(fileName = "ShopUpgradeData", menuName = "Dramon/Shop Upgrade Data")]
    public class ShopUpgradeData : ScriptableObject, ILocalizedSource
    {
        [Header("번역")]
        [Tooltip("번역 표에서 찾을 키 앞부분. 비워 두면 에셋 이름을 사용 (Upgrade_MaxEnergy → upgrade.MaxEnergy: .name · .desc)")]
        [SerializeField] string locKey = "";

        [Header("표시 (이름·설명은 원문 · 키가 없을 때 표시용, 실제 글자는 번역 표)")]
        [Tooltip("상점에 보일 강화 이름")]
        [SerializeField] string displayName = "강화";
        [Tooltip("강화 아이콘")]
        [SerializeField] Sprite icon;
        [Tooltip("상점에 보일 짧은 설명")]
        [TextArea(1, 3)]
        [SerializeField] string description;

        [Header("효과")]
        [Tooltip("올릴 능력 종류 (카드 결투 단계에서 사용)")]
        [SerializeField] UpgradeStat stat = UpgradeStat.SwordAttack;
        [Tooltip("한 단계마다 오르는 양")]
        [SerializeField] int amountPerLevel = 1;
        [Tooltip("최대 단계 (아래 '단계 제한 없음'을 켜면 무시)")]
        [Min(1)]
        [SerializeField] int maxLevel = 5;
        [Tooltip("켜면 최대 단계 없이 계속 강화할 수 있어요 (모드별 상한도 무시)")]
        [SerializeField] bool unlimitedLevels;

        [Header("재료")]
        [Tooltip("낼 재료 등급 (일반 = 비늘, 고급, 희귀). 어느 드래곤의 재료든 상관없고, 판매가가 낮은 것부터 자동으로 골라요")]
        [SerializeField] MaterialRarity materialRarity = MaterialRarity.Common;
        [Tooltip("1단계로 올릴 때 드는 재료 수 (0 = 재료 없음)")]
        [Min(0)]
        [FormerlySerializedAs("scaleCost")]
        [SerializeField] int materialCost;
        [Tooltip("단계마다 늘어나는 재료 수 (n단계 = 위 개수 + 이 값 × (n − 1). 에너지 강화: 1, 2, 3)")]
        [Min(0)]
        [SerializeField] int materialCostPerLevel;
        [Tooltip("한 단계 올릴 때 드는 클리어 증표 수 (0 = 안 듦)")]
        [Min(0)]
        [SerializeField] int tokenCost;

        [Header("가격")]
        [Tooltip("켜면 아래 증가 규칙으로 가격을 계산해요 (끄면 단계별 가격 목록)")]
        [SerializeField] bool useGrowthRule;
        [Tooltip("증가 규칙: 1단계로 올릴 때 가격")]
        [Min(0)]
        [SerializeField] int firstPrice = 40;
        [Tooltip("증가 규칙: 2단계 가격 = 1단계 가격 + 이 값")]
        [Min(0)]
        [SerializeField] int firstIncrease = 30;
        [Tooltip("증가 규칙: 오르는 폭이 단계마다 이만큼 커져요 (n단계 = 이전 가격 + 첫 증가폭 + 이 값 × (n − 2) → 40, 70, 110, 160, 220, 290 …)")]
        [Min(0)]
        [SerializeField] int increaseGrowth = 10;
        [Tooltip("단계별 가격 (증가 규칙을 끄면 씀. 첫 칸 = 1단계로 올릴 때). 칸이 모자라면 마지막 가격을 계속 써요")]
        [SerializeField] int[] pricesPerLevel = { 50, 80, 120, 170, 230 };

        /// <summary>원문(한국어) 이름. 화면에는 LocalizedName을 써요</summary>
        public string DisplayName => displayName;
        /// <summary>번역 키 앞부분</summary>
        public string LocKey => Loc.AssetKey("upgrade", this, locKey);
        /// <summary>지금 언어의 이름</summary>
        public string LocalizedName => Loc.GetOr(LocKey + ".name", displayName);
        /// <summary>지금 언어의 설명</summary>
        public string LocalizedDescription => string.IsNullOrEmpty(description) ? "" : Loc.GetOr(LocKey + ".desc", description);
        public Sprite Icon => icon;
        /// <summary>원문(한국어) 설명. 화면에는 LocalizedDescription을 써요</summary>
        public string Description => description;
        public UpgradeStat Stat => stat;
        public int AmountPerLevel => amountPerLevel;
        public int MaxLevel => maxLevel;
        /// <summary>단계 제한 없음</summary>
        public bool Unlimited => unlimitedLevels;
        /// <summary>낼 재료 등급</summary>
        public MaterialRarity MaterialRarity => materialRarity;
        /// <summary>한 단계 올릴 때 드는 클리어 증표 수</summary>
        public int TokenCost => tokenCost;

        /// <summary>targetLevel 단계로 올릴 때 드는 재료 수 (1부터)</summary>
        public int MaterialCostFor(int targetLevel) =>
            materialCost <= 0 && materialCostPerLevel <= 0 ? 0 : materialCost + materialCostPerLevel * Mathf.Max(0, targetLevel - 1);

        /// <summary>level 단계로 올릴 때의 가격 (1부터)</summary>
        public int PriceForLevel(int level)
        {
            int n = Mathf.Max(1, level);
            if (useGrowthRule)
            {
                long p = firstPrice + (long)firstIncrease * (n - 1) + (long)increaseGrowth * (n - 1) * (n - 2) / 2;
                return (int)System.Math.Min(int.MaxValue, System.Math.Max(0L, p));
            }
            if (pricesPerLevel == null || pricesPerLevel.Length == 0) return 0;
            int i = Mathf.Clamp(n - 1, 0, pricesPerLevel.Length - 1);
            return Mathf.Max(0, pricesPerLevel[i]);
        }

        /// <summary>level 단계일 때의 능력 보너스</summary>
        /// (최대 단계는 PlayerUpgrades가 모드별 상한으로 막아요. 여기서는 단계 × 양만 계산)
        public int BonusAt(int level) => amountPerLevel * Mathf.Max(0, level);

        public void CollectLocEntries(List<LocEntry> into)
        {
            into.Add(new LocEntry(LocKey + ".name", displayName));
            if (!string.IsNullOrEmpty(description)) into.Add(new LocEntry(LocKey + ".desc", description));
        }
    }
}
