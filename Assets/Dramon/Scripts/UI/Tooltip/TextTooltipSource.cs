using UnityEngine;

namespace Dramon
{
    /// <summary>Inspector에 적은 고정 문구를 설명 창으로 보여 준다 (HUD의 클리어 증표처럼 설명이 늘 같은 곳). TooltipTrigger와 함께 붙여요.</summary>
    public class TextTooltipSource : MonoBehaviour, ITooltipSource
    {
        [Tooltip("설명 창 제목")]
        [SerializeField] string title = "";
        [Tooltip("설명 창 본문")]
        [TextArea(2, 4)]
        [SerializeField] string body = "";

        public bool TryGetTooltip(out string title, out string body)
        {
            title = this.title;
            body = this.body;
            return !string.IsNullOrEmpty(title) || !string.IsNullOrEmpty(body);
        }
    }
}
