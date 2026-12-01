using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Dramon.EditorTools
{
    /// <summary>
    /// 메뉴 Dramon/검증/산미 피해 계산표.
    /// 카드 데이터(Settings/Cards)를 실제 결투와 같은 계산 함수(AttackDamageMath)로 돌려 기대값과 비교해요.
    /// 기준: 강화 0단계, 능력 강화 0, 드래곤 방어 0, 공포 배율은 열린 Scene의 CardStatCalculator 값 (없으면 0.75).
    /// 결과는 Console과 Logs/Dramon_SourDamageTable.txt
    /// </summary>
    public static class SourDamageTableChecker
    {
        const string LogPath = "Logs/Dramon_SourDamageTable.txt";

        struct Case
        {
            public string card;      // 카드 에셋 이름 (Card_ 뒤)
            public string label;     // 조건 설명
            public int level;        // 카드 강화 단계
            public int sour;
            public bool fear;
            public int upgrade;      // 능력 강화로 더하는 공격 피해
            public int expected;
        }

        static Case C(string card, string label, int sour, bool fear, int expected, int level = 0, int upgrade = 0) =>
            new Case { card = card, label = label, level = level, sour = sour, fear = fear, upgrade = upgrade, expected = expected };

        [MenuItem("Dramon/검증/산미 피해 계산표")]
        public static void Run()
        {
            float fearMul = 0.75f;
            var calc = Object.FindAnyObjectByType<CardStatCalculator>(FindObjectsInactive.Include);
            if (calc != null) fearMul = calc.FearDamageMultiplier;

            var cases = new List<Case>
            {
                // 기본 표 (강화 0단계)
                C("SwordSlash", "산미 0", 0, false, 6), C("SwordSlash", "산미 3", 3, false, 9),
                C("SwordSlash", "산미 5", 5, false, 11), C("SwordSlash", "산미 3 + 공포", 3, true, 7),
                C("DoubleSlash", "산미 0", 0, false, 6), C("DoubleSlash", "산미 3", 3, false, 12),
                C("DoubleSlash", "산미 5", 5, false, 16), C("DoubleSlash", "산미 3 + 공포", 3, true, 10),
                C("ThrownLemon", "산미 0", 0, false, 4), C("ThrownLemon", "산미 3", 3, false, 7),
                C("ThrownLemon", "산미 5", 5, false, 9), C("ThrownLemon", "산미 3 + 공포", 3, true, 6),
                C("LemonBurst", "산미 0", 0, false, 0), C("LemonBurst", "산미 3", 3, false, 6),
                C("LemonBurst", "산미 5", 5, false, 10), C("LemonBurst", "산미 3 + 공포", 3, true, 4),
                C("DragonSlayer", "산미 0", 0, false, 20), C("DragonSlayer", "산미 3", 3, false, 33),
                C("DragonSlayer", "산미 5", 5, false, 35), C("DragonSlayer", "산미 3 + 공포", 3, true, 25),
                // 강화 상태
                C("DragonSlayer", "+2, 산미 3 (22 + 10 + 3)", 3, false, 35, level: 2),
                C("LemonBurst", "+1, 산미 3 (추가 피해 0: 3 × 2)", 3, false, 6, level: 1),
                C("LemonBurst", "+2, 산미 3 (추가 피해 1: 3 × 2 + 1)", 3, false, 7, level: 2),
                C("LemonBurst", "+3, 산미 3 (추가 피해 2: 3 × 2 + 2)", 3, false, 8, level: 3),
                C("LemonBurst", "+3, 산미 5 + 공포 (floor((10 + 2) × 공포))", 5, true, Mathf.FloorToInt(12 * fearMul), level: 3),
                C("SwordSlash", "공격력 강화 +2, 산미 3 ((6 + 2) + 3)", 3, false, 11, upgrade: 2),
            };

            var sb = new StringBuilder();
            sb.AppendLine($"산미 피해 계산표 · 공포 배율 {fearMul} ({(calc != null ? "Scene의 CardStatCalculator" : "기본값")}) · 드래곤 방어 0");
            sb.AppendLine("카드 | 조건 | 기대값 | 실제값 | 일치 | 계산");
            int ok = 0, bad = 0, missing = 0;
            foreach (var c in cases)
            {
                var card = FindCard(c.card);
                if (card == null) { missing++; sb.AppendLine($"{c.card} | {c.label} | {c.expected} | (카드 없음) | ✗ |"); continue; }
                var effects = new List<CardEffect>();
                for (int i = 0; i < card.Effects.Count; i++) effects.Add(card.EffectFor(i, c.level));
                var ctx = new AttackDamageMath.Context
                {
                    sour = c.sour, fear = c.fear, fearMultiplier = fearMul, upgradeBonus = c.upgrade, addSourToScaled = false,
                };
                var hits = AttackDamageMath.CardHits(effects, ctx);
                int actual = AttackDamageMath.Total(hits);
                bool match = actual == c.expected;
                if (match) ok++; else bad++;
                sb.AppendLine($"{card.name} | {c.label} | {c.expected} | {actual} | {(match ? "○" : "✗")} | {Explain(hits)}");
            }
            sb.Insert(0, $"[Dramon] 산미 피해 계산표: {ok}개 일치 · {bad}개 다름" + (missing > 0 ? $" · 카드 없음 {missing}" : "") + $" · 자세한 표: {LogPath}\n");
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
            File.WriteAllText(LogPath, sb.ToString(), new UTF8Encoding(true));
            if (bad > 0 || missing > 0) Debug.LogWarning(sb.ToString());
            else Debug.Log(sb.ToString());
        }

        static CardData FindCard(string shortName)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:CardData"))
            {
                var c = AssetDatabase.LoadAssetAtPath<CardData>(AssetDatabase.GUIDToAssetPath(guid));
                if (c != null && c.name == "Card_" + shortName) return c;
            }
            return null;
        }

        /// <summary>때리기마다 "기본 + 강화 + 보너스 → 공포 + 산미 = 최종"</summary>
        static string Explain(List<AttackDamageMath.Hit> hits)
        {
            var parts = new List<string>();
            foreach (var h in hits)
            {
                string s = h.scaled ? $"산미{h.scaledSour}×{h.scaledMultiplier}" + (h.scaledBonus > 0 ? $"+{h.scaledBonus}" : "") : h.baseDamage.ToString();
                if (h.upgradeBonus > 0) s += $"+강화{h.upgradeBonus}";
                if (h.slayerBonus > 0) s += $"+보너스{h.slayerBonus}";
                if (h.fear) s += $"→공포{h.afterFear}";
                if (h.sourAdded > 0) s += $"+산미{h.sourAdded}";
                parts.Add(s + $"={h.total}");
            }
            return parts.Count == 0 ? "(때리기 없음)" : string.Join(", ", parts);
        }
    }
}
