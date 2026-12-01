using System.Collections.Generic;
using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 손패 카드에 마우스를 올렸을 때, 에너지가 모자라 낼 수 없는 카드면 설명 창에 "에너지 4 필요"를 알려 준다.
    /// 낼 수 있거나, 카드 데이터에서 "Show Energy Short Tooltip"을 끈 카드(드래곤 슬레이어)면 설명 창을 띄우지 않는다.
    /// CardView Prefab에 TooltipTrigger와 함께 붙어 있어요.
    /// </summary>
    public class CardEnergyTooltipSource : MonoBehaviour, ITooltipSource, ILocalizedSource
    {
        [Header("번역")]
        [Tooltip("번역 표(CSV)에서 찾을 키 앞부분. 비워 두면 battle.energyTooltip. 아래 문구 칸은 원문(한국어)이고, 화면에는 번역 표의 글자가 나와요")]
        [SerializeField] string locKey = "";

        [Header("연결")]
        [Tooltip("이 카드 (비우면 같은 오브젝트에서 찾아요)")]
        [SerializeField] CardView card;

        [Header("문구")]
        [Tooltip("제목. {0} = 필요한 에너지, {1} = 지금 에너지")]
        [SerializeField] string titleFormat = "에너지 {0} 필요";
        [Tooltip("본문. {0} = 필요한 에너지, {1} = 지금 에너지")]
        [SerializeField] string bodyFormat = "지금 에너지 {1}. 에너지가 모자라 낼 수 없어요.";

        public bool TryGetTooltip(out string title, out string body)
        {
            title = body = null;
            if (card == null) card = GetComponent<CardView>();
            var hand = card != null ? card.Owner : null;
            if (hand == null || card.Card == null || hand.IsDragging(card)) return false;
            if (card.Card.Data != null && !card.Card.Data.ShowEnergyShortTooltip) return false;
            int energy = hand.EnergyNow;
            int cost = hand.EnergyCostOf(card.Card);
            if (energy < 0 || cost <= energy) return false;
            title = F("title", titleFormat, cost, energy);
            body = F("body", bodyFormat, cost, energy);
            return true;
        }

        // ── 번역 ──
        const string LocDefault = "battle.energyTooltip";
        string K(string suffix) => Loc.Key(locKey, LocDefault, suffix);
        string L(string suffix, string original) => Loc.GetOr(K(suffix), original);
        string F(string suffix, string original, params object[] args) => Loc.FormatOr(K(suffix), original, args);

        public void CollectLocEntries(List<LocEntry> into)
        {
            into.Add(new LocEntry(K("title"), titleFormat));
            into.Add(new LocEntry(K("body"), bodyFormat));
        }
    }
}
