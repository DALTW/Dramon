using System.Collections.Generic;

namespace Dramon
{
    /// <summary>상태 효과 이름 (문구·떠오르는 숫자용). 화면에는 Localized를 써요 (키: status.Sour.name 등, 상태 설명 에셋과 같은 키)</summary>
    public static class StatusNames
    {
        /// <summary>지금 언어의 상태 이름</summary>
        public static string Localized(StatusType type)
        {
            string ko = Korean(type);
            return string.IsNullOrEmpty(ko) ? "" : Loc.GetOr("status." + type + ".name", ko);
        }

        /// <summary>빠진 번역 검사용</summary>
        [LocKeyProvider]
        static void Keys(List<LocEntry> into)
        {
            foreach (StatusType t in System.Enum.GetValues(typeof(StatusType)))
            {
                string ko = Korean(t);
                if (!string.IsNullOrEmpty(ko)) into.Add(new LocEntry("status." + t + ".name", ko));
            }
        }

        /// <summary>원문(한국어) 이름</summary>
        public static string Korean(StatusType type)
        {
            switch (type)
            {
                case StatusType.Sour: return "산미";
                case StatusType.Burn: return "화상";
                case StatusType.Poison: return "중독";
                case StatusType.Shock: return "감전";
                case StatusType.Frozen: return "빙결";
                case StatusType.Drenched: return "젖음";
                case StatusType.Fear: return "공포";
                case StatusType.Bleed: return "출혈";
                default: return "";
            }
        }
    }
}
