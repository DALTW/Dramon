using System;
using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>
    /// 카드 목록의 한 줄 (카드 구매·카드 강화·덱 보기 탭이 같이 씀): 카드 그림·이름·코스트·설명·정보·가격·버튼·못 하는 이유.
    /// 카드 그림은 완성 카드 이미지, 없으면 종류별 틀 + 단색 배경 + 카드 그림 + 틀(위) (손패 카드와 같은 방식, 예: 동전).
    /// (Prefabs/UI/Shop/ShopCardRow, 카드 강화 탭은 Variant ShopCardUpgradeRow — 버튼 위 미리보기 줄이 더 있음)
    /// </summary>
    public class ShopCardRow : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] Image cardImage;
        [SerializeField] Text nameLabel;
        [SerializeField] Text costLabel;
        [SerializeField] Text descriptionLabel;
        [SerializeField] Text infoLabel;
        [SerializeField] Text priceLabel;
        [SerializeField] Text reasonLabel;
        [SerializeField] Button actionButton;
        [Tooltip("버튼 글자")]
        [SerializeField] Text actionLabel;
        [Tooltip("버튼 위 작은 안내 (카드 강화 탭의 \"사용될 비늘: …\", 없으면 비워 둬요)")]
        [SerializeField] Text previewLabel;

        [Header("완성 카드 이미지가 없을 때 (틀 + 그림)")]
        [Tooltip("틀 안 그림 자리 (CardImage의 자식, 틀의 그림 창 위치)")]
        [SerializeField] Image cardArt;
        [Tooltip("그림 칸 뒤 단색 배경 (그림의 투명한 부분으로 뒤가 비치지 않게). 색은 이 Image의 Color")]
        [SerializeField] Image cardArtBackground;
        [Tooltip("그림 위에 한 번 더 그리는 틀 (그림 칸 밖으로 나온 배경을 틀이 가려요)")]
        [SerializeField] Image cardFrameOverlay;
        [Tooltip("종류별 카드 틀 (손패 카드 CardView와 같은 그림)")]
        [SerializeField] Sprite attackFrame;
        [SerializeField] Sprite defenseFrame;
        [SerializeField] Sprite specialFrame;
        [SerializeField] Sprite powerFrame;

        [Header("코스트 색")]
        [Tooltip("강화로 코스트가 기본보다 낮아졌을 때 코스트 숫자 색 (손패 카드와 같은 진한 초록)")]
        [SerializeField] Color reducedCostColor = new Color(0.04f, 0.38f, 0.06f);

        [Header("버튼 색")]
        [SerializeField] Color enabledButtonColor = Color.white;
        [SerializeField] Color disabledButtonColor = new Color(0.55f, 0.52f, 0.48f, 1f);

        public CardData Card { get; private set; }

        /// <summary>코스트 숫자 글자: 기본 코스트보다 낮으면 초록색으로 감쌈</summary>
        public string CostNumber(int cost, int baseCost) =>
            cost < baseCost ? $"<color=#{ColorUtility.ToHtmlStringRGB(reducedCostColor)}>{cost}</color>" : cost.ToString();

        public void Setup(CardData card, string name, string cost, string description, string info, string price, string reason,
            string buttonText, bool canAct, Action<CardData> action)
        {
            Card = card;
            ShowCardImage(card);
            if (nameLabel != null) nameLabel.text = name;
            if (costLabel != null) costLabel.text = cost;
            if (descriptionLabel != null) descriptionLabel.text = description;
            if (infoLabel != null) infoLabel.text = info;
            if (priceLabel != null) priceLabel.text = price;
            if (reasonLabel != null) reasonLabel.text = reason;
            if (actionButton != null)
            {
                actionButton.gameObject.SetActive(action != null);
                actionButton.interactable = canAct;
                if (actionButton.image != null) actionButton.image.color = canAct ? enabledButtonColor : disabledButtonColor;
                actionButton.onClick.RemoveAllListeners();
                if (action != null) actionButton.onClick.AddListener(() => action(card));
            }
            if (actionLabel != null && buttonText != null) actionLabel.text = buttonText;
            SetPreview("");
        }

        /// <summary>완성 카드 이미지가 있으면 그것, 없으면 종류별 틀 + 그림 (틀이 없으면 그림만)</summary>
        void ShowCardImage(CardData card)
        {
            if (cardImage == null) return;
            Sprite frame = card != null && card.ComposedImage == null ? FrameFor(card.Type) : null;
            bool framed = frame != null && cardArt != null;
            var sprite = card == null ? null
                : card.ComposedImage != null ? card.ComposedImage
                : framed ? frame : card.Art;
            cardImage.sprite = sprite;
            cardImage.enabled = sprite != null;
            if (cardArt != null)
            {
                cardArt.sprite = framed ? card.Art : null;
                cardArt.enabled = framed && card.Art != null;
            }
            if (cardArtBackground != null) cardArtBackground.enabled = framed;
            if (cardFrameOverlay != null)
            {
                cardFrameOverlay.sprite = framed ? frame : null;
                cardFrameOverlay.enabled = framed;
            }
        }

        Sprite FrameFor(CardType type)
        {
            switch (type)
            {
                case CardType.Defense: return defenseFrame;
                case CardType.Special: return specialFrame;
                case CardType.Power: return powerFrame;
                default: return attackFrame;
            }
        }

        /// <summary>버튼 위 작은 안내 글 (미리보기 칸이 없는 줄이면 무시)</summary>
        public void SetPreview(string text)
        {
            if (previewLabel == null) return;
            previewLabel.text = text ?? "";
            previewLabel.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }
    }
}
