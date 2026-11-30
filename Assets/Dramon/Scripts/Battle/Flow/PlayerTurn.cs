using System;
using UnityEngine;

namespace Dramon
{
    /// <summary>내 턴: 시작(방어 초기화·에너지 채우기·지속 효과·뽑기), 카드 사용, 끝(남은 손패 버리기)</summary>
    public class PlayerTurn : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] PlayerBattleStats stats;
        [SerializeField] DrawPile drawPile;
        [SerializeField] DiscardPile discardPile;
        [SerializeField] ExhaustPile exhaustPile;
        [SerializeField] Hand hand;
        [SerializeField] CardEffectResolver resolver;
        [Tooltip("강화가 반영된 코스트")]
        [SerializeField] CardStatCalculator calculator;
        [Tooltip("감전·빙결·출혈 처리")]
        [SerializeField] StatusEffectProcessor statusProcessor;
        [Tooltip("드래곤 상태 효과 (지속 효과로 산미를 줄 때)")]
        [SerializeField] StatusEffects dragonStatus;
        [Tooltip("카드 동작 모션")]
        [SerializeField] BattleMotionLink motions;
        [Tooltip("떠오르는 숫자")]
        [SerializeField] FloatingNumberUI floating;
        [Tooltip("결투 기록 (로그 창·메시지 창이 같이 씀)")]
        [SerializeField] BattleLog battleLog;

        [Header("기록 문구")]
        [Tooltip("카드를 뽑았을 때. {0} = 장수")]
        [SerializeField] string drawFormat = "카드 {0}장 뽑음";
        [Tooltip("손패가 가득 차 뽑은 카드가 버린 더미로 갈 때. {0} = 카드 이름")]
        [SerializeField] string handFullFormat = "손패가 가득 차서 {0}을(를) 버린 더미로";
        [Tooltip("버린 더미를 섞어 뽑을 더미로 만들 때. {0} = 장수")]
        [SerializeField] string reshuffleFormat = "버린 카드 {0}장을 섞어 뽑을 더미로";
        [Tooltip("소멸 카드를 썼을 때. {0} = 카드 이름")]
        [SerializeField] string exhaustFormat = "{0} 소멸 (이번 결투에서 다시 안 나와요)";
        [Tooltip("감전으로 에너지가 줄 때. {0} = 줄어든 양")]
        [SerializeField] string shockFormat = "감전! 이번 턴 에너지 −{0}";
        [Tooltip("빙결로 뽑기가 줄 때. {0} = 줄어든 장수")]
        [SerializeField] string frozenFormat = "빙결! 이번 턴 뽑기 −{0}";
        [Tooltip("출혈 피해. {0} = 받은 피해")]
        [SerializeField] string bleedFormat = "출혈로 {0} 피해";

        int sourAura;

        public bool IsActive { get; private set; }

        /// <summary>카드를 냈을 때</summary>
        public event Action<CardInstance, CardEffectResolver.Result> CardPlayed;
        /// <summary>카드를 뽑았을 때 (손패에 들어온 장수)</summary>
        public event Action<int> CardsDrawn;
        /// <summary>에너지가 모자라 카드를 못 냈을 때</summary>
        public event Action<CardInstance> PlayRejected;
        /// <summary>내 턴이 시작됐을 때 (카드를 다 뽑은 뒤)</summary>
        public event Action TurnStarted;
        /// <summary>내 턴이 끝났을 때</summary>
        public event Action TurnEnded;

        /// <summary>결투 시작: 지속 효과 초기화</summary>
        public void ResetForDuel()
        {
            sourAura = 0;
            IsActive = false;
        }

        /// <summary>지속 효과 (상큼한 기운): 내 턴 시작마다 드래곤에게 산미</summary>
        public void AddSourAura(int amount) => sourAura += Mathf.Max(0, amount);

        /// <summary>내 턴 시작</summary>
        public void BeginTurn(int maxEnergy, int draw)
        {
            var (energyPenalty, drawPenalty) = statusProcessor != null ? statusProcessor.PlayerTurnStartPenalty() : (0, 0);
            if (stats != null)
            {
                stats.ClearBlock();
                stats.RefillEnergy(maxEnergy);
                if (energyPenalty > 0) stats.AddEnergy(-energyPenalty);
            }
            if (energyPenalty > 0) Log(string.Format(shockFormat, energyPenalty), BattleLogCategory.StatusHeal);
            if (drawPenalty > 0) Log(string.Format(frozenFormat, drawPenalty), BattleLogCategory.StatusHeal);
            if (sourAura > 0 && dragonStatus != null)
            {
                dragonStatus.Add(StatusType.Sour, sourAura);
                if (floating != null) floating.OnDragon($"산미 +{sourAura}", FloatingNumberUI.Kind.Status);
            }
            Draw(Mathf.Max(0, draw - drawPenalty));
            IsActive = true;
            TurnStarted?.Invoke();
        }

        /// <summary>n장 뽑는다 (뽑을 더미가 비면 버린 더미를 섞어서). 손패가 가득이면 버린 더미로. 실제로 손패에 들어온 장수를 돌려준다</summary>
        public int Draw(int n)
        {
            int drawn = 0;
            for (int i = 0; i < n; i++)
            {
                if (drawPile.Count == 0 && discardPile.Count > 0)
                {
                    var cards = discardPile.TakeAll();
                    Log(string.Format(reshuffleFormat, cards.Count), BattleLogCategory.System);
                    drawPile.AddAndShuffle(cards);
                }
                var card = drawPile.DrawTop();
                if (card == null) break;
                if (hand.IsFull)
                {
                    discardPile.Add(card);
                    Log(string.Format(handFullFormat, card.Data != null ? card.Data.DisplayName : "카드"), BattleLogCategory.System);
                }
                else { hand.Add(card); drawn++; }
            }
            if (drawn > 0)
            {
                Log(string.Format(drawFormat, drawn), BattleLogCategory.System);
                CardsDrawn?.Invoke(drawn);
            }
            return drawn;
        }

        public int CostOf(CardInstance card) =>
            card == null || card.Data == null ? 0 : calculator != null ? calculator.Cost(card.Data) : card.Data.Cost;

        public bool CanPlay(CardInstance card) =>
            IsActive && card != null && card.Data != null && stats != null && stats.Energy >= CostOf(card) && Contains(card);

        /// <summary>카드를 낸다. 성공하면 true</summary>
        public bool TryPlay(CardInstance card)
        {
            if (!CanPlay(card))
            {
                if (IsActive && card != null && card.Data != null && stats != null && Contains(card) && stats.Energy < CostOf(card))
                    PlayRejected?.Invoke(card);
                return false;
            }
            stats.TrySpendEnergy(CostOf(card));
            hand.Remove(card);
            if (motions != null) motions.PlayCard(card.Data);
            var result = resolver != null ? resolver.Apply(card.Data) : default; // 효과마다 결투 기록(로그 창)에 남김
            if (battleLog != null) battleLog.Announce(CardEffectResolver.Describe(card.Data, result)); // 메시지 창에는 짧은 요약만
            if (card.Data.Exhaust && exhaustPile != null)
            {
                exhaustPile.Add(card);
                Log(string.Format(exhaustFormat, card.Data.DisplayName), BattleLogCategory.System);
            }
            else discardPile.Add(card);
            int bleed = statusProcessor != null ? statusProcessor.OnCardPlayed() : 0; // 출혈
            if (bleed > 0) Log(string.Format(bleedFormat, bleed), BattleLogCategory.StatusHeal);
            CardPlayed?.Invoke(card, result);
            return true;
        }

        void Log(string text, BattleLogCategory category)
        {
            if (battleLog != null) battleLog.Add(text, category);
        }

        /// <summary>내 턴 끝: 남은 손패를 버린 더미로</summary>
        public void EndTurn()
        {
            IsActive = false;
            foreach (var c in hand.TakeAll()) discardPile.Add(c);
            TurnEnded?.Invoke();
        }

        /// <summary>결투가 끝나 멈춤</summary>
        public void Stop() => IsActive = false;

        bool Contains(CardInstance card)
        {
            foreach (var c in hand.Cards) if (c == card) return true;
            return false;
        }
    }
}
