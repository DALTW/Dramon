using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 카드 결투 진행: 결투 시작(체력·덱 준비) → 내 턴 ↔ 드래곤 턴 반복 → 드래곤 체력 0이면 승리, 내 체력 0이면 패배.
    /// 등장 연출이 끝나면 DuelSession이 Begin을 부르고, 끝나면 DuelSession.Win / Lose를 부른다.
    /// </summary>
    public class CardBattleController : MonoBehaviour, ILocalizedSource
    {
        [Header("번역")]
        [Tooltip("번역 표(CSV)에서 찾을 키 앞부분. 비워 두면 log.duel. 아래 문구 칸은 원문(한국어)이고, 화면에는 번역 표의 글자가 나와요")]
        [SerializeField] string locKey = "";

        [Header("연결 — 진행")]
        [SerializeField] BattleRules rules;
        [SerializeField] DuelSession session;
        [Tooltip("게임 오버·다시 시작이면 결투를 멈춰요")]
        [SerializeField] GamePhaseController phaseController;
        [SerializeField] PlayerTurn playerTurn;
        [SerializeField] DragonTurn dragonTurn;
        [SerializeField] DragonIntentPicker intent;
        [SerializeField] DragonActionExecutor dragonActions;

        [Header("연결 — 덱·수치")]
        [SerializeField] PlayerDeck playerDeck;
        [SerializeField] DrawPile drawPile;
        [SerializeField] DiscardPile discardPile;
        [SerializeField] ExhaustPile exhaustPile;
        [SerializeField] Hand hand;
        [SerializeField] PlayerBattleStats playerStats;
        [SerializeField] DragonBattleStats dragonStats;

        [Header("연결 — 상태·배율 (v3)")]
        [Tooltip("드래곤 체력·공격 배율 (스테이지·결투 순서·보스)")]
        [SerializeField] DragonScaling scaling;
        [Tooltip("스테이지별 최대 에너지·뽑기 장수. 비우면 BattleRules 값")]
        [SerializeField] StageRules stageRules;
        [Tooltip("화상·중독 등 내 턴 끝 처리")]
        [SerializeField] StatusEffectProcessor statusProcessor;
        [SerializeField] StatusEffects playerStatus;
        [SerializeField] StatusEffects dragonStatus;
        [Tooltip("체력 증가 강화를 시작 체력에 더해요")]
        [SerializeField] PlayerUpgrades playerUpgrades;
        [Tooltip("검사 저체력 표시 등에 씀")]
        [SerializeField] HeroBattlerView hero;

        [Header("연결 — 화면")]
        [Tooltip("카드 결투 화면 묶음 (손패·에너지·더미·턴 종료, 평소에는 꺼짐)")]
        [SerializeField] GameObject battleRoot;
        [SerializeField] PlayerHealthUI playerHealthUI;
        [Tooltip("결투 기록 (결투가 시작되면 비우고 턴 구분·예고·승패를 남겨요)")]
        [SerializeField] BattleLog battleLog;
        [Tooltip("임시 승패 버튼을 테스트로 보일 때 씀")]
        [SerializeField] DuelScreenUI duelScreen;

        [Header("진행")]
        [Tooltip("켜면 등장 연출이 끝난 뒤 카드 결투를 시작해요. 끄면 예전처럼 임시 승패 버튼만")]
        [SerializeField] bool useCardBattle = true;
        [Tooltip("내 턴이 시작되기 전 잠깐 기다리는 시간(초)")]
        [Min(0f)]
        [SerializeField] float turnStartDelay = 0.2f;
        [Tooltip("내 턴 끝에 화상·중독 문구를 보여 주는 시간(초)")]
        [Min(0f)]
        [SerializeField] float statusTickDelay = 0.6f;
        [Tooltip("체력이 이 비율 아래면 검사가 지친 모습 (0이면 끔)")]
        [Range(0f, 1f)]
        [SerializeField] float lowHealthRatio = 0.3f;
        [Tooltip("드래곤이 쓰러진 뒤 승리 처리까지(초)")]
        [Min(0f)]
        [SerializeField] float endDelay = 0.6f;

        [Header("문구")]
        [Tooltip("내 턴 시작. {0} = 드래곤 이름, {1} = 다음 행동, {2} = 수치")]
        [SerializeField] string intentFormat = "{0}이(가) {1} {2}을(를) 준비한다";

        [Header("기록 문구 (로그 창)")]
        [Tooltip("결투 시작. {0} = 드래곤 이름, {1} = 드래곤 체력, {2} = 덱 장수")]
        [SerializeField] string duelStartFormat = "{0}와(과) 결투 시작! (드래곤 체력 {1}, 덱 {2}장을 섞음)";
        [Tooltip("내 턴 구분 줄. {0} = 턴")]
        [SerializeField] string playerTurnSeparator = "── {0}턴 · 내 차례 ──";
        [Tooltip("드래곤 턴 구분 줄. {0} = 턴")]
        [SerializeField] string dragonTurnSeparator = "── {0}턴 · 드래곤 차례 ──";
        [Tooltip("기습 결투에서 드래곤이 먼저 행동할 때 구분 줄")]
        [SerializeField] string dragonFirstSeparator = "── 기습! 드래곤 선공 ──";
        [Tooltip("승리. {0} = 드래곤 이름")]
        [SerializeField] string winFormat = "승리! {0}을(를) 쓰러뜨렸다";
        [Tooltip("패배. {0} = 드래곤 이름")]
        [SerializeField] string loseFormat = "패배… {0}에게 쓰러졌다";

        [Header("테스트 (에디터에서만, Play 중 Inspector 버튼)")]
        [Tooltip("[손패에 넣기] 버튼으로 넣을 카드")]
        [SerializeField] CardData testCard;

        bool running;
        bool endTurnRequested;
        Coroutine loop;

        public bool UseCardBattle => useCardBattle;
        public bool IsRunning => running;
        public bool IsPlayerTurn => running && playerTurn != null && playerTurn.IsActive;
        public int Turn { get; private set; }
        /// <summary>이번 결투 최대 에너지 = 스테이지 기본 최대 에너지(보통 3) + 에너지 강화</summary>
        public int MaxEnergy => BaseMaxEnergy + (playerUpgrades != null ? playerUpgrades.GetBonus(UpgradeStat.MaxEnergy) : 0);
        /// <summary>강화 전 스테이지 기본 최대 에너지</summary>
        public int BaseMaxEnergy => stageRules != null && scaling != null ? stageRules.Get(scaling.Stage).maxEnergy : rules != null ? rules.EnergyPerTurn : 3;
        /// <summary>이번 결투 턴마다 뽑는 장수 (최대 에너지에 따라: 3~4는 5장, 5~6은 6장)</summary>
        public int DrawPerTurn => stageRules != null ? stageRules.DrawFor(MaxEnergy) : rules != null ? rules.DrawPerTurn : 5;

        /// <summary>결투 상태가 바뀔 때 (시작·끝·턴 변경)</summary>
        public event Action StateChanged;

        void OnEnable()
        {
            if (phaseController != null) phaseController.PhaseChanged += HandlePhaseChanged;
            if (playerStats != null) playerStats.Died += HandlePlayerDied;
            if (dragonStats != null) dragonStats.Died += HandleDragonDied;
            if (playerStats != null) playerStats.Changed += HandlePlayerChanged;
            HideUI();
        }

        void OnDisable()
        {
            if (phaseController != null) phaseController.PhaseChanged -= HandlePhaseChanged;
            if (playerStats != null) playerStats.Died -= HandlePlayerDied;
            if (dragonStats != null) dragonStats.Died -= HandleDragonDied;
            if (playerStats != null) playerStats.Changed -= HandlePlayerChanged;
        }

        /// <summary>카드 결투 시작 (등장 연출이 끝난 뒤 DuelSession이 호출)</summary>
        public void Begin(DragonSpecies species) => Begin(species, false);

        /// <summary>카드 결투 시작. dragonStrikesFirst면 내 첫 턴 전에 드래곤이 행동 순서의 첫 행동을 한 번 먼저 해요 (기습 결투)</summary>
        public void Begin(DragonSpecies species, bool dragonStrikesFirst)
        {
            Abort();
            running = true;
            Turn = 0;
            if (battleLog != null) battleLog.Clear();

            int bonusHealth = playerUpgrades != null ? playerUpgrades.GetBonus(UpgradeStat.MaxHealth) : 0;
            playerStats.ResetForDuel((rules != null ? rules.StartHealth : 50) + bonusHealth);
            dragonStats.ResetForDuel(scaling != null ? scaling.MaxHealth(species) : species != null ? species.MaxHealth : 1);
            if (playerStatus != null) playerStatus.ClearAll();
            if (dragonStatus != null) dragonStatus.ClearAll();
            playerTurn.ResetForDuel();
            intent.ResetFor(species);

            drawPile.Clear();
            discardPile.Clear();
            exhaustPile.Clear();
            hand.Clear();
            var cards = new List<CardInstance>();
            foreach (var data in playerDeck.BuildCardList()) cards.Add(new CardInstance(data));
            drawPile.AddAndShuffle(cards);
            if (battleLog != null)
                battleLog.Add(F("start", duelStartFormat, species != null ? species.LocalizedName : Loc.GetOr("ui.common.dragon", "드래곤"), dragonStats.MaxHealth, cards.Count),
                    BattleLogCategory.System);

            if (battleRoot != null) battleRoot.SetActive(true);
            if (playerHealthUI != null) playerHealthUI.Show();
            loop = StartCoroutine(Loop(dragonStrikesFirst));
            StateChanged?.Invoke();
        }

        /// <summary>[턴 종료] 버튼</summary>
        public void RequestEndTurn()
        {
            if (IsPlayerTurn) endTurnRequested = true;
        }

        IEnumerator Loop(bool dragonFirst)
        {
            if (dragonFirst)
            {
                // 기습: 드래곤이 첫 행동을 먼저 하고, 다음 드래곤 턴에는 그다음 행동부터
                if (turnStartDelay > 0f) yield return new WaitForSeconds(turnStartDelay);
                if (battleLog != null) battleLog.AddSeparator(L("dragonFirst", dragonFirstSeparator));
                ShowIntent();
                StateChanged?.Invoke();
                yield return dragonTurn.Run();
                if (!running) yield break;
            }
            while (running)
            {
                Turn++;
                if (turnStartDelay > 0f) yield return new WaitForSeconds(turnStartDelay);
                if (battleLog != null) battleLog.AddSeparator(F("playerTurn", playerTurnSeparator, Turn));
                ShowIntent();
                endTurnRequested = false;
                playerTurn.BeginTurn(MaxEnergy, DrawPerTurn);
                StateChanged?.Invoke();
                while (running && !endTurnRequested) yield return null;
                if (!running) yield break;

                playerTurn.EndTurn();
                StateChanged?.Invoke();
                if (statusProcessor != null)
                {
                    var lines = statusProcessor.OnPlayerTurnEnd(); // 화상·중독 (상태가 줄고 풀리는 건 BattleStatusLogger가 남김)
                    if (lines.Count > 0)
                    {
                        if (battleLog != null) foreach (var line in lines) battleLog.Add(line, BattleLogCategory.StatusHeal, true);
                        if (statusTickDelay > 0f) yield return new WaitForSeconds(statusTickDelay);
                    }
                    if (!running) yield break;
                }
                if (battleLog != null) battleLog.AddSeparator(F("dragonTurn", dragonTurnSeparator, Turn));
                yield return dragonTurn.Run();
            }
        }

        void ShowIntent()
        {
            var action = intent.Current;
            var species = intent.Species;
            if (battleLog == null || action == null || species == null) return;
            int value = dragonActions.DamageOf(action);
            string amount = action.Type == DragonActionType.MultiHit ? dragonActions.MultiHitLabel(action) : value.ToString();
            battleLog.Add(F("intent", intentFormat, species.LocalizedName, action.LocalizedName, amount), BattleLogCategory.Dragon, true);
        }

        void HandlePlayerChanged()
        {
            if (hero == null || playerStats == null || !running) return;
            hero.SetLowHealth(lowHealthRatio > 0f && playerStats.Health < playerStats.MaxHealth * lowHealthRatio);
        }

        void HandleDragonDied()
        {
            if (!running) return;
            StartCoroutine(Finish(true));
        }

        void HandlePlayerDied()
        {
            if (!running) return;
            StartCoroutine(Finish(false));
        }

        IEnumerator Finish(bool won)
        {
            running = false;
            if (loop != null) StopCoroutine(loop);
            loop = null;
            playerTurn.Stop();
            StateChanged?.Invoke();
            if (endDelay > 0f) yield return new WaitForSeconds(endDelay);
            else yield return null; // 마지막 카드·공격의 기록 줄이 승패 줄보다 먼저 남도록
            if (battleLog != null)
            {
                string dragonName = intent != null && intent.Species != null ? intent.Species.LocalizedName : Loc.GetOr("ui.common.dragon", "드래곤");
                battleLog.Add(won ? F("win", winFormat, dragonName) : F("lose", loseFormat, dragonName), BattleLogCategory.System, true);
            }
            HideUI();
            ClearPiles();
            if (session == null) yield break;
            if (won) session.Win();
            else session.Lose();
        }

        /// <summary>결투를 바로 멈춘다 (게임 오버·다시 시작·숲으로)</summary>
        public void Abort()
        {
            StopAllCoroutines();
            loop = null;
            bool was = running;
            running = false;
            if (playerTurn != null) playerTurn.Stop();
            HideUI();
            ClearPiles();
            if (was) StateChanged?.Invoke();
        }

        void HideUI()
        {
            if (battleRoot != null) battleRoot.SetActive(false);
            if (playerHealthUI != null) playerHealthUI.Hide();
        }

        void ClearPiles()
        {
            if (hand != null) hand.Clear();
            if (drawPile != null) drawPile.Clear();
            if (discardPile != null) discardPile.Clear();
            if (exhaustPile != null) exhaustPile.Clear();
        }

        void HandlePhaseChanged(GamePhase phase)
        {
            if (phase == GamePhase.GameOver || phase == GamePhase.LemonMarking || phase == GamePhase.SwordHunt) Abort();
        }

        // ── 테스트 (에디터에서만) ─────────────
        public void TestDragonHealthToOne()
        {
            if (Application.isEditor && running) dragonStats.SetHealth(1);
        }

        public void TestToggleInvincible()
        {
            if (Application.isEditor) playerStats.TestInvincible = !playerStats.TestInvincible;
        }

        public void TestEnergy99()
        {
            if (Application.isEditor && running) playerStats.AddEnergy(99 - playerStats.Energy);
        }

        public void TestAddCardToHand()
        {
            if (!Application.isEditor || !running || testCard == null || hand.IsFull) return;
            hand.Add(new CardInstance(testCard));
        }

        /// <summary>테스트: 플레이어에게 상태 효과 주기</summary>
        public void TestAddPlayerStatus(StatusType type, int amount)
        {
            if (Application.isEditor && running && playerStatus != null) playerStatus.Add(type, amount);
        }

        /// <summary>테스트: 드래곤에게 산미 주기</summary>
        public void TestAddDragonSour(int amount)
        {
            if (Application.isEditor && running && dragonStatus != null) dragonStatus.Add(StatusType.Sour, amount);
        }

        /// <summary>테스트: 드래곤에게 방어 주기 (막힌 피해 기록 확인용, 드래곤 턴이 시작되면 사라져요)</summary>
        public void TestAddDragonBlock(int amount)
        {
            if (Application.isEditor && running && dragonStats != null) dragonStats.GainBlock(amount);
        }

        /// <summary>테스트: 드래곤의 다음 예고 행동을 그 드래곤의 숨결로 바꾸기 (숨결 이펙트·피해 타이밍 확인용)</summary>
        public void TestForceBreath()
        {
            if (!Application.isEditor || !running || intent == null || intent.Species == null) return;
            foreach (var a in intent.Species.BattleActions)
            {
                if (a == null || a.Type != DragonActionType.Breath) continue;
                intent.JumpTo(a);
                return;
            }
        }

        public void TestToggleTempButtons()
        {
            if (!Application.isEditor || duelScreen == null) return;
            duelScreen.TestShowTempButtons = !duelScreen.TestShowTempButtons;
            duelScreen.SetButtonsVisible(running || (session != null && session.InDuel));
        }

        // ── 번역 ──
        const string LocDefault = "log.duel";
        string K(string suffix) => Loc.Key(locKey, LocDefault, suffix);
        string L(string suffix, string original) => Loc.GetOr(K(suffix), original);
        string F(string suffix, string original, params object[] args) => Loc.FormatOr(K(suffix), original, args);

        public void CollectLocEntries(List<LocEntry> into)
        {
            into.Add(new LocEntry(K("intent"), intentFormat));
            into.Add(new LocEntry(K("start"), duelStartFormat));
            into.Add(new LocEntry(K("playerTurn"), playerTurnSeparator));
            into.Add(new LocEntry(K("dragonTurn"), dragonTurnSeparator));
            into.Add(new LocEntry(K("dragonFirst"), dragonFirstSeparator));
            into.Add(new LocEntry(K("win"), winFormat));
            into.Add(new LocEntry(K("lose"), loseFormat));
        }
    }
}
