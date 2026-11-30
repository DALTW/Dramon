using UnityEngine;

namespace Dramon
{
    /// <summary>스테이지를 클리어할 때마다 클리어 증표를 준다 (일반·무한 모드 모두).</summary>
    public class ClearTokenReward : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("스테이지 클리어를 알려 주는 곳")]
        [SerializeField] StageProgress stageProgress;
        [Tooltip("증표를 넣을 곳")]
        [SerializeField] ClearTokenWallet tokens;

        [Header("보상")]
        [Tooltip("스테이지를 클리어할 때마다 받는 클리어 증표 수")]
        [SerializeField, Min(0)] int tokensPerClear = 1;

        /// <summary>한 번 클리어에 받는 개수 (클리어 창 표시용)</summary>
        public int TokensPerClear => tokensPerClear;

        void OnEnable()
        {
            if (stageProgress != null) stageProgress.StageCleared += HandleStageCleared;
        }

        void OnDisable()
        {
            if (stageProgress != null) stageProgress.StageCleared -= HandleStageCleared;
        }

        void HandleStageCleared(int stage, int gold)
        {
            if (tokens != null) tokens.Add(tokensPerClear);
        }
    }
}
