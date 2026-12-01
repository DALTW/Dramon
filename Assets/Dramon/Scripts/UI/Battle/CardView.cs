using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>
    /// 카드 한 장의 모습: 틀(종류별) + 그림 + 이름 + 코스트 + 설명. 완성 카드 그림이 있으면 그것을 쓴다.
    /// 손패에서는 마우스 올림·클릭·드래그를 HandView에 알린다. (Prefabs/UI/Battle/CardView)
    /// </summary>
    public class CardView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Header("연결")]
        [Tooltip("틀 (완성 카드가 있으면 완성 카드를 그려요)")]
        [SerializeField] Image frame;
        [Tooltip("틀 안의 그림 (완성 카드를 쓸 때는 숨겨요)")]
        [SerializeField] Image art;
        [Tooltip("완성 카드가 없을 때 그림 칸 뒤에 까는 단색 배경 (그림의 투명한 부분으로 카드 뒤 화면이 비치지 않게). 색은 이 Image의 Color")]
        [SerializeField] Image artBackground;
        [Tooltip("완성 카드가 없을 때 그림 위에 한 번 더 그리는 틀 (그림 칸 밖으로 나온 배경·그림을 틀이 가려 모서리가 사각형으로 보이지 않게)")]
        [SerializeField] Image frameOverlay;
        [SerializeField] Text costLabel;
        [SerializeField] Text nameLabel;
        [SerializeField] Text descriptionLabel;
        [Tooltip("못 쓰는 카드를 흐리게 할 때 씀")]
        [SerializeField] CanvasGroup canvasGroup;

        [Header("종류별 틀")]
        [SerializeField] Sprite attackFrame;
        [SerializeField] Sprite defenseFrame;
        [SerializeField] Sprite specialFrame;
        [SerializeField] Sprite powerFrame;

        [Header("표시")]
        [Tooltip("에너지가 모자라 못 쓸 때 투명도")]
        [Range(0f, 1f)]
        [SerializeField] float unplayableAlpha = 0.55f;
        [Tooltip("강화된 카드 이름 형식. {0} = 카드 이름, {1} = 강화 단계 (\"검 베기 +3\")")]
        [SerializeField] string levelNameFormat = "{0} +{1}";
        [Tooltip("강화된 카드 이름 색")]
        [SerializeField] Color upgradedNameColor = new Color(0.12f, 0.48f, 0.12f);
        [Tooltip("강화로 코스트가 기본보다 낮아졌을 때 코스트 숫자 색 (레몬색 보석 위에서도 잘 보이게 진한 초록)")]
        [SerializeField] Color reducedCostColor = new Color(0.04f, 0.38f, 0.06f);

        Color baseNameColor = Color.black;
        Color baseCostColor = Color.white;
        int baseDescriptionSize;
        float baseDescriptionSpacing;
        bool colorsSaved;

        HandView owner;

        public CardInstance Card { get; private set; }
        /// <summary>이 카드를 가진 손패 (상점 미리보기면 null)</summary>
        public HandView Owner => owner;
        public RectTransform Rect => (RectTransform)transform;

        /// <summary>카드 내용 채우기 (description = 숫자가 들어간 설명, level = 강화 단계, 0 = 강화 전)</summary>
        public void Setup(CardInstance card, string description, HandView handOwner = null, int cost = -1, int level = 0)
        {
            Card = card;
            owner = handOwner;
            var data = card != null ? card.Data : null;
            Show(data, description, cost, level);
        }

        /// <summary>카드 데이터만으로 보여 주기 (상점 미리보기 등). cost −1 = 카드 기본 코스트</summary>
        public void Show(CardData data, string description) => Show(data, description, -1, 0);

        /// <summary>카드 보여 주기. cost −1 = 카드 기본 코스트, level = 강화 단계 (이름 뒤 "+N")</summary>
        public void Show(CardData data, string description, int cost, int level)
        {
            bool upgraded = level > 0;
            if (data == null) return;
            SaveColors();
            if (cost < 0) cost = data.Cost;
            bool composed = data.ComposedImage != null;
            if (frame != null) frame.sprite = composed ? data.ComposedImage : FrameFor(data.Type);
            if (art != null)
            {
                art.enabled = !composed && data.Art != null;
                art.sprite = data.Art;
            }
            // 완성 카드가 없으면: 단색 배경 → 그림 → 틀(한 번 더) 순서로 그려 틀의 그림 창 모양대로 보이게
            if (artBackground != null) artBackground.enabled = !composed;
            if (frameOverlay != null)
            {
                frameOverlay.sprite = composed ? null : FrameFor(data.Type);
                frameOverlay.enabled = !composed;
            }
            if (costLabel != null)
            {
                costLabel.text = cost.ToString();
                costLabel.color = cost < data.Cost ? reducedCostColor : baseCostColor;
            }
            if (nameLabel != null)
            {
                nameLabel.text = upgraded ? string.Format(levelNameFormat, data.LocalizedName, level) : data.LocalizedName;
                nameLabel.color = upgraded ? upgradedNameColor : baseNameColor;
            }
            if (descriptionLabel != null)
            {
                descriptionLabel.text = description;
                // 카드마다 설명 글자 크기·줄 간격을 따로 정할 수 있어요 (0 = Prefab 기본)
                descriptionLabel.fontSize = data.DescriptionFontSize > 0 ? data.DescriptionFontSize : baseDescriptionSize;
                descriptionLabel.lineSpacing = data.DescriptionLineSpacing > 0f ? data.DescriptionLineSpacing : baseDescriptionSpacing;
            }
        }

        void SaveColors()
        {
            if (colorsSaved) return;
            colorsSaved = true;
            if (nameLabel != null) baseNameColor = nameLabel.color;
            if (costLabel != null) baseCostColor = costLabel.color;
            if (descriptionLabel != null)
            {
                baseDescriptionSize = descriptionLabel.fontSize;
                baseDescriptionSpacing = descriptionLabel.lineSpacing;
            }
        }

        public void SetPlayable(bool playable)
        {
            if (canvasGroup != null) canvasGroup.alpha = playable ? 1f : unplayableAlpha;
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

        public void OnPointerEnter(PointerEventData e) { if (owner != null) owner.OnCardHover(this, true); }
        public void OnPointerExit(PointerEventData e) { if (owner != null) owner.OnCardHover(this, false); }
        public void OnPointerClick(PointerEventData e) { if (owner != null && e.button == PointerEventData.InputButton.Left) owner.OnCardClick(this); }
        public void OnBeginDrag(PointerEventData e) { if (owner != null) owner.OnCardBeginDrag(this, e); }
        public void OnDrag(PointerEventData e) { if (owner != null) owner.OnCardDrag(this, e); }
        public void OnEndDrag(PointerEventData e) { if (owner != null) owner.OnCardEndDrag(this, e); }
    }
}
