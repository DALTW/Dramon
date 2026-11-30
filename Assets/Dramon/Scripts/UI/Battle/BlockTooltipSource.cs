using UnityEngine;

namespace Dramon
{
    /// <summary>방어 아이콘(드래곤 또는 플레이어)의 설명 내용: 이름 + 지금 방어 수치</summary>
    public class BlockTooltipSource : MonoBehaviour, ITooltipSource
    {
        [Tooltip("설명 문구 (Settings/Battle/Tooltips/Status_DragonBlock 또는 Status_PlayerBlock)")]
        [SerializeField] StatusDefinition definition;
        [Tooltip("드래곤 방어를 보여 줄 때 연결 (플레이어 방어면 비워 둬요)")]
        [SerializeField] DragonBattleStats dragon;
        [Tooltip("플레이어 방어를 보여 줄 때 연결 (드래곤 방어면 비워 둬요)")]
        [SerializeField] PlayerBattleStats player;

        public bool TryGetTooltip(out string title, out string body)
        {
            int block = dragon != null ? dragon.Block : player != null ? player.Block : 0;
            if (definition == null || block <= 0) { title = body = null; return false; }
            title = definition.Title(block);
            body = definition.Body(block);
            return true;
        }
    }
}
