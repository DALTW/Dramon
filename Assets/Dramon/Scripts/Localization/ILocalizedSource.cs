using System.Collections.Generic;

namespace Dramon
{
    /// <summary>번역 키 하나와 그 원문(지금 Inspector·에셋에 적힌 한국어)</summary>
    public struct LocEntry
    {
        public string key;
        public string original;

        public LocEntry(string key, string original)
        {
            this.key = key;
            this.original = original;
        }
    }

    /// <summary>
    /// 번역 키를 쓰는 컴포넌트·에셋이 "어떤 키를 쓰는지 + 원문"을 알려 주는 약속.
    /// Dramon/Localization/빠진 번역 검사 메뉴가 이것으로 CSV에 없는 키, 원문과 다른 ko를 찾아요.
    /// </summary>
    public interface ILocalizedSource
    {
        void CollectLocEntries(List<LocEntry> into);
    }
}
