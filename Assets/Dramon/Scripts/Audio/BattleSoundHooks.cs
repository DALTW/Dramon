using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 카드 결투 소리: 카드(뽑기·섞기·올리기·내기·에너지 부족), 턴, 검사 동작, 맞음·막음·회복, 드래곤 행동·숨결(종마다),
    /// 상태 효과, 드래곤 쓰러짐, 전리품, 보스 분노.
    /// </summary>
    public class BattleSoundHooks : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] SfxPlayer sfx;
        [SerializeField] PlayerTurn playerTurn;
        [SerializeField] DrawPile drawPile;
        [SerializeField] HandView hand;
        [SerializeField] HeroBattlerView hero;
        [SerializeField] PlayerBattleStats playerStats;
        [SerializeField] DragonBattleStats dragonStats;
        [SerializeField] StatusEffects playerStatus;
        [SerializeField] StatusEffects dragonStatus;
        [SerializeField] DragonActionExecutor dragonActions;
        [SerializeField] DuelSession duelSession;
        [SerializeField] BossFight bossFight;

        [Header("카드 · 턴")]
        [SerializeField] string cardDraw = "SFX_Card_Draw";
        [SerializeField] string cardShuffle = "SFX_Card_Shuffle";
        [SerializeField] string cardHover = "SFX_Card_Hover";
        [SerializeField] string cardPlay = "SFX_Card_Play";
        [SerializeField] string cardNoEnergy = "SFX_Card_NoEnergy";
        [SerializeField] string turnStart = "SFX_Turn_Start";
        [SerializeField] string turnEnd = "SFX_Turn_End";

        [Header("검사 동작")]
        [SerializeField] string heroSlash = "SFX_Hero_Slash";
        [SerializeField] string heroBlock = "SFX_Hero_Block";
        [SerializeField] string heroRoll = "SFX_Hero_Roll";
        [SerializeField] string heroLemonThrow = "SFX_Hero_LemonThrow";
        [SerializeField] string heroLemonSqueeze = "SFX_Hero_LemonSqueeze";
        [SerializeField] string heroHerb = "SFX_Hero_Herb";
        [Tooltip("검사 '카드 뽑기' 동작 소리 (비우면 카드 뽑기 소리만)")]
        [SerializeField] string heroDrawCard = "";
        [SerializeField] string heroHit = "SFX_Hero_Hit";
        [SerializeField] string heroDefeat = "SFX_Hero_Defeat";

        [Header("맞음 · 막음 · 회복")]
        [SerializeField] string hitDragon = "SFX_Hit_Dragon";
        [SerializeField] string blockAbsorb = "SFX_Block_Absorb";
        [SerializeField] string heal = "SFX_Heal";

        [Header("드래곤")]
        [SerializeField] string dragonClaw = "SFX_Dragon_Claw";
        [SerializeField] string dragonDefend = "SFX_Dragon_Defend";
        [SerializeField] string dragonHeal = "SFX_Dragon_Heal";
        [SerializeField] string dragonBuff = "SFX_Dragon_Buff";
        [SerializeField] string dragonDefeat = "SFX_Dragon_Defeat";
        [Tooltip("숨결 소리 크기 (숨결 소리는 각 DragonSpecies의 '숨결 소리' 칸)")]
        [Range(0f, 1f)] [SerializeField] float breathVolume = 1f;

        [Header("상태 · 전리품 · 보스")]
        [Tooltip("상태 효과가 걸릴 때 소리 키 앞부분 (뒤에 Sour, Burn … 이 붙어요)")]
        [SerializeField] string statusPrefix = "SFX_Status_";
        [SerializeField] string lootDrop = "SFX_Loot_Drop";
        [SerializeField] string bossRage = "SFX_Boss_Rage";

        void OnEnable()
        {
            if (playerTurn != null)
            {
                playerTurn.CardsDrawn += HandleDrawn;
                playerTurn.CardPlayed += HandlePlayed;
                playerTurn.PlayRejected += HandleRejected;
                playerTurn.TurnStarted += HandleTurnStart;
                playerTurn.TurnEnded += HandleTurnEnd;
            }
            if (drawPile != null) drawPile.Shuffled += HandleShuffled;
            if (hand != null) hand.CardHovered += HandleHover;
            if (hero != null) hero.ActionPlayed += HandleHero;
            if (playerStats != null) { playerStats.Damaged += HandlePlayerDamaged; playerStats.Healed += HandleHealed; }
            if (dragonStats != null) { dragonStats.Damaged += HandleDragonDamaged; dragonStats.Died += HandleDragonDied; }
            if (playerStatus != null) playerStatus.Added += HandleStatus;
            if (dragonStatus != null) dragonStatus.Added += HandleStatus;
            if (dragonActions != null) dragonActions.ActionStarted += HandleDragonAction;
            if (duelSession != null) duelSession.LootGranted += HandleLoot;
            if (bossFight != null) bossFight.EnrageStarted += HandleRage;
        }

        void OnDisable()
        {
            if (playerTurn != null)
            {
                playerTurn.CardsDrawn -= HandleDrawn;
                playerTurn.CardPlayed -= HandlePlayed;
                playerTurn.PlayRejected -= HandleRejected;
                playerTurn.TurnStarted -= HandleTurnStart;
                playerTurn.TurnEnded -= HandleTurnEnd;
            }
            if (drawPile != null) drawPile.Shuffled -= HandleShuffled;
            if (hand != null) hand.CardHovered -= HandleHover;
            if (hero != null) hero.ActionPlayed -= HandleHero;
            if (playerStats != null) { playerStats.Damaged -= HandlePlayerDamaged; playerStats.Healed -= HandleHealed; }
            if (dragonStats != null) { dragonStats.Damaged -= HandleDragonDamaged; dragonStats.Died -= HandleDragonDied; }
            if (playerStatus != null) playerStatus.Added -= HandleStatus;
            if (dragonStatus != null) dragonStatus.Added -= HandleStatus;
            if (dragonActions != null) dragonActions.ActionStarted -= HandleDragonAction;
            if (duelSession != null) duelSession.LootGranted -= HandleLoot;
            if (bossFight != null) bossFight.EnrageStarted -= HandleRage;
        }

        void Play(string key) { if (sfx != null && !string.IsNullOrEmpty(key)) sfx.Play(key); }

        void HandleDrawn(int count) => Play(cardDraw);
        void HandleShuffled() => Play(cardShuffle);
        void HandleHover() => Play(cardHover);
        void HandlePlayed(CardInstance card, CardEffectResolver.Result result) => Play(cardPlay);
        void HandleRejected(CardInstance card) => Play(cardNoEnergy);
        void HandleTurnStart() => Play(turnStart);
        void HandleTurnEnd() => Play(turnEnd);

        void HandleHero(HeroAction action)
        {
            switch (action)
            {
                case HeroAction.Slash: Play(heroSlash); break;
                case HeroAction.Block: Play(heroBlock); break;
                case HeroAction.Roll: Play(heroRoll); break;
                case HeroAction.LemonThrow: Play(heroLemonThrow); break;
                case HeroAction.LemonSqueeze: Play(heroLemonSqueeze); break;
                case HeroAction.Herb: Play(heroHerb); break;
                case HeroAction.DrawCard: Play(heroDrawCard); break;
                case HeroAction.Hit: Play(heroHit); break;
                case HeroAction.Defeat: Play(heroDefeat); break;
            }
        }

        // 검사가 맞은 소리는 검사 '피격' 동작이 내고, 여기서는 방어로 전부 막았을 때만
        void HandlePlayerDamaged(int blocked, int lost) { if (lost == 0 && blocked > 0) Play(blockAbsorb); }
        void HandleHealed(int amount) => Play(heal);

        void HandleDragonDamaged(int blocked, int lost)
        {
            if (lost > 0) Play(hitDragon);
            else if (blocked > 0) Play(blockAbsorb);
        }

        void HandleDragonDied() => Play(dragonDefeat);
        void HandleStatus(StatusType type, int amount) => Play(statusPrefix + type);
        void HandleLoot(DragonSpecies species, System.Collections.Generic.IReadOnlyList<LootEntry> loot) => Play(lootDrop);
        void HandleRage() => Play(bossRage);

        void HandleDragonAction(DragonSpecies species, DragonActionData action)
        {
            if (action == null) return;
            switch (action.Type)
            {
                case DragonActionType.Claw:
                case DragonActionType.MultiHit: Play(dragonClaw); break;
                case DragonActionType.Breath:
                    if (sfx != null && species != null && species.BreathSound != null) sfx.PlayClip(species.BreathSound, breathVolume);
                    break;
                case DragonActionType.Defend: Play(dragonDefend); break;
                case DragonActionType.Heal: Play(dragonHeal); break;
                case DragonActionType.Buff: Play(dragonBuff); break;
            }
        }
    }
}
