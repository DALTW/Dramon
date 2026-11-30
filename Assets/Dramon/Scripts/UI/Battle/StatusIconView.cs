using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>상태 아이콘 한 칸: 그림 + 남은 수치 (Prefabs/UI/Battle/StatusIconView). 마우스를 올리면 설명 창에 이 상태의 설명을 줘요</summary>
    public class StatusIconView : MonoBehaviour, ITooltipSource
    {
        [SerializeField] Image icon;
        [SerializeField] Text countLabel;

        StatusDefinition definition;
        int count;

        public StatusType Type { get; private set; }

        /// <summary>그림·수치 바꾸기. definition = 설명 창 문구 (비우면 설명 창이 안 떠요)</summary>
        public void Show(StatusType type, Sprite sprite, int count, StatusDefinition definition = null)
        {
            Type = type;
            this.count = count;
            this.definition = definition;
            if (icon != null) icon.sprite = sprite;
            if (countLabel != null) countLabel.text = count.ToString();
        }

        public bool TryGetTooltip(out string title, out string body)
        {
            if (definition == null || count <= 0) { title = body = null; return false; }
            title = definition.Title(count);
            body = definition.Body(count);
            return true;
        }
    }
}
