namespace Dramon
{
    /// <summary>설명 창(TooltipUI)에 보여 줄 내용을 주는 스크립트. 마우스를 올린 동안 계속 물어봐서 수치가 바뀌면 바로 반영돼요</summary>
    public interface ITooltipSource
    {
        /// <summary>보여 줄 내용이 있으면 true (제목, 본문)</summary>
        bool TryGetTooltip(out string title, out string body);
    }
}
