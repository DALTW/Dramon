using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>상점 창 위쪽(탭 위)의 보유 비늘 합계 "보유 비늘 12". 인벤토리가 바뀌면 다시 쓴다.</summary>
    public class ShopScaleTotalUI : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("비늘 합계를 세는 곳")]
        [SerializeField] UpgradeScalePicker scalePicker;
        [Tooltip("합계를 표시할 Text")]
        [SerializeField] Text label;

        [Header("표시")]
        [Tooltip("표시 형식. {0} = 가진 비늘 합계")]
        [SerializeField] string format = "보유 비늘 {0}";

        PlayerInventory Inventory => scalePicker != null ? scalePicker.Inventory : null;

        void OnEnable()
        {
            if (Inventory != null) Inventory.Changed += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            if (Inventory != null) Inventory.Changed -= Refresh;
        }

        void Refresh()
        {
            if (label != null) label.text = string.Format(format, scalePicker != null ? scalePicker.TotalScales() : 0);
        }
    }
}
