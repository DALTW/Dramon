using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>
    /// 스테이지 클리어 창: 클리어한 스테이지, 보상 골드·클리어 증표, 다음 스테이지 안내. [다음 스테이지] 버튼은 StageProgress.GoToNextStage에 연결.
    /// </summary>
    public class StageClearUI : MonoBehaviour, ILocalizedSource
    {
        [Header("번역")]
        [Tooltip("번역 표(CSV)에서 찾을 키 앞부분. 비워 두면 stageClear. 아래 문구 칸은 원문(한국어)이고, 화면에는 번역 표의 글자가 나와요")]
        [SerializeField] string locKey = "";

        [Header("연결")]
        [SerializeField] StageProgress stageProgress;
        [Tooltip("창을 닫을 때를 알려주는 단계 관리자")]
        [SerializeField] GamePhaseController phaseController;
        [Tooltip("클리어 창 (자식 Panel, 평소에는 꺼져 있음)")]
        [SerializeField] GameObject panel;
        [SerializeField] Text titleLabel;
        [SerializeField] Text rewardLabel;
        [SerializeField] Text nextLabel;
        [Tooltip("클리어 그림 칸 (그림이 비어 있으면 숨겨요). 스테이지 클리어 그림이 생기면 여기에 넣기")]
        [SerializeField] Image banner;
        [Tooltip("다음 스테이지 결투 수를 알려 줘요 (깨어난 둥지만 결투인지, 모든 둥지와 결투인지)")]
        [SerializeField] AwakenedNestPicker nestPicker;
        [Tooltip("클리어 증표 보상 (\"클리어 증표 +1\" 표시, 비우면 안 보임)")]
        [SerializeField] ClearTokenReward tokenReward;
        [Tooltip("다음 스테이지 최대 에너지에 에너지 강화를 더해서 보여 줘요")]
        [SerializeField] PlayerUpgrades playerUpgrades;

        [Header("문구")]
        [Tooltip("{0} = 클리어한 스테이지")]
        [SerializeField] string titleFormat = "{0} 스테이지 클리어!";
        [Tooltip("{0} = 보상 골드")]
        [SerializeField] string rewardFormat = "클리어 보상  {0}G";
        [Tooltip("보상 뒤에 붙는 클리어 증표. {0} = 받은 증표 수")]
        [SerializeField] string tokenRewardFormat = "  ·  클리어 증표 +{0}";
        [Tooltip("{0} = 다음 스테이지, {1}×{2} = 숲 크기, {3} = 둥지, {4} = 결투, {5} = 최대 에너지 (에너지 강화 포함)")]
        [TextArea(2, 3)]
        [SerializeField] string nextFormat = "다음: {0} 스테이지\n숲 {1}×{2} · 둥지 {3} · 결투 {4} · 에너지 {5}";

        [Header("임시 에셋 표시")]
        [Tooltip("임시로 채운 자리 메모 (정식 그림을 넣으면 지워도 돼요)")]
        [TextArea(1, 3)]
        [SerializeField] string tempAssetNote = "임시: 기본 창(UI_Window_9Slice)과 글자만 씀. 스테이지 클리어 그림(Banner 칸)이 비어 있음";

        public string TempAssetNote => tempAssetNote;
        bool hasResult;

        void OnEnable()
        {
            if (stageProgress != null) stageProgress.StageCleared += Show;
            if (phaseController != null) phaseController.PhaseChanged += HandlePhaseChanged;
            if (playerUpgrades != null) playerUpgrades.Changed += RefreshNext;
            Loc.Changed += HandleLanguageChanged;
            if (panel != null) panel.SetActive(false);
        }

        void OnDisable()
        {
            if (stageProgress != null) stageProgress.StageCleared -= Show;
            if (phaseController != null) phaseController.PhaseChanged -= HandlePhaseChanged;
            if (playerUpgrades != null) playerUpgrades.Changed -= RefreshNext;
            Loc.Changed -= HandleLanguageChanged;
        }

        int lastStage, lastGold;

        // 창이 떠 있을 때 언어를 바꾸면 그 언어로 다시 써요
        void HandleLanguageChanged()
        {
            if (hasResult && panel != null && panel.activeSelf) Show(lastStage, lastGold);
        }

        void Show(int stage, int gold)
        {
            lastStage = stage;
            lastGold = gold;
            if (titleLabel != null) titleLabel.text = F("title", titleFormat, stage);
            if (rewardLabel != null)
            {
                string reward = F("reward", rewardFormat, gold);
                if (tokenReward != null && tokenReward.TokensPerClear > 0) reward += F("tokenReward", tokenRewardFormat, tokenReward.TokensPerClear);
                rewardLabel.text = reward;
            }
            hasResult = true;
            RefreshNext();
            if (banner != null) banner.gameObject.SetActive(banner.sprite != null);
            if (panel != null) panel.SetActive(true);
        }

        /// <summary>다음 스테이지 안내 (상점에서 에너지 강화를 하면 다시 계산)</summary>
        void RefreshNext()
        {
            if (!hasResult || nextLabel == null || stageProgress == null) return;
            var n = stageProgress.Next;
            int duels = nestPicker != null ? nestPicker.DuelCount(n) : n.awakened;
            int energy = n.maxEnergy + (playerUpgrades != null ? playerUpgrades.GetBonus(UpgradeStat.MaxEnergy) : 0);
            nextLabel.text = F("nextInfo", nextFormat, n.stage, n.width, n.height, n.nests, duels, energy);
        }

        void HandlePhaseChanged(GamePhase phase)
        {
            if (phase == GamePhase.LemonMarking || phase == GamePhase.GameOver) hasResult = false;
            // 상점에 다녀오면 (상점 → 스테이지 클리어) 창을 다시 보여 줌
            if (panel != null) panel.SetActive(phase == GamePhase.StageClear && hasResult);
        }

        // ── 번역 ──
        const string LocDefault = "stageClear";
        string K(string suffix) => Loc.Key(locKey, LocDefault, suffix);
        string L(string suffix, string original) => Loc.GetOr(K(suffix), original);
        string F(string suffix, string original, params object[] args) => Loc.FormatOr(K(suffix), original, args);

        public void CollectLocEntries(List<LocEntry> into)
        {
            into.Add(new LocEntry(K("title"), titleFormat));
            into.Add(new LocEntry(K("reward"), rewardFormat));
            into.Add(new LocEntry(K("tokenReward"), tokenRewardFormat));
            into.Add(new LocEntry(K("nextInfo"), nextFormat));
        }
    }
}
