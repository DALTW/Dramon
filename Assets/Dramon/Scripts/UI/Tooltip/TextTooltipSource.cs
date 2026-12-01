using System.Collections.Generic;
using UnityEngine;

namespace Dramon
{
    /// <summary>Inspector에 적은 고정 문구를 설명 창으로 보여 준다 (HUD의 클리어 증표처럼 설명이 늘 같은 곳). TooltipTrigger와 함께 붙여요.</summary>
    public class TextTooltipSource : MonoBehaviour, ITooltipSource, ILocalizedSource
    {
        [Tooltip("번역 표(CSV)에서 찾을 키 앞부분 (예: hud.token.tooltip → .title · .body). 비우면 아래 원문을 그대로 보여 줘요")]
        [SerializeField] string locKey = "";

        [Header("원문 (실제 글자는 번역 표)")]
        [Tooltip("설명 창 제목")]
        [SerializeField] string title = "";
        [Tooltip("설명 창 본문")]
        [TextArea(2, 4)]
        [SerializeField] string body = "";

        public bool TryGetTooltip(out string title, out string body)
        {
            title = string.IsNullOrEmpty(locKey) || string.IsNullOrEmpty(this.title) ? this.title : Loc.GetOr(locKey + ".title", this.title);
            body = string.IsNullOrEmpty(locKey) || string.IsNullOrEmpty(this.body) ? this.body : Loc.GetOr(locKey + ".body", this.body);
            return !string.IsNullOrEmpty(title) || !string.IsNullOrEmpty(body);
        }

        public void CollectLocEntries(List<LocEntry> into)
        {
            if (!string.IsNullOrEmpty(title)) into.Add(new LocEntry(string.IsNullOrEmpty(locKey) ? "" : locKey + ".title", title));
            if (!string.IsNullOrEmpty(body)) into.Add(new LocEntry(string.IsNullOrEmpty(locKey) ? "" : locKey + ".body", body));
        }
    }
}
