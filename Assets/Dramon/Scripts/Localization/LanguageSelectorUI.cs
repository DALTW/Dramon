using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>
    /// [한국어] [English] 버튼 두 개 (Prefab: Prefabs/UI/LanguageSelector). 누르면 바로 그 언어로 바뀌고 저장돼요.
    /// 지금 언어 버튼은 강조 색(버튼 그림 그대로 레몬 노랑), 다른 버튼은 흐린 색. 언어 이름은 번역하지 않아요.
    /// 모드 선택 화면 오른쪽 위와 ESC 메뉴 버튼 아래에 있어요.
    /// </summary>
    public class LanguageSelectorUI : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("언어 관리자 (Managers/Language)")]
        [SerializeField] LanguageManager manager;
        [Tooltip("[한국어] 버튼")]
        [SerializeField] Button koreanButton;
        [Tooltip("[English] 버튼")]
        [SerializeField] Button englishButton;

        [Header("색")]
        [Tooltip("지금 언어 버튼 색 (흰색 = 버튼 그림의 레몬 노랑 그대로)")]
        [SerializeField] Color selectedColor = Color.white;
        [Tooltip("다른 언어 버튼 색 (상점 탭의 고르지 않은 색과 같음)")]
        [SerializeField] Color idleColor = new Color(0.72f, 0.66f, 0.56f, 1f);

        void OnEnable()
        {
            if (koreanButton != null) koreanButton.onClick.AddListener(ChooseKorean);
            if (englishButton != null) englishButton.onClick.AddListener(ChooseEnglish);
            Loc.Changed += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            if (koreanButton != null) koreanButton.onClick.RemoveListener(ChooseKorean);
            if (englishButton != null) englishButton.onClick.RemoveListener(ChooseEnglish);
            Loc.Changed -= Refresh;
        }

        void ChooseKorean() => Choose(GameLanguage.Korean);
        void ChooseEnglish() => Choose(GameLanguage.English);

        void Choose(GameLanguage language)
        {
            var target = manager != null ? manager : LanguageManager.Instance;
            if (target != null) target.SetLanguage(language);
            Refresh();
        }

        void Refresh()
        {
            Paint(koreanButton, Loc.Language == GameLanguage.Korean);
            Paint(englishButton, Loc.Language == GameLanguage.English);
        }

        void Paint(Button button, bool selected)
        {
            if (button == null || button.targetGraphic == null) return;
            button.targetGraphic.color = selected ? selectedColor : idleColor;
        }
    }
}
