using UnityEngine;
using UnityEngine.EventSystems;

namespace Dramon
{
    /// <summary>
    /// 마우스를 올리면 공용 설명 창(TooltipUI)을 부른다. 벗어나면 바로 닫는다.
    /// 이 오브젝트나 자식에 Raycast Target이 켜진 Image가 있어야 마우스를 알아채요.
    /// </summary>
    public class TooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Tooltip("설명 내용을 주는 스크립트 (StatusIconView·BlockTooltipSource·DragonIntentTooltipSource). 비우면 같은 오브젝트에서 찾아요")]
        [SerializeField] MonoBehaviour source;
        [Tooltip("설명 창을 붙일 기준 칸. 비우면 이 오브젝트")]
        [SerializeField] RectTransform target;

        ITooltipSource cached;

        public RectTransform Target => target != null ? target : (RectTransform)transform;

        public bool TryGetContent(out string title, out string body)
        {
            if (cached == null) cached = source as ITooltipSource ?? GetComponent<ITooltipSource>();
            if (cached == null) { title = body = null; return false; }
            return cached.TryGetTooltip(out title, out body);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (TooltipUI.Current != null) TooltipUI.Current.Request(this);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (TooltipUI.Current != null) TooltipUI.Current.Release(this);
        }

        void OnDisable()
        {
            if (TooltipUI.Current != null) TooltipUI.Current.Release(this);
        }
    }
}
