using System;

namespace Dramon
{
    /// <summary>
    /// 정적 메서드에 붙이면 "빠진 번역 검사"가 이 메서드로 키 목록을 받아요 (키를 코드에서 이어 붙여 만드는 곳용).
    /// 모양: static void 이름(List&lt;LocEntry&gt; into)
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public class LocKeyProviderAttribute : Attribute
    {
    }
}
