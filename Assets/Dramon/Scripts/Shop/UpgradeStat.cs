using UnityEngine;

namespace Dramon
{
    /// <summary>강화로 올릴 수 있는 능력 종류 (카드 결투 단계에서 사용)</summary>
    public enum UpgradeStat
    {
        [InspectorName("검 공격력")] SwordAttack,
        [InspectorName("방패 방어력")] ShieldDefense,
        [InspectorName("최대 체력")] MaxHealth,
        [InspectorName("공격력")] AttackPower,
        [InspectorName("레몬 공격력")] LemonAttack,
        [InspectorName("최대 에너지")] MaxEnergy,
        [InspectorName("행운")] Luck,
    }

    /// <summary>능력 종류의 표시 이름. 화면에는 Localized를 써요 (키: upgrade.stat.MaxHealth 등)</summary>
    public static class UpgradeStatNames
    {
        /// <summary>지금 언어의 능력 이름</summary>
        public static string Localized(UpgradeStat stat) => Loc.GetOr("upgrade.stat." + stat, Get(stat));

        /// <summary>빠진 번역 검사용</summary>
        [LocKeyProvider]
        static void Keys(System.Collections.Generic.List<LocEntry> into)
        {
            foreach (UpgradeStat s in System.Enum.GetValues(typeof(UpgradeStat)))
                into.Add(new LocEntry("upgrade.stat." + s, Get(s)));
        }

        /// <summary>원문(한국어) 이름</summary>
        public static string Get(UpgradeStat stat)
        {
            switch (stat)
            {
                case UpgradeStat.SwordAttack: return "검 공격력";
                case UpgradeStat.ShieldDefense: return "방패 방어력";
                case UpgradeStat.MaxHealth: return "최대 체력";
                case UpgradeStat.AttackPower: return "공격력";
                case UpgradeStat.LemonAttack: return "레몬 공격력";
                case UpgradeStat.MaxEnergy: return "최대 에너지";
                case UpgradeStat.Luck: return "행운";
                default: return stat.ToString();
            }
        }
    }
}
