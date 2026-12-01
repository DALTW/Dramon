using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Dramon
{
    /// <summary>
    /// 카드 설명의 {0}·{0x}·{0b} 자리를 실제 숫자로 바꾼다 (수치·횟수·추가 수치). 비교값보다 커진 숫자는 초록색, 작아진 숫자(공포·젖음)는 빨간색,
    /// highlight로 고른 숫자(결투 중 산미가 더해진 피해)는 highlightColor. 비교값은 보통 카드 기본값, 상점 강화 탭에서는 지금 단계 값.
    /// 줄 앞의 {?1}·{?0b}는 그 값이 0보다 클 때만 그 줄을 남기고, 비교값이 0이라 새로 생긴 줄은 줄 전체를 초록색으로.
    /// changedFormat("{0}→{1}")을 주면 바뀐 숫자를 "지금→다음"으로 보여 준다 (다음 숫자만 색).
    /// </summary>
    public static class CardText
    {
        static readonly Regex Token = new Regex(@"\{(\d+)([xb]?)\}");
        static readonly Regex Condition = new Regex(@"^\{\?(\d+)(b?)\}");

        /// <summary>숫자 목록 묶음 (효과 i의 수치·횟수·추가 수치)</summary>
        public sealed class Numbers
        {
            public readonly List<int> values = new List<int>();
            public readonly List<int> counts = new List<int>();
            public readonly List<int> bonuses = new List<int>();
        }

        /// <summary>finalValues[i] = 효과 i의 최종 수치, finalCounts[i] = 최종 횟수 (null이면 기본값), highlight[i] = 효과 i의 수치를 highlightColor로</summary>
        public static string Format(CardData card, IReadOnlyList<int> finalValues = null, IReadOnlyList<int> finalCounts = null,
            string upColor = "#1E7A1E", string downColor = "#B02020",
            IReadOnlyList<bool> highlight = null, string highlightColor = null, IReadOnlyList<int> finalBonuses = null)
        {
            return Format(card, finalValues, finalCounts, finalBonuses, null, upColor, downColor, highlight, highlightColor, null);
        }

        /// <summary>최종 숫자(final)를 비교 숫자(compare, null이면 카드 기본값)와 견줘서 색을 입힌 설명</summary>
        public static string Format(CardData card, IReadOnlyList<int> finalValues, IReadOnlyList<int> finalCounts, IReadOnlyList<int> finalBonuses,
            Numbers compare, string upColor = "#1E7A1E", string downColor = "#B02020",
            IReadOnlyList<bool> highlight = null, string highlightColor = null, string changedFormat = null)
        {
            if (card == null) return "";
            var effects = card.Effects;
            string text = ApplyConditions(card.LocalizedDescription ?? "", card, finalValues, finalBonuses, compare, upColor);
            return Token.Replace(text, m =>
            {
                int i = int.Parse(m.Groups[1].Value);
                if (i < 0 || i >= effects.Count) return m.Value;
                char kind = m.Groups[2].Value.Length > 0 ? m.Groups[2].Value[0] : 'v';
                int baseValue = Compare(effects, compare, i, kind);
                int final = Final(effects, finalValues, finalCounts, finalBonuses, i, kind);
                if (kind == 'v' && highlight != null && i < highlight.Count && highlight[i] && !string.IsNullOrEmpty(highlightColor))
                    return $"<color={highlightColor}>{final}</color>";
                string shown = final > baseValue ? $"<color={upColor}>{final}</color>"
                    : final < baseValue ? $"<color={downColor}>{final}</color>" : final.ToString();
                if (final != baseValue && !string.IsNullOrEmpty(changedFormat)) return string.Format(changedFormat, baseValue, shown);
                return shown;
            });
        }

        static int Raw(CardEffect e, char kind) => kind == 'x' ? e.count : kind == 'b' ? e.bonus : e.value;

        static int Compare(IReadOnlyList<CardEffect> effects, Numbers compare, int i, char kind)
        {
            if (compare != null)
            {
                var list = kind == 'x' ? compare.counts : kind == 'b' ? compare.bonuses : compare.values;
                if (i < list.Count) return list[i];
            }
            return Raw(effects[i], kind);
        }

        static int Final(IReadOnlyList<CardEffect> effects, IReadOnlyList<int> values, IReadOnlyList<int> counts, IReadOnlyList<int> bonuses, int i, char kind)
        {
            var list = kind == 'x' ? counts : kind == 'b' ? bonuses : values;
            return list != null && i < list.Count ? list[i] : Raw(effects[i], kind);
        }

        /// <summary>{?N}·{?Nb}로 시작하는 줄: 그 값이 0 이하면 줄을 빼고, 비교값이 0이었다면(강화로 생긴 줄) 초록색으로 감쌈</summary>
        static string ApplyConditions(string description, CardData card, IReadOnlyList<int> finalValues, IReadOnlyList<int> finalBonuses,
            Numbers compare, string upColor)
        {
            if (description.IndexOf("{?", System.StringComparison.Ordinal) < 0) return description;
            var effects = card.Effects;
            var lines = description.Split('\n');
            var kept = new List<string>();
            foreach (var line in lines)
            {
                var m = Condition.Match(line);
                if (!m.Success) { kept.Add(line); continue; }
                int i = int.Parse(m.Groups[1].Value);
                char kind = m.Groups[2].Value == "b" ? 'b' : 'v';
                string rest = line.Substring(m.Length);
                if (i < 0 || i >= effects.Count) { kept.Add(rest); continue; }
                int baseValue = Compare(effects, compare, i, kind);
                int final = Final(effects, finalValues, null, finalBonuses, i, kind);
                if (final <= 0) continue;
                if (baseValue > 0) { kept.Add(rest); continue; }
                // 기본(또는 지금 단계)에는 없던 줄이면 줄 전체를 초록색 (그 값 자리는 색 없이 숫자만)
                string inner = Token.Replace(rest, t =>
                {
                    char k = t.Groups[2].Value.Length > 0 ? t.Groups[2].Value[0] : 'v';
                    return int.Parse(t.Groups[1].Value) == i && k == kind ? final.ToString() : t.Value;
                });
                kept.Add($"<color={upColor}>{inner}</color>");
            }
            return string.Join("\n", kept);
        }
    }
}
