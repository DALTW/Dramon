using UnityEngine;

namespace Dramon
{
    /// <summary>둥지 칸을 열었을 때 어떻게 할지</summary>
    public enum OpenedNestOutcome
    {
        [InspectorName("기습 결투 (드래곤이 먼저 습격)")] AmbushDuel,
        [InspectorName("바로 게임 오버 (예전 방식)")] GameOver,
    }

    /// <summary>빈칸에 레몬을 놓았을 때 어떻게 할지</summary>
    public enum WrongLemonOutcome
    {
        [InspectorName("칸이 열리고 벌칙 (골드·보상 감소)")] Penalty,
        [InspectorName("바로 게임 오버 (예전 방식)")] GameOver,
    }

    /// <summary>
    /// 레몬 표시 단계의 실수 규칙: 둥지를 열었을 때(기습 결투) / 빈칸에 레몬을 놓았을 때(벌칙).
    /// 예전처럼 바로 게임 오버로도 바꿀 수 있어요.
    /// </summary>
    [CreateAssetMenu(fileName = "MarkingMistakeRules", menuName = "Dramon/Marking Mistake Rules")]
    public class MarkingMistakeRules : ScriptableObject
    {
        [Header("둥지 칸을 열었을 때")]
        [Tooltip("기습 결투 = 드래곤이 먼저 습격하는 결투 (이기면 레몬 표시로 돌아감, 지면 게임 오버) / 바로 게임 오버 = 예전 방식")]
        [SerializeField] OpenedNestOutcome openedNest = OpenedNestOutcome.AmbushDuel;
        [Tooltip("기습 결투에서 이겼을 때 잃는 골드 비율(%). 가진 골드 × 비율, 내림 (골드가 0이면 잃지 않음)")]
        [Range(0, 100)]
        [SerializeField] int ambushWinGoldLossPercent = 50;
        [Tooltip("켜면 기습 결투에서 이길 때마다 이번 스테이지 검 사냥 때 싸울 깨어난 둥지 수가 1 줄어요 (최소 0)")]
        [SerializeField] bool ambushReducesAwakened = true;
        [Tooltip("켜면 기습 결투에서 내 첫 턴 전에 드래곤이 행동 순서의 첫 행동을 한 번 먼저 해요 (드래곤 선공)")]
        [SerializeField] bool dragonStrikesFirst = true;

        [Header("빈칸에 레몬을 놓았을 때")]
        [Tooltip("칸이 열리고 벌칙 = 그 칸이 평소처럼 열리고 골드·레몬 표시 보상이 줄어요 / 바로 게임 오버 = 예전 방식")]
        [SerializeField] WrongLemonOutcome wrongLemon = WrongLemonOutcome.Penalty;
        [Tooltip("빈칸에 레몬을 놓을 때마다 잃는 골드 비율(%). 가진 골드 × 비율, 내림 (골드가 0이면 잃지 않음)")]
        [Range(0, 100)]
        [SerializeField] int wrongLemonGoldLossPercent = 20;
        [Tooltip("빈칸에 레몬을 놓을 때마다 이번 스테이지 레몬 표시 보상이 줄어드는 비율(%). 틀릴 때마다 쌓이고 다음 스테이지에서 처음으로 (보상은 0 아래로 안 내려가요)")]
        [Range(0, 100)]
        [SerializeField] int rewardPenaltyPercentPerMistake = 5;

        public OpenedNestOutcome OpenedNest => openedNest;
        public int AmbushWinGoldLossPercent => ambushWinGoldLossPercent;
        public bool AmbushReducesAwakened => ambushReducesAwakened;
        public bool DragonStrikesFirst => dragonStrikesFirst;
        public WrongLemonOutcome WrongLemon => wrongLemon;
        public int WrongLemonGoldLossPercent => wrongLemonGoldLossPercent;
        public int RewardPenaltyPercentPerMistake => rewardPenaltyPercentPerMistake;

        /// <summary>가진 골드에서 잃을 양 (비율, 내림)</summary>
        public static int GoldLoss(int money, int percent) => money <= 0 || percent <= 0 ? 0 : (int)((long)money * percent / 100);
    }
}
